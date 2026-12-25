using MES.Domain.Common;
using MES.Domain.DocumentControl;

namespace MES.UnitTests.DocumentControl;

public class ControlledDocumentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 8, 0, 0, TimeSpan.Zero);

    private static ControlledDocument NewDocument(int? reviewMonths = null)
    {
        var document = new ControlledDocument("sop-001", "Cleaning procedure", DocumentCategory.StandardOperatingProcedure, "owner", true, reviewMonths);
        document.AddRevision("//docs/sop-001-v1.pdf", "First issue", "alice", Now);
        return document;
    }

    [Fact]
    public void A_revision_goes_draft_review_effective_and_the_author_cannot_approve_it()
    {
        var document = NewDocument();
        Should.Throw<DomainException>(() => document.Approve(1, "bob", Now));
        document.Submit(1);
        Should.Throw<DomainException>(() => document.Approve(1, "ALICE", Now));
        document.Approve(1, "bob", Now.AddDays(1));
        document.EffectiveRevision!.Number.ShouldBe(1);
        document.EffectiveRevision.ApprovedBy.ShouldBe("bob");
    }

    [Fact]
    public void Only_one_revision_is_open_at_a_time_and_a_new_effective_revision_supersedes_the_old()
    {
        var document = NewDocument();
        document.Submit(1);
        document.Approve(1, "bob", Now);
        document.AddRevision("//docs/v2.pdf", "Changed step 4", "alice", Now.AddDays(30));
        Should.Throw<DomainException>(() => document.AddRevision("//docs/v3.pdf", "Another", "alice", Now));
        document.Submit(2);
        document.Approve(2, "bob", Now.AddDays(31));
        document.GetRevision(1).Status.ShouldBe(DocumentRevisionStatus.Superseded);
        document.EffectiveRevision!.Number.ShouldBe(2);
    }

    [Fact]
    public void A_rejected_revision_goes_back_to_draft_with_the_reason()
    {
        var document = NewDocument();
        document.Submit(1);
        Should.Throw<DomainException>(() => document.Reject(1, "no", "alice"));
        Should.Throw<DomainException>(() => document.Reject(1, " ", "bob"));
        document.Reject(1, "Step 3 unclear", "bob");
        document.GetRevision(1).Status.ShouldBe(DocumentRevisionStatus.Draft);
        document.GetRevision(1).RejectionReason.ShouldBe("Step 3 unclear");
    }

    [Fact]
    public void The_review_date_follows_the_effective_date_and_obsolete_documents_take_no_revisions()
    {
        var document = NewDocument(reviewMonths: 12);
        document.NextReviewDueUtc.ShouldBeNull();
        document.Submit(1);
        document.Approve(1, "bob", Now);
        document.NextReviewDueUtc.ShouldBe(Now.AddMonths(12));
        Should.Throw<DomainException>(() => document.MakeObsolete(" ", Now));
        document.MakeObsolete("Process discontinued", Now);
        document.IsObsolete.ShouldBeTrue();
        document.EffectiveRevision.ShouldBeNull();
        Should.Throw<DomainException>(() => document.AddRevision("x", "y", "alice", Now));
        Should.Throw<DomainException>(() => new ControlledDocument("D", "T", DocumentCategory.Other, "o", false, 0));
    }
}
