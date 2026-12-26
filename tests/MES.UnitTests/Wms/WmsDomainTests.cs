using MES.Domain.Common;
using MES.Domain.Wms;

namespace MES.UnitTests.Wms;

public class WmsDomainTests
{
    private static readonly Guid MaterialId = Guid.NewGuid();
    private static readonly Guid LocationA = Guid.NewGuid();
    private static readonly Guid LocationB = Guid.NewGuid();

    [Fact]
    public void A_delivery_line_cannot_be_over_received_beyond_the_tolerance()
    {
        var line = new InboundDeliveryLine(Guid.NewGuid(), 1, MaterialId, 100);
        line.Receive(100, 0);
        Should.Throw<DomainException>(() => line.Receive(1, 0));

        var tolerantLine = new InboundDeliveryLine(Guid.NewGuid(), 1, MaterialId, 100);
        tolerantLine.Receive(105, 5);
        tolerantLine.IsComplete.ShouldBeTrue();
        Should.Throw<DomainException>(() => tolerantLine.Receive(1, 5));
    }

    [Fact]
    public void The_delivery_status_follows_the_received_quantities()
    {
        var delivery = new InboundDelivery("D1", Guid.NewGuid(), LocationA, "Acme", null, null);
        var first = new InboundDeliveryLine(delivery.Id, 1, MaterialId, 10);
        var second = new InboundDeliveryLine(delivery.Id, 2, MaterialId, 5);
        delivery.RefreshStatus([first, second]);
        delivery.Status.ShouldBe(InboundDeliveryStatus.Open);

        first.Receive(10, 0);
        delivery.RefreshStatus([first, second]);
        delivery.Status.ShouldBe(InboundDeliveryStatus.PartiallyReceived);
        Should.Throw<DomainException>(() => delivery.Cancel());

        second.Receive(5, 0);
        delivery.RefreshStatus([first, second]);
        delivery.Status.ShouldBe(InboundDeliveryStatus.Received);
        Should.Throw<DomainException>(delivery.EnsureCanReceive);
    }

    [Fact]
    public void A_task_is_worked_once_and_only_putaway_can_change_its_target()
    {
        var putaway = new WarehouseTask("T1", WarehouseTaskType.Putaway, MaterialId, null, 5, LocationA, LocationB, 5, null);
        putaway.Claim("anna");
        putaway.Status.ShouldBe(WarehouseTaskStatus.InProgress);
        var otherBin = Guid.NewGuid();
        putaway.ChangeTarget(otherBin);
        putaway.ToLocationId.ShouldBe(otherBin);
        putaway.Complete("anna", DateTimeOffset.UtcNow, null);
        Should.Throw<DomainException>(() => putaway.Complete("anna", DateTimeOffset.UtcNow, null));
        Should.Throw<DomainException>(() => putaway.Cancel("late"));

        var pick = new WarehouseTask("T2", WarehouseTaskType.Pick, MaterialId, null, 5, LocationA, LocationB, 3, null);
        Should.Throw<DomainException>(() => pick.ChangeTarget(otherBin));
    }

    [Theory]
    [InlineData(11, 0)]    // above the minimum of 10: nothing
    [InlineData(5, 35)]
    [InlineData(10, 30)]   // at the minimum: fill up to the maximum of 40
    [InlineData(0, 40)]
    public void Replenishment_fills_up_to_the_maximum_when_stock_is_at_or_below_the_minimum(int onHand, int expected)
    {
        var rule = new ReplenishmentRule(MaterialId, LocationA, 10, 40);
        rule.QuantityNeeded(onHand).ShouldBe(expected);
    }

    [Fact]
    public void A_replenishment_rule_needs_a_maximum_above_the_minimum()
    {
        Should.Throw<DomainException>(() => new ReplenishmentRule(MaterialId, LocationA, 10, 10));
    }

    [Fact]
    public void A_count_line_exceeds_the_tolerance_only_beyond_the_percentage()
    {
        var line = new CountLine(Guid.NewGuid(), MaterialId, null, LocationA, 100);
        line.ExceedsTolerance(2).ShouldBeFalse(); // not counted yet
        line.RecordCount(98, "anna", DateTimeOffset.UtcNow);
        line.Difference.ShouldBe(-2);
        line.ExceedsTolerance(2).ShouldBeFalse();
        line.RecordCount(97, "anna", DateTimeOffset.UtcNow);
        line.ExceedsTolerance(2).ShouldBeTrue();
        line.CountAttempts.ShouldBe(2);

        var unexpectedFind = new CountLine(Guid.NewGuid(), MaterialId, null, LocationB, 0);
        unexpectedFind.RecordCount(1, "anna", DateTimeOffset.UtcNow);
        unexpectedFind.ExceedsTolerance(50).ShouldBeTrue();
    }

    [Fact]
    public void A_count_is_posted_only_after_review()
    {
        var session = new CountSession("C1", Guid.NewGuid(), null, LocationA, true, 2);
        Should.Throw<DomainException>(() => session.MarkPosted("boss", DateTimeOffset.UtcNow));
        session.SubmitForReview();
        Should.Throw<DomainException>(session.EnsureCounting);
        session.ReopenCounting();
        session.SubmitForReview();
        session.MarkPosted("boss", DateTimeOffset.UtcNow);
        Should.Throw<DomainException>(session.Cancel);
    }

    [Fact]
    public void A_pick_list_is_complete_when_every_task_is_done()
    {
        var pickList = new PickList("P1", Guid.NewGuid(), LocationB, null, "PO-1");
        var first = new WarehouseTask("T1", WarehouseTaskType.Pick, MaterialId, null, 5, LocationA, LocationB, 3, null);
        var second = new WarehouseTask("T2", WarehouseTaskType.Pick, MaterialId, null, 5, LocationA, LocationB, 3, null);
        pickList.RefreshStatus([first, second]);
        pickList.Status.ShouldBe(PickListStatus.Open);
        first.Complete("anna", DateTimeOffset.UtcNow, null);
        pickList.RefreshStatus([first, second]);
        pickList.Status.ShouldBe(PickListStatus.Open);
        second.Complete("anna", DateTimeOffset.UtcNow, null);
        pickList.RefreshStatus([first, second]);
        pickList.Status.ShouldBe(PickListStatus.Completed);
    }
}
