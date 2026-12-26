using MES.Domain.Common;
using MES.Domain.Containment;

namespace MES.UnitTests.Operations;

public class ContainmentDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);

    private static ContainmentCase NewCase() => new("CNT-1", "Suspect resin", "Contamination found", "RESIN", "L-77", "PO-1", "anna", Now);

    [Fact]
    public void A_case_without_actions_cannot_be_closed()
    {
        var containment = NewCase();
        Should.Throw<DomainException>(() => containment.Close("ben", "ok", containment.Actions, Now));
    }

    [Fact]
    public void A_case_is_contained_when_every_action_is_done_and_can_then_be_closed()
    {
        var containment = NewCase();
        var block = containment.AddAction(ContainmentActionKind.BlockLot, "Block L-77", null, Now.AddHours(4));
        var inspect = containment.AddAction(ContainmentActionKind.Inspect, "Inspect line 2", "carl", null);

        block.Complete("ben", "blocked", Now);
        containment.RefreshStatus(containment.Actions);
        containment.Status.ShouldBe(ContainmentStatus.Open);
        Should.Throw<DomainException>(() => containment.Close("ben", "ok", containment.Actions, Now)).Message.ShouldContain("1 action");

        inspect.Complete("carl", null, Now);
        containment.RefreshStatus(containment.Actions);
        containment.Status.ShouldBe(ContainmentStatus.Contained);
        containment.Close("ben", "all clear", containment.Actions, Now);
        containment.Status.ShouldBe(ContainmentStatus.Closed);
        Should.Throw<DomainException>(() => containment.AddAction(ContainmentActionKind.Other, "late", null, null));
    }

    [Fact]
    public void An_action_is_done_once_and_is_overdue_only_while_open()
    {
        var containment = NewCase();
        var action = containment.AddAction(ContainmentActionKind.Notify, "Tell the customer", null, Now.AddHours(1));
        action.IsOverdue(Now).ShouldBeFalse();
        action.IsOverdue(Now.AddHours(2)).ShouldBeTrue();
        action.Complete("ben", null, Now.AddHours(2));
        action.IsOverdue(Now.AddHours(3)).ShouldBeFalse();
        Should.Throw<DomainException>(() => action.Complete("ben", null, Now));
    }
}
