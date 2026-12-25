using MES.Domain.Production;

namespace MES.UnitTests.Production;

public class CapacityLoadTests
{
    private static readonly Guid WorkCenterId = Guid.NewGuid();
    private static readonly DateTimeOffset Monday = new(2026, 12, 28, 0, 0, 0, TimeSpan.Zero);

    private static List<CapacityDay> Days(int count)
        => Enumerable.Range(0, count)
            .Select(offset => new CapacityDay(DateOnly.FromDateTime(Monday.AddDays(offset).DateTime), Monday.AddDays(offset), Monday.AddDays(offset + 1)))
            .ToList();

    /// <summary>Two eight-hour windows (06:00 to 14:00) on Monday and Tuesday; nothing on Wednesday.</summary>
    private static WorkingCalendar TwoWorkingDays() => new(
    [
        (Monday.AddHours(6), Monday.AddHours(14)),
        (Monday.AddDays(1).AddHours(6), Monday.AddDays(1).AddHours(14)),
    ]);

    [Fact]
    public void Available_time_is_the_working_windows_times_the_capacity_units()
    {
        var operations = new List<CapacityOperation> { new(WorkCenterId, 96, Monday.AddHours(6), Monday.AddHours(8)) };
        var result = CapacityLoadCalculator.Calculate(operations, new Dictionary<Guid, int> { [WorkCenterId] = 2 }, TwoWorkingDays(), Days(3)).Single();
        result.Units.ShouldBe(2);
        result.Days[0].AvailableMinutes.ShouldBe(960m);
        result.Days[1].AvailableMinutes.ShouldBe(960m);
        result.Days[2].AvailableMinutes.ShouldBe(0m);
        result.Days[0].LoadMinutes.ShouldBe(96m);
        result.Days[0].UtilizationPercent.ShouldBe(10m);
    }

    [Fact]
    public void Work_is_spread_over_the_days_of_its_schedule_and_an_overload_is_flagged()
    {
        // 15 hours of work scheduled from Monday 06:00 to Tuesday 12:00 (30 hours): half on each day boundary share.
        var operations = new List<CapacityOperation> { new(WorkCenterId, 900, Monday.AddHours(6), Monday.AddDays(1).AddHours(12)) };
        var result = CapacityLoadCalculator.Calculate(operations, new Dictionary<Guid, int>(), TwoWorkingDays(), Days(2)).Single();
        result.Days[0].LoadMinutes.ShouldBe(540m);
        result.Days[1].LoadMinutes.ShouldBe(360m);
        result.Days[0].IsOverloaded.ShouldBeTrue();
        result.Days[1].IsOverloaded.ShouldBeFalse();
    }

    [Fact]
    public void Unscheduled_overdue_and_beyond_horizon_work_is_reported_separately()
    {
        var operations = new List<CapacityOperation>
        {
            new(WorkCenterId, 120, null, null),
            new(WorkCenterId, 100, Monday.AddHours(-2), Monday.AddHours(-1)),
            new(WorkCenterId, 200, Monday.AddDays(1).AddHours(12), Monday.AddDays(2).AddHours(12)),
        };
        var result = CapacityLoadCalculator.Calculate(operations, new Dictionary<Guid, int>(), TwoWorkingDays(), Days(2)).Single();
        result.UnscheduledMinutes.ShouldBe(120m);
        result.Days[0].LoadMinutes.ShouldBe(100m);
        result.Days[1].LoadMinutes.ShouldBe(100m);
        result.BeyondHorizonMinutes.ShouldBe(100m);
    }

    [Fact]
    public void Without_shifts_a_work_center_is_available_around_the_clock()
    {
        var operations = new List<CapacityOperation> { new(WorkCenterId, 720, Monday, Monday.AddDays(1)) };
        var result = CapacityLoadCalculator.Calculate(operations, new Dictionary<Guid, int>(), WorkingCalendar.AroundTheClock, Days(1)).Single();
        result.Days[0].AvailableMinutes.ShouldBe(1440m);
        result.Days[0].UtilizationPercent.ShouldBe(50m);
    }
}
