using MES.Domain.Common;
using MES.Domain.Production;
using MES.UnitTests.Domain;

namespace MES.UnitTests.Production;

/// <summary>Rules of order management: release override, reopen, priority, reschedule and archive marking.</summary>
public class OrderManagementTests
{
    private static readonly DateTimeOffset Now = ProductionFixtures.Now;

    [Fact]
    public void Release_with_override_reason_records_the_reason_in_the_history()
    {
        var order = ProductionFixtures.Order(release: false);

        order.Release(Now, "supervisor", "Spare press is being installed");

        order.Status.ShouldBe(OrderStatus.Released);
        order.Events.Last().Kind.ShouldBe(OrderEventKind.Released);
        order.Events.Last().Message.ShouldContain("Spare press is being installed");
    }

    [Fact]
    public void Reopen_takes_a_short_completed_order_back_into_production()
    {
        var order = ProductionFixtures.Order();
        order.StartOperation(order.Op(10).Id, null, null, Now, "operator");
        order.Confirm(order.Op(10).Id, new ConfirmationData(3), Now, "operator");
        order.PauseOperation(order.Op(10).Id, null, Now, "operator");
        order.Complete(Now.AddHours(1), "supervisor", "Customer reduced the order");
        order.Op(20).Status.ShouldBe(OperationStatus.Skipped);

        order.Reopen("Customer wants the full quantity after all", Now.AddHours(2), "supervisor");

        order.Status.ShouldBe(OrderStatus.InProgress);
        order.ActualEnd.ShouldBeNull();
        order.StatusReason.ShouldBeNull();
        order.Op(10).Status.ShouldBe(OperationStatus.Paused);
        order.Op(20).Status.ShouldBe(OperationStatus.Ready); // operation 10 delivered 3 good units
        order.Events.Last().Kind.ShouldBe(OrderEventKind.Reopened);
    }

    [Fact]
    public void Reopen_needs_a_completed_order_and_a_reason()
    {
        var releasedOrder = ProductionFixtures.Order();
        Should.Throw<DomainException>(() => releasedOrder.Reopen("Why not", Now, "supervisor"))
            .Message.ShouldContain("completed");

        releasedOrder.Complete(Now, "supervisor", "Nothing to do");
        Should.Throw<DomainException>(() => releasedOrder.Reopen("  ", Now, "supervisor"));
        releasedOrder.Close(Now, "supervisor");
        Should.Throw<DomainException>(() => releasedOrder.Reopen("Too late", Now, "supervisor"))
            .Message.ShouldContain("closed order cannot be reopened");
    }

    [Fact]
    public void Priority_changes_only_within_1_to_9_and_only_for_unfinished_orders()
    {
        var order = ProductionFixtures.Order(priority: 5);

        order.ChangePriority(2, Now, "planner");

        order.Priority.ShouldBe(2);
        order.Events.Last().Kind.ShouldBe(OrderEventKind.PriorityChanged);
        order.Events.Last().Message.ShouldContain("from 5 to 2");
        Should.Throw<DomainException>(() => order.ChangePriority(0, Now, "planner"));
        Should.Throw<DomainException>(() => order.ChangePriority(10, Now, "planner"));

        order.Complete(Now, "supervisor", "Nothing to do");
        Should.Throw<DomainException>(() => order.ChangePriority(1, Now, "planner"));
    }

    [Fact]
    public void Reschedule_moves_the_dates_and_refuses_a_due_date_before_the_start()
    {
        var order = ProductionFixtures.Order();
        var newStart = Now.AddDays(2);
        var newDue = Now.AddDays(5);

        order.Reschedule(newStart, newDue, "Material arrives late", Now, "planner");

        order.PlannedStart.ShouldBe(newStart);
        order.DueDate.ShouldBe(newDue);
        order.Events.Last().Kind.ShouldBe(OrderEventKind.Rescheduled);
        order.Events.Last().Message.ShouldContain("Material arrives late");
        Should.Throw<DomainException>(() => order.Reschedule(newDue, newStart, null, Now, "planner"));
    }

    [Fact]
    public void Only_closed_or_cancelled_orders_can_be_marked_as_archived()
    {
        var order = ProductionFixtures.Order();
        Should.Throw<DomainException>(() => order.MarkArchived(Now, "system"));

        order.Cancel("Not needed any more", Now, "planner");
        order.MarkArchived(Now.AddDays(100), "system");

        order.ArchivedAtUtc.ShouldBe(Now.AddDays(100));
        order.Events.Last().Kind.ShouldBe(OrderEventKind.Archived);
    }

    [Fact]
    public void Erp_orders_keep_dates_and_quantity_for_the_erp_while_mes_orders_stay_editable()
    {
        var mesOrder = ProductionFixtures.Order();
        mesOrder.Source.ShouldBe(OrderSource.Mes);
        mesOrder.Reschedule(Now.AddDays(1), Now.AddDays(2), null, Now, "planner");

        var erpOrder = ProductionFixtures.ErpOrder();
        erpOrder.Source.ShouldBe(OrderSource.Erp);
        Should.Throw<DomainException>(() => erpOrder.Reschedule(Now.AddDays(1), Now.AddDays(2), null, Now, "planner"))
            .Message.ShouldContain("ERP");
        Should.Throw<DomainException>(() => erpOrder.Split("PO-2", 2, Now, "planner")).Message.ShouldContain("ERP");
        Should.Throw<DomainException>(() => mesOrder.Merge(erpOrder, Now, "planner")).Message.ShouldContain("ERP");
        var planningWithNewDue = new ProductionOrderPlanning(5, erpOrder.PlannedStart, Now.AddDays(9), null, null, 0, null);
        Should.Throw<DomainException>(() => erpOrder.UpdatePlanning(planningWithNewDue, Now, "planner"));

        // The priority is the shop floor's; the ERP flow itself may change the dates.
        erpOrder.ChangePriority(2, Now, "planner");
        erpOrder.UpdatePlanning(planningWithNewDue, Now, "erp.service", changedByErp: true);
        erpOrder.DueDate.ShouldBe(Now.AddDays(9));
    }
}
