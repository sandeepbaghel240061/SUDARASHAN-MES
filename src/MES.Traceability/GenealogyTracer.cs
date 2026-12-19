namespace MES.Traceability;

/// <summary>A lot, serial number or untraced material as the genealogy sees it.</summary>
internal sealed record TraceItem(
    TraceNodeKind Kind,
    Guid Id,
    string Number,
    string MaterialCode,
    string MaterialName,
    string Status,
    Guid? ProducedByOrderId,
    string UomCode);

internal sealed record TraceOrder(Guid Id, string Number, string ProductCode, string Status);

/// <summary>An item consumed by an order, with the net quantity.</summary>
internal sealed record TraceConsumption(Guid OrderId, TraceItem Item, decimal Quantity);

/// <summary>Where the tracer reads the genealogy from (the database, or test data).</summary>
internal interface IGenealogySource
{
    Task<TraceItem?> ItemAsync(TraceNodeKind kind, Guid id, CancellationToken cancellationToken);
    Task<TraceOrder?> OrderAsync(Guid orderId, CancellationToken cancellationToken);
    /// <summary>The lots, serial numbers and untraced materials an order consumed.</summary>
    Task<IReadOnlyList<TraceConsumption>> ConsumedByOrderAsync(Guid orderId, CancellationToken cancellationToken);
    /// <summary>The orders that consumed a lot or serial number (a lot includes its serial numbers).</summary>
    Task<IReadOnlyList<TraceConsumption>> ConsumersOfAsync(TraceItem item, CancellationToken cancellationToken);
    /// <summary>The lots an order produced, and serial numbers it produced outside a lot.</summary>
    Task<IReadOnlyList<TraceItem>> OutputsOfOrderAsync(Guid orderId, CancellationToken cancellationToken);
}

/// <summary>
/// Builds genealogy trees. Backward: item → the order that produced it → what that order consumed → and so on.
/// Forward: item → the orders that consumed it → what those orders produced → and so on. Every order and item is
/// expanded once (later appearances are marked as repeated), and the tree stops at a maximum depth and size.
/// </summary>
internal sealed class GenealogyTracer(IGenealogySource source)
{
    public const int MaximumDepth = 25;
    public const int MaximumNodes = 2000;

    private readonly HashSet<(TraceNodeKind Kind, Guid Id)> _expanded = [];
    private int _nodeCount;
    private bool _isTruncated;

    public int NodeCount => _nodeCount;
    public bool IsTruncated => _isTruncated;

    /// <summary>Every order reached by the last trace.</summary>
    public List<Guid> OrdersReached { get; } = [];
    /// <summary>Every lot and serial number reached by the last trace (the start item excluded).</summary>
    public List<TraceItem> ItemsReached { get; } = [];

    public async Task<TraceNodeDto?> TraceAsync(
        TraceNodeKind kind,
        Guid id,
        TraceDirection direction,
        CancellationToken cancellationToken)
    {
        var item = await source.ItemAsync(kind, id, cancellationToken);
        if (item is null)
        {
            return null;
        }
        return direction == TraceDirection.Backward
            ? await BackwardFromItemAsync(item, null, 0, isStart: true, cancellationToken)
            : await ForwardFromItemAsync(item, null, 0, isStart: true, cancellationToken);
    }

    private async Task<TraceNodeDto> BackwardFromItemAsync(
        TraceItem item,
        decimal? quantity,
        int depth,
        bool isStart,
        CancellationToken cancellationToken)
    {
        _nodeCount = _nodeCount + 1;
        if (!isStart)
        {
            ItemsReached.Add(item);
        }
        var isFirstVisit = _expanded.Add((item.Kind, item.Id));
        var children = new List<TraceNodeDto>();
        var stopsHere = !isFirstVisit || item.ProducedByOrderId is null;
        if (!stopsHere && LimitReached(depth))
        {
            return ItemNode(item, quantity, children, isRepeated: false, isTruncated: true);
        }
        if (!stopsHere)
        {
            var orderId = item.ProducedByOrderId!.Value;
            var order = await source.OrderAsync(orderId, cancellationToken);
            if (order is not null)
            {
                children.Add(await BackwardFromOrderAsync(order, depth + 1, cancellationToken));
            }
        }
        return ItemNode(item, quantity, children, isRepeated: !isFirstVisit, isTruncated: false);
    }

