using MES.Domain.Common;
using MES.Domain.Reporting;

namespace MES.UnitTests.Dispensing;

public class ReportScheduleTests
{
    private static readonly DateTimeOffset Monday = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private static ReportSchedule Create(ReportFrequency frequency, int hour = 6, DayOfWeek? dayOfWeek = null, int? dayOfMonth = null) =>
        new(Guid.NewGuid(), frequency, hour, dayOfWeek, dayOfMonth, "a@example.com", "tester", Monday);

    [Fact]
    public void A_daily_report_runs_today_when_the_hour_is_ahead_and_tomorrow_when_it_has_passed()
    {
        Create(ReportFrequency.Daily, hour: 14).NextRunAtUtc.ShouldBe(new DateTimeOffset(2026, 12, 21, 14, 0, 0, TimeSpan.Zero));
        Create(ReportFrequency.Daily, hour: 6).NextRunAtUtc.ShouldBe(new DateTimeOffset(2026, 12, 22, 6, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void A_weekly_report_waits_for_its_day()
    {
        Create(ReportFrequency.Weekly, 6, DayOfWeek.Friday).NextRunAtUtc.ShouldBe(new DateTimeOffset(2026, 12, 25, 6, 0, 0, TimeSpan.Zero));
        Create(ReportFrequency.Weekly, 6, DayOfWeek.Monday).NextRunAtUtc.ShouldBe(new DateTimeOffset(2026, 12, 28, 6, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void A_monthly_report_runs_on_its_day_of_the_next_month_when_the_day_has_passed()
    {
        Create(ReportFrequency.Monthly, 6, dayOfMonth: 5).NextRunAtUtc.ShouldBe(new DateTimeOffset(2027, 1, 5, 6, 0, 0, TimeSpan.Zero));
        Create(ReportFrequency.Monthly, 6, dayOfMonth: 28).NextRunAtUtc.ShouldBe(new DateTimeOffset(2026, 12, 28, 6, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void After_a_run_the_next_run_moves_forward()
    {
        var schedule = Create(ReportFrequency.Daily, hour: 14);

        schedule.RecordRun(true, null, new DateTimeOffset(2026, 12, 21, 14, 0, 5, TimeSpan.Zero));

        schedule.NextRunAtUtc.ShouldBe(new DateTimeOffset(2026, 12, 22, 14, 0, 0, TimeSpan.Zero));
        schedule.LastRunSucceeded.ShouldBe(true);
    }

    [Theory]
    [InlineData("", 6)]
    [InlineData("nobody", 6)]
    [InlineData("a@example.com", 24)]
    public void Bad_recipients_or_hours_are_refused(string recipients, int hour)
    {
        Should.Throw<DomainException>(() => new ReportSchedule(Guid.NewGuid(), ReportFrequency.Daily, hour, null, null, recipients, "tester", Monday));
    }
}
