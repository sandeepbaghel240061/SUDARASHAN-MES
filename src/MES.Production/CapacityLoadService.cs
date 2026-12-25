using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Production;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Production;

public sealed record CapacityLoadDayDto(DateOnly Date, decimal AvailableMinutes, decimal LoadMinutes, decimal UtilizationPercent, bool IsOverloaded);

public sealed record CapacityLoadWorkCenterDto(
    Guid WorkCenterId,
    string WorkCenterCode,
    int CapacityUnits,
    decimal TotalAvailableMinutes,
    decimal TotalLoadMinutes,
    decimal UtilizationPercent,
    int OverloadedDays,
    decimal UnscheduledMinutes,
    decimal BeyondHorizonMinutes,
    IReadOnlyList<CapacityLoadDayDto> Days);

public sealed record CapacityLoadDto(
    Guid PlantId,
    DateOnly FromDate,
    int Days,
    bool AroundTheClock,
    IReadOnlyList<CapacityLoadWorkCenterDto> WorkCenters,
    IReadOnlyList<string> Warnings);

public interface ICapacityLoadService
{
    /// <summary>Work still to be done against available working time, per work center and day.</summary>
    Task<CapacityLoadDto> GetAsync(Guid plantId, DateOnly? fromDate, int days, bool includeCreated, CancellationToken cancellationToken = default);
}

/// <summary>
/// Capacity planning view: for each work center with open operations, the required minutes (setup, teardown and
/// the remaining quantity times the cycle time) against the available minutes of the plant's shifts and production
/// calendar times the work center's capacity units. Run the finite schedule first to place the work on days;
/// operations without a schedule are listed as unscheduled load.
/// </summary>
internal sealed class CapacityLoadService(ProductionData data, IAccessGuard guard, IClock clock) : ICapacityLoadService
{
    public async Task<CapacityLoadDto> GetAsync(Guid plantId, DateOnly? fromDate, int days, bool includeCreated, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        if (days is < 1 or > 90)
        {
            throw new ValidationFailedException(nameof(days), "The number of days must be between 1 and 90.");
        }
        var db = data.Db;
        var plant = await db.Plants.AsNoTracking().FirstOrDefaultAsync(existing => existing.Id == plantId, cancellationToken)
            ?? throw new NotFoundException("Plant", plantId);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(plant.TimeZoneId);
        var firstDate = fromDate ?? DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.UtcNow, timeZone).DateTime);

        var capacityDays = new List<CapacityDay>();
        for (var offset = 0; offset < days; offset++)
        {
            var date = firstDate.AddDays(offset);
            capacityDays.Add(new CapacityDay(date, LocalMidnightUtc(date, timeZone), LocalMidnightUtc(date.AddDays(1), timeZone)));
        }

        var statuses = includeCreated
            ? new[] { OrderStatus.Created, OrderStatus.Released, OrderStatus.InProgress }
            : new[] { OrderStatus.Released, OrderStatus.InProgress };
        var orders = await data.OrdersWithOperations()
            .Where(productionOrder => productionOrder.PlantId == plantId && statuses.Contains(productionOrder.Status))
            .ToListAsync(cancellationToken);

        var operations = new List<CapacityOperation>();
        foreach (var productionOrder in orders)
        {
            foreach (var orderOperation in productionOrder.Operations)
            {
                var finished = orderOperation.Status is OperationStatus.Completed or OperationStatus.Skipped;
                if (finished || orderOperation.WorkCenterId is not { } workCenterId)
                {
                    continue;
                }
                var remainingQuantity = Math.Max(0, productionOrder.Quantity - orderOperation.ProcessedQuantity);
                var setupSeconds = orderOperation.ActualStart is null ? orderOperation.SetupTimeSeconds : 0;
                var requiredSeconds = setupSeconds + orderOperation.TeardownTimeSeconds + remainingQuantity * orderOperation.CycleTimePerUnitSeconds;
                operations.Add(new CapacityOperation(workCenterId, requiredSeconds / 60m, orderOperation.ScheduledStart, orderOperation.ScheduledEnd));
            }
        }

        var shifts = await db.Shifts.AsNoTracking().Where(shift => shift.PlantId == plantId).ToListAsync(cancellationToken);
        var calendar = await db.Calendars.AsNoTracking().Include(existing => existing.Exceptions)
            .Where(existing => existing.PlantId == plantId).OrderBy(existing => existing.Code).FirstOrDefaultAsync(cancellationToken);
        var workingCalendar = ProductionScheduler.CalendarFromShifts(shifts, calendar, timeZone, capacityDays[0].StartUtc, days);

        var workCenterIds = operations.Select(operation => operation.WorkCenterId).Distinct().ToList();
        var units = await data.CapacityUnitsAsync(workCenterIds, cancellationToken);
        var codes = await data.WorkCenterCodesAsync(workCenterIds.Select(id => (Guid?)id), cancellationToken);
        var loads = CapacityLoadCalculator.Calculate(operations, units, workingCalendar, capacityDays);

        var workCenters = loads
            .Select(load =>
            {
                var totalAvailable = load.Days.Sum(day => day.AvailableMinutes);
                var totalLoad = load.Days.Sum(day => day.LoadMinutes);
                return new CapacityLoadWorkCenterDto(
                    load.WorkCenterId,
                    codes.GetValueOrDefault(load.WorkCenterId, "?"),
                    load.Units,
                    totalAvailable,
                    totalLoad,
                    totalAvailable <= 0 ? (totalLoad > 0 ? 999m : 0m) : Math.Round(totalLoad * 100m / totalAvailable, 1),
                    load.Days.Count(day => day.IsOverloaded),
                    load.UnscheduledMinutes,
                    load.BeyondHorizonMinutes,
                    load.Days.Select(day => new CapacityLoadDayDto(day.Date, day.AvailableMinutes, day.LoadMinutes, day.UtilizationPercent, day.IsOverloaded)).ToList());
            })
            .OrderBy(workCenter => workCenter.WorkCenterCode)
            .ToList();

        var warnings = new List<string>();
        if (workingCalendar.IsAroundTheClock)
        {
            warnings.Add("No active shifts are defined for the plant, so each work center is counted as available 24 hours a day.");
        }
        if (workCenters.Any(workCenter => workCenter.UnscheduledMinutes > 0))
        {
            warnings.Add("Some operations have no schedule yet. Run the finite schedule to place them on days.");
        }
        return new CapacityLoadDto(plantId, firstDate, days, workingCalendar.IsAroundTheClock, workCenters, warnings);
    }

    private static DateTimeOffset LocalMidnightUtc(DateOnly date, TimeZoneInfo timeZone)
    {
        var localMidnight = date.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(localMidnight, timeZone.GetUtcOffset(localMidnight)).ToUniversalTime();
    }
}
