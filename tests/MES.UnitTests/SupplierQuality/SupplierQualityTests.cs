using MES.Domain.Common;
using MES.Domain.SupplierQuality;
using MES.SupplierQuality;

namespace MES.UnitTests.SupplierQuality;

public class SupplierQualityTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 8, 0, 0, TimeSpan.Zero);

    private static SupplierCorrectiveAction NewScar()
        => new("SCAR-2026-00001", Guid.NewGuid(), "SUP-1", null, "Burrs on housings", null, Now.AddDays(14), Now, "quality");

    [Fact]
    public void A_corrective_action_needs_a_future_due_date_and_a_response_before_closing()
    {
        Should.Throw<DomainException>(() => new SupplierCorrectiveAction("SCAR-1", Guid.NewGuid(), "SUP-1", null, "T", null, Now, Now, "q"));
        var scar = NewScar();
        Should.Throw<DomainException>(() => scar.Close(true, null, Now, "q"));
        scar.RecordResponse("Worn tool", "Tool replaced, added check", Now.AddDays(3));
        scar.Status.ShouldBe(SupplierCorrectiveActionStatus.ResponseReceived);
        scar.Close(true, null, Now.AddDays(10), "q");
        scar.Status.ShouldBe(SupplierCorrectiveActionStatus.Closed);
        Should.Throw<DomainException>(() => scar.Cancel("late", Now, "q"));
    }

    [Fact]
    public void A_not_effective_closing_needs_a_comment_and_overdue_means_no_response_after_the_due_date()
    {
        var scar = NewScar();
        scar.IsOverdue(Now.AddDays(13)).ShouldBeFalse();
        scar.IsOverdue(Now.AddDays(15)).ShouldBeTrue();
        scar.RecordResponse("Cause", "Action", Now.AddDays(16));
        scar.IsOverdue(Now.AddDays(20)).ShouldBeFalse();
        Should.Throw<DomainException>(() => scar.Close(false, " ", Now.AddDays(21), "q"));
        scar.Close(false, "Problem came back", Now.AddDays(21), "q");
        scar.WasEffective.ShouldBe(false);
    }

    [Theory]
    [InlineData(10, 0, 10, 100, 100, "A")]
    [InlineData(8, 2, 10, 90, 90, "B")]
    [InlineData(6, 0, 10, 60, 60, "D")]
    public void Acceptance_rate_and_rating(int accepted, int deviation, int decided, double rate, double score, string rating)
    {
        var acceptanceRate = SupplierScoring.AcceptanceRatePercent(accepted, deviation, decided);
        acceptanceRate.ShouldBe((decimal)rate);
        SupplierScoring.Score(acceptanceRate, 0).ShouldBe((decimal)score);
        SupplierScoring.Rating(SupplierScoring.Score(acceptanceRate, 0)).ShouldBe(rating);
    }

    [Fact]
    public void Overdue_actions_lower_the_score_and_no_decided_lots_counts_as_perfect()
    {
        SupplierScoring.AcceptanceRatePercent(0, 0, 0).ShouldBe(100m);
        SupplierScoring.Score(96m, 2).ShouldBe(86m);
        SupplierScoring.Score(5m, 3).ShouldBe(0m);
    }
}
