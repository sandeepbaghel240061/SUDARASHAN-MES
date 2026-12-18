using MES.Application.Configuration;
using MES.Domain.Common;
using MES.Domain.Configuration;

namespace MES.UnitTests.Domain;

public class ShiftTests
{
    private static readonly Guid Plant = Guid.NewGuid();

    private static ShiftDefinition Shift(string code, int startH, int endH, WorkDays days = WorkDays.All, int breakMin = 30)
        => new(Plant, code, code, new TimeOnly(startH, 0), new TimeOnly(endH, 0), breakMin, days);

    [Fact]
    public void Day_shift_duration_and_net_time()
    {
        var s = Shift("A", 6, 14);
        s.CrossesMidnight.ShouldBeFalse();
        s.Duration.ShouldBe(TimeSpan.FromHours(8));
        s.NetWorkingTime.ShouldBe(TimeSpan.FromMinutes(450));
    }

    [Fact]
    public void Night_shift_crosses_midnight_and_belongs_to_start_date()
    {
        var c = Shift("C", 22, 6);
        c.CrossesMidnight.ShouldBeTrue();
        c.Duration.ShouldBe(TimeSpan.FromHours(8));
        c.GetOccurrenceDate(new DateTime(2026, 12, 17, 2, 0, 0)).ShouldBe(new DateOnly(2026, 12, 16));
        c.GetOccurrenceDate(new DateTime(2026, 12, 16, 23, 0, 0)).ShouldBe(new DateOnly(2026, 12, 16));
        c.GetOccurrenceDate(new DateTime(2026, 12, 16, 12, 0, 0)).ShouldBeNull();
    }

    [Fact]
    public void End_time_is_exclusive()
    {
        var a = Shift("A", 6, 14);
        a.GetOccurrenceDate(new DateTime(2026, 12, 16, 14, 0, 0)).ShouldBeNull();
        a.GetOccurrenceDate(new DateTime(2026, 12, 16, 6, 0, 0)).ShouldBe(new DateOnly(2026, 12, 16));
    }

    [Fact]
    public void Production_date_respects_work_days()
    {
        // Friday night shift running into Saturday morning, weekdays only.
        var c = Shift("C", 22, 6, WorkDays.Weekdays);
        c.GetProductionDate(new DateTime(2026, 12, 19, 2, 0, 0)).ShouldBe(new DateOnly(2026, 12, 18)); // Sat 02:00 -> Fri
        c.GetProductionDate(new DateTime(2026, 12, 20, 2, 0, 0)).ShouldBeNull(); // Sun 02:00 -> Sat not worked
    }

    [Theory]
    [InlineData(6, 6, 0, "same time")]
    [InlineData(6, 14, 480, "Breaks")]
    [InlineData(6, 14, -1, "negative")]
    public void Invalid_shifts_are_rejected(int start, int end, int breakMin, string message)
        => Should.Throw<DomainException>(() => Shift("X", start, end, breakMin: breakMin)).Message.ShouldContain(message);

    [Fact]
    public void Shift_without_work_days_is_rejected()
        => Should.Throw<DomainException>(() => Shift("X", 6, 14, WorkDays.None));

    [Fact]
    public void Overlap_detection_handles_midnight_and_work_days()
    {
        var a = Shift("A", 6, 14);
        var b = Shift("B", 14, 22);
        var c = Shift("C", 22, 6);
        ShiftOverlap.Overlaps(a, b).ShouldBeFalse();
        ShiftOverlap.Overlaps(b, c).ShouldBeFalse();
        ShiftOverlap.Overlaps(c, a).ShouldBeFalse();
        ShiftOverlap.Overlaps(Shift("X", 5, 7), a).ShouldBeTrue();
        ShiftOverlap.Overlaps(Shift("Y", 4, 7), c).ShouldBeTrue(); // overlaps the tail after midnight

        var weekdays = Shift("W", 8, 16, WorkDays.Weekdays);
        var weekend = Shift("S", 8, 16, WorkDays.Saturday | WorkDays.Sunday);
        ShiftOverlap.Overlaps(weekdays, weekend).ShouldBeFalse();
    }

    [Fact]
    public void Sunday_night_shift_wraps_into_monday()
    {
        var sunNight = Shift("N", 22, 6, WorkDays.Sunday);
        var monMorning = Shift("M", 5, 13, WorkDays.Monday);
        ShiftOverlap.Overlaps(sunNight, monMorning).ShouldBeTrue();
    }
}

public class ProductionCalendarTests
{
    private readonly ShiftDefinition _weekdayShift = new(Guid.NewGuid(), "A", "Day", new TimeOnly(6, 0), new TimeOnly(14, 0), 30, WorkDays.Weekdays);

    [Fact]
    public void Exceptions_override_the_shift_pattern()
    {
        var cal = new ProductionCalendar(Guid.NewGuid(), "2027", "Calendar 2027", null);
        var holiday = new DateOnly(2027, 1, 26);    // Tuesday
        var extraDay = new DateOnly(2027, 1, 30);   // Saturday
        var normalSat = new DateOnly(2027, 2, 6);
        cal.AddException(holiday, CalendarDayType.Holiday, "Republic Day");
        cal.AddException(extraDay, CalendarDayType.ExtraWorkingDay, "Catch-up");

        cal.IsWorked(_weekdayShift, holiday).ShouldBeFalse();
        cal.IsWorked(_weekdayShift, extraDay).ShouldBeTrue();
        cal.IsWorked(_weekdayShift, normalSat).ShouldBeFalse();
        cal.IsWorked(_weekdayShift, new DateOnly(2027, 1, 27)).ShouldBeTrue();
    }

    [Fact]
    public void Duplicate_and_missing_exceptions_are_rejected()
    {
        var cal = new ProductionCalendar(Guid.NewGuid(), "C", "Cal", null);
        var d = new DateOnly(2027, 5, 1);
        cal.AddException(d, CalendarDayType.Shutdown, null);
        Should.Throw<DomainException>(() => cal.AddException(d, CalendarDayType.Holiday, null));
        cal.RemoveException(d);
        Should.Throw<DomainException>(() => cal.RemoveException(d));
    }
}
