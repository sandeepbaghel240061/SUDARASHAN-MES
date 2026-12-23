using MES.Traceability;

namespace MES.UnitTests.Inventory;

/// <summary>
/// Genealogy used by the tests: supplier lot STEEL-A and lot BOLT-A go into order PO-1, which produces lot FRAME-1;
/// FRAME-1 goes into order PO-2, which produces lot BIKE-1 and serial number BK-001 (outside a lot).
/// </summary>
public class GenealogyTracerTests
{
    private readonly FakeGenealogySource _source = new();

    [Fact]
    public async Task Backward_trace_follows_producing_orders_down_to_purchased_lots()
    {
        var tracer = new GenealogyTracer(_source);

        var root = await tracer.TraceAsync(TraceNodeKind.Lot, FakeGenealogySource.BikeLot.Id, TraceDirection.Backward, CancellationToken.None);

        root.ShouldNotBeNull();
        root.Title.ShouldBe("Lot BIKE-1");
        var secondOrder = root.Children.Single();
        secondOrder.Title.ShouldBe("Order PO-2");
        var frame = secondOrder.Children.Single();
        frame.Title.ShouldBe("Lot FRAME-1");
        frame.Quantity.ShouldBe(1m);
        var firstOrder = frame.Children.Single();
        firstOrder.Children.Select(node => node.Title).ShouldBe(["Lot BOLT-A", "Lot STEEL-A"], ignoreOrder: true);
        firstOrder.Children.ShouldAllBe(node => node.Children.Count == 0);
        tracer.IsTruncated.ShouldBeFalse();
    }

    [Fact]
    public async Task Forward_trace_follows_consuming_orders_to_finished_lots_and_serial_numbers()
    {
        var tracer = new GenealogyTracer(_source);

        var root = await tracer.TraceAsync(TraceNodeKind.Lot, FakeGenealogySource.SteelLot.Id, TraceDirection.Forward, CancellationToken.None);

        root.ShouldNotBeNull();
        var firstOrder = root.Children.Single();
        firstOrder.Title.ShouldBe("Order PO-1");
        firstOrder.Quantity.ShouldBe(4m);
        var frame = firstOrder.Children.Single();
        frame.Title.ShouldBe("Lot FRAME-1");
        var secondOrder = frame.Children.Single();
        secondOrder.Children.Select(node => node.Title).ShouldBe(["Lot BIKE-1", "Serial BK-001"], ignoreOrder: true);
        tracer.OrdersReached.Distinct().Count().ShouldBe(2);
        tracer.ItemsReached.Select(item => item.Number).ShouldBe(["FRAME-1", "BIKE-1", "BK-001"], ignoreOrder: true);
    }

    [Fact]
    public async Task A_cycle_in_the_genealogy_is_shown_once_and_marked_as_repeated()
    {
        // Rework: BIKE-1 is fed back into PO-1 (which made FRAME-1 → PO-2 → BIKE-1).
        _source.AddConsumption(FakeGenealogySource.FirstOrder.Id, FakeGenealogySource.BikeLot, 1);
        var tracer = new GenealogyTracer(_source);

        var root = await tracer.TraceAsync(TraceNodeKind.Lot, FakeGenealogySource.BikeLot.Id, TraceDirection.Backward, CancellationToken.None);

        var firstOrder = root!.Children.Single().Children.Single().Children.Single();
        var repeatedBike = firstOrder.Children.Single(node => node.Title == "Lot BIKE-1");
        repeatedBike.IsRepeated.ShouldBeTrue();
        repeatedBike.Children.ShouldBeEmpty();
    }

    [Fact]
    public async Task An_unknown_item_gives_no_tree()
    {
        var tracer = new GenealogyTracer(_source);

        var root = await tracer.TraceAsync(TraceNodeKind.Lot, Guid.NewGuid(), TraceDirection.Forward, CancellationToken.None);

        root.ShouldBeNull();
    }

    private sealed class FakeGenealogySource : IGenealogySource
    {
        public static readonly TraceOrder FirstOrder = new(Guid.NewGuid(), "PO-1", "FRAME", "Completed");
        public static readonly TraceOrder SecondOrder = new(Guid.NewGuid(), "PO-2", "BIKE", "Completed");
        public static readonly TraceItem SteelLot = Lot("STEEL-A", "STEEL", null);
        public static readonly TraceItem BoltLot = Lot("BOLT-A", "BOLT", null);
        public static readonly TraceItem FrameLot = Lot("FRAME-1", "FRAME", FirstOrder.Id);
        public static readonly TraceItem BikeLot = Lot("BIKE-1", "BIKE", SecondOrder.Id);
        public static readonly TraceItem BikeSerial = new(
            TraceNodeKind.Serial,
            Guid.NewGuid(),
            "BK-001",
            "BIKE",
            "Bike",
            "InStock",
            SecondOrder.Id,
            "EA");

        private readonly List<TraceConsumption> _consumptions =
        [
            new(FirstOrder.Id, SteelLot, 4),
            new(FirstOrder.Id, BoltLot, 8),
            new(SecondOrder.Id, FrameLot, 1),
        ];

        private static TraceItem Lot(string number, string material, Guid? producedByOrderId)
        {
            return new TraceItem(TraceNodeKind.Lot, Guid.NewGuid(), number, material, material, "Released", producedByOrderId, "EA");
        }

        public void AddConsumption(Guid orderId, TraceItem item, decimal quantity)
        {
            _consumptions.Add(new TraceConsumption(orderId, item, quantity));
        }

        public Task<TraceItem?> ItemAsync(TraceNodeKind kind, Guid id, CancellationToken cancellationToken)
        {
            var items = new[] { SteelLot, BoltLot, FrameLot, BikeLot, BikeSerial };
            return Task.FromResult(items.FirstOrDefault(item => item.Kind == kind && item.Id == id));
        }

        public Task<TraceOrder?> OrderAsync(Guid orderId, CancellationToken cancellationToken)
        {
            var orders = new[] { FirstOrder, SecondOrder };
            return Task.FromResult(orders.FirstOrDefault(order => order.Id == orderId));
        }

        public Task<IReadOnlyList<TraceConsumption>> ConsumedByOrderAsync(Guid orderId, CancellationToken cancellationToken)
        {
            IReadOnlyList<TraceConsumption> consumptions = _consumptions.Where(consumption => consumption.OrderId == orderId).ToList();
            return Task.FromResult(consumptions);
        }

        public Task<IReadOnlyList<TraceConsumption>> ConsumersOfAsync(TraceItem item, CancellationToken cancellationToken)
        {
            IReadOnlyList<TraceConsumption> consumptions = _consumptions.Where(consumption => consumption.Item.Id == item.Id).ToList();
            return Task.FromResult(consumptions);
        }

        public Task<IReadOnlyList<TraceItem>> OutputsOfOrderAsync(Guid orderId, CancellationToken cancellationToken)
        {
            IReadOnlyList<TraceItem> outputs = orderId == FirstOrder.Id
                ? [FrameLot]
                : orderId == SecondOrder.Id ? [BikeLot, BikeSerial] : [];
            return Task.FromResult(outputs);
        }
    }
}
