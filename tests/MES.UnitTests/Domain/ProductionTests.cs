using MES.Domain.Common;
using MES.Domain.Configuration;
using MES.Domain.Engineering;
using MES.Domain.MasterData;
using MES.Domain.Production;

namespace MES.UnitTests.Domain;

internal static class ProductionFixtures
{
    public static readonly Guid Product = Guid.NewGuid(), Plant = Guid.NewGuid(), Ea = Guid.NewGuid();
    public static readonly Guid Steel = Guid.NewGuid(), Bolt = Guid.NewGuid(), WcCut = Guid.NewGuid(), WcWeld = Guid.NewGuid();
    public static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    /// <summary>Released routing: 10 cut → 20 weld, 10 cut → 30 paint, (20, 30) → 40 pack.</summary>
    public static (Routing Routing, RoutingRevision Revision) Routing(
        RoutingType type = RoutingType.Standard,
        bool parallel = true)
    {
        var routing = new Routing(
            type == RoutingType.Rework ? "RW-1" : "R-1",
            Product,
            type,
            1,
            "Test routing",
            null,
            new RoutingScope());
        var revision = routing.AddRevision("A", "Initial", null, null);
        revision.AddOperation(new RoutingOperationData(
            10,
            "Cut",
            OperationType.Machining,
            WorkCenterId: WcCut,
            SetupTimeSeconds: 600,
            CycleTimeSeconds: 60));
        revision.AddOperation(new RoutingOperationData(
            20,
            "Weld",
            OperationType.Assembly,
            WorkCenterId: WcWeld,
            CycleTimeSeconds: 120));
        if (parallel)
        {
            revision.AddOperation(new RoutingOperationData(
                30,
                "Paint",
                OperationType.Processing,
                CycleTimeSeconds: 30));
            revision.AddOperation(new RoutingOperationData(40, "Pack", OperationType.Packaging, CycleTimeSeconds: 10));
            revision.AddLink(10, 20);
            revision.AddLink(10, 30);
            revision.AddLink(20, 40);
            revision.AddLink(30, 40);
        }
        revision.Submit("engineer", Now.AddDays(-2));
        routing.ReleaseRevision(revision.Id, "approver", Now.AddDays(-1), null);
        return (routing, revision);
    }

    public static (Bom Bom, BomRevision Revision) Bom()
    {
        return EngineeringFixtures.Released(Product, 1m, 100m,
            new BomItemData(10, Steel, 2m, Ea, OperationNumber: 10, IsBackflushed: true),
            new BomItemData(20, Bolt, 4m, Ea, OperationNumber: 20));
    }

    public static ProductionOrder Order(
        decimal quantity = 10,
        ManufacturingMode mode = ManufacturingMode.Discrete,
        bool release = true,
        bool parallel = true,
        int priority = 5)
    {
        var (routing, revision) = Routing(parallel: parallel);
        var (bom, bomRevision) = Bom();
        var order = ProductionOrder.Create(
            "PO-1",
            new ProductionOrderHeader(OrderType.Standard, mode, Product, null, Plant, null, quantity, Ea, priority),
            routing,
            revision,
            bom,
            bomRevision,
            Now,
            "planner");
        if (release)
        {
            order.Release(Now, "planner");
        }
        return order;
    }

    public static ProductionOrder ErpOrder(decimal quantity = 10)
    {
        var (routing, revision) = Routing();
        var (bom, bomRevision) = Bom();
        var order = ProductionOrder.Create(
            "PO-E1",
            new ProductionOrderHeader(
                OrderType.Standard,
                ManufacturingMode.Discrete,
                Product,
                null,
                Plant,
                null,
                quantity,
                Ea,
                Source: OrderSource.Erp,
                ExternalReference: "4711"),
            routing,
            revision,
            bom,
            bomRevision,
            Now,
            "erp.service");
        order.Release(Now, "erp.service");
        return order;
    }

    public static OrderOperation Op(this ProductionOrder productionOrder, int number)
    {
        return productionOrder.Operations.Single(orderOperation => orderOperation.OperationNumber == number);
    }
}

public class ProductionOrderTests
{
    private static readonly DateTimeOffset Now = ProductionFixtures.Now;

