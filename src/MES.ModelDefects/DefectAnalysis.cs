using MES.Domain.ModelDefects;
using MES.Domain.Quality;

namespace MES.ModelDefects;

/// <summary>The few columns of a defect that the heat-map and the Pareto chart need.</summary>
public sealed record DefectAnalysisRow(
    string PartName,
    string DefectTypeCode,
    string? ReasonCode,
    DefectSeverity Severity,
    decimal Quantity,
    string? ComponentCode);

/// <summary>Counts defects per model part for the heat-map and ranks them for the Pareto chart. Pure calculations.</summary>
public static class DefectAnalysis
{
    public const int CriticalWeight = 10;
    public const int MajorWeight = 3;
    public const int MinorWeight = 1;

    public static int Weight(DefectSeverity severity) => severity switch
    {
        DefectSeverity.Critical => CriticalWeight,
        DefectSeverity.Major => MajorWeight,
        _ => MinorWeight,
    };

    /// <summary>One entry per part of the model (parts without defects get intensity 0).</summary>
    public static IReadOnlyList<HeatMapPartDto> BuildHeatMap(
        IEnumerable<string> allPartNames,
        IReadOnlyCollection<DefectAnalysisRow> rows,
        HeatMapMetric metric)
    {
        var perPart = new List<(string PartName, int Count, decimal Quantity, int Score, DefectSeverity? Worst, string? Component)>();
        foreach (var partName in allPartNames)
        {
            var partRows = rows.Where(row => row.PartName == partName).ToList();
            perPart.Add((
                partName,
                partRows.Count,
                partRows.Sum(row => row.Quantity),
                partRows.Sum(row => Weight(row.Severity)),
                partRows.Count == 0 ? null : partRows.Min(row => row.Severity),
                partRows.Select(row => row.ComponentCode).FirstOrDefault(code => code is not null)));
        }
        double ValueOf((string PartName, int Count, decimal Quantity, int Score, DefectSeverity? Worst, string? Component) entry) => metric switch
        {
            HeatMapMetric.Quantity => (double)entry.Quantity,
            HeatMapMetric.SeverityScore => entry.Score,
            _ => entry.Count,
        };
        var highestValue = perPart.Count == 0 ? 0 : perPart.Max(ValueOf);
        var heatMapParts = new List<HeatMapPartDto>();
        foreach (var entry in perPart)
        {
            var intensity = highestValue <= 0 ? 0 : ValueOf(entry) / highestValue;
            heatMapParts.Add(new HeatMapPartDto(
                entry.PartName,
                entry.Count,
                entry.Quantity,
                entry.Score,
                entry.Worst,
                Math.Round(intensity, 3),
                ColourFor(intensity),
                entry.Component));
        }
        return heatMapParts;
    }

    /// <summary>Pale yellow (few) to red (most). Intensity 0 gives null-like grey so that clean parts stand out as clean.</summary>
    public static string ColourFor(double intensity)
    {
        if (intensity <= 0)
        {
            return "#b8c4d0";
        }
        // Yellow (255,224,102) to red (200,30,30).
        var red = (int)Math.Round(255 + (200 - 255) * intensity);
        var green = (int)Math.Round(224 + (30 - 224) * intensity);
        var blue = (int)Math.Round(102 + (30 - 102) * intensity);
        return $"#{red:x2}{green:x2}{blue:x2}";
    }

    public static IReadOnlyList<ParetoItemDto> BuildPareto(IReadOnlyCollection<DefectAnalysisRow> rows, ParetoGrouping grouping)
    {
        string LabelOf(DefectAnalysisRow row) => grouping switch
        {
            ParetoGrouping.DefectType => row.DefectTypeCode,
            ParetoGrouping.Reason => row.ReasonCode ?? "(no reason)",
            _ => row.ComponentCode is null ? row.PartName : $"{row.PartName} [{row.ComponentCode}]",
        };
        var groups = rows
            .GroupBy(LabelOf)
            .Select(group => (Label: group.Key, Count: group.Count(), Quantity: group.Sum(row => row.Quantity)))
            .OrderByDescending(group => group.Count)
            .ThenByDescending(group => group.Quantity)
            .ThenBy(group => group.Label, StringComparer.Ordinal)
            .ToList();
        var total = groups.Sum(group => group.Count);
        var items = new List<ParetoItemDto>();
        var runningCount = 0;
        foreach (var group in groups)
        {
            runningCount += group.Count;
            items.Add(new ParetoItemDto(
                group.Label,
                group.Count,
                group.Quantity,
                Math.Round(100.0 * group.Count / total, 1),
                Math.Round(100.0 * runningCount / total, 1)));
        }
        return items;
    }
}
