namespace MES.Domain.Production;

/// <summary>One day of the capacity view: the start and end of the plant-local day in UTC.</summary>
public sealed record CapacityDay(DateOnly Date, DateTimeOffset StartUtc, DateTimeOffset EndUtc);

/// <summary>Work still to be done on one operation, with its scheduled window when the order has been scheduled.</summary>
public sealed record CapacityOperation(Guid WorkCenterId, decimal RequiredMinutes, DateTimeOffset? ScheduledStart, DateTimeOffset? ScheduledEnd);

public sealed record CapacityDayLoad(DateOnly Date, decimal AvailableMinutes, decimal LoadMinutes)
{
    public decimal UtilizationPercent => AvailableMinutes <= 0
        ? (LoadMinutes > 0 ? 999m : 0m)
        : Math.Round(LoadMinutes * 100m / AvailableMinutes, 1);

    public bool IsOverloaded => LoadMinutes > AvailableMinutes;
}

public sealed record CapacityWorkCenterLoad(
    Guid WorkCenterId,
    int Units,
    IReadOnlyList<CapacityDayLoad> Days,
    decimal UnscheduledMinutes,
    decimal BeyondHorizonMinutes);

/// <summary>
/// Compares the work that is still to be done with the available working time of each work center, day by day.
/// Available time = working time from the shift calendar (holidays and shutdowns taken off) times the capacity
/// units of the work center. Work of a scheduled operation is spread over the days of its scheduled window;
/// the part before the first day is charged to the first day (overdue work), the part after the last day is
/// counted as beyond the horizon. Operations without a schedule are shown separately.
/// </summary>
public static class CapacityLoadCalculator
{
    public static IReadOnlyList<CapacityWorkCenterLoad> Calculate(
        IReadOnlyList<CapacityOperation> operations,
        IReadOnlyDictionary<Guid, int> capacityUnits,
        WorkingCalendar workingCalendar,
        IReadOnlyList<CapacityDay> days)
    {
        var results = new List<CapacityWorkCenterLoad>();
        foreach (var group in operations.GroupBy(operation => operation.WorkCenterId))
        {
            var units = capacityUnits.TryGetValue(group.Key, out var configured) && configured > 0 ? configured : 1;
            var loadPerDay = new decimal[days.Count];
            decimal unscheduled = 0;
            decimal beyondHorizon = 0;

            foreach (var operation in group)
            {
                if (operation.ScheduledStart is not { } start || operation.ScheduledEnd is not { } end || end <= start)
                {
                    unscheduled += operation.RequiredMinutes;
                    continue;
                }
                var totalSeconds = (decimal)(end - start).TotalSeconds;
                var horizonStart = days[0].StartUtc;
                var horizonEnd = days[^1].EndUtc;

                if (start < horizonStart)
                {
                    var secondsBefore = (decimal)(Min(end, horizonStart) - start).TotalSeconds;
                    loadPerDay[0] += operation.RequiredMinutes * secondsBefore / totalSeconds;
                }
                if (end > horizonEnd)
                {
                    var secondsAfter = (decimal)(end - Max(start, horizonEnd)).TotalSeconds;
                    beyondHorizon += operation.RequiredMinutes * secondsAfter / totalSeconds;
                }
                for (var index = 0; index < days.Count; index++)
                {
                    var overlapStart = Max(start, days[index].StartUtc);
                    var overlapEnd = Min(end, days[index].EndUtc);
                    if (overlapEnd > overlapStart)
                    {
                        loadPerDay[index] += operation.RequiredMinutes * (decimal)(overlapEnd - overlapStart).TotalSeconds / totalSeconds;
                    }
                }
            }

            var dayLoads = days
                .Select((day, index) => new CapacityDayLoad(
                    day.Date,
                    Math.Round(AvailableMinutes(workingCalendar, day) * units, 1),
                    Math.Round(loadPerDay[index], 1)))
                .ToList();
            results.Add(new CapacityWorkCenterLoad(group.Key, units, dayLoads, Math.Round(unscheduled, 1), Math.Round(beyondHorizon, 1)));
        }
        return results;
    }

    /// <summary>Working minutes of one day for one capacity unit.</summary>
    public static decimal AvailableMinutes(WorkingCalendar workingCalendar, CapacityDay day)
    {
        if (workingCalendar.IsAroundTheClock)
        {
            return (decimal)(day.EndUtc - day.StartUtc).TotalMinutes;
        }
        decimal minutes = 0;
        foreach (var (windowStart, windowEnd) in workingCalendar.Windows)
        {
            var overlapStart = Max(windowStart, day.StartUtc);
            var overlapEnd = Min(windowEnd, day.EndUtc);
            if (overlapEnd > overlapStart)
            {
                minutes += (decimal)(overlapEnd - overlapStart).TotalMinutes;
            }
        }
        return minutes;
    }

    private static DateTimeOffset Min(DateTimeOffset first, DateTimeOffset second) => first <= second ? first : second;

    private static DateTimeOffset Max(DateTimeOffset first, DateTimeOffset second) => first >= second ? first : second;
}