    [Fact]
    public void Create_copies_routing_operations_precedence_and_single_level_components()
    {
        var order = ProductionFixtures.Order(release: false);
        order.Status.ShouldBe(OrderStatus.Created);
        order.Operations.Select(orderOperation => orderOperation.OperationNumber).ShouldBe([10, 20, 30, 40]);
        order.Op(40).Predecessors.ShouldBe([20, 30]);
        order.Components
            .Single(orderComponent => orderComponent.MaterialId == ProductionFixtures.Steel).RequiredQuantity
            .ShouldBe(20m);
        order.Components
            .Single(orderComponent => orderComponent.MaterialId == ProductionFixtures.Bolt).OperationNumber
            .ShouldBe(20);
        order.Operations.ShouldAllBe(orderOperation => orderOperation.Status == OperationStatus.Pending);
        order.Events.Single().Kind.ShouldBe(OrderEventKind.Created);
    }

    [Fact]
    public void Draft_routing_and_rework_routing_cannot_be_used_for_standard_orders()
    {
        var routing = new Routing(
            "R-X",
            ProductionFixtures.Product,
            RoutingType.Standard,
            1,
            "Draft",
            null,
            new RoutingScope());
        var revision = routing.AddRevision("A", "x", null, null);
        revision.AddOperation(new RoutingOperationData(10, "Op", OperationType.Assembly));
        var header = new ProductionOrderHeader(
            OrderType.Standard,
            ManufacturingMode.Discrete,
            ProductionFixtures.Product,
            null,
            ProductionFixtures.Plant,
            null,
            1,
            ProductionFixtures.Ea);
        Should
            .Throw<DomainException>(() => ProductionOrder.Create(
                "PO-X",
                header,
                routing,
                revision,
                null,
                null,
                Now,
                "p")).Message
            .ShouldContain("Draft");

        var (reworkRouting, reworkRevision) = ProductionFixtures.Routing(RoutingType.Rework, parallel: false);
        Should
            .Throw<DomainException>(() => ProductionOrder.Create(
                "PO-Y",
                header,
                reworkRouting,
                reworkRevision,
                null,
                null,
                Now,
                "p")).Message
            .ShouldContain("rework");
    }

    [Fact]
    public void Discrete_orders_need_whole_quantities_and_batch_orders_get_a_batch_number()
    {
        Should.Throw<DomainException>(() => ProductionFixtures.Order(2.5m));
        var batch = ProductionFixtures.Order(2.5m, ManufacturingMode.Batch);
        batch.BatchNumber.ShouldBe("PO-1");
    }

    [Fact]
    public void Release_makes_first_operations_ready_and_successors_follow_good_output()
    {
        var order = ProductionFixtures.Order();
        order.Op(10).Status.ShouldBe(OperationStatus.Ready);
        order.Op(20).Status.ShouldBe(OperationStatus.Pending);

        Should.Throw<DomainException>(() => order.StartOperation(order.Op(20).Id, null, null, Now, "op"));
        order.StartOperation(order.Op(10).Id, null, null, Now, "op");
        order.Status.ShouldBe(OrderStatus.InProgress);
        order.Confirm(order.Op(10).Id, new ConfirmationData(4), Now, "op");

        // Overlapping production: successors can start as soon as some good units arrive.
        order.Op(20).Status.ShouldBe(OperationStatus.Ready);
        order.Op(30).Status.ShouldBe(OperationStatus.Ready);
        order.Op(40).Status.ShouldBe(OperationStatus.Pending);
        order.WipQuantity(order.Op(20)).ShouldBe(4m);
        order.WipQuantity(order.Op(10)).ShouldBe(6m);
    }

    [Fact]
    public void Operation_cannot_process_more_than_its_input()
    {
        var order = ProductionFixtures.Order();
        order.StartOperation(order.Op(10).Id, null, null, Now, "op");
        Should
            .Throw<DomainException>(() => order.Confirm(order.Op(10).Id, new ConfirmationData(11), Now, "op")).Message
            .ShouldContain("at most 10");
        order.Confirm(order.Op(10).Id, new ConfirmationData(5), Now, "op");
        order.StartOperation(order.Op(20).Id, null, null, Now, "op");
        Should.Throw<DomainException>(() => order.Confirm(order.Op(20).Id, new ConfirmationData(6), Now, "op"));
    }

