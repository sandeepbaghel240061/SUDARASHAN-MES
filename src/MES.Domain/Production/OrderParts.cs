using MES.Domain.Common;
using MES.Domain.Engineering;
using MES.Domain.MasterData;

namespace MES.Domain.Production;

/// <summary>
/// One operation of a production order: the work order that is dispatched to a work center. It is a copy of the
/// routing operation taken when the order was created, plus execution state (status, quantities, times,
/// allocated machine and operator, place in the dispatch queue).
/// </summary>
public class OrderOperation : Entity
{
    private OrderOperation() { }

    internal OrderOperation(Guid orderId, RoutingOperation source, IEnumerable<int> predecessors)
    {
        ProductionOrderId = orderId;
        RoutingOperationId = source.Id;
        OperationNumber = source.OperationNumber;
        Name = source.Name;
        Description = source.Description;
        Type = source.Type;
        WorkCenterId = source.WorkCenterId;
        MachineId = source.MachineId;
        ResourceId = source.ResourceId;
        SetupTimeSeconds = source.SetupTimeSeconds;
        CycleTimeSeconds = source.CycleTimeSeconds;
        TeardownTimeSeconds = source.TeardownTimeSeconds;
        BaseQuantity = source.BaseQuantity;
        LaborCount = source.LaborCount;
        SkillCode = source.SkillCode;
        IsReportingPoint = source.IsReportingPoint;
        WorkInstructions = source.WorkInstructions;
        DocumentCode = source.DocumentCode;
        PredecessorNumbers = string.Join(',', predecessors.Distinct().OrderBy(predecessor => predecessor));
        Status = OperationStatus.Pending;
    }

    public Guid ProductionOrderId { get; private set; }
    public Guid? RoutingOperationId { get; private set; }
    public int OperationNumber { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public OperationType Type { get; private set; }
    public Guid? WorkCenterId { get; private set; }
    /// <summary>Machine planned by the routing.</summary>
    public Guid? MachineId { get; private set; }
    public Guid? ResourceId { get; private set; }
    public decimal SetupTimeSeconds { get; private set; }
    public decimal CycleTimeSeconds { get; private set; }
    public decimal TeardownTimeSeconds { get; private set; }
    public decimal BaseQuantity { get; private set; }
    public decimal LaborCount { get; private set; }
    public string? SkillCode { get; private set; }
    public bool IsReportingPoint { get; private set; }
    public string? WorkInstructions { get; private set; }
    public string? DocumentCode { get; private set; }
    /// <summary>Comma-separated operation numbers that must deliver before this one (empty = first operation).</summary>
    public string PredecessorNumbers { get; private set; } = "";

    public OperationStatus Status { get; private set; }
    public decimal GoodQuantity { get; private set; }
    public decimal ScrapQuantity { get; private set; }
    public decimal ReworkQuantity { get; private set; }
    public DateTimeOffset? ScheduledStart { get; private set; }
    public DateTimeOffset? ScheduledEnd { get; private set; }
    public DateTimeOffset? ActualStart { get; private set; }
    public DateTimeOffset? ActualEnd { get; private set; }
    /// <summary>Machine allocated by dispatching or at start.</summary>
    public Guid? AssignedMachineId { get; private set; }
    public Guid? AssignedOperatorId { get; private set; }
    /// <summary>Position in the work center's dispatch queue (lower runs first).</summary>
    public int? DispatchSequence { get; private set; }
    public DateTimeOffset? DispatchedAtUtc { get; private set; }

    public IReadOnlyList<int> Predecessors => string.IsNullOrEmpty(PredecessorNumbers)
        ? []
        : PredecessorNumbers.Split(',').Select(int.Parse).ToList();

    public decimal ProcessedQuantity => GoodQuantity + ScrapQuantity + ReworkQuantity;
    public decimal CycleTimePerUnitSeconds => CycleTimeSeconds / BaseQuantity;

    /// <summary>Planned duration for a quantity: setup + teardown + quantity × cycle time per unit.</summary>
    public decimal DurationSeconds(decimal quantity)
    {
        return SetupTimeSeconds + TeardownTimeSeconds + quantity * CycleTimePerUnitSeconds;
    }

    internal OrderOperation CopyFor(Guid orderId)
    {
        var copy = (OrderOperation)MemberwiseClone();
        copy.Id = Guid.CreateVersion7();
        copy.ProductionOrderId = orderId;
        copy.Status = OperationStatus.Pending;
        copy.GoodQuantity = copy.ScrapQuantity = copy.ReworkQuantity = 0;
        copy.ScheduledStart = copy.ScheduledEnd = copy.ActualStart = copy.ActualEnd = copy.DispatchedAtUtc = null;
        copy.AssignedMachineId = copy.AssignedOperatorId = null;
        copy.DispatchSequence = null;
        return copy;
    }

    internal void SetReady(bool ready) => Status = ready ? OperationStatus.Ready : OperationStatus.Pending;

    internal void SetSchedule(DateTimeOffset start, DateTimeOffset end)
    {
        ScheduledStart = start;
        ScheduledEnd = end;
    }

    internal void Dispatch(Guid? machineId, Guid? operatorId, int? sequence, DateTimeOffset now)
    {
        if (sequence is <= 0)
        {
            throw new DomainException("The dispatch position must be greater than zero.");
        }
        AssignedMachineId = machineId;
        AssignedOperatorId = operatorId;
        DispatchSequence = sequence;
        DispatchedAtUtc = now;
    }

    internal void Start(Guid? machineId, Guid? operatorId, DateTimeOffset now)
    {
        if (Status == OperationStatus.Paused)
        {
            throw new DomainException($"Operation {OperationNumber} is paused. Resume it instead.");
        }
        if (Status != OperationStatus.Ready)
        {
            throw new DomainException(Status == OperationStatus.Pending
                ? $"Operation {OperationNumber} is waiting for operations {PredecessorNumbers}."
                : $"Operation {OperationNumber} is {Status} and cannot be started.");
        }
        if (machineId is not null)
        {
            AssignedMachineId = machineId;
        }
        if (operatorId is not null)
        {
            AssignedOperatorId = operatorId;
        }
        ActualStart ??= now;
        Status = OperationStatus.Running;
    }

    internal void Pause()
    {
        if (Status != OperationStatus.Running)
        {
            throw new DomainException(
                $"Operation {OperationNumber} is {Status}; only running operations can be paused.");
        }
        Status = OperationStatus.Paused;
    }

    internal void Resume()
    {
        if (Status != OperationStatus.Paused)
        {
            throw new DomainException(
                $"Operation {OperationNumber} is {Status}; only paused operations can be resumed.");
        }
        Status = OperationStatus.Running;
    }

    internal void AddQuantities(decimal good, decimal scrap, decimal rework)
    {
        GoodQuantity += good;
        ScrapQuantity += scrap;
        ReworkQuantity += rework;
    }

    internal void Finish(DateTimeOffset now)
    {
        Status = OperationStatus.Completed;
        ActualEnd = now;
    }

    internal void Skip() => Status = OperationStatus.Skipped;

    internal void Reopen()
    {
        Status = OperationStatus.Paused;
        ActualEnd = null;
    }
}

/// <summary>A material the order needs (single-level from the BOM revision), with the quantity recorded as consumed.</summary>
public class OrderComponent : Entity
{
    private OrderComponent() { }