    private async Task<TraceNodeDto> BackwardFromOrderAsync(TraceOrder order, int depth, CancellationToken cancellationToken)
    {
        _nodeCount = _nodeCount + 1;
        OrdersReached.Add(order.Id);
        var isFirstVisit = _expanded.Add((TraceNodeKind.Order, order.Id));
        var children = new List<TraceNodeDto>();
        if (!isFirstVisit)
        {
            return OrderNode(order, children, isRepeated: true, isTruncated: false);
        }
        if (LimitReached(depth))
        {
            return OrderNode(order, children, isRepeated: false, isTruncated: true);
        }
        var consumptions = await source.ConsumedByOrderAsync(order.Id, cancellationToken);
        foreach (var consumption in consumptions)
        {
            children.Add(await BackwardFromItemAsync(
                consumption.Item,
                consumption.Quantity,
                depth + 1,
                isStart: false,
                cancellationToken));
        }
        return OrderNode(order, children, isRepeated: false, isTruncated: false);
    }

    private async Task<TraceNodeDto> ForwardFromItemAsync(
        TraceItem item,
        decimal? quantity,
        int depth,
        bool isStart,
        CancellationToken cancellationToken)
    {
        _nodeCount = _nodeCount + 1;
        if (!isStart)
        {
            ItemsReached.Add(item);
        }
        var isFirstVisit = _expanded.Add((item.Kind, item.Id));
        var children = new List<TraceNodeDto>();
        if (!isFirstVisit || item.Kind == TraceNodeKind.Material)
        {
            return ItemNode(item, quantity, children, isRepeated: !isFirstVisit, isTruncated: false);
        }
        if (LimitReached(depth))
        {
            return ItemNode(item, quantity, children, isRepeated: false, isTruncated: true);
        }
        var consumptions = await source.ConsumersOfAsync(item, cancellationToken);
        var quantityByOrder = consumptions
            .GroupBy(consumption => consumption.OrderId)
            .Select(group => (OrderId: group.Key, Quantity: group.Sum(consumption => consumption.Quantity)))
            .ToList();
        foreach (var (orderId, consumedQuantity) in quantityByOrder)
        {
            var order = await source.OrderAsync(orderId, cancellationToken);
            if (order is not null)
            {
                children.Add(await ForwardFromOrderAsync(order, consumedQuantity, item.UomCode, depth + 1, cancellationToken));
            }
        }
        return ItemNode(item, quantity, children, isRepeated: false, isTruncated: false);
    }

    private async Task<TraceNodeDto> ForwardFromOrderAsync(
        TraceOrder order,
        decimal consumedQuantity,
        string consumedUomCode,
        int depth,
        CancellationToken cancellationToken)
    {
        _nodeCount = _nodeCount + 1;
        OrdersReached.Add(order.Id);
        var isFirstVisit = _expanded.Add((TraceNodeKind.Order, order.Id));
        var children = new List<TraceNodeDto>();
        if (!isFirstVisit)
        {
            return OrderNode(order, children, isRepeated: true, isTruncated: false, consumedQuantity, consumedUomCode);
        }
        if (LimitReached(depth))
        {
            return OrderNode(order, children, isRepeated: false, isTruncated: true, consumedQuantity, consumedUomCode);
        }
        var outputs = await source.OutputsOfOrderAsync(order.Id, cancellationToken);
        foreach (var output in outputs)
        {
            children.Add(await ForwardFromItemAsync(output, null, depth + 1, isStart: false, cancellationToken));
        }
        return OrderNode(order, children, isRepeated: false, isTruncated: false, consumedQuantity, consumedUomCode);
    }

    private bool LimitReached(int depth)
    {
        if (depth >= MaximumDepth || _nodeCount >= MaximumNodes)
        {
            _isTruncated = true;
            return true;
        }
        return false;
    }

    private static TraceNodeDto ItemNode(
        TraceItem item,
        decimal? quantity,
        List<TraceNodeDto> children,
        bool isRepeated,
        bool isTruncated)
    {
        var title = item.Kind switch
        {
            TraceNodeKind.Lot => $"Lot {item.Number}",
            TraceNodeKind.Serial => $"Serial {item.Number}",
            _ => $"{item.MaterialCode} (no lot)",
        };
        return new TraceNodeDto(
            item.Kind,
            item.Id,
            title,
            $"{item.MaterialCode} {item.MaterialName}",
            item.Status,
            quantity,
            quantity is null ? null : item.UomCode,
            children,
            isRepeated,
            isTruncated);
    }

    private static TraceNodeDto OrderNode(
        TraceOrder order,
        List<TraceNodeDto> children,
        bool isRepeated,
        bool isTruncated,
        decimal? quantity = null,
        string? uomCode = null)
    {
        return new TraceNodeDto(
            TraceNodeKind.Order,
            order.Id,
            $"Order {order.Number}",
            order.ProductCode,
            order.Status,
            quantity,
            uomCode,
            children,
            isRepeated,
            isTruncated);
    }
}