    [Fact]
    public void Over_delivery_tolerance_applies_to_first_operations()
    {
        var order = ProductionFixtures.Order();
        order.UpdatePlanning(new ProductionOrderPlanning(5, null, null, null, null, 10, null), Now, "planner");
        order.StartOperation(order.Op(10).Id, null, null, Now, "op");
        order.Confirm(order.Op(10).Id, new ConfirmationData(11), Now, "op");
        order.Op(10).GoodQuantity.ShouldBe(11m);
    }

    [Fact]
    public void Scrap_needs_a_reason_and_backflush_consumes_components_of_the_operation()
    {
        var order = ProductionFixtures.Order();
        order.StartOperation(order.Op(10).Id, null, null, Now, "op");
        Should.Throw<DomainException>(() => order.Confirm(
            order.Op(10).Id,
            new ConfirmationData(3, ScrapQuantity: 1),
            Now,
            "op"));
        order.Confirm(order.Op(10).Id, new ConfirmationData(3, ScrapQuantity: 1, ScrapReason: "Burr"), Now, "op");
        // 2 steel per unit, consumed for good + scrap = 4 units
        order.Components
            .Single(orderComponent => orderComponent.MaterialId == ProductionFixtures.Steel).ConsumedQuantity
            .ShouldBe(8m);
        // Bolts are not backflushed
        order.Components
            .Single(orderComponent => orderComponent.MaterialId == ProductionFixtures.Bolt).ConsumedQuantity
            .ShouldBe(0m);
        order.ScrapQuantity.ShouldBe(1m);
    }

    [Fact]
    public void Full_run_completes_operations_and_order_automatically()
    {
        var order = ProductionFixtures.Order(5);
        foreach (var operationNumber in new[] { 10, 20, 30, 40 })
        {
            order.StartOperation(order.Op(operationNumber).Id, null, null, Now, "op");
            var scrap = operationNumber == 20 ? 1 : 0;
            var input = order.InputQuantity(order.Op(operationNumber));
            order.Confirm(
                order.Op(operationNumber).Id,
                new ConfirmationData(input - scrap, scrap, 0, scrap > 0 ? "Crack" : null, IsFinal: true),
                Now.AddHours(operationNumber),
                "op");
        }
        order.Status.ShouldBe(OrderStatus.Completed);
        order.GoodQuantity.ShouldBe(4m);   // pack is limited by weld output (min of predecessors)
        order.ScrapQuantity.ShouldBe(1m);
        order.ActualEnd.ShouldNotBeNull();
        order.Close(Now.AddDays(1), "supervisor");
        order.Status.ShouldBe(OrderStatus.Closed);
    }

    [Fact]
    public void Final_confirmation_requires_completed_predecessors()
    {
        var order = ProductionFixtures.Order();
        order.StartOperation(order.Op(10).Id, null, null, Now, "op");
        order.Confirm(order.Op(10).Id, new ConfirmationData(5), Now, "op");
        order.StartOperation(order.Op(20).Id, null, null, Now, "op");
        Should
            .Throw<DomainException>(() => order.Confirm(
                order.Op(20).Id,
                new ConfirmationData(5, IsFinal: true),
                Now,
                "op")).Message
            .ShouldContain("10");
    }

    [Fact]
    public void Reversal_restores_quantities_and_is_blocked_when_successor_used_the_units()
    {
        var order = ProductionFixtures.Order();
        order.StartOperation(order.Op(10).Id, null, null, Now, "op");
        var first = order.Confirm(order.Op(10).Id, new ConfirmationData(6), Now, "op");
        order.StartOperation(order.Op(20).Id, null, null, Now, "op");
        order.Confirm(order.Op(20).Id, new ConfirmationData(5), Now, "op");
        Should
            .Throw<DomainException>(() => order.Reverse(first.Id, "wrong count", Now, "sup")).Message
            .ShouldContain("20");

        var second = order.Confirm(order.Op(10).Id, new ConfirmationData(2), Now, "op");
        var reversal = order.Reverse(second.Id, "double count", Now, "sup");
        reversal.GoodQuantity.ShouldBe(-2m);
        order.Op(10).GoodQuantity.ShouldBe(6m);
        order.Components
            .Single(orderComponent => orderComponent.MaterialId == ProductionFixtures.Steel).ConsumedQuantity
            .ShouldBe(12m);
        Should.Throw<DomainException>(() => order.Reverse(second.Id, "again", Now, "sup"));
    }