    internal OrderComponent(
        Guid orderId,
        BomItem item,
        decimal requiredQuantity,
        decimal orderQuantity,
        int operationNumber)
    {
        ProductionOrderId = orderId;
        BomItemId = item.Id;
        ItemNumber = item.ItemNumber;
        MaterialId = item.MaterialId;
        UomId = item.UomId;
        Category = item.Category;
        RequiredQuantity = requiredQuantity;
        IsFixedQuantity = item.IsFixedQuantity;
        QuantityPerUnit = item.IsFixedQuantity ? 0 : Math.Round(requiredQuantity / orderQuantity, 8);
        OperationNumber = operationNumber;
        IsBackflushed = item.IsBackflushed;
        IsCritical = item.IsCritical;
    }

    public Guid ProductionOrderId { get; private set; }
    public Guid? BomItemId { get; private set; }
    public int ItemNumber { get; private set; }
    public Guid MaterialId { get; private set; }
    public Guid UomId { get; private set; }
    public BomItemCategory Category { get; private set; }
    public decimal RequiredQuantity { get; private set; }
    /// <summary>Required per unit of the order (0 for fixed quantities).</summary>
    public decimal QuantityPerUnit { get; private set; }
    public bool IsFixedQuantity { get; private set; }
    public decimal ConsumedQuantity { get; private set; }
    /// <summary>The operation that consumes the component.</summary>
    public int OperationNumber { get; private set; }
    /// <summary>Consumed automatically with the production reported at <see cref="OperationNumber"/>.</summary>
    public bool IsBackflushed { get; private set; }
    public bool IsCritical { get; private set; }
    public DateTimeOffset? LastConsumedAtUtc { get; private set; }

    public decimal OpenQuantity => Math.Max(0, RequiredQuantity - ConsumedQuantity);

    internal OrderComponent CopyFor(Guid orderId, decimal orderQuantity)
    {
        var copy = (OrderComponent)MemberwiseClone();
        copy.Id = Guid.CreateVersion7();
        copy.ProductionOrderId = orderId;
        copy.ConsumedQuantity = 0;
        copy.LastConsumedAtUtc = null;
        copy.Rescale(orderQuantity);
        return copy;
    }

    internal void Rescale(decimal orderQuantity)
    {
        if (!IsFixedQuantity)
        {
            RequiredQuantity = Math.Round(QuantityPerUnit * orderQuantity, 6);
        }
    }

