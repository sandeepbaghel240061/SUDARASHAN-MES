using MES.Domain.Quality;
using MES.ModelDefects;

namespace MES.UnitTests.ModelDefects;

public class DefectAnalysisTests
{
    private static DefectAnalysisRow Row(string part, DefectSeverity severity, decimal quantity = 1, string type = "SCRATCH", string? reason = null, string? component = null)
        => new(part, type, reason, severity, quantity, component);

    [Fact]
    public void The_heat_map_scales_every_part_against_the_part_with_the_most_defects()
    {
        var rows = new[]
        {
            Row("HOUSING", DefectSeverity.Minor), Row("HOUSING", DefectSeverity.Minor),
            Row("HOUSING", DefectSeverity.Major), Row("HOUSING", DefectSeverity.Minor),
            Row("SHAFT", DefectSeverity.Minor), Row("SHAFT", DefectSeverity.Minor),
        };

        var parts = DefectAnalysis.BuildHeatMap(["HOUSING", "SHAFT", "COVER"], rows, HeatMapMetric.DefectCount);

        parts.Single(part => part.PartName == "HOUSING").Intensity.ShouldBe(1.0);
        parts.Single(part => part.PartName == "SHAFT").Intensity.ShouldBe(0.5);
        parts.Single(part => part.PartName == "COVER").Intensity.ShouldBe(0.0);
        parts.Single(part => part.PartName == "COVER").ColourHex.ShouldBe("#b8c4d0");
        parts.Single(part => part.PartName == "HOUSING").ColourHex.ShouldBe("#c81e1e");
        parts.Single(part => part.PartName == "HOUSING").WorstSeverity.ShouldBe(DefectSeverity.Major);
    }

    [Fact]
    public void The_severity_score_makes_one_critical_defect_outweigh_several_minor_ones()
    {
        var rows = new[]
        {
            Row("HOUSING", DefectSeverity.Minor), Row("HOUSING", DefectSeverity.Minor), Row("HOUSING", DefectSeverity.Minor),
            Row("SHAFT", DefectSeverity.Critical),
        };

        var parts = DefectAnalysis.BuildHeatMap(["HOUSING", "SHAFT"], rows, HeatMapMetric.SeverityScore);

        parts.Single(part => part.PartName == "SHAFT").SeverityScore.ShouldBe(DefectAnalysis.CriticalWeight);
        parts.Single(part => part.PartName == "SHAFT").Intensity.ShouldBe(1.0);
        parts.Single(part => part.PartName == "HOUSING").Intensity.ShouldBe(0.3);
    }

    [Fact]
    public void The_quantity_metric_counts_pieces_not_defects()
    {
        var rows = new[] { Row("HOUSING", DefectSeverity.Minor, quantity: 1), Row("SHAFT", DefectSeverity.Minor, quantity: 4) };

        var parts = DefectAnalysis.BuildHeatMap(["HOUSING", "SHAFT"], rows, HeatMapMetric.Quantity);

        parts.Single(part => part.PartName == "SHAFT").Intensity.ShouldBe(1.0);
        parts.Single(part => part.PartName == "HOUSING").Intensity.ShouldBe(0.25);
    }

    [Fact]
    public void Without_defects_every_part_has_intensity_zero()
    {
        var parts = DefectAnalysis.BuildHeatMap(["A", "B"], [], HeatMapMetric.DefectCount);

        parts.ShouldAllBe(part => part.Intensity == 0 && part.DefectCount == 0);
    }

    [Fact]
    public void The_pareto_ranks_groups_and_the_cumulative_share_ends_at_one_hundred()
    {
        var rows = new[]
        {
            Row("HOUSING", DefectSeverity.Minor, component: "RM-STEEL"), Row("HOUSING", DefectSeverity.Minor, component: "RM-STEEL"),
            Row("HOUSING", DefectSeverity.Major, component: "RM-STEEL"), Row("SEAL", DefectSeverity.Major),
        };

        var pareto = DefectAnalysis.BuildPareto(rows, ParetoGrouping.Component);

        pareto[0].Label.ShouldBe("HOUSING [RM-STEEL]");
        pareto[0].DefectCount.ShouldBe(3);
        pareto[0].Percent.ShouldBe(75.0);
        pareto[0].CumulativePercent.ShouldBe(75.0);
        pareto[1].Label.ShouldBe("SEAL");
        pareto[1].CumulativePercent.ShouldBe(100.0);
    }

    [Fact]
    public void The_pareto_can_group_by_reason_and_names_missing_reasons()
    {
        var rows = new[]
        {
            Row("A", DefectSeverity.Minor, reason: "MACHINE"), Row("B", DefectSeverity.Minor, reason: "MACHINE"),
            Row("C", DefectSeverity.Minor),
        };

        var pareto = DefectAnalysis.BuildPareto(rows, ParetoGrouping.Reason);

        pareto.Select(item => item.Label).ShouldBe(["MACHINE", "(no reason)"]);
    }
}
