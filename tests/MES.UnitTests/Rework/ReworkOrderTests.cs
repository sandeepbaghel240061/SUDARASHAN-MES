using MES.Domain.Common;
using MES.Domain.Rework;

namespace MES.UnitTests.Rework;

public class ReworkOrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 10, 0, 0, TimeSpan.Zero);

    private static ReworkOrder NewOrder(int maximumAttempts = 2, decimal quantity = 5, Guid? serialUnitId = null)
    {
        var data = new ReworkOrderData(
            "Bore too small", quantity, "BORE-SMALL", null, null, null, null, serialUnitId, serialUnitId is null ? null : "H-1", null, null, maximumAttempts);
        return new ReworkOrder("RWK-2026-00001", data, "inspector", Now);
    }

    [Fact]
    public void A_new_order_waits_for_a_decision_in_the_first_attempt()
    {
        var order = NewOrder();
        order.Status.ShouldBe(ReworkStatus.Open);
        order.AttemptNumber.ShouldBe(1);
        order.Disposition.ShouldBeNull();
    }

    [Fact]
    public void A_single_serial_number_must_have_the_quantity_one()
    {
        Should.Throw<DomainException>(() => NewOrder(quantity: 2, serialUnitId: Guid.NewGuid()));
    }

    [Fact]
    public void Rework_needs_steps_and_runs_to_a_passed_reinspection()
    {
        var order = NewOrder();
        Should.Throw<DomainException>(() => order.Decide(ReworkDisposition.Rework, null, [], "boss", Now));

        order.Decide(ReworkDisposition.Rework, "Re-bore", ["Re-bore to 25.0", "Clean"], "boss", Now);
        order.Status.ShouldBe(ReworkStatus.InProgress);
        order.Steps.Count.ShouldBe(2);

        var secondStep = order.Steps.Single(step => step.Sequence == 2);
        Should.Throw<DomainException>(() => order.CompleteStep(secondStep.Id, null, "operator", Now));
        order.CompleteStep(order.Steps.Single(step => step.Sequence == 1).Id, null, "operator", Now);
        order.Status.ShouldBe(ReworkStatus.InProgress);
        order.CompleteStep(secondStep.Id, "ok", "operator", Now);
        order.Status.ShouldBe(ReworkStatus.AwaitingReinspection);

        order.Reinspect(true, "good", "inspector", Now);
        order.Status.ShouldBe(ReworkStatus.Completed);
        order.IsFinished.ShouldBeTrue();
    }

    [Fact]
    public void A_failed_reinspection_starts_the_next_attempt_and_the_last_failure_scraps()
    {
        var order = NewOrder(maximumAttempts: 2);
        order.Decide(ReworkDisposition.Repair, null, ["Weld"], "boss", Now);
        order.CompleteStep(order.Steps.Single().Id, null, "operator", Now);
        order.Reinspect(false, "crack remains", "inspector", Now);
        order.Status.ShouldBe(ReworkStatus.Open);
        order.AttemptNumber.ShouldBe(2);
        order.Disposition.ShouldBeNull();

        order.Decide(ReworkDisposition.Repair, null, ["Weld again"], "boss", Now);
        order.Steps.Count.ShouldBe(2);
        order.CompleteStep(order.Steps.Single(step => step.AttemptNumber == 2).Id, null, "operator", Now);
        order.Reinspect(false, null, "inspector", Now);
        order.Status.ShouldBe(ReworkStatus.Scrapped);
        order.ClosedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public void Use_as_it_is_and_scrap_need_a_written_note()
    {
        Should.Throw<DomainException>(() => NewOrder().Decide(ReworkDisposition.UseAsIs, " ", [], "boss", Now));
        Should.Throw<DomainException>(() => NewOrder().Decide(ReworkDisposition.Scrap, null, [], "boss", Now));

        var accepted = NewOrder();
        accepted.Decide(ReworkDisposition.UseAsIs, "Customer concession 4711", [], "boss", Now);
        accepted.Status.ShouldBe(ReworkStatus.Completed);

        var scrapped = NewOrder();
        scrapped.Decide(ReworkDisposition.Scrap, "Cracked beyond repair", [], "boss", Now);
        scrapped.Status.ShouldBe(ReworkStatus.Scrapped);

        var returned = NewOrder();
        returned.Decide(ReworkDisposition.ReturnToSupplier, null, [], "boss", Now);
        returned.Status.ShouldBe(ReworkStatus.Completed);
    }

    [Fact]
    public void A_finished_order_cannot_be_cancelled_or_decided_again()
    {
        var order = NewOrder();
        order.Cancel("Reported twice", Now);
        order.Status.ShouldBe(ReworkStatus.Cancelled);
        Should.Throw<DomainException>(() => order.Cancel("again", Now));
        Should.Throw<DomainException>(() => order.Decide(ReworkDisposition.Scrap, "x", [], "boss", Now));
    }
}
