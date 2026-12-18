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
    Task<ScheduleResultDto> PreviewAsync(ScheduleRequest request, CancellationToken ct = default);
    /// <summary>Calculates the schedule and stores the scheduled start and end of every operation and order.</summary>
    Task<ScheduleResultDto> ApplyAsync(ScheduleRequest request, CancellationToken ct = default);
}

/// <summary>
/// Finite and infinite capacity scheduling of a plant's open production orders over the plant's shift calendar.
/// Work-center capacity = active resource units at the work center, else active machines, else 1.
/// Material and tool availability are not constraints yet (they need the material and tool modules).
/// </summary>
internal sealed class SchedulingService(ProductionData data, IAccessGuard guard, IAuditTrail audit, IClock clock) : ISchedulingService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<ScheduleResultDto> PreviewAsync(ScheduleRequest request, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, ct);
        var (result, orders, _) = await CalculateAsync(request, tracking: false, ct);
        return await MapAsync(result, orders, applied: false, ct);
    }

    public async Task<ScheduleResultDto> ApplyAsync(ScheduleRequest request, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, ct);
        var (result, orders, now) = await CalculateAsync(request, tracking: true, ct);
        var byOrder = result.Tasks.GroupBy(t => t.OrderId).ToDictionary(g => g.Key, g => g.ToDictionary(t => t.OperationId, t => (t.Start, t.End)));
        foreach (var order in orders)
            if (byOrder.TryGetValue(order.Id, out var slots))
                order.ApplySchedule(slots, now, guard.ActorName, $"Scheduled ({request.Mode}, {request.Rule}): {slots.Values.Min(s => s.Start):yyyy-MM-dd HH:mm} – {slots.Values.Max(s => s.End):yyyy-MM-dd HH:mm} UTC");
        audit.Record(AuditAction.BusinessEvent, "ProductionSchedule", request.PlantId.ToString(),
            $"{request.Mode} schedule applied to {orders.Count} orders ({request.Rule}{(request.OptimizeChangeovers ? ", changeover optimisation" : "")})");
        await Db.SaveChangesAsync(ct);
        return await MapAsync(result, orders, applied: true, ct);
    }

    private async Task<(ScheduleResult Result, List<ProductionOrder> Orders, DateTimeOffset Now)> CalculateAsync(ScheduleRequest r, bool tracking, CancellationToken ct)
    {
        if (r.HorizonDays is < 1 or > 366) throw new ValidationFailedException(nameof(r.HorizonDays), "The horizon must be between 1 and 366 days.");
        var plant = await Db.Plants.AsNoTracking().FirstOrDefaultAsync(p => p.Id == r.PlantId, ct) ?? throw new NotFoundException("Plant", r.PlantId);
        var statuses = r.IncludeCreated
            ? new[] { OrderStatus.Created, OrderStatus.Released, OrderStatus.InProgress }
            : new[] { OrderStatus.Released, OrderStatus.InProgress };
        var query = (tracking ? data.OrdersWithDetails(true) : data.OrdersWithOperations()).Where(o => o.PlantId == r.PlantId && statuses.Contains(o.Status));
        var orders = await query.ToListAsync(ct);
        var now = clock.UtcNow;

        var jobs = orders.Select(o => new ScheduleJob(o.Id, o.Number, o.ProductId, o.Priority, o.PlannedStart, o.DueDate, o.CreatedAtUtc,
            o.Operations.Select(x =>
            {
                var remaining = Math.Max(0, o.Quantity - x.ProcessedQuantity);
                var done = x.Status is OperationStatus.Completed or OperationStatus.Skipped;
                return new ScheduleTask(x.Id, x.OperationNumber, x.Predecessors, x.WorkCenterId, x.ActualStart is null ? x.SetupTimeSeconds : 0,
                    x.TeardownTimeSeconds + remaining * x.CycleTimePerUnitSeconds, done, x.Status == OperationStatus.Running);
            }).ToList())).ToList();

        var tz = TimeZoneInfo.FindSystemTimeZoneById(plant.TimeZoneId);
        var shifts = await Db.Shifts.AsNoTracking().Where(s => s.PlantId == r.PlantId).ToListAsync(ct);
        var calendar = await Db.Calendars.AsNoTracking().Include(c => c.Exceptions).Where(c => c.PlantId == r.PlantId).OrderBy(c => c.Code).FirstOrDefaultAsync(ct);
        var working = ProductionScheduler.CalendarFromShifts(shifts, calendar, tz, now, r.HorizonDays);
        var wcIds = orders.SelectMany(o => o.Operations).Where(x => x.WorkCenterId != null).Select(x => x.WorkCenterId!.Value).Distinct().ToList();
        var units = await data.CapacityUnitsAsync(wcIds, ct);
        var capacities = wcIds.ToDictionary(id => id, id => new WorkCenterCapacity(id, units[id], working));

        var result = ProductionScheduler.Schedule(jobs, capacities, new ScheduleOptions(r.Mode, r.Rule, now, r.OptimizeChangeovers));
        if (working.IsAroundTheClock)
            result = result with { Warnings = [.. result.Warnings, "No active shifts are defined for the plant, so work centers were scheduled around the clock."] };
        return (result, orders, now);
    }

    private async Task<ScheduleResultDto> MapAsync(ScheduleResult s, List<ProductionOrder> orders, bool applied, CancellationToken ct)
    {
        var products = await data.ProductsAsync(orders.Select(o => o.ProductId), ct);
        var wcs = await data.WorkCenterCodesAsync(s.Tasks.Select(t => t.WorkCenterId), ct);
        var byId = orders.ToDictionary(o => o.Id);
        var opNames = orders.SelectMany(o => o.Operations).ToDictionary(x => x.Id, x => x.Name);
        return new ScheduleResultDto(s.Mode, s.Rule, clock.UtcNow,
            s.Jobs.Select(j => new ScheduledOrderDto(j.OrderId, j.OrderNumber, j.Sequence, products.GetValueOrDefault(byId[j.OrderId].ProductId).Code ?? "?",
                byId[j.OrderId].Priority, j.Start, j.End, j.DueDate, Math.Round(j.Lateness.TotalHours, 1))).ToList(),
            s.Tasks.OrderBy(t => t.Start).Select(t => new ScheduledOperationDto(t.OrderId, byId[t.OrderId].Number, t.OperationId, t.OperationNumber,
                opNames.GetValueOrDefault(t.OperationId, "?"), t.WorkCenterId is { } w ? wcs.GetValueOrDefault(w) : null, t.Lane + 1, t.Start, t.End,
                Math.Round(t.WorkSeconds / 3600m, 2), t.SetupSaved)).ToList(),
            s.Loads.Select(l => new WorkCenterLoadDto(l.WorkCenterId, wcs.GetValueOrDefault(l.WorkCenterId, "?"), l.Units, l.Operations, l.WorkHours, l.FirstStart, l.LastEnd,
                l.UtilizationPercent)).OrderBy(l => l.WorkCenterCode).ToList(),
            s.Warnings, s.SetupsSaved, applied);
    }
}
