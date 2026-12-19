using MES.Domain.Automotive;
using MES.Domain.Common;

namespace MES.UnitTests.Industry;

public class AutomotiveDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static FmeaLineData Line(int severity, int occurrence, int detection)
    {
        return new FmeaLineData("Press fit", "Hold the bearing", "Bearing loose", "Noise", "Wrong force", severity, occurrence, detection, null, null, null);
    }

    // ---- risk rules -----------------------------------------------------------------------------

    [Theory]
    [InlineData(5, 5, 8, 200, ActionPriority.High)]
    [InlineData(5, 5, 4, 100, ActionPriority.Medium)]
    [InlineData(4, 3, 3, 36, ActionPriority.Low)]
    [InlineData(9, 2, 2, 36, ActionPriority.Medium)]
    [InlineData(10, 3, 4, 120, ActionPriority.High)]
    public void Risk_priority_follows_the_rpn_and_looks_at_severity_first(
        int severity,
        int occurrence,
        int detection,
        int expectedRpn,
        ActionPriority expectedPriority)
    {
        FmeaRisk.RpnOf(severity, occurrence, detection).ShouldBe(expectedRpn);
        FmeaRisk.PriorityOf(severity, occurrence, detection).ShouldBe(expectedPriority);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void Ratings_outside_one_to_ten_are_refused(int rating)
    {
        var study = new FmeaStudy("PFMEA-1", "Press", FmeaType.Process, null, null, null);

        Should.Throw<DomainException>(() => study.AddLine(Line(rating, 3, 3)));
    }

    // ---- FMEA study -----------------------------------------------------------------------------

    [Fact]
    public void A_study_with_an_unaddressed_high_priority_line_cannot_be_released()
    {
        var study = new FmeaStudy("PFMEA-1", "Press", FmeaType.Process, null, null, null);
        var risky = study.AddLine(Line(8, 6, 6));
        study.AddLine(Line(2, 2, 2));

        Should.Throw<DomainException>(() => study.Release(Now, "qm")).Message.ShouldContain("1");

        study.PlanAction(risky.Id, "Add a force monitor", "engineer", null);
        study.Release(Now, "qm");

        study.Status.ShouldBe(FmeaStatus.Released);
        study.ReleasedBy.ShouldBe("qm");
    }

    [Fact]
    public void After_release_lines_are_frozen_but_actions_can_still_be_completed_and_never_make_risk_worse()
    {
        var study = new FmeaStudy("PFMEA-1", "Press", FmeaType.Process, null, null, null);
        var risky = study.AddLine(Line(8, 6, 6));
        study.PlanAction(risky.Id, "Add a force monitor", "engineer", null);
        study.Release(Now, "qm");

        Should.Throw<DomainException>(() => study.AddLine(Line(1, 1, 1)));
        Should.Throw<DomainException>(() => study.UpdateLine(risky.Id, Line(1, 1, 1)));
        Should.Throw<DomainException>(() => study.RemoveLine(risky.Id));
        Should.Throw<DomainException>(() => study.CompleteAction(risky.Id, "Monitor installed", new DateOnly(2026, 6, 2), 8, 7, 6));

        study.CompleteAction(risky.Id, "Monitor installed", new DateOnly(2026, 6, 2), 8, 3, 3);

        var line = study.Lines.Single();
        line.RemainingRpn.ShouldBe(72);
        line.RemainingPriority.ShouldBe(ActionPriority.Low);
        line.Rpn.ShouldBe(288);
    }

    [Fact]
    public void An_action_must_be_planned_before_it_can_be_completed()
    {
        var study = new FmeaStudy("PFMEA-1", "Press", FmeaType.Process, null, null, null);
        var line = study.AddLine(Line(5, 5, 5));

        Should.Throw<DomainException>(() => study.CompleteAction(line.Id, "Done", new DateOnly(2026, 6, 2), 5, 4, 5));
    }

    // ---- PPAP -----------------------------------------------------------------------------------

    private static PpapSubmission NewSubmission(PpapSubmissionLevel level)
    {
        return new PpapSubmission("PPAP-2026-00001", Guid.NewGuid(), null, "B", level, PpapReason.NewPart, null, "engineer");
    }

    private static void ProvideAllRequired(PpapSubmission submission)
    {
        foreach (var element in submission.Elements.Where(element => element.IsRequired))
        {
            submission.RecordElement(element.Type, PpapElementStatus.Provided, "DOC-1", null, null);
        }
    }

    [Theory]
    [InlineData(PpapSubmissionLevel.Level1, 1)]
    [InlineData(PpapSubmissionLevel.Level2, 8)]
    [InlineData(PpapSubmissionLevel.Level3, 18)]
    [InlineData(PpapSubmissionLevel.Level4, 1)]
    [InlineData(PpapSubmissionLevel.Level5, 18)]
    public void The_submission_level_decides_which_of_the_eighteen_elements_are_required(PpapSubmissionLevel level, int requiredCount)
    {
        var submission = NewSubmission(level);

        submission.Elements.Count.ShouldBe(18);
        submission.Elements.Count(element => element.IsRequired).ShouldBe(requiredCount);
        submission.Elements.Single(element => element.Type == PpapElementType.PartSubmissionWarrant).IsRequired.ShouldBeTrue();
    }

    [Fact]
    public void A_submission_cannot_be_sent_while_required_elements_are_open()
    {
        var submission = NewSubmission(PpapSubmissionLevel.Level2);

        Should.Throw<DomainException>(() => submission.Submit(Now, "engineer")).Message.ShouldContain("PartSubmissionWarrant");

        ProvideAllRequired(submission);
        submission.Submit(Now, "engineer");

        submission.Status.ShouldBe(PpapStatus.Submitted);
    }

    [Fact]
    public void The_person_who_submitted_cannot_decide_and_a_rejection_needs_a_reason()
    {
        var submission = NewSubmission(PpapSubmissionLevel.Level1);
        ProvideAllRequired(submission);
        submission.Submit(Now, "engineer");

        Should.Throw<DomainException>(() => submission.Decide(PpapStatus.Approved, null, null, Now, "engineer"));
        Should.Throw<DomainException>(() => submission.Decide(PpapStatus.Rejected, null, null, Now, "qm"));

        submission.Decide(PpapStatus.Approved, "OK", null, Now, "qm");

        submission.Status.ShouldBe(PpapStatus.Approved);
        submission.MayShip(new DateOnly(2027, 1, 1)).ShouldBeTrue();
    }

    [Fact]
    public void An_interim_approval_allows_shipping_only_until_it_expires()
    {
        var submission = NewSubmission(PpapSubmissionLevel.Level1);
        ProvideAllRequired(submission);
        submission.Submit(Now, "engineer");

        Should.Throw<DomainException>(() => submission.Decide(PpapStatus.InterimApproved, null, null, Now, "qm"));
        Should.Throw<DomainException>(() => submission.Decide(PpapStatus.InterimApproved, null, new DateOnly(2026, 5, 1), Now, "qm"));

        submission.Decide(PpapStatus.InterimApproved, "Open: gauge study", new DateOnly(2026, 7, 1), Now, "qm");

        submission.MayShip(new DateOnly(2026, 7, 1)).ShouldBeTrue();
        submission.MayShip(new DateOnly(2026, 7, 2)).ShouldBeFalse();
    }

    [Fact]
    public void A_rejected_element_blocks_full_approval_and_the_warrant_cannot_be_not_applicable()
    {
        var submission = NewSubmission(PpapSubmissionLevel.Level1);

        Should.Throw<DomainException>(() => submission.RecordElement(
            PpapElementType.PartSubmissionWarrant, PpapElementStatus.NotApplicable, null, "n/a", null));
        Should.Throw<DomainException>(() => submission.RecordElement(
            PpapElementType.DesignRecords, PpapElementStatus.Accepted, "DOC", null, null)); // customer answers only after submission

        ProvideAllRequired(submission);
        submission.RecordElement(PpapElementType.ControlPlan, PpapElementStatus.Provided, "CP-1", null, null);
        submission.Submit(Now, "engineer");
        submission.RecordElement(PpapElementType.ControlPlan, PpapElementStatus.Rejected, "CP-1", "Missing reaction plan", null);

        Should.Throw<DomainException>(() => submission.Decide(PpapStatus.Approved, null, null, Now, "qm"));
    }

    [Fact]
    public void Only_the_fmea_elements_can_link_an_fmea_study_and_evidence_must_be_named()
    {
        var submission = NewSubmission(PpapSubmissionLevel.Level3);

        Should.Throw<DomainException>(() => submission.RecordElement(
            PpapElementType.ControlPlan, PpapElementStatus.Provided, "CP", null, Guid.NewGuid()));
        Should.Throw<DomainException>(() => submission.RecordElement(
            PpapElementType.ControlPlan, PpapElementStatus.Provided, null, null, null));

        submission.RecordElement(PpapElementType.ProcessFmea, PpapElementStatus.Provided, null, null, Guid.NewGuid());
    }
}
