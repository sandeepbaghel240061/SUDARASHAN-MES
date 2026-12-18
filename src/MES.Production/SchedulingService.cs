using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Production;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Production;

public interface ISchedulingService
{
    /// <summary>Calculates a schedule for the plant's open orders without saving it (simulation).</summary>
    Task<ScheduleResultDto> PreviewAsync(ScheduleRequest request, CancellationToken cancellationToken = default);
    /// <summary>Calculates the schedule and stores the scheduled start and end of every operation and order.</summary>
    Task<ScheduleResultDto> ApplyAsync(ScheduleRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Finite and infinite capacity scheduling of a plant's open production orders over the plant's shift calendar.
/// Work-center capacity = active resource units at the work center, else active machines, else 1.
/// Material and tool availability are not constraints yet (they need the material and tool modules).
/// </summary>
internal sealed class SchedulingService(
    ProductionData data,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : ISchedulingService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<ScheduleResultDto> PreviewAsync(
        ScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        var (result, orders, _) = await CalculateAsync(request, tracking: false, cancellationToken);
        return await MapAsync(result, orders, applied: false, cancellationToken);
    }

    public async Task<ScheduleResultDto> ApplyAsync(
        ScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, cancellationToken);
        var (result, orders, now) = await CalculateAsync(request, tracking: true, cancellationToken);
        var byOrder = result.Tasks
            .GroupBy(scheduledTask => scheduledTask.OrderId)
            .ToDictionary(
                scheduledTaskGroup => scheduledTaskGroup.Key,
                scheduledTaskGroup => scheduledTaskGroup.ToDictionary(
                    scheduledTask => scheduledTask.OperationId,
                    scheduledTask => (scheduledTask.Start, scheduledTask.End)));
        foreach (var order in orders)
        {
            if (byOrder.TryGetValue(order.Id, out var slots))
            {
                order.ApplySchedule(
                    slots,
                    now,
                    guard.ActorName,
                    $"Scheduled ({request.Mode}, {request.Rule}): {slots.Values.Min(slot => slot.Start):yyyy-MM-dd HH:mm} – {slots.Values.Max(slot => slot.End):yyyy-MM-dd HH:mm} UTC");
            }
        }
        audit.Record(AuditAction.BusinessEvent, "ProductionSchedule", request.PlantId.ToString(),
            $"{request.Mode} schedule applied to {orders.Count} orders ({request.Rule}{(request.OptimizeChangeovers ? ", changeover optimisation" : "")})");
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(result, orders, applied: true, cancellationToken);
    }

    private async Task<(ScheduleResult Result, List<ProductionOrder> Orders, DateTimeOffset Now)> CalculateAsync(
        ScheduleRequest scheduleRequest,
        bool tracking,
        CancellationToken cancellationToken)
    {
        if (scheduleRequest.HorizonDays is < 1 or > 366)
        {
            throw new ValidationFailedException(
                nameof(scheduleRequest.HorizonDays),
                "The horizon must be between 1 and 366 days.");
        }
        var plant = await Db.Plants
            .AsNoTracking()
            .FirstOrDefaultAsync(existingPlant => existingPlant.Id == scheduleRequest.PlantId, cancellationToken)
            ?? throw new NotFoundException("Plant", scheduleRequest.PlantId);
        var statuses = scheduleRequest.IncludeCreated
            ? new[] { OrderStatus.Created, OrderStatus.Released, OrderStatus.InProgress }
            : new[] { OrderStatus.Released, OrderStatus.InProgress };
        var query = (tracking
            ? data.OrdersWithDetails(true)
            : data.OrdersWithOperations()).Where(productionOrder => productionOrder.PlantId == scheduleRequest.PlantId
                && statuses.Contains(productionOrder.Status));
        var orders = await query.ToListAsync(cancellationToken);
        var now = clock.UtcNow;

        var jobs = orders
            .Select(productionOrder => new ScheduleJob(
                productionOrder.Id,
                productionOrder.Number,
                productionOrder.ProductId,
                productionOrder.Priority,
                productionOrder.PlannedStart,
                productionOrder.DueDate,
                productionOrder.CreatedAtUtc,
                productionOrder.Operations.Select(orderOperation =>
            {
                var remaining = Math.Max(0, productionOrder.Quantity - orderOperation.ProcessedQuantity);
                var done = orderOperation.Status is OperationStatus.Completed or OperationStatus.Skipped;
                return new ScheduleTask(
                    orderOperation.Id,
                    orderOperation.OperationNumber,
                    orderOperation.Predecessors,
                    orderOperation.WorkCenterId,
                    orderOperation.ActualStart is null ? orderOperation.SetupTimeSeconds : 0,
                    orderOperation.TeardownTimeSeconds + remaining * orderOperation.CycleTimePerUnitSeconds,
                    done,
                    orderOperation.Status == OperationStatus.Running);
            }).ToList()))
            .ToList();

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(plant.TimeZoneId);
        var shifts = await Db.Shifts
            .AsNoTracking()
            .Where(shiftDefinition => shiftDefinition.PlantId == scheduleRequest.PlantId)
            .ToListAsync(cancellationToken);
        var calendar = await Db.Calendars
            .AsNoTracking()
            .Include(productionCalendar => productionCalendar.Exceptions)
            .Where(productionCalendar => productionCalendar.PlantId == scheduleRequest.PlantId)
            .OrderBy(productionCalendar => productionCalendar.Code)
            .FirstOrDefaultAsync(cancellationToken);
        var working = ProductionScheduler.CalendarFromShifts(
            shifts,
            calendar,
            timeZone,
            now,
            scheduleRequest.HorizonDays);
        var workCenterIds = orders
            .SelectMany(productionOrder => productionOrder.Operations)
            .Where(orderOperation => orderOperation.WorkCenterId != null)
            .Select(orderOperation => orderOperation.WorkCenterId!.Value)
            .Distinct()
            .ToList();
        var units = await data.CapacityUnitsAsync(workCenterIds, cancellationToken);
        var capacities = workCenterIds.ToDictionary(id => id, id => new WorkCenterCapacity(id, units[id], working));

        var result = ProductionScheduler.Schedule(
            jobs,
            capacities,
            new ScheduleOptions(scheduleRequest.Mode, scheduleRequest.Rule, now, scheduleRequest.OptimizeChangeovers));
        if (working.IsAroundTheClock)
        {
            result = result with { Warnings = [
                .. result.Warnings,
                "No active shifts are defined for the plant, so work centers were scheduled around the clock."] };
        }
        return (result, orders, now);
    }

    private async Task<ScheduleResultDto> MapAsync(
        ScheduleResult scheduleResult,
        List<ProductionOrder> orders,
        bool applied,
        CancellationToken cancellationToken)
    {
        var products = await data.ProductsAsync(
            orders.Select(productionOrder => productionOrder.ProductId),
            cancellationToken);
        var workCenterCodes = await data.WorkCenterCodesAsync(
            scheduleResult.Tasks.Select(scheduledTask => scheduledTask.WorkCenterId),
            cancellationToken);
        var byId = orders.ToDictionary(productionOrder => productionOrder.Id);
        var operationNames = orders
            .SelectMany(productionOrder => productionOrder.Operations)
            .ToDictionary(orderOperation => orderOperation.Id, orderOperation => orderOperation.Name);
        return new ScheduleResultDto(scheduleResult.Mode, scheduleResult.Rule, clock.UtcNow,
            scheduleResult.Jobs
                .Select(scheduledJob => new ScheduledOrderDto(
                    scheduledJob.OrderId,
                    scheduledJob.OrderNumber,
                    scheduledJob.Sequence,
                    products.GetValueOrDefault(byId[scheduledJob.OrderId].ProductId).Code ?? "?",
                    byId[scheduledJob.OrderId].Priority,
                    scheduledJob.Start,
                    scheduledJob.End,
                    scheduledJob.DueDate,
                    Math.Round(scheduledJob.Lateness.TotalHours, 1)))
                .ToList(),
            scheduleResult.Tasks
                .OrderBy(scheduledTask => scheduledTask.Start)
                .Select(scheduledTask => new ScheduledOperationDto(
                    scheduledTask.OrderId,
                    byId[scheduledTask.OrderId].Number,
                    scheduledTask.OperationId,
                    scheduledTask.OperationNumber,
                    operationNames.GetValueOrDefault(scheduledTask.OperationId, "?"),
                    scheduledTask.WorkCenterId is { } workCenterId
                        ? workCenterCodes.GetValueOrDefault(workCenterId)
                        : null,
                    scheduledTask.Lane + 1,
                    scheduledTask.Start,
                    scheduledTask.End,
                    Math.Round(scheduledTask.WorkSeconds / 3600m, 2),
                    scheduledTask.SetupSaved))
                .ToList(),
            scheduleResult.Loads
                .Select(workCenterLoad => new WorkCenterLoadDto(
                    workCenterLoad.WorkCenterId,
                    workCenterCodes.GetValueOrDefault(workCenterLoad.WorkCenterId, "?"),
                    workCenterLoad.Units,
                    workCenterLoad.Operations,
                    workCenterLoad.WorkHours,
                    workCenterLoad.FirstStart,
                    workCenterLoad.LastEnd,
                    workCenterLoad.UtilizationPercent))
                .OrderBy(workCenterLoadDto => workCenterLoadDto.WorkCenterCode)
                .ToList(),
            scheduleResult.Warnings, scheduleResult.SetupsSaved, applied);
    }
}
