namespace MES.Domain.Maintenance;

/// <summary>One breakdown of an asset: when it failed and when it was back in service (null: still down).</summary>
public sealed record BreakdownInterval(DateTimeOffset FailedAtUtc, DateTimeOffset? RestoredAtUtc);

/// <summary>Reliability figures of one asset over a period.</summary>
public sealed record ReliabilityFigures(
    int FailureCount,
    decimal PeriodHours,
    decimal DowntimeHours,
    decimal UptimeHours,
    /// <summary>Mean time between failures: uptime divided by the number of failures. Null without failures.</summary>
    decimal? MeanTimeBetweenFailuresHours,
    /// <summary>Mean time to repair: downtime of the repaired failures divided by their number. Null without repairs.</summary>
    decimal? MeanTimeToRepairHours,
    /// <summary>Share of the period the asset was not down, in percent.</summary>
    decimal AvailabilityPercent);

/// <summary>
/// Calculates MTBF, MTTR and availability from breakdowns. Only the part of each breakdown inside the period counts
/// as downtime; a breakdown counts as a failure when it started inside the period. A breakdown still open at the
/// end of the period counts as down until the end of the period, but not for MTTR.
/// </summary>
public static class ReliabilityCalculator
{
    public static ReliabilityFigures Calculate(
        IReadOnlyCollection<BreakdownInterval> breakdowns,
        DateTimeOffset periodStartUtc,
        DateTimeOffset periodEndUtc)
    {
        if (periodEndUtc <= periodStartUtc)
        {
            throw new ArgumentException("The period must end after it starts.");
        }
        var periodHours = (decimal)(periodEndUtc - periodStartUtc).TotalHours;
        var failureCount = 0;
        var repairedCount = 0;
        var repairHoursOfRepairedFailures = 0m;
        var downtimeHoursInPeriod = 0m;
        foreach (var breakdown in breakdowns)
        {
            var restoredOrPeriodEnd = breakdown.RestoredAtUtc ?? periodEndUtc;
            var overlapStart = breakdown.FailedAtUtc > periodStartUtc ? breakdown.FailedAtUtc : periodStartUtc;
            var overlapEnd = restoredOrPeriodEnd < periodEndUtc ? restoredOrPeriodEnd : periodEndUtc;
            if (overlapEnd > overlapStart)
            {
                downtimeHoursInPeriod += (decimal)(overlapEnd - overlapStart).TotalHours;
            }
            var startedInPeriod = breakdown.FailedAtUtc >= periodStartUtc && breakdown.FailedAtUtc < periodEndUtc;
            if (!startedInPeriod)
            {
                continue;
            }
            failureCount++;
            if (breakdown.RestoredAtUtc is { } restoredAtUtc)
            {
                repairedCount++;
                repairHoursOfRepairedFailures += (decimal)(restoredAtUtc - breakdown.FailedAtUtc).TotalHours;
            }
        }
        // Overlapping breakdowns of the same asset are unusual; never report more downtime than the period.
        if (downtimeHoursInPeriod > periodHours)
        {
            downtimeHoursInPeriod = periodHours;
        }
        var uptimeHours = periodHours - downtimeHoursInPeriod;
        decimal? meanTimeBetweenFailures = null;
        if (failureCount > 0)
        {
            meanTimeBetweenFailures = Math.Round(uptimeHours / failureCount, 2);
        }
        decimal? meanTimeToRepair = null;
        if (repairedCount > 0)
        {
            meanTimeToRepair = Math.Round(repairHoursOfRepairedFailures / repairedCount, 2);
        }
        var availabilityPercent = Math.Round(uptimeHours * 100m / periodHours, 2);
        return new ReliabilityFigures(
            failureCount,
            Math.Round(periodHours, 2),
            Math.Round(downtimeHoursInPeriod, 2),
            Math.Round(uptimeHours, 2),
            meanTimeBetweenFailures,
            meanTimeToRepair,
            availabilityPercent);
    }
}
