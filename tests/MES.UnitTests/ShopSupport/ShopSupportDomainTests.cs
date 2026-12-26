using MES.Domain.Common;
using MES.Domain.ShopSupport;
using MES.ShopSupport;

namespace MES.UnitTests.ShopSupport;

public class ShopSupportDomainTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 26, 6, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Attendance_counts_minutes_and_cannot_be_closed_twice()
    {
        var record = new AttendanceRecord("anna", null, null, "PO-1", Start);
        record.Minutes(Start.AddMinutes(30)).ShouldBe(30);
        record.ClockOut(Start.AddHours(2));
        record.Minutes(Start.AddHours(9)).ShouldBe(120);
        Should.Throw<DomainException>(() => record.ClockOut(Start.AddHours(3)));
    }

    [Fact]
    public void Nobody_approves_their_own_time_and_approved_time_is_final()
    {
        var record = new AttendanceRecord("anna", null, null, "PO-1", Start);
        Should.Throw<DomainException>(() => record.Approve("boss")); // still open
        record.ClockOut(Start.AddHours(1));
        Should.Throw<DomainException>(() => record.Approve("ANNA"));
        record.Approve("boss");
        record.Status.ShouldBe(AttendanceStatus.Approved);
        Should.Throw<DomainException>(() => record.Correct(Start, Start.AddHours(2), "late"));
    }

    [Fact]
    public void A_correction_needs_a_reason_and_a_later_end()
    {
        var record = new AttendanceRecord("anna", null, null, "PO-1", Start);
        Should.Throw<DomainException>(() => record.Correct(Start, Start.AddHours(2), " "));
        Should.Throw<DomainException>(() => record.Correct(Start, Start, "forgot"));
        record.Correct(Start, Start.AddHours(8), "forgot to clock out");
        record.Status.ShouldBe(AttendanceStatus.Closed);
        record.Minutes(Start.AddDays(2)).ShouldBe(480);
    }

    [Fact]
    public void A_printer_with_a_host_needs_a_port()
    {
        Should.Throw<DomainException>(() => new LabelPrinter("P1", "Dock", LabelLanguage.Zpl, "10.0.0.5", null));
        new LabelPrinter("P2", "Spool only", LabelLanguage.Text, null, null).Host.ShouldBeNull();
        new LabelPrinter("P3", "Dock", LabelLanguage.Zpl, "10.0.0.5", 9100).Port.ShouldBe(9100);
    }

    [Fact]
    public void Template_fields_are_found_once_and_known_fields_depend_on_the_subject()
    {
        LabelService.FieldsOf("^FD{{LotNumber}}^FS {{ MaterialCode }} {{LotNumber}}").ShouldBe(["LotNumber", "MaterialCode"]);
        LabelService.KnownFields(LabelSubject.Lot).ShouldContain("ExpiresOn");
        LabelService.KnownFields(LabelSubject.StorageLocation).ShouldNotContain("LotNumber");
    }

    [Theory]
    [InlineData(IssueSeverity.Critical, 4)]
    [InlineData(IssueSeverity.High, 24)]
    [InlineData(IssueSeverity.Medium, 72)]
    [InlineData(IssueSeverity.Low, 168)]
    public void Due_time_follows_the_severity(IssueSeverity severity, int hours)
    {
        ShopIssue.DueHours(severity).ShouldBe(hours);
    }

    private static ShopIssue NewIssue(IssueSeverity severity = IssueSeverity.High)
        => new("ISS-1", "Leak", null, IssueCategory.Equipment, severity, "anna", null, null, "FILLER-1", Start, Start.AddHours(ShopIssue.DueHours(severity)));

    [Fact]
    public void An_issue_is_resolved_then_closed_by_somebody_else_and_can_be_reopened()
    {
        var issue = NewIssue();
        Should.Throw<DomainException>(() => issue.Close("boss", null)); // not resolved yet
        issue.Assign("tom");
        issue.Status.ShouldBe(IssueStatus.InProgress);
        issue.Resolve("seal replaced", Start.AddHours(3));
        Should.Throw<DomainException>(() => issue.Close("TOM", "tom"));
        issue.Close("boss", "tom");
        issue.Status.ShouldBe(IssueStatus.Closed);
        Should.Throw<DomainException>(() => issue.Assign("tom"));
        issue.Reopen(Start.AddDays(1));
        issue.Status.ShouldBe(IssueStatus.InProgress);
        issue.DueUtc.ShouldBe(Start.AddDays(1).AddHours(24));
    }

    [Fact]
    public void Escalation_stops_at_level_three_and_only_applies_to_open_work()
    {
        var issue = NewIssue(IssueSeverity.Critical);
        issue.IsOverdue(Start.AddHours(3)).ShouldBeFalse();
        issue.IsOverdue(Start.AddHours(5)).ShouldBeTrue();
        issue.Escalate().ShouldBeTrue();
        issue.Escalate().ShouldBeTrue();
        issue.Escalate().ShouldBeTrue();
        issue.Escalate().ShouldBeFalse();
        issue.EscalationLevel.ShouldBe(3);
        var resolved = NewIssue();
        resolved.Resolve("done", Start);
        resolved.Escalate().ShouldBeFalse();
        resolved.IsOverdue(Start.AddDays(30)).ShouldBeFalse();
    }
}