    [Fact]
    public void Hold_blocks_execution_until_resumed()
    {
        var order = ProductionFixtures.Order();
        order.Hold("Quality alert", Now, "sup");
        Should
            .Throw<DomainException>(() => order.StartOperation(order.Op(10).Id, null, null, Now, "op")).Message
            .ShouldContain("Quality alert");
        order.Resume(Now, "sup");
        order.Status.ShouldBe(OrderStatus.Released);
        order.StartOperation(order.Op(10).Id, null, null, Now, "op");
        Should.Throw<DomainException>(() => order.Hold("x", Now, "sup")).Message.ShouldContain("Pause");
    }

    [Fact]
    public void Cancel_only_without_production_and_complete_short_skips_unstarted_operations()
    {
        var order = ProductionFixtures.Order();
        order.StartOperation(order.Op(10).Id, null, null, Now, "op");
        order.Confirm(order.Op(10).Id, new ConfirmationData(3), Now, "op");
        order.PauseOperation(order.Op(10).Id, null, Now, "op");
        Should.Throw<DomainException>(() => order.Cancel("no longer needed", Now, "planner"));
        Should.Throw<DomainException>(() => order.Complete(Now, "sup"));
        order.Complete(Now, "sup", "Customer reduced the order");
        order.Status.ShouldBe(OrderStatus.Completed);
        order.Op(10).Status.ShouldBe(OperationStatus.Completed);
        order.Op(20).Status.ShouldBe(OperationStatus.Skipped);
    }

    [Fact]
    public void Split_moves_open_quantity_and_scales_components()
    {
        var order = ProductionFixtures.Order(10);
        order.StartOperation(order.Op(10).Id, null, null, Now, "op");
        order.Confirm(order.Op(10).Id, new ConfirmationData(4), Now, "op");
        Should.Throw<DomainException>(() => order.Split("PO-2", 7, Now, "planner"));
        var child = order.Split("PO-2", 6, Now, "planner");
        order.Quantity.ShouldBe(4m);
        child.Quantity.ShouldBe(6m);
        child.Status.ShouldBe(OrderStatus.Created);
        child.ParentOrderId.ShouldBe(order.Id);
        child.Components
            .Single(orderComponent => orderComponent.MaterialId == ProductionFixtures.Steel).RequiredQuantity
            .ShouldBe(12m);
        order.Components
            .Single(orderComponent => orderComponent.MaterialId == ProductionFixtures.Steel).RequiredQuantity
            .ShouldBe(8m);
        child.Operations.ShouldAllBe(orderOperation => orderOperation.GoodQuantity == 0
            && orderOperation.Status == OperationStatus.Pending);
        child.Operations
            .Select(orderOperation => orderOperation.Id)
            .Intersect(order.Operations.Select(orderOperation => orderOperation.Id))
            .ShouldBeEmpty();
    }

    [Fact]
    public void Merge_combines_compatible_unstarted_orders()
    {
        var (routing, revision) = ProductionFixtures.Routing();
        var (bom, bomRevision) = ProductionFixtures.Bom();
        ProductionOrder Make(string orderNumber, decimal quantity, int priority)
        {
            return ProductionOrder.Create(
                orderNumber,
                new ProductionOrderHeader(
                    OrderType.Standard,
                    ManufacturingMode.Discrete,
                    ProductionFixtures.Product,
                    null,
                    ProductionFixtures.Plant,
                    null,
                    quantity,
                    ProductionFixtures.Ea,
                    priority),
                routing,
                revision,
                bom,
                bomRevision,
                Now,
                "planner");
        }
        var productionOrder = Make("PO-A", 5, 5);
        var otherProductionOrder = Make("PO-B", 3, 2);
        productionOrder.Merge(otherProductionOrder, Now, "planner");
        productionOrder.Quantity.ShouldBe(8m);
        productionOrder.Priority.ShouldBe(2);
        otherProductionOrder.Status.ShouldBe(OrderStatus.Cancelled);
        otherProductionOrder.MergedIntoOrderId.ShouldBe(productionOrder.Id);
        productionOrder.Components
            .Single(orderComponent => orderComponent.MaterialId == ProductionFixtures.Steel).RequiredQuantity
            .ShouldBe(16m);
        Should.Throw<DomainException>(() => productionOrder.Merge(otherProductionOrder, Now, "planner"));
    }

