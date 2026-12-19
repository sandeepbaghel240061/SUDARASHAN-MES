using MES.Domain.Common;
using MES.Domain.Pharmaceutical;

namespace MES.UnitTests.Industry;

public class PharmaceuticalDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static BatchRecordReview NewReview()
    {
        return new BatchRecordReview("BRR-2026-00001", Guid.NewGuid(), "PO-2026-00007", "LOT-77", "planner");
    }

    private static void SettleEverything(BatchRecordReview review, string reviewer)
    {
        foreach (var item in review.Items.Where(item => !item.IsSettled).ToList())
        {
            var result = item.Kind == BatchReviewItemKind.Exception ? BatchReviewItemResult.Resolved : BatchReviewItemResult.Conforming;
            review.RecordItem(item.Id, result, "checked", Now, reviewer);
        }
    }

    // ---- signatures -----------------------------------------------------------------------------

    [Fact]
    public void A_signature_carries_its_meaning_and_detects_any_later_change()
    {
        var userId = Guid.NewGuid();
        var first = new ElectronicSignature(userId, "reviewer", SignatureMeaning.Reviewed, "BatchRecordReview", Guid.NewGuid(), "ABC", "ok", Now, null);
        var second = new ElectronicSignature(userId, "qa", SignatureMeaning.Released, "BatchRecordReview", first.EntityId, "ABC", null, Now.AddMinutes(5), first.SignatureHash);

        first.IsIntact.ShouldBeTrue();
        second.PreviousSignatureHash.ShouldBe(first.SignatureHash);
        second.Manifest.ShouldContain("qa");
        second.Manifest.ShouldContain("Released");

        typeof(ElectronicSignature)
            .GetProperty(nameof(ElectronicSignature.RecordDigest))!
            .GetSetMethod(nonPublic: true)!
            .Invoke(first, ["TAMPERED"]);
        first.IsIntact.ShouldBeFalse();
    }

    [Fact]
    public void The_digest_of_the_same_content_is_the_same_and_changes_with_the_content()
    {
        ElectronicSignature.DigestOf("a").ShouldBe(ElectronicSignature.DigestOf("a"));
        ElectronicSignature.DigestOf("a").ShouldNotBe(ElectronicSignature.DigestOf("b"));
    }

    // ---- batch review ---------------------------------------------------------------------------

    [Fact]
    public void A_new_review_starts_with_the_checklist_and_system_found_problems_are_added_once()
    {
        var review = NewReview();
        var referenceId = Guid.NewGuid();

        review.Items.Count.ShouldBe(BatchRecordReview.StandardChecklist.Length);
        review.AddException("Open nonconformance NCR-1", "Nonconformance", referenceId).ShouldBeTrue();
        review.AddException("Open nonconformance NCR-1", "Nonconformance", referenceId).ShouldBeFalse();

        review.Items.Single(item => item.Kind == BatchReviewItemKind.Exception).Result.ShouldBe(BatchReviewItemResult.Exception);
    }

    [Fact]
    public void The_review_cannot_be_completed_while_items_or_problems_are_open()
    {
        var review = NewReview();
        review.AddException("Open nonconformance NCR-1", "Nonconformance", Guid.NewGuid());

        Should.Throw<DomainException>(() => review.CompleteReview(Now, "reviewer"));

        var problem = review.Items.Single(item => item.Kind == BatchReviewItemKind.Exception);
        Should.Throw<DomainException>(() => review.RecordItem(problem.Id, BatchReviewItemResult.Conforming, "fine", Now, "reviewer"));
        Should.Throw<DomainException>(() => review.RecordItem(problem.Id, BatchReviewItemResult.Resolved, null, Now, "reviewer"));

        SettleEverything(review, "reviewer");
        review.CompleteReview(Now, "reviewer");

        review.Status.ShouldBe(BatchReviewStatus.ReadyForRelease);
    }

    [Fact]
    public void Someone_who_took_part_in_the_review_cannot_release_the_batch()
    {
        var review = NewReview();
        SettleEverything(review, "reviewer");
        review.CompleteReview(Now, "reviewer");

        Should.Throw<DomainException>(() => review.Release(Guid.NewGuid(), null, Now, "reviewer"));

        var signatureId = Guid.NewGuid();
        review.Release(signatureId, "Released for sale", Now, "qa");

        review.Status.ShouldBe(BatchReviewStatus.Released);
        review.DecisionSignatureId.ShouldBe(signatureId);
        review.DecidedBy.ShouldBe("qa");
        Should.Throw<DomainException>(() => review.AddManualItem("late"));
    }

    [Fact]
    public void A_change_after_completion_reopens_the_review_and_a_rejection_needs_a_reason()
    {
        var review = NewReview();
        SettleEverything(review, "reviewer");
        review.CompleteReview(Now, "reviewer");

        review.AddManualItem("Check retained samples");

        review.Status.ShouldBe(BatchReviewStatus.Open);
        Should.Throw<DomainException>(() => review.Release(Guid.NewGuid(), null, Now, "qa"));

        SettleEverything(review, "reviewer");
        review.CompleteReview(Now, "reviewer");
        Should.Throw<DomainException>(() => review.Reject(Guid.NewGuid(), "", Now, "qa"));
        review.Reject(Guid.NewGuid(), "Out of specification", Now, "qa");

        review.Status.ShouldBe(BatchReviewStatus.Rejected);
    }

    [Fact]
    public void The_signed_content_changes_when_a_review_item_changes()
    {
        var review = NewReview();
        SettleEverything(review, "reviewer");
        var before = review.SignedContent();

        review.AddManualItem("One more check");

        review.SignedContent().ShouldNotBe(before);
    }
}
