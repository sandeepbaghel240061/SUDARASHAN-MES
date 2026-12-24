using MES.Domain.Common;
using MES.Domain.Engineering;
using MES.Domain.MasterData;

namespace MES.Domain.Production;

/// <summary>Header values of a new production order.</summary>
public sealed record ProductionOrderHeader(
    OrderType Type,
    ManufacturingMode Mode,
    Guid ProductId,
    Guid? ProductVariantId,
    Guid PlantId,
    Guid? ProductionLineId,
    decimal Quantity,
    Guid UomId,
    int Priority = 5,
    DateTimeOffset? PlannedStart = null,
    DateTimeOffset? DueDate = null,
    string? BatchNumber = null,
    Guid? CustomerId = null,
    string? ExternalReference = null,
    decimal OverDeliveryTolerancePercent = 0,
    string? Notes = null,
    OrderSource Source = OrderSource.Mes);

/// <summary>Changeable planning values of an order that is not yet in production.</summary>
public sealed record ProductionOrderPlanning(
    int Priority,
    DateTimeOffset? PlannedStart,
    DateTimeOffset? DueDate,
    Guid? ProductionLineId,
    string? BatchNumber,
    decimal OverDeliveryTolerancePercent,
    string? Notes);

/// <summary>A quantity reported at an operation.</summary>
public sealed record ConfirmationData(
    decimal GoodQuantity,
    decimal ScrapQuantity = 0,
    decimal ReworkQuantity = 0,
    string? ScrapReason = null,
    Guid? OperatorId = null,
    Guid? MachineId = null,
    decimal? LaborMinutes = null,
    bool IsFinal = false,
    string? Comment = null,
    Guid? ScrapReasonCodeId = null,
    Guid? ReworkReasonCodeId = null);

/// <summary>
/// Production order (aggregate root). It is the manufacturing order, batch order or rework order for one product,
/// and owns:
/// <list type="bullet">
/// <item>its <see cref="OrderOperation"/>s, a snapshot of the released routing revision. Each operation is the work
/// order dispatched to a work center;</item>
/// <item>its <see cref="OrderComponent"/>s, the single-level material requirement from the BOM revision;</item>
/// <item>its <see cref="ProductionConfirmation"/>s (partial and final production reports, with reversals);</item>
/// <item>its <see cref="OrderEvent"/>s, the production history.</item>
/// </list>
/// Quantities flow through the operation network: an operation can process at most what its predecessors produced
/// as good (or the order quantity, plus the over-delivery tolerance, for first operations). The difference is the
/// work in process (WIP) waiting in front of the operation.
/// </summary>
public class ProductionOrder : TenantEntity
{
    private readonly List<OrderOperation> _operations = [];
    private readonly List<OrderComponent> _components = [];
    private readonly List<ProductionConfirmation> _confirmations = [];
    private readonly List<OrderEvent> _events = [];

    private ProductionOrder() { }

    private ProductionOrder(string number, ProductionOrderHeader productionOrderHeader)
    {
        Number = Guard.Code(number, "Order number");
        Type = productionOrderHeader.Type;
        Source = productionOrderHeader.Source;
        Mode = productionOrderHeader.Mode;
        ProductId = productionOrderHeader.ProductId;
        ProductVariantId = productionOrderHeader.ProductVariantId;
        PlantId = productionOrderHeader.PlantId;
        UomId = productionOrderHeader.UomId;
        CustomerId = productionOrderHeader.CustomerId;
        ExternalReference = Guard.Optional(productionOrderHeader.ExternalReference, "External reference", 100);
        Quantity = CheckQuantity(productionOrderHeader.Quantity, "Order quantity");
        ApplyPlanning(new ProductionOrderPlanning(
            productionOrderHeader.Priority,
            productionOrderHeader.PlannedStart,
            productionOrderHeader.DueDate,
            productionOrderHeader.ProductionLineId,
            productionOrderHeader.BatchNumber,
            productionOrderHeader.OverDeliveryTolerancePercent,
            productionOrderHeader.Notes));
        Status = OrderStatus.Created;
    }