    [Fact]
    public void Rework_quantity_can_be_put_on_a_rework_order_once()
    {
        var order = ProductionFixtures.Order(5, parallel: false);
        order.StartOperation(order.Op(10).Id, null, null, Now, "op");
        order.Confirm(order.Op(10).Id, new ConfirmationData(3, 0, 2), Now, "op");
        var (reworkRouting, reworkRevision) = ProductionFixtures.Routing(RoutingType.Rework, parallel: false);
        Should.Throw<DomainException>(() => order.CreateReworkOrder(
            "RW-1",
            3,
            reworkRouting,
            reworkRevision,
            Now,
            "sup"));
        var rework = order.CreateReworkOrder("RW-1", 2, reworkRouting, reworkRevision, Now, "sup");
        rework.Type.ShouldBe(OrderType.Rework);
        rework.ReworkOfOrderId.ShouldBe(order.Id);
        rework.Components.ShouldBeEmpty();
        order.ReworkOpenQuantity.ShouldBe(0m);
    }
}

public class ProductionSchedulerTests
{
    private static readonly DateTimeOffset Now = ProductionFixtures.Now;
    private static readonly Guid Wc = Guid.NewGuid(), P1 = Guid.NewGuid(), P2 = Guid.NewGuid();

    private static ScheduleJob Job(
        string number,
        Guid product,
        int priority,
        decimal runHours,
        decimal setupHours = 0,
        DateTimeOffset? due = null)
    {
        return new(
            Guid.NewGuid(),
            number,
            product,
            priority,
            null,
            due,
            Now,
            [new ScheduleTask(Guid.NewGuid(), 10, [], Wc, setupHours * 3600, runHours * 3600, false, false)]);
    }

    [Fact]
    public void Infinite_capacity_runs_everything_in_parallel_and_finite_queues_by_priority()
    {
        var jobs = new[] { Job("A", P1, 5, 2), Job("B", P1, 1, 1) };
        var capacities = new Dictionary<Guid, WorkCenterCapacity> { [Wc] = new(Wc, 1, WorkingCalendar.AroundTheClock) };

        var infinite = ProductionScheduler.Schedule(
            jobs,
            capacities,
            new ScheduleOptions(SchedulingMode.Infinite, SequencingRule.Priority, Now));
        infinite.Tasks.ShouldAllBe(scheduledTask => scheduledTask.Start == Now);

        var finite = ProductionScheduler.Schedule(
            jobs,
            capacities,
            new ScheduleOptions(SchedulingMode.Finite, SequencingRule.Priority, Now));
        finite.Jobs[0].OrderNumber.ShouldBe("B");
        finite.Jobs.Single(scheduledJob => scheduledJob.OrderNumber == "A").Start.ShouldBe(Now.AddHours(1));
        finite.Jobs.Single(scheduledJob => scheduledJob.OrderNumber == "A").End.ShouldBe(Now.AddHours(3));
        finite.Loads.Single().UtilizationPercent.ShouldBe(100m);
    }

    [Fact]
    public void Two_capacity_units_run_two_jobs_at_once()
    {
        var jobs = new[] { Job("A", P1, 1, 2), Job("B", P2, 2, 2), Job("C", P1, 3, 1) };
        var capacities = new Dictionary<Guid, WorkCenterCapacity> { [Wc] = new(Wc, 2, WorkingCalendar.AroundTheClock) };
        var scheduleResult = ProductionScheduler.Schedule(
            jobs,
            capacities,
            new ScheduleOptions(SchedulingMode.Finite, SequencingRule.Priority, Now, OptimizeChangeovers: false));
        scheduleResult.Jobs.Single(scheduledJob => scheduledJob.OrderNumber == "B").Start.ShouldBe(Now);
        scheduleResult.Jobs.Single(scheduledJob => scheduledJob.OrderNumber == "C").Start.ShouldBe(Now.AddHours(2));
    }

