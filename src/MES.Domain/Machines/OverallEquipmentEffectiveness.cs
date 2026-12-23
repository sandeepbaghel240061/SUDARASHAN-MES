namespace MES.Domain.Machines;

/// <summary>OEE = availability × performance × quality, each between 0 and 1.</summary>
public sealed record OeeResult(
    double Availability,
    double Performance,
    double Quality,
    double Oee,
    double PlannedMinutes,
    double DowntimeMinutes,
    double RunMinutes);

public static class OverallEquipmentEffectiveness
{
    /// <summary>
    /// Calculates OEE for a period.
    /// Availability = run time ÷ planned time, where run time = planned time − downtime.
    /// Performance = (ideal cycle time × total count) ÷ run time, capped at 1.
    /// Quality = good count ÷ total count.
    /// With no ideal cycle time, performance is taken as 1; with no output, quality is taken as 1.
    /// </summary>
    public static OeeResult Calculate(
        double plannedMinutes,
        double downtimeMinutes,
        double? idealCycleSeconds,
        decimal goodCount,
        decimal scrapCount)
    {
        var planned = Math.Max(0, plannedMinutes);
        var downtime = Math.Clamp(downtimeMinutes, 0, planned);
        var runMinutes = planned - downtime;

        double availability;
        if (planned > 0)
        {
            availability = runMinutes / planned;
        }
        else
        {
            availability = 0;
        }

        var totalCount = (double)(goodCount + scrapCount);
        double performance;
        if (idealCycleSeconds is { } idealSeconds && idealSeconds > 0 && runMinutes > 0)
        {
            var idealMinutes = idealSeconds * totalCount / 60.0;
            performance = Math.Min(1.0, idealMinutes / runMinutes);
        }
        else
        {
            performance = 1.0;
        }

        double quality;
        if (totalCount > 0)
        {
            quality = (double)goodCount / totalCount;
        }
        else
        {
            quality = 1.0;
        }

        var oee = availability * performance * quality;
        return new OeeResult(availability, performance, quality, oee, planned, downtime, runMinutes);
    }

    /// <summary>
    /// Calculates OEE when the ideal time is already known as a sum over several products (each with its own
    /// cycle time). Ideal minutes = sum over confirmations of ideal cycle time × (good + scrap) ÷ 60.
    /// Availability here is run time ÷ observed time, where run time = observed time − downtime.
    /// </summary>
    public static OeeResult CalculateFromIdealMinutes(
        double observedMinutes,
        double downtimeMinutes,
        double idealMinutes,
        decimal goodCount,
        decimal scrapCount)
    {
        var observed = Math.Max(0, observedMinutes);
        var downtime = Math.Clamp(downtimeMinutes, 0, observed);
        var runMinutes = observed - downtime;

        double availability = observed > 0 ? runMinutes / observed : 0;

        double performance = 1.0;
        if (idealMinutes > 0 && runMinutes > 0)
        {
            performance = Math.Min(1.0, idealMinutes / runMinutes);
        }

        var totalCount = (double)(goodCount + scrapCount);
        double quality = totalCount > 0 ? (double)goodCount / totalCount : 1.0;

        return new OeeResult(availability, performance, quality, availability * performance * quality, observed, downtime, runMinutes);
    }
}
