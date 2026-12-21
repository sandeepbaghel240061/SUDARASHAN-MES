using MES.Domain.Common;
using MES.Domain.Maintenance;
using MES.Domain.MasterData;

namespace MES.UnitTests.Maintenance;

public class CalibrationToolAndReliabilityTests
{
    private static readonly DateOnly Today = new(2026, 6, 1);
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static CalibrationRecord Calibrate(int? intervalDays, params CalibrationPointData[] points)
    {
        var calibrationData = new CalibrationData(Today, "metrologist", null, "CERT-1", "Gauge block set", null, null);
        return new CalibrationRecord("CAL-2026-00001", MaintenanceTarget.ForTool(Guid.NewGuid()), calibrationData, points, intervalDays, Today, Now, "metrologist");
    }

    private static CalibrationPointData Point(decimal asFound, decimal? asLeft = null)
    {
        return new CalibrationPointData("50 N·m", 50m, 1m, "N·m", asFound, asLeft);
    }

    [Fact]
    public void Calibration_in_tolerance_as_found_passes_and_sets_the_next_due_date()
    {
        var calibration = Calibrate(180, Point(50.4m), Point(49.2m));

        calibration.Result.ShouldBe(CalibrationResult.Pass);
        calibration.WasFoundOutOfTolerance.ShouldBeFalse();
        calibration.NextDueOn.ShouldBe(Today.AddDays(180));
        calibration.Points.Select(point => point.Sequence).ShouldBe([1, 2]);
    }

    [Fact]
    public void Calibration_out_as_found_but_adjusted_passes_after_adjustment()
    {
        var calibration = Calibrate(180, Point(51.5m, 50.1m));

        calibration.Result.ShouldBe(CalibrationResult.PassAfterAdjustment);
        calibration.WasFoundOutOfTolerance.ShouldBeTrue();
        calibration.NextDueOn.ShouldBe(Today.AddDays(180));
    }

    [Fact]
    public void Calibration_still_out_of_tolerance_fails_without_a_next_due_date()
    {
        var withoutAdjustment = Calibrate(180, Point(52m));
        withoutAdjustment.Result.ShouldBe(CalibrationResult.Fail);
        withoutAdjustment.NextDueOn.ShouldBeNull();

        var adjustmentDidNotHelp = Calibrate(180, Point(52m, 51.2m));
        adjustmentDidNotHelp.Result.ShouldBe(CalibrationResult.Fail);
    }

    [Fact]
    public void Calibration_needs_points_and_cannot_be_in_the_future()
    {
        Should.Throw<DomainException>(() => Calibrate(180));
        var futureData = new CalibrationData(Today.AddDays(1), "metrologist", null, null, null, null, null);
        Should.Throw<DomainException>(() => new CalibrationRecord(
            "CAL-2026-00002",
            MaintenanceTarget.ForTool(Guid.NewGuid()),
            futureData,
            [Point(50m)],
            180,
            Today,
            Now,
            "metrologist"));
        Should.Throw<DomainException>(() => Calibrate(180, new CalibrationPointData("x", 1m, -1m, null, 1m, null)));
    }

    private static Tool NewTool()
    {
        return new Tool("DRILL-8", "Drill 8 mm", "Drill", "SN-1", null, null);
    }

    [Fact]
    public void Tool_life_warns_and_blocks_at_the_limit_and_resets_after_regrind()
    {
        var tool = NewTool();
        tool.ConfigureManagement(new ToolManagementData(100, null, 90, false, null, null, null));
        tool.LifeUnit.ShouldBe("uses");

        tool.RecordUsage(80, Now).ShouldBeFalse();
        tool.RecordUsage(10, Now).ShouldBeTrue();
        tool.IsLifeWarning.ShouldBeTrue();
        tool.UsageProblems(Today).ShouldBeEmpty();

        tool.RecordUsage(5, Now).ShouldBeFalse();
        tool.RecordUsage(5, Now).ShouldBeTrue();
        tool.IsLifeExhausted.ShouldBeTrue();
        tool.LifeRemaining.ShouldBe(0);
        tool.UsageProblems(Today).ShouldHaveSingleItem().ShouldContain("life limit");

        tool.ResetLife(isRegrind: true);
        tool.UsageCount.ShouldBe(0);
        tool.TotalUsageCount.ShouldBe(100);
        tool.RegrindCount.ShouldBe(1);
        tool.UsageProblems(Today).ShouldBeEmpty();
    }