    [Fact]
    public void Changeover_optimisation_saves_setup_for_the_same_product()
    {
        var jobs = new[] { Job("A", P1, 1, 1, setupHours: 1), Job("B", P1, 2, 1, setupHours: 1) };
        var capacities = new Dictionary<Guid, WorkCenterCapacity> { [Wc] = new(Wc, 1, WorkingCalendar.AroundTheClock) };
        var plain = ProductionScheduler.Schedule(
            jobs,
            capacities,
            new ScheduleOptions(SchedulingMode.Finite, SequencingRule.Priority, Now, OptimizeChangeovers: false));
        var optimised = ProductionScheduler.Schedule(
            jobs,
            capacities,
            new ScheduleOptions(SchedulingMode.Finite, SequencingRule.Priority, Now, OptimizeChangeovers: true));
        plain.Jobs.Max(scheduledJob => scheduledJob.End).ShouldBe(Now.AddHours(4));
        optimised.Jobs.Max(scheduledJob => scheduledJob.End).ShouldBe(Now.AddHours(3));
        optimised.SetupsSaved.ShouldBe(1);
    }

    [Fact]
    public void Precedence_and_due_date_lateness_are_respected()
    {
        var secondWorkCenter = Guid.NewGuid();
        var job = new ScheduleJob(Guid.NewGuid(), "A", P1, 1, null, Now.AddHours(2), Now,
        [
            new ScheduleTask(Guid.NewGuid(), 20, [10], secondWorkCenter, 0, 3600 * 2, false, false),
            new ScheduleTask(Guid.NewGuid(), 10, [], Wc, 0, 3600, false, false),
        ]);
        var scheduleResult = ProductionScheduler.Schedule(
            [job],
            new Dictionary<Guid, WorkCenterCapacity>(),
            new ScheduleOptions(SchedulingMode.Finite, SequencingRule.EarliestDueDate, Now));
        scheduleResult.Tasks
            .Single(scheduledTask => scheduledTask.OperationNumber == 20).Start
            .ShouldBe(Now.AddHours(1));
        scheduleResult.Jobs.Single().IsLate.ShouldBeTrue();
        scheduleResult.Warnings.ShouldContain(warning => warning.Contains("after its due date"));
    }

    [Fact]
    public void Working_calendar_skips_non_working_time()
    {
        // One 8-hour window per day, 06:00–14:00 UTC
        var windows = Enumerable
            .Range(0, 5)
            .Select(dayOffset => (Now.Date.AddDays(dayOffset).AddHours(6), Now.Date.AddDays(dayOffset).AddHours(14)))
            .Select(window => (new DateTimeOffset(
                window.Item1,
                TimeSpan.Zero), new DateTimeOffset(window.Item2, TimeSpan.Zero)));
        var calendar = new WorkingCalendar(windows);
        calendar.NextWorking(Now.AddHours(10)).ShouldBe(new DateTimeOffset(2026, 6, 2, 6, 0, 0, TimeSpan.Zero));
        // 10 hours of work from 08:00: 6 h on day 1, 4 h on day 2 → 10:00 next day
        calendar
            .Advance(Now, 10 * 3600, out var beyond)
            .ShouldBe(new DateTimeOffset(2026, 6, 2, 10, 0, 0, TimeSpan.Zero));
        beyond.ShouldBeFalse();
    }

    [Fact]
    public void Calendar_from_shifts_honours_work_days_holidays_and_breaks()
    {
        var shift = new ShiftDefinition(
            ProductionFixtures.Plant,
            "EARLY",
            "Early",
            new TimeOnly(6, 0),
            new TimeOnly(14, 0),
            30,
            WorkDays.Monday | WorkDays.Tuesday | WorkDays.Wednesday | WorkDays.Thursday | WorkDays.Friday);
        var calendar = new ProductionCalendar(ProductionFixtures.Plant, "CAL", "Calendar", null);
        calendar.AddException(new DateOnly(2026, 6, 2), CalendarDayType.Holiday, "Holiday");
        // 2026-06-01 is a Monday.
        var otherCalendar = ProductionScheduler.CalendarFromShifts(
            [shift],
            calendar,
            TimeZoneInfo.Utc,
            new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero),
            7);
        var days = otherCalendar.Windows.Select(window => window.Start.Date).ToList();
        days.ShouldContain(new DateTime(2026, 6, 1));
        days.ShouldNotContain(new DateTime(2026, 6, 2)); // holiday
        days.ShouldNotContain(new DateTime(2026, 6, 6)); // Saturday
        otherCalendar.Windows[0].End.ShouldBe(new DateTimeOffset(
            2026,
            6,
            1,
            13,
            30,
            0,
            TimeSpan.Zero)); // 30 min break off the end
    }
}
