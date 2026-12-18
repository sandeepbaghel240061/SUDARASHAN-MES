using MES.Domain.Quality;

namespace MES.UnitTests.Quality;

public class StatisticalProcessControlTests
{
    private const double Tolerance = 0.002;
    private static readonly DateTimeOffset Start = new(2026, 6, 1, 6, 0, 0, TimeSpan.Zero);

    private static List<SpcValue> Values(params double[] numbers)
    {
        var values = new List<SpcValue>();
        for (var index = 0; index < numbers.Length; index++)
        {
            values.Add(new SpcValue(numbers[index], Start.AddMinutes(index), null));
        }
        return values;
    }

    [Theory]
    [InlineData(1, ControlChartType.IndividualsMovingRange)]
    [InlineData(2, ControlChartType.AverageRange)]
    [InlineData(10, ControlChartType.AverageRange)]
    [InlineData(11, ControlChartType.AverageStandardDeviation)]
    [InlineData(25, ControlChartType.AverageStandardDeviation)]
    public void The_chart_type_follows_the_subgroup_size(int subgroupSize, ControlChartType expected)
    {
        StatisticalProcessControl.ChartTypeFor(subgroupSize).ShouldBe(expected);
    }

    [Fact]
    public void Individuals_chart_limits_come_from_the_average_moving_range()
    {
        var analysis = StatisticalProcessControl.AnalyseVariable(Values(10, 12, 11, 13, 12), 1, null, null);

        // Mean 11.6, average moving range 1.5, sigma = 1.5 / d2(2) = 1.5 / 1.128.
        analysis.ChartType.ShouldBe(ControlChartType.IndividualsMovingRange);
        analysis.LocationChart.CenterLine.ShouldBe(11.6, Tolerance);
        analysis.LocationChart.UpperControlLimit.ShouldBe(11.6 + 3 * 1.5 / 1.128, 0.01);
        analysis.LocationChart.LowerControlLimit.ShouldBe(11.6 - 3 * 1.5 / 1.128, 0.01);
        analysis.LocationChart.Points.Count.ShouldBe(5);
        analysis.DispersionChart.CenterLine.ShouldBe(1.5, Tolerance);
        analysis.DispersionChart.UpperControlLimit.ShouldBe(3.267 * 1.5, 0.01);
        analysis.DispersionChart.LowerControlLimit.ShouldBe(0, Tolerance);
    }

    [Fact]
    public void Average_range_chart_uses_subgroup_means_and_ranges()
    {
        var analysis = StatisticalProcessControl.AnalyseVariable(Values(1, 2, 3, 4, 5, 2, 3, 4, 5, 6, 99), 5, null, null);

        // The incomplete last subgroup (99) is left out.
        analysis.ChartType.ShouldBe(ControlChartType.AverageRange);
        analysis.LocationChart.Points.Select(point => point.Value).ShouldBe([3.0, 4.0]);
        analysis.LocationChart.CenterLine.ShouldBe(3.5, Tolerance);
        // UCL = grand mean + A2 · R̄ with A2(5) = 0.577 and R̄ = 4.
        analysis.LocationChart.UpperControlLimit.ShouldBe(3.5 + 0.577 * 4, 0.01);
        analysis.DispersionChart.CenterLine.ShouldBe(4, Tolerance);
        analysis.Capability.ValueCount.ShouldBe(10);
    }