    [Fact]
    public void Torque_tool_needs_a_valid_range()
    {
        var tool = NewTool();
        Should.Throw<DomainException>(() => tool.ConfigureManagement(new ToolManagementData(null, null, 90, true, 20, 10, null)));
        Should.Throw<DomainException>(() => tool.ConfigureManagement(new ToolManagementData(null, null, 90, true, null, 10, null)));
        Should.Throw<DomainException>(() => tool.ConfigureManagement(new ToolManagementData(0, null, 90, false, null, null, null)));

        tool.ConfigureManagement(new ToolManagementData(null, null, 90, true, 10, 20, 365));
        tool.TorqueMinimumNewtonMetres.ShouldBe(10);
        tool.TorqueMaximumNewtonMetres.ShouldBe(20);
    }

    [Fact]
    public void Tool_with_calibration_interval_is_blocked_until_calibrated_and_after_a_failure()
    {
        var tool = NewTool();
        tool.ConfigureManagement(new ToolManagementData(null, null, 90, true, 10, 20, 180));
        tool.UsageProblems(Today).ShouldHaveSingleItem().ShouldContain("never been calibrated");

        tool.ApplyCalibration(Today, failed: false, Today.AddDays(180));
        tool.UsageProblems(Today).ShouldBeEmpty();
        tool.UsageProblems(Today.AddDays(181)).ShouldHaveSingleItem().ShouldContain("calibration was due");

        tool.ApplyCalibration(Today.AddDays(10), failed: true, null);
        tool.UsageProblems(Today.AddDays(11)).ShouldHaveSingleItem().ShouldContain("failed");

        Should.Throw<DomainException>(() => tool.ApplyCalibration(Today.AddDays(5), failed: false, null));
    }

    [Fact]
    public void Retiring_a_tool_takes_it_off_its_machine()
    {
        var tool = NewTool();
        tool.Assign(Guid.NewGuid(), Guid.NewGuid(), Now);
        tool.AssignedAtUtc.ShouldBe(Now);

        tool.ChangeStatus(ToolStatus.Retired);
        tool.AssignedMachineId.ShouldBeNull();
        tool.UsageProblems(Today).ShouldHaveSingleItem().ShouldContain("retired");
        Should.Throw<DomainException>(() => tool.Assign(Guid.NewGuid(), null, Now));
    }

    [Fact]
    public void Reliability_figures_come_from_breakdowns_inside_the_period()
    {
        var periodStart = new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero);
        var periodEnd = periodStart.AddHours(100);
        var breakdowns = new List<BreakdownInterval>
        {
            new(periodStart.AddHours(10), periodStart.AddHours(12)),
            new(periodStart.AddHours(50), periodStart.AddHours(54)),
            // Started before the period: only its downtime inside the period counts, not the failure.
            new(periodStart.AddHours(-5), periodStart.AddHours(1)),
        };

        var figures = ReliabilityCalculator.Calculate(breakdowns, periodStart, periodEnd);

        figures.FailureCount.ShouldBe(2);
        figures.DowntimeHours.ShouldBe(7);
        figures.UptimeHours.ShouldBe(93);
        figures.MeanTimeBetweenFailuresHours.ShouldBe(46.5m);
        figures.MeanTimeToRepairHours.ShouldBe(3);
        figures.AvailabilityPercent.ShouldBe(93);
    }

    [Fact]
    public void Reliability_without_breakdowns_has_full_availability_and_no_means()
    {
        var periodStart = new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero);

        var figures = ReliabilityCalculator.Calculate([], periodStart, periodStart.AddDays(1));

        figures.FailureCount.ShouldBe(0);
        figures.MeanTimeBetweenFailuresHours.ShouldBeNull();
        figures.MeanTimeToRepairHours.ShouldBeNull();
        figures.AvailabilityPercent.ShouldBe(100);
    }

    [Fact]
    public void An_unrepaired_breakdown_counts_downtime_up_to_the_end_of_the_period()
    {
        var periodStart = new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero);
        var periodEnd = periodStart.AddHours(10);

        var figures = ReliabilityCalculator.Calculate([new BreakdownInterval(periodStart.AddHours(8), null)], periodStart, periodEnd);

        figures.FailureCount.ShouldBe(1);
        figures.DowntimeHours.ShouldBe(2);
        figures.MeanTimeToRepairHours.ShouldBeNull();
        figures.AvailabilityPercent.ShouldBe(80);
    }
}