    public string Number { get; private set; } = default!;
    public OrderType Type { get; private set; }
    /// <summary>Where the order comes from (MES or ERP).</summary>
    public OrderSource Source { get; private set; }
    public ManufacturingMode Mode { get; private set; }
    public OrderStatus Status { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid? ProductVariantId { get; private set; }
    public Guid PlantId { get; private set; }
    public Guid? ProductionLineId { get; private set; }
    public Guid? BomId { get; private set; }
    public Guid? BomRevisionId { get; private set; }
    public Guid RoutingId { get; private set; }
    public Guid RoutingRevisionId { get; private set; }
    public decimal Quantity { get; private set; }
    public Guid UomId { get; private set; }
    /// <summary>1 = most urgent, 9 = least urgent.</summary>
    public int Priority { get; private set; }
    public DateTimeOffset? PlannedStart { get; private set; }
    public DateTimeOffset? DueDate { get; private set; }
    public DateTimeOffset? ScheduledStart { get; private set; }
    public DateTimeOffset? ScheduledEnd { get; private set; }
    public DateTimeOffset? ActualStart { get; private set; }
    public DateTimeOffset? ActualEnd { get; private set; }
    public string? BatchNumber { get; private set; }
    public Guid? CustomerId { get; private set; }
    /// <summary>ERP order number or other external key.</summary>
    public string? ExternalReference { get; private set; }
    /// <summary>How much more than the order quantity the first operations may process.</summary>
    public decimal OverDeliveryTolerancePercent { get; private set; }
    public string? Notes { get; private set; }
    /// <summary>The order this one was split from.</summary>
    public Guid? ParentOrderId { get; private set; }
    /// <summary>Set when this order was merged into another one (and cancelled).</summary>
    public Guid? MergedIntoOrderId { get; private set; }
    /// <summary>For rework orders: the order whose rework quantity is repaired.</summary>
    public Guid? ReworkOfOrderId { get; private set; }
    public decimal GoodQuantity { get; private set; }
    public decimal ScrapQuantity { get; private set; }
    public decimal ReworkQuantity { get; private set; }
    /// <summary>Rework quantity already placed on rework orders.</summary>
    public decimal ReworkOrderedQuantity { get; private set; }
    public string? StatusReason { get; private set; }
    /// <summary>Set when a snapshot of the finished order was copied to the historical database (ODS).</summary>
    public DateTimeOffset? ArchivedAtUtc { get; private set; }

    public IReadOnlyCollection<OrderOperation> Operations => _operations;
    public IReadOnlyCollection<OrderComponent> Components => _components;
    public IReadOnlyCollection<ProductionConfirmation> Confirmations => _confirmations;
    public IReadOnlyCollection<OrderEvent> Events => _events;

    public bool IsWholeUnits => Mode is ManufacturingMode.Discrete or ManufacturingMode.Repetitive;
    public bool IsTerminal => Status is OrderStatus.Closed or OrderStatus.Cancelled;
    public decimal OpenQuantity => Math.Max(0, Quantity - GoodQuantity - ScrapQuantity);
    public decimal ReworkOpenQuantity => Math.Max(0, ReworkQuantity - ReworkOrderedQuantity);
    public decimal ProgressPercent => Quantity == 0 ? 0 : Math.Min(100, Math.Round(GoodQuantity / Quantity * 100, 1));

    // ---- creation --------------------------------------------------------------------------------

    /// <summary>
    /// Creates an order from a released routing revision and, optionally, a BOM revision. Operations and components
    /// are copied, so later engineering changes do not alter an order that already exists.
    /// </summary>
    public static ProductionOrder Create(
        string number,
        ProductionOrderHeader header,
        Routing routing,
        RoutingRevision routingRevision,
        Bom? bom,
        BomRevision? bomRevision,
        DateTimeOffset now,
        string actor)
    {
        if (routingRevision.RoutingId != routing.Id)
        {
            throw new DomainException("The routing revision does not belong to the routing.");
        }
        if (routing.ProductId != header.ProductId)
        {
            throw new DomainException($"Routing {routing.Code} is not a routing of the order's product.");
        }
        if (routingRevision.Status is not (RevisionStatus.Released or RevisionStatus.Superseded))
        {
            throw new DomainException(
                $"Routing {routing.Code} revision {routingRevision.RevisionCode} is {routingRevision.Status}; only released revisions can be used for production.");
        }
        if (routingRevision.Operations.Count == 0)
        {
            throw new DomainException(
                $"Routing {routing.Code} revision {routingRevision.RevisionCode} has no operations.");
        }
        if (header.Type == OrderType.Standard && routing.Type == RoutingType.Rework)
        {
            throw new DomainException("A rework routing can only be used for a rework order.");
        }
        if (bom is not null)
        {
            if (bomRevision is null || bomRevision.BomId != bom.Id)
            {
                throw new DomainException("The BOM revision does not belong to the BOM.");
            }
            if (bom.ProductId != header.ProductId)
            {
                throw new DomainException("The BOM is not a BOM of the order's product.");
            }
            if (bomRevision.Status is not (RevisionStatus.Released or RevisionStatus.Superseded))
            {
                throw new DomainException(
                    $"BOM revision {bomRevision.RevisionCode} is {bomRevision.Status}; only released revisions can be used for production.");
            }
        }

        var order = new ProductionOrder(number, header)
        {
            RoutingId = routing.Id,
            RoutingRevisionId = routingRevision.Id,
            BomId = bom?.Id,
            BomRevisionId = bomRevision?.Id,
        };
        var predecessors = RoutingNetwork.Predecessors(routingRevision);
        foreach (var operation in routingRevision.Operations.OrderBy(
            routingOperation => routingOperation.OperationNumber))
        {
            order._operations.Add(new OrderOperation(
                order.Id,
                operation,
                predecessors.TryGetValue(operation.OperationNumber, out var predecessorNumbers)
                    ? predecessorNumbers
                    : []));
        }

        if (bom is not null && bomRevision is not null)
        {
            var at = header.PlannedStart ?? now;
            var firstOperation = order._operations.Min(orderOperation => orderOperation.OperationNumber);
            foreach (var (item, share) in BomExplosion.ApplicableItems(bomRevision.Items, new ExplosionOptions(at)))
            {
                var required = Math.Round(
                    BomExplosion.LineQuantity(item, order.Quantity, bom.BaseQuantity, bom.YieldPercent) * share,
                    6);
                var operationNumber = item.OperationNumber is { } requestedOperationNumber
                    && order._operations.Any(
                        orderOperation => orderOperation.OperationNumber == requestedOperationNumber)
                    ? requestedOperationNumber
                    : firstOperation;
                order._components.Add(new OrderComponent(order.Id, item, required, order.Quantity, operationNumber));
            }
        }
        if (header.Mode is ManufacturingMode.Batch or ManufacturingMode.Process && order.BatchNumber is null)
        {
            order.BatchNumber = order.Number;
        }
        order.AddEvent(
            OrderEventKind.Created,
            now,
            actor,
            $"Order {order.Number} created for {order.Quantity:0.###} units (routing {routing.Code} rev {routingRevision.RevisionCode}" +
            (bomRevision is null ? ", no BOM)" : $", BOM rev {bomRevision.RevisionCode})"));
        return order;
    }

    /// <summary>Creates a rework order for rework quantity reported on this order.</summary>
    public ProductionOrder CreateReworkOrder(
        string number,
        decimal quantity,
        Routing reworkRouting,
        RoutingRevision revision,
        DateTimeOffset now,
        string actor,
        int? priority = null)
    {
        if (Status is OrderStatus.Cancelled or OrderStatus.Created)
        {
            throw new DomainException($"Order {Number} is {Status}; rework can only be ordered for produced quantity.");
        }
        if (reworkRouting.Type != RoutingType.Rework)
        {
            throw new DomainException($"Routing {reworkRouting.Code} is not a rework routing.");
        }
        CheckQuantity(quantity, "Rework quantity");
        if (quantity > ReworkOpenQuantity)
        {
            throw new DomainException(
                $"Only {ReworkOpenQuantity:0.###} units of order {Number} are waiting for rework.");
        }
        var header = new ProductionOrderHeader(
            OrderType.Rework,
            Mode,
            ProductId,
            ProductVariantId,
            PlantId,
            ProductionLineId,
            quantity,
            UomId,
            priority ?? Math.Max(1, Priority - 1),
            now,
            DueDate,
            BatchNumber,
            CustomerId,
            ExternalReference,
            0,
            $"Rework of order {Number}");
        var rework = Create(number, header, reworkRouting, revision, null, null, now, actor);
        rework.ReworkOfOrderId = Id;
        ReworkOrderedQuantity += quantity;
        AddEvent(
            OrderEventKind.ReworkOrdered,
            now,
            actor,
            $"Rework order {rework.Number} created for {quantity:0.###} units");
        return rework;
    }

    // ---- planning ---------------------------------------------------------------------------------

    /// <param name="changedByErp">True when the ERP itself sends the change; only then may the ERP-owned dates of an ERP order change.</param>
    public void UpdatePlanning(ProductionOrderPlanning planning, DateTimeOffset now, string actor, bool changedByErp = false)
    {
        if (Status is not (OrderStatus.Created or OrderStatus.Released or OrderStatus.OnHold or OrderStatus.InProgress))
        {
            throw new DomainException($"Order {Number} is {Status} and can no longer be changed.");
        }
        if (Source == OrderSource.Erp && !changedByErp
            && (planning.PlannedStart != PlannedStart || planning.DueDate != DueDate))
        {
            throw new DomainException(
                $"Order {Number} comes from the ERP; its planned start and due date are changed in the ERP.");
        }
        if (Status != OrderStatus.Created && planning.ProductionLineId != ProductionLineId)
        {
            throw new DomainException("The production line can only be changed before the order is released.");
        }
        ApplyPlanning(planning);
        AddEvent(
            OrderEventKind.Changed,
            now,
            actor,
            $"Planning changed: priority {Priority}, due {DueDate:yyyy-MM-dd HH:mm}");
    }

    private void ApplyPlanning(ProductionOrderPlanning productionOrderPlanning)
    {
        Priority = productionOrderPlanning.Priority is >= 1 and <= 9
            ? productionOrderPlanning.Priority
            : throw new DomainException("Priority must be between 1 (most urgent) and 9.");
        if (productionOrderPlanning.PlannedStart is { } plannedStart
            && productionOrderPlanning.DueDate is { } dueDate
            && dueDate < plannedStart)
        {
            throw new DomainException("The due date must not be before the planned start.");
        }
        PlannedStart = productionOrderPlanning.PlannedStart;
        DueDate = productionOrderPlanning.DueDate;
        ProductionLineId = productionOrderPlanning.ProductionLineId;
        BatchNumber = productionOrderPlanning.BatchNumber is null
            ? null
            : Guard.Code(productionOrderPlanning.BatchNumber, "Batch number");
        if (Mode is ManufacturingMode.Batch or ManufacturingMode.Process && BatchNumber is null && Number is not null)
        {
            BatchNumber = Number;
        }
        OverDeliveryTolerancePercent = productionOrderPlanning.OverDeliveryTolerancePercent is >= 0 and <= 100
            ? productionOrderPlanning.OverDeliveryTolerancePercent
            : throw new DomainException("Over-delivery tolerance must be between 0 and 100 percent.");
        Notes = Guard.Optional(productionOrderPlanning.Notes, "Notes", 2000);
    }

    public void ApplySchedule(
        IReadOnlyDictionary<Guid, (DateTimeOffset Start, DateTimeOffset End)> operations,
        DateTimeOffset now,
        string actor,
        string description)
    {
        EnsureOpen();
        foreach (var operation in _operations)
        {
            if (operations.TryGetValue(operation.Id, out var slot))
            {
                operation.SetSchedule(slot.Start, slot.End);
            }
        }
        var scheduled = _operations.Where(orderOperation => orderOperation.ScheduledStart is not null).ToList();
        ScheduledStart = scheduled.Count == 0 ? null : scheduled.Min(orderOperation => orderOperation.ScheduledStart);
        ScheduledEnd = scheduled.Count == 0 ? null : scheduled.Max(orderOperation => orderOperation.ScheduledEnd);
        AddEvent(OrderEventKind.Scheduled, now, actor, description);
    }

    // ---- lifecycle -------------------------------------------------------------------------------

    /// <param name="overrideReason">Set when a supervisor released the order although the readiness check found blocking problems.</param>
    public void Release(DateTimeOffset now, string actor, string? overrideReason = null)
    {
        if (Status != OrderStatus.Created)
        {
            throw new DomainException($"Only Created orders can be released; order {Number} is {Status}.");
        }
        Status = OrderStatus.Released;
        StatusReason = null;
        RefreshOperationReadiness();
        var overrideNote = string.IsNullOrWhiteSpace(overrideReason)
            ? ""
            : $" (readiness problems overridden: {overrideReason.Trim()})";
        AddEvent(OrderEventKind.Released, now, actor, $"Order {Number} released to the shop floor{overrideNote}");
    }

    public void Hold(string reason, DateTimeOffset now, string actor)
    {
        if (Status is not (OrderStatus.Released or OrderStatus.InProgress))
        {
            throw new DomainException(
                $"Only released or running orders can be put on hold; order {Number} is {Status}.");
        }
        if (_operations.Any(orderOperation => orderOperation.Status == OperationStatus.Running))
        {
            throw new DomainException("Pause the running operations before putting the order on hold.");
        }
        StatusReason = Guard.Required(reason, "Hold reason", 500);
        Status = OrderStatus.OnHold;
        AddEvent(OrderEventKind.Held, now, actor, $"Put on hold: {StatusReason}");
    }

    public void Resume(DateTimeOffset now, string actor)
    {
        if (Status != OrderStatus.OnHold)
        {
            throw new DomainException($"Order {Number} is not on hold.");
        }
        Status = _operations.Any(orderOperation => orderOperation.ActualStart is not null)
            ? OrderStatus.InProgress
            : OrderStatus.Released;
        StatusReason = null;
        AddEvent(OrderEventKind.Resumed, now, actor, "Hold released");
    }

    public void Cancel(string reason, DateTimeOffset now, string actor)
    {
        if (Status is not (OrderStatus.Created or OrderStatus.Released or OrderStatus.OnHold))
        {
            throw new DomainException($"Order {Number} is {Status} and cannot be cancelled.");
        }
        if (_confirmations.Count > 0 || _operations.Any(orderOperation => orderOperation.ActualStart is not null))
        {
            throw new DomainException(
                $"Production has already been reported on order {Number}. Complete it short instead of cancelling it.");
        }
        StatusReason = Guard.Required(reason, "Cancellation reason", 500);
        Status = OrderStatus.Cancelled;
        AddEvent(OrderEventKind.Cancelled, now, actor, $"Cancelled: {StatusReason}");
    }

    /// <summary>
    /// Completes the order. With <paramref name="shortCloseReason"/> an order can be completed before all
    /// operations are done (operations not started are skipped); running operations must be stopped first.
    /// </summary>
    public void Complete(DateTimeOffset now, string actor, string? shortCloseReason = null)
    {
        if (Status is not (OrderStatus.Released or OrderStatus.InProgress))
        {
            throw new DomainException($"Order {Number} is {Status} and cannot be completed.");
        }
        var open = _operations
            .Where(
                orderOperation => orderOperation.Status is not (OperationStatus.Completed or OperationStatus.Skipped))
            .ToList();
        if (open.Count > 0)
        {
            if (string.IsNullOrWhiteSpace(shortCloseReason))
            {
                throw new DomainException(
                    $"Operations {string.Join(", ", open.Select(orderOperation => orderOperation.OperationNumber))} are not completed. Give a reason to complete the order short.");
            }
            if (open.Any(orderOperation => orderOperation.Status is OperationStatus.Running))
            {
                throw new DomainException("Pause the running operations before completing the order short.");
            }
            foreach (var operation in open)
            {
                if (operation.ActualStart is not null)
                {
                    operation.Finish(now);
                }
                else
                {
                    operation.Skip();
                }
            }
            StatusReason = Guard.Required(shortCloseReason, "Reason", 500);
        }
        RecalculateQuantities();
        Status = OrderStatus.Completed;
        ActualEnd = now;
        AddEvent(OrderEventKind.Completed, now, actor, open.Count == 0
            ? $"Completed: {GoodQuantity:0.###} good, {ScrapQuantity:0.###} scrap"
            : $"Completed short ({StatusReason}): {GoodQuantity:0.###} good of {Quantity:0.###}");
    }

    public void Close(DateTimeOffset now, string actor)
    {
        if (Status != OrderStatus.Completed)
        {
            throw new DomainException($"Only completed orders can be closed; order {Number} is {Status}.");
        }
        Status = OrderStatus.Closed;
        AddEvent(OrderEventKind.Closed, now, actor, "Order closed");
    }

    /// <summary>
    /// Takes a completed order back into production, for example when more quantity must be produced or a
    /// completion was done too early. Operations that were skipped or finished by a short completion become
    /// available again, and the final operations are reopened (paused) so production can be reported.
    /// </summary>
    public void Reopen(string reason, DateTimeOffset now, string actor)
    {
        if (Status != OrderStatus.Completed)
        {
            throw new DomainException(
                $"Only completed orders can be reopened; order {Number} is {Status}. A closed order cannot be reopened.");
        }
        var reopenReason = Guard.Required(reason, "Reopen reason", 500);
        var completedAt = ActualEnd;
        foreach (var operation in _operations)
        {
            if (operation.Status == OperationStatus.Skipped)
            {
                operation.SetReady(false);
                continue;
            }
            var isFinalOperation = _operations.All(
                otherOperation => !otherOperation.Predecessors.Contains(operation.OperationNumber));
            var finishedByShortCompletion = operation.ActualEnd is not null && operation.ActualEnd == completedAt;
            if (operation.Status == OperationStatus.Completed && (isFinalOperation || finishedByShortCompletion))
            {
                operation.Reopen();
            }
        }
        Status = _operations.Any(operation => operation.ActualStart is not null)
            ? OrderStatus.InProgress
            : OrderStatus.Released;
        ActualEnd = null;
        StatusReason = null;
        RefreshOperationReadiness();
        AddEvent(OrderEventKind.Reopened, now, actor, $"Reopened: {reopenReason}");
    }

    /// <summary>Changes only the priority (1 = most urgent, 9 = least urgent) of an order that is not finished.</summary>
    public void ChangePriority(int priority, DateTimeOffset now, string actor)
    {
        if (Status is not (OrderStatus.Created or OrderStatus.Released or OrderStatus.OnHold or OrderStatus.InProgress))
        {
            throw new DomainException($"Order {Number} is {Status}; its priority can no longer be changed.");
        }
        if (priority is < 1 or > 9)
        {
            throw new DomainException("Priority must be between 1 (most urgent) and 9.");
        }
        var oldPriority = Priority;
        Priority = priority;
        AddEvent(OrderEventKind.PriorityChanged, now, actor, $"Priority changed from {oldPriority} to {priority}");
    }

    /// <summary>
    /// Moves the planned start and the due date. The dates of the schedule that was calculated earlier no longer
    /// match, so the order must be scheduled again.
    /// </summary>
    public void Reschedule(
        DateTimeOffset? plannedStart,
        DateTimeOffset? dueDate,
        string? reason,
        DateTimeOffset now,
        string actor,
        bool changedByErp = false)
    {
        if (Source == OrderSource.Erp && !changedByErp)
        {
            throw new DomainException(
                $"Order {Number} comes from the ERP; its planned start and due date are changed in the ERP.");
        }
        if (Status is not (OrderStatus.Created or OrderStatus.Released or OrderStatus.OnHold or OrderStatus.InProgress))
        {
            throw new DomainException($"Order {Number} is {Status} and can no longer be rescheduled.");
        }
        if (plannedStart is { } start && dueDate is { } due && due < start)
        {
            throw new DomainException("The due date must not be before the planned start.");
        }
        PlannedStart = plannedStart;
        DueDate = dueDate;
        var hadSchedule = ScheduledStart is not null;
        var reasonText = string.IsNullOrWhiteSpace(reason) ? "" : $" ({reason.Trim()})";
        AddEvent(
            OrderEventKind.Rescheduled,
            now,
            actor,
            $"Rescheduled: planned start {plannedStart:yyyy-MM-dd HH:mm}, due {dueDate:yyyy-MM-dd HH:mm}{reasonText}"
            + (hadSchedule ? ". Run scheduling again." : ""));
    }

    /// <summary>Records that a snapshot of this finished order is kept in the historical database.</summary>
    public void MarkArchived(DateTimeOffset now, string actor)
    {
        if (Status is not (OrderStatus.Closed or OrderStatus.Cancelled))
        {
            throw new DomainException($"Only closed or cancelled orders can be archived; order {Number} is {Status}.");
        }
        ArchivedAtUtc = now;
        AddEvent(OrderEventKind.Archived, now, actor, "Order archived to the historical database");
    }

    // ---- split and merge -------------------------------------------------------------------------

    /// <summary>
    /// Moves <paramref name="quantity"/> of the open quantity to a new order (status Created). The remaining
    /// quantity must still cover everything already processed at any operation.
    /// </summary>
    public ProductionOrder Split(string newNumber, decimal quantity, DateTimeOffset now, string actor)
    {
        if (Status is not (OrderStatus.Created or OrderStatus.Released or OrderStatus.InProgress or OrderStatus.OnHold))
        {
            throw new DomainException($"Order {Number} is {Status} and cannot be split.");
        }
        if (Source == OrderSource.Erp)
        {
            throw new DomainException($"Order {Number} comes from the ERP; its quantity is changed in the ERP.");
        }
        CheckQuantity(quantity, "Split quantity");
        var remaining = Quantity - quantity;
        var processed = _operations.Count == 0
            ? 0
            : _operations.Max(orderOperation => orderOperation.ProcessedQuantity);
        if (remaining <= 0)
        {
            throw new DomainException("The split quantity must be less than the order quantity.");
        }
        if (remaining < processed)
        {
            throw new DomainException(
                $"{processed:0.###} units have already been processed; at most {Quantity - processed:0.###} can be split off.");
        }

        var header = new ProductionOrderHeader(
            Type,
            Mode,
            ProductId,
            ProductVariantId,
            PlantId,
            ProductionLineId,
            quantity,
            UomId,
            Priority,
            PlannedStart,
            DueDate,
            Mode is ManufacturingMode.Batch or ManufacturingMode.Process ? null : BatchNumber,
            CustomerId,
            ExternalReference,
            OverDeliveryTolerancePercent,
            Notes);
        var child = new ProductionOrder(newNumber, header)
        {
            RoutingId = RoutingId, RoutingRevisionId = RoutingRevisionId, BomId = BomId, BomRevisionId = BomRevisionId,
            ParentOrderId = Id, ReworkOfOrderId = ReworkOfOrderId,
        };
        foreach (var operation in _operations)
        {
            child._operations.Add(operation.CopyFor(child.Id));
        }
        foreach (var orderComponent in _components)
        {
            child._components.Add(orderComponent.CopyFor(child.Id, quantity));
        }
        foreach (var orderComponent in _components)
        {
            orderComponent.Rescale(remaining);
        }
        Quantity = remaining;
        child.AddEvent(
            OrderEventKind.Created,
            now,
            actor,
            $"Created by splitting {quantity:0.###} units from order {Number}");
        AddEvent(
            OrderEventKind.Split,
            now,
            actor,
            $"{quantity:0.###} units split to order {child.Number}; {remaining:0.###} remain");
        RecalculateQuantities();
        RefreshOperationReadiness();
        return child;
    }

    /// <summary>Takes over the quantity of <paramref name="source"/>, which is cancelled. Neither order may have production reported.</summary>
    public void Merge(ProductionOrder source, DateTimeOffset now, string actor)
    {
        if (Source == OrderSource.Erp || source.Source == OrderSource.Erp)
        {
            throw new DomainException(
                $"Orders from the ERP cannot be merged in the MES ({(Source == OrderSource.Erp ? Number : source.Number)}); their quantity is changed in the ERP.");
        }
        if (source.Id == Id)
        {
            throw new DomainException("An order cannot be merged into itself.");
        }
        foreach (var productionOrder in new[] { this, source })
        {
            if (productionOrder.Status is not (OrderStatus.Created or OrderStatus.Released))
            {
                throw new DomainException(
                    $"Order {productionOrder.Number} is {productionOrder.Status}; only Created or Released orders can be merged.");
            }
            if (productionOrder._confirmations.Count > 0
                || productionOrder._operations.Any(orderOperation => orderOperation.ActualStart is not null))
            {
                throw new DomainException($"Production has already been reported on order {productionOrder.Number}.");
            }
        }
        if (source.ProductId != ProductId
            || source.ProductVariantId != ProductVariantId
            || source.PlantId != PlantId
            || source.UomId != UomId
            || source.RoutingRevisionId != RoutingRevisionId
            || source.BomRevisionId != BomRevisionId
            || source.Mode != Mode
            || source.Type != Type)
        {
            throw new DomainException(
                $"Order {source.Number} cannot be merged into {Number}: product, variant, plant, unit, mode, routing revision and BOM revision must be the same.");
        }
        Quantity += source.Quantity;
        foreach (var orderComponent in _components)
        {
            orderComponent.Rescale(Quantity);
        }
        if (source.Priority < Priority)
        {
            Priority = source.Priority;
        }
        if (source.DueDate is { } dueDate && (DueDate is null || dueDate < DueDate))
        {
            DueDate = dueDate;
        }
        source.MergedIntoOrderId = Id;
        source.Status = OrderStatus.Cancelled;
        source.StatusReason = $"Merged into order {Number}";
        source.AddEvent(OrderEventKind.Merged, now, actor, $"Merged into order {Number}");
        AddEvent(
            OrderEventKind.Merged,
            now,
            actor,
            $"Order {source.Number} ({source.Quantity:0.###} units) merged in; quantity now {Quantity:0.###}");
    }

    // ---- dispatching and execution ---------------------------------------------------------------

    public OrderOperation GetOperation(Guid operationId)
    {
        return _operations.FirstOrDefault(orderOperation => orderOperation.Id == operationId)
            ?? throw new DomainException("Operation not found on this order.");
    }

    /// <summary>Allocates an operation to a machine and/or operator and gives it a place in the work center's queue.</summary>
    public void Dispatch(
        Guid operationId,
        Guid? machineId,
        Guid? operatorId,
        int? sequence,
        DateTimeOffset now,
        string actor)
    {
        EnsureExecutable(allowCreated: false);
        var operation = GetOperation(operationId);
        if (operation.Status is OperationStatus.Completed or OperationStatus.Skipped)
        {
            throw new DomainException($"Operation {operation.OperationNumber} is already {operation.Status}.");
        }
        operation.Dispatch(machineId, operatorId, sequence, now);
        AddEvent(
            OrderEventKind.Dispatched,
            now,
            actor,
            $"Operation {operation.OperationNumber} dispatched" + (sequence is null ? "" : $" at position {sequence}"),
            operation.OperationNumber);
    }

    public void StartOperation(Guid operationId, Guid? machineId, Guid? operatorId, DateTimeOffset now, string actor)
    {
        EnsureExecutable(allowCreated: false);
        var operation = GetOperation(operationId);
        operation.Start(machineId, operatorId, now);
        ActualStart ??= now;
        if (Status == OrderStatus.Released)
        {
            Status = OrderStatus.InProgress;
        }
        AddEvent(
            OrderEventKind.OperationStarted,
            now,
            actor,
            $"Operation {operation.OperationNumber} {operation.Name} started",
            operation.OperationNumber);
    }

    public void PauseOperation(Guid operationId, string? reason, DateTimeOffset now, string actor)
    {
        if (IsTerminal || Status == OrderStatus.Completed)
        {
            throw new DomainException($"Order {Number} is {Status}.");
        }
        var operation = GetOperation(operationId);
        operation.Pause();
        AddEvent(
            OrderEventKind.OperationPaused,
            now,
            actor,
            $"Operation {operation.OperationNumber} paused" + (string.IsNullOrWhiteSpace(reason)
                ? ""
                : $": {reason.Trim()}"),
            operation.OperationNumber);
    }

    public void ResumeOperation(Guid operationId, DateTimeOffset now, string actor)
    {
        EnsureExecutable(allowCreated: false);
        var operation = GetOperation(operationId);
        operation.Resume();
        AddEvent(
            OrderEventKind.OperationResumed,
            now,
            actor,
            $"Operation {operation.OperationNumber} resumed",
            operation.OperationNumber);
    }

    /// <summary>Quantity an operation may still process: what its predecessors produced as good (or the order quantity plus tolerance).</summary>
    public decimal InputQuantity(OrderOperation operation)
    {
        if (operation.Predecessors.Count == 0)
        {
            return Quantity * (1 + OverDeliveryTolerancePercent / 100m);
        }
        var predecessors = _operations
            .Where(orderOperation => operation.Predecessors.Contains(orderOperation.OperationNumber))
            .ToList();
        return predecessors.Count == 0 ? Quantity : predecessors.Min(orderOperation => orderOperation.GoodQuantity);
    }

    /// <summary>Units waiting in front of an operation (received from predecessors, not yet processed).</summary>
    public decimal WipQuantity(OrderOperation operation)
    {
        if (operation.Status is OperationStatus.Completed or OperationStatus.Skipped)
        {
            return 0;
        }
        if (operation.Predecessors.Count == 0 && operation.ActualStart is null)
        {
            return 0;
        } // material not yet started
        var input = operation.Predecessors.Count == 0 ? Quantity : InputQuantity(operation);
        return Math.Max(0, input - operation.ProcessedQuantity);
    }

    /// <summary>
    /// Reports production at a running operation (partial or final). Good quantity moves on to the successors;
    /// scrap leaves the flow; rework is set aside for a rework order. Backflushed components mapped to the operation
    /// are consumed for good + scrap.
    /// </summary>
    public ProductionConfirmation Confirm(Guid operationId, ConfirmationData data, DateTimeOffset now, string actor)
    {
        EnsureExecutable(allowCreated: false);
        var operation = GetOperation(operationId);
        if (operation.Status != OperationStatus.Running)
        {
            throw new DomainException(
                $"Operation {operation.OperationNumber} is {operation.Status}. Start it before reporting production.");
        }
        Guard.NonNegative(data.GoodQuantity, "Good quantity");
        Guard.NonNegative(data.ScrapQuantity, "Scrap quantity");
        Guard.NonNegative(data.ReworkQuantity, "Rework quantity");
        var total = data.GoodQuantity + data.ScrapQuantity + data.ReworkQuantity;
        if (total == 0 && !data.IsFinal)
        {
            throw new DomainException("Enter a good, scrap or rework quantity.");
        }
        if (IsWholeUnits
            && (decimal.Truncate(data.GoodQuantity) != data.GoodQuantity
                || decimal.Truncate(data.ScrapQuantity) != data.ScrapQuantity
                || decimal.Truncate(data.ReworkQuantity) != data.ReworkQuantity))
        {
            throw new DomainException($"{Mode} orders are reported in whole units.");
        }
        if (data.ScrapQuantity > 0 && string.IsNullOrWhiteSpace(data.ScrapReason))
        {
            throw new DomainException("Give a scrap reason.");
        }
        var input = InputQuantity(operation);
        if (operation.ProcessedQuantity + total > input)
        {
            throw new DomainException(
                $"Operation {operation.OperationNumber} can process at most {input:0.###} units; {operation.ProcessedQuantity:0.###} are already reported, so at most {Math.Max(0, input - operation.ProcessedQuantity):0.###} more.");
        }
        if (data.IsFinal)
        {
            var unfinished = _operations
                .Where(orderOperation => operation.Predecessors.Contains(orderOperation.OperationNumber)
                    && orderOperation.Status is not (OperationStatus.Completed or OperationStatus.Skipped))
                .ToList();
            if (unfinished.Count > 0)
            {
                throw new DomainException(
                    $"Predecessor operations {string.Join(", ", unfinished.Select(orderOperation => orderOperation.OperationNumber))} are not completed, so more units may still arrive. Report a partial quantity instead.");
            }
        }
        if (data.LaborMinutes is < 0)
        {
            throw new DomainException("Labor minutes cannot be negative.");
        }

        var confirmation = new ProductionConfirmation(Id, operation, data, now, actor);
        _confirmations.Add(confirmation);
        operation.AddQuantities(data.GoodQuantity, data.ScrapQuantity, data.ReworkQuantity);
        Backflush(operation.OperationNumber, data.GoodQuantity + data.ScrapQuantity, now);
        AddEvent(
            OrderEventKind.Confirmed,
            now,
            actor,
            $"Operation {operation.OperationNumber}: {data.GoodQuantity:0.###} good, {data.ScrapQuantity:0.###} scrap, {data.ReworkQuantity:0.###} rework"
            + (data.IsFinal ? " (final)" : ""),
            operation.OperationNumber);
        if (data.IsFinal)
        {
            FinishOperation(operation, now, actor);
        }
        RecalculateQuantities();
        RefreshOperationReadiness();
        if (_operations.All(
            orderOperation => orderOperation.Status is OperationStatus.Completed or OperationStatus.Skipped))
        {
            Complete(now, actor);
        }
        return confirmation;
    }

    /// <summary>Completes a running or paused operation without reporting more quantity.</summary>
    public void CompleteOperation(Guid operationId, DateTimeOffset now, string actor)
    {
        EnsureExecutable(allowCreated: false);
        var operation = GetOperation(operationId);
        if (operation.Status is not (OperationStatus.Running or OperationStatus.Paused))
        {
            throw new DomainException(
                $"Operation {operation.OperationNumber} is {operation.Status} and cannot be completed.");
        }
        var unfinished = _operations
            .Where(orderOperation => operation.Predecessors.Contains(orderOperation.OperationNumber)
                && orderOperation.Status is not (OperationStatus.Completed or OperationStatus.Skipped))
            .ToList();
        if (unfinished.Count > 0)
        {
            throw new DomainException(
                $"Complete predecessor operations {string.Join(", ", unfinished.Select(orderOperation => orderOperation.OperationNumber))} first.");
        }
        FinishOperation(operation, now, actor);
        RefreshOperationReadiness();
        if (_operations.All(
            orderOperation => orderOperation.Status is OperationStatus.Completed or OperationStatus.Skipped))
        {
            Complete(now, actor);
        }
    }

    private void FinishOperation(OrderOperation operation, DateTimeOffset now, string actor)
    {
        operation.Finish(now);
        AddEvent(
            OrderEventKind.OperationCompleted,
            now,
            actor,
            $"Operation {operation.OperationNumber} completed: {operation.GoodQuantity:0.###} good, {operation.ScrapQuantity:0.###} scrap",
            operation.OperationNumber);
    }

    /// <summary>
    /// Cancels a confirmation by posting a reversal with negative quantities. Not allowed when the good quantity
    /// has already been processed further by a successor operation.
    /// </summary>
    public ProductionConfirmation Reverse(Guid confirmationId, string reason, DateTimeOffset now, string actor)
    {
        if (Status is OrderStatus.Closed or OrderStatus.Cancelled)
        {
            throw new DomainException($"Order {Number} is {Status}.");
        }
        var original = _confirmations.FirstOrDefault(
            productionConfirmation => productionConfirmation.Id == confirmationId)
            ?? throw new DomainException("Confirmation not found on this order.");
        if (original.IsReversal)
        {
            throw new DomainException("A reversal cannot be reversed.");
        }
        if (original.IsReversed)
        {
            throw new DomainException("This confirmation has already been reversed.");
        }
        var operation = GetOperation(original.OperationId);
        var successors = _operations
            .Where(orderOperation => orderOperation.Predecessors.Contains(operation.OperationNumber))
            .ToList();
        foreach (var orderOperation in successors)
        {
            var inputAfter = _operations
                .Where(
                    existingOrderOperation =>
                        orderOperation.Predecessors.Contains(existingOrderOperation.OperationNumber))
                .Min(existingOrderOperation => existingOrderOperation.Id == operation.Id
                    ? existingOrderOperation.GoodQuantity - original.GoodQuantity
                    : existingOrderOperation.GoodQuantity);
            if (orderOperation.ProcessedQuantity > inputAfter)
            {
                throw new DomainException(
                    $"Operation {orderOperation.OperationNumber} has already processed these units. Reverse its confirmations first.");
            }
        }
        if (original.ReworkQuantity > 0 && ReworkOpenQuantity < original.ReworkQuantity)
        {
            throw new DomainException("The rework quantity of this confirmation is already on a rework order.");
        }

        var reversal = original.CreateReversal(Guard.Required(reason, "Reversal reason", 500), now, actor);
        _confirmations.Add(reversal);
        operation.AddQuantities(-original.GoodQuantity, -original.ScrapQuantity, -original.ReworkQuantity);
        Backflush(operation.OperationNumber, -(original.GoodQuantity + original.ScrapQuantity), now);
        if (operation.Status == OperationStatus.Completed)
        {
            operation.Reopen();
        }
        if (Status == OrderStatus.Completed)
        {
            Status = OrderStatus.InProgress;
            ActualEnd = null;
        }
        AddEvent(
            OrderEventKind.ConfirmationReversed,
            now,
            actor,
            $"Confirmation at operation {operation.OperationNumber} reversed: {reason.Trim()}",
            operation.OperationNumber);
        RecalculateQuantities();
        RefreshOperationReadiness();
        return reversal;
    }

    /// <summary>Records consumption of a component that is not backflushed (no stock posting until the material module exists).</summary>
    public void RecordConsumption(Guid componentId, decimal quantity, DateTimeOffset now, string actor)
    {
        EnsureExecutable(allowCreated: false);
        var orderComponent = _components.FirstOrDefault(
            existingOrderComponent => existingOrderComponent.Id == componentId)
            ?? throw new DomainException("Component not found on this order.");
        if (quantity == 0)
        {
            throw new DomainException("Enter a quantity.");
        }
        orderComponent.Issue(quantity, now);
        AddEvent(
            OrderEventKind.MaterialConsumed,
            now,
            actor,
            $"Component {orderComponent.ItemNumber}: {quantity:0.###} recorded as consumed",
            orderComponent.OperationNumber);
    }

    private void Backflush(int operationNumber, decimal unitQuantity, DateTimeOffset now)
    {
        if (unitQuantity == 0)
        {
            return;
        }
        foreach (var orderComponent in _components.Where(orderComponent => orderComponent.IsBackflushed
            && orderComponent.OperationNumber == operationNumber))
        {
            orderComponent.Issue(Math.Round(orderComponent.QuantityPerUnit * unitQuantity, 6), now);
        }
    }

    private void RecalculateQuantities()
    {
        var finals = _operations
            .Where(
                orderOperation => _operations.All(
                    existingOrderOperation =>
                        !existingOrderOperation.Predecessors.Contains(orderOperation.OperationNumber)))
            .ToList();
        GoodQuantity = finals.Count == 0 ? 0 : finals.Min(orderOperation => orderOperation.GoodQuantity);
        ScrapQuantity = _operations.Sum(orderOperation => orderOperation.ScrapQuantity);
        ReworkQuantity = _operations.Sum(orderOperation => orderOperation.ReworkQuantity);
    }

    private void RefreshOperationReadiness()
    {
        var executable = Status is OrderStatus.Released or OrderStatus.InProgress or OrderStatus.OnHold;
        foreach (var operation in _operations)
        {
            if (operation.Status is not (OperationStatus.Pending or OperationStatus.Ready))
            {
                continue;
            }
            var predecessors = _operations
                .Where(orderOperation => operation.Predecessors.Contains(orderOperation.OperationNumber))
                .ToList();
            var ready = executable
                && predecessors.All(orderOperation => orderOperation.GoodQuantity > 0
                    || orderOperation.Status is OperationStatus.Completed or OperationStatus.Skipped);
            operation.SetReady(ready);
        }
    }

    private void EnsureExecutable(bool allowCreated)
    {
        if (Status == OrderStatus.OnHold)
        {
            throw new DomainException($"Order {Number} is on hold: {StatusReason}");
        }
        if (Status is OrderStatus.Released or OrderStatus.InProgress)
        {
            return;
        }
        if (allowCreated && Status == OrderStatus.Created)
        {
            return;
        }
        throw new DomainException(Status == OrderStatus.Created
            ? $"Order {Number} is not released yet."
            : $"Order {Number} is {Status}.");
    }

    private void EnsureOpen()
    {
        if (Status is OrderStatus.Completed or OrderStatus.Closed or OrderStatus.Cancelled)
        {
            throw new DomainException($"Order {Number} is {Status}.");
        }
    }

    private decimal CheckQuantity(decimal quantity, string field)
    {
        Guard.Positive(quantity, field);
        if (IsWholeUnits && decimal.Truncate(quantity) != quantity)
        {
            throw new DomainException($"{field} must be a whole number for {Mode} production.");
        }
        return quantity;
    }

    private void AddEvent(
        OrderEventKind kind,
        DateTimeOffset at,
        string actor,
        string message,
        int? operationNumber = null)
    {
        _events.Add(new OrderEvent(Id, kind, at, actor, message, operationNumber));
    }
}