    internal void Issue(decimal quantity, DateTimeOffset now)
    {
        if (ConsumedQuantity + quantity < 0)
        {
            throw new DomainException($"Component {ItemNumber}: consumption cannot become negative.");
        }
        ConsumedQuantity += quantity;
        LastConsumedAtUtc = now;
    }
}

/// <summary>
/// A production report at an operation (partial or final). Confirmations are never changed or deleted: a wrong
/// report is cancelled by a reversal (a new confirmation with negative quantities that points to the original).
/// </summary>
public class ProductionConfirmation : Entity
{
    private ProductionConfirmation() { }

    internal ProductionConfirmation(
        Guid orderId,
        OrderOperation operation,
        ConfirmationData confirmationData,
        DateTimeOffset now,
        string actor)
    {
        ProductionOrderId = orderId;
        OperationId = operation.Id;
        OperationNumber = operation.OperationNumber;
        WorkCenterId = operation.WorkCenterId;
        GoodQuantity = confirmationData.GoodQuantity;
        ScrapQuantity = confirmationData.ScrapQuantity;
        ReworkQuantity = confirmationData.ReworkQuantity;
        ScrapReason = Guard.Optional(confirmationData.ScrapReason, "Scrap reason", 200);
        ScrapReasonCodeId = confirmationData.ScrapReasonCodeId;
        ReworkReasonCodeId = confirmationData.ReworkReasonCodeId;
        OperatorId = confirmationData.OperatorId ?? operation.AssignedOperatorId;
        MachineId = confirmationData.MachineId ?? operation.AssignedMachineId;
        LaborMinutes = confirmationData.LaborMinutes;
        IsFinal = confirmationData.IsFinal;
        Comment = Guard.Optional(confirmationData.Comment, "Comment", 1000);
        ConfirmedBy = actor;
        ConfirmedAtUtc = now;
    }

    public Guid ProductionOrderId { get; private set; }
    public Guid OperationId { get; private set; }
    public int OperationNumber { get; private set; }
    public Guid? WorkCenterId { get; private set; }
    public decimal GoodQuantity { get; private set; }
    public decimal ScrapQuantity { get; private set; }
    public decimal ReworkQuantity { get; private set; }
    public string? ScrapReason { get; private set; }
    /// <summary>The entry of the shared reason catalog chosen for the scrap (the text above keeps the old free text).</summary>
    public Guid? ScrapReasonCodeId { get; private set; }
    /// <summary>The entry of the shared reason catalog chosen for the rework.</summary>
    public Guid? ReworkReasonCodeId { get; private set; }
    public Guid? OperatorId { get; private set; }
    public Guid? MachineId { get; private set; }
    public decimal? LaborMinutes { get; private set; }
    public bool IsFinal { get; private set; }
    public string? Comment { get; private set; }
    public string ConfirmedBy { get; private set; } = default!;
    public DateTimeOffset ConfirmedAtUtc { get; private set; }
    /// <summary>For a reversal: the confirmation it cancels.</summary>
    public Guid? ReversalOfId { get; private set; }
    public bool IsReversed { get; private set; }

    public bool IsReversal => ReversalOfId is not null;

    internal ProductionConfirmation CreateReversal(string reason, DateTimeOffset now, string actor)
    {
        IsReversed = true;
        var productionConfirmation = (ProductionConfirmation)MemberwiseClone();
        productionConfirmation.Id = Guid.CreateVersion7();
        productionConfirmation.GoodQuantity = -GoodQuantity;
        productionConfirmation.ScrapQuantity = -ScrapQuantity;
        productionConfirmation.ReworkQuantity = -ReworkQuantity;
        productionConfirmation.LaborMinutes = LaborMinutes is null ? null : -LaborMinutes;
        productionConfirmation.IsFinal = false;
        productionConfirmation.Comment = reason;
        productionConfirmation.ConfirmedBy = actor;
        productionConfirmation.ConfirmedAtUtc = now;
        productionConfirmation.ReversalOfId = Id;
        productionConfirmation.IsReversed = false;
        return productionConfirmation;
    }
}

/// <summary>An entry in the production history of an order.</summary>
public class OrderEvent : Entity
{
    private OrderEvent() { }

    internal OrderEvent(
        Guid orderId,
        OrderEventKind kind,
        DateTimeOffset at,
        string actor,
        string message,
        int? operationNumber)
    {
        ProductionOrderId = orderId;
        Kind = kind;
        OccurredAtUtc = at;
        Actor = actor;
        Message = message.Length > 1000 ? message[..1000] : message;
        OperationNumber = operationNumber;
    }

    public Guid ProductionOrderId { get; private set; }
    public OrderEventKind Kind { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public string Actor { get; private set; } = default!;
    public string Message { get; private set; } = default!;
    public int? OperationNumber { get; private set; }
}