    [Fact]
    public void Average_standard_deviation_chart_is_used_for_large_subgroups()
    {
        var numbers = Enumerable.Range(0, 24).Select(index => 10.0 + (index % 4) * 0.1).ToArray();

        var analysis = StatisticalProcessControl.AnalyseVariable(Values(numbers), 12, 9, 11);

        analysis.ChartType.ShouldBe(ControlChartType.AverageStandardDeviation);
        analysis.LocationChart.Points.Count.ShouldBe(2);
        analysis.LocationChart.CenterLine.ShouldBe(10.15, Tolerance);
        analysis.DispersionChart.CenterLine.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Too_few_values_for_a_chart_are_refused()
    {
        Should.Throw<InvalidOperationException>(() => StatisticalProcessControl.AnalyseVariable(Values(10), 1, null, null));
        Should.Throw<InvalidOperationException>(() => StatisticalProcessControl.AnalyseVariable(Values(1, 2, 3, 4, 5), 5, null, null));
        Should.Throw<ArgumentOutOfRangeException>(() => StatisticalProcessControl.AnalyseVariable(Values(1, 2, 3), 26, null, null));
    }

    [Theory]
    [InlineData(2, 0.7979)]
    [InlineData(5, 0.9400)]
    [InlineData(10, 0.9727)]
    [InlineData(25, 0.9896)]
    public void C4_matches_the_published_table(int subgroupSize, double expected)
    {
        StatisticalProcessControl.C4(subgroupSize).ShouldBe(expected, 0.0005);
    }

    [Fact]
    public void A_point_beyond_three_sigma_breaks_rule_one()
    {
        var violations = StatisticalProcessControl.ApplyRunRules([0, 0.5, -0.5, 3.5, 0], 0, 1);

        violations.ShouldContain(violation => violation.PointIndex == 4 && violation.Rule == RunRule.BeyondControlLimits);
    }

    [Fact]
    public void Nine_points_on_one_side_break_rule_two()
    {
        double[] values = [0.5, 0.4, 0.6, 0.3, 0.5, 0.2, 0.6, 0.4, 0.5];

        var violations = StatisticalProcessControl.ApplyRunRules(values, 0, 1);

        violations.ShouldContain(violation => violation.PointIndex == 9 && violation.Rule == RunRule.NineOnOneSide);
    }

    [Fact]
    public void Six_points_steadily_rising_break_rule_three()
    {
        double[] values = [-1, -0.6, -0.2, 0.2, 0.6, 1.0];

        var violations = StatisticalProcessControl.ApplyRunRules(values, 0, 1);

        violations.ShouldContain(violation => violation.PointIndex == 6 && violation.Rule == RunRule.SixTrending);
    }

    [Fact]
    public void A_stable_process_has_no_signals()
    {
        double[] values = [0.2, -0.3, 0.5, -0.1, 0.0, 0.4, -0.6, 0.1, -0.2, 0.3];

        StatisticalProcessControl.ApplyRunRules(values, 0, 1).ShouldBeEmpty();
    }

    [Fact]
    public void Capability_indices_compare_the_specification_with_six_sigma()
    {
        var capability = StatisticalProcessControl.Capability([9, 10, 11], 1, 7, 13);

        capability.Mean.ShouldBe(10, Tolerance);
        capability.OverallSigma.ShouldBe(1, Tolerance);
        capability.Cp!.Value.ShouldBe(1, Tolerance);
        capability.Cpk!.Value.ShouldBe(1, Tolerance);
        capability.Pp!.Value.ShouldBe(1, Tolerance);
        capability.Ppk!.Value.ShouldBe(1, Tolerance);
        capability.ValuesOutsideSpecification.ShouldBe(0);
    }

    [Fact]
    public void One_sided_specifications_give_only_the_k_indices()
    {
        var capability = StatisticalProcessControl.Capability([9, 10, 11, 14], 1, null, 13);

        capability.Cp.ShouldBeNull();
        capability.Pp.ShouldBeNull();
        capability.Cpk!.Value.ShouldBe((13 - 11) / 3.0, Tolerance);
        capability.ValuesOutsideSpecification.ShouldBe(1);
    }

    [Fact]
    public void P_chart_limits_depend_on_the_units_inspected()
    {
        var samples = new List<SpcAttributeSample>
        {
            new(100, 5, Start, null),
            new(100, 3, Start.AddHours(1), null),
            new(100, 4, Start.AddHours(2), null),
            new(100, 8, Start.AddHours(3), null),
            new(400, 20, Start.AddHours(4), null),
        };

        var chart = StatisticalProcessControl.ProportionDefective(samples);

        chart.CenterLine.ShouldBe(0.05, Tolerance);
        chart.Points[0].UpperControlLimit.ShouldBe(0.05 + 3 * Math.Sqrt(0.05 * 0.95 / 100), Tolerance);
        chart.Points[4].UpperControlLimit.ShouldBe(0.05 + 3 * Math.Sqrt(0.05 * 0.95 / 400), Tolerance);
        chart.Points[0].LowerControlLimit.ShouldBe(0, Tolerance);
    }
}
