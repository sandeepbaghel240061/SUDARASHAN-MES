using MES.Domain.Common;

namespace MES.Domain.Wms;

public enum InboundDeliveryStatus
{
    Open = 1,
    PartiallyReceived = 2,
    Received = 3,
    Cancelled = 4,
}

/// <summary>An announced delivery from a supplier (or another plant) that is received line by line.</summary>
public class InboundDelivery : TenantEntity
{
    private InboundDelivery() { }

    public InboundDelivery(
        string deliveryNumber,
        Guid plantId,
        Guid receivingLocationId,
        string? supplierName,
        string? referenceNumber,
        DateTimeOffset? expectedOnUtc)
    {
        DeliveryNumber = Guard.Code(deliveryNumber, "Delivery number");
        PlantId = plantId;
        ReceivingLocationId = receivingLocationId;
        SupplierName = Guard.Optional(supplierName, "Supplier", 200);
        ReferenceNumber = Guard.Optional(referenceNumber, "Reference", 100);
        ExpectedOnUtc = expectedOnUtc;
        Status = InboundDeliveryStatus.Open;
    }

    public string DeliveryNumber { get; private set; } = default!;
    public Guid PlantId { get; private set; }
    public Guid ReceivingLocationId { get; private set; }
    public string? SupplierName { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public DateTimeOffset? ExpectedOnUtc { get; private set; }
    public InboundDeliveryStatus Status { get; private set; }

    public void EnsureCanReceive()
    {
        if (Status is InboundDeliveryStatus.Received or InboundDeliveryStatus.Cancelled)
        {
            throw new DomainException($"Delivery {DeliveryNumber} is {Status.ToString().ToLowerInvariant()} and cannot be changed.");
        }
    }

    /// <summary>Sets the status from the quantities of all lines.</summary>
    public void RefreshStatus(IEnumerable<InboundDeliveryLine> lines)
    {
        if (Status == InboundDeliveryStatus.Cancelled)
        {
            return;
        }
        var lineList = lines.ToList();
        var anythingReceived = lineList.Any(line => line.ReceivedQuantity > 0);
        var everythingReceived = lineList.Count > 0 && lineList.All(line => line.IsComplete);
        Status = everythingReceived
            ? InboundDeliveryStatus.Received
            : anythingReceived ? InboundDeliveryStatus.PartiallyReceived : InboundDeliveryStatus.Open;
    }

    public void Cancel()
    {
        if (Status is InboundDeliveryStatus.Received or InboundDeliveryStatus.PartiallyReceived)
        {
            throw new DomainException("A delivery that has already been received (even partly) cannot be cancelled.");
        }
        Status = InboundDeliveryStatus.Cancelled;
    }
}

public class InboundDeliveryLine : TenantEntity
{
    private InboundDeliveryLine() { }

    public InboundDeliveryLine(Guid deliveryId, int lineNumber, Guid materialId, decimal expectedQuantity)
    {
        DeliveryId = deliveryId;
        LineNumber = lineNumber;
        MaterialId = materialId;
        ExpectedQuantity = Guard.Positive(expectedQuantity, "Expected quantity");
    }

    public Guid DeliveryId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid MaterialId { get; private set; }
    public decimal ExpectedQuantity { get; private set; }
    public decimal ReceivedQuantity { get; private set; }

    public bool IsComplete => ReceivedQuantity >= ExpectedQuantity;
    public decimal OpenQuantity => Math.Max(0, ExpectedQuantity - ReceivedQuantity);

    /// <summary>Books a receipt. Over-delivery above the tolerance (percent of the expected quantity) is refused.</summary>
    public void Receive(decimal quantity, decimal overDeliveryTolerancePercent)
    {
        Guard.Positive(quantity, "Received quantity");
        var maximumQuantity = ExpectedQuantity * (1 + overDeliveryTolerancePercent / 100m);
        if (ReceivedQuantity + quantity > maximumQuantity)
        {
            throw new DomainException(
                $"Line {LineNumber}: {ReceivedQuantity + quantity:0.######} would exceed the expected {ExpectedQuantity:0.######} " +
                $"(tolerance {overDeliveryTolerancePercent:0.##} percent).");
        }
        ReceivedQuantity += quantity;
    }
}

public enum WarehouseTaskType
{
    Putaway = 1,
    Pick = 2,
    Replenishment = 3,
}

public enum WarehouseTaskStatus
{
    Open = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4,
}

/// <summary>
/// One stock move that a warehouse worker has to do: put received goods away, pick material for an order, or refill a
/// line-side location. Completing the task moves the stock in the inventory ledger.
/// </summary>
public class WarehouseTask : TenantEntity
{
    private WarehouseTask() { }

    public WarehouseTask(
        string taskNumber,
        WarehouseTaskType type,
        Guid materialId,
        Guid? lotId,
        decimal quantity,
        Guid fromLocationId,
        Guid toLocationId,
        int priority,
        string? sourceReference)
    {
        TaskNumber = Guard.Code(taskNumber, "Task number");
        Type = type;
        MaterialId = materialId;
        LotId = lotId;
        Quantity = Guard.Positive(quantity, "Quantity");
        FromLocationId = fromLocationId;
        ToLocationId = toLocationId;
        Priority = priority;
        SourceReference = Guard.Optional(sourceReference, "Source reference", 100);
        Status = WarehouseTaskStatus.Open;
    }

    public string TaskNumber { get; private set; } = default!;
    public WarehouseTaskType Type { get; private set; }
    public WarehouseTaskStatus Status { get; private set; }
    public Guid MaterialId { get; private set; }
    public Guid? LotId { get; private set; }
    public decimal Quantity { get; private set; }
    public Guid FromLocationId { get; private set; }
    public Guid ToLocationId { get; private set; }
    public int Priority { get; private set; }
    public string? SourceReference { get; private set; }
    public Guid? PickListId { get; private set; }
    public Guid? InboundDeliveryId { get; private set; }
    public string? AssignedTo { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public string? CompletedBy { get; private set; }
    public string? Notes { get; private set; }

    public void LinkToPickList(Guid pickListId) => PickListId = pickListId;
    public void LinkToDelivery(Guid deliveryId) => InboundDeliveryId = deliveryId;

    public bool IsOpenWork => Status is WarehouseTaskStatus.Open or WarehouseTaskStatus.InProgress;

    public void Claim(string worker)
    {
        if (!IsOpenWork)
        {
            throw new DomainException($"Task {TaskNumber} is {Status.ToString().ToLowerInvariant()}.");
        }
        AssignedTo = Guard.Required(worker, "Worker", 256);
        Status = WarehouseTaskStatus.InProgress;
    }

    /// <summary>Lets the worker put the goods somewhere else than suggested (putaway only).</summary>
    public void ChangeTarget(Guid newToLocationId)
    {
        if (!IsOpenWork)
        {
            throw new DomainException($"Task {TaskNumber} is {Status.ToString().ToLowerInvariant()}.");
        }
        if (Type != WarehouseTaskType.Putaway)
        {
            throw new DomainException("Only putaway tasks can get another target location.");
        }
        ToLocationId = newToLocationId;
    }

    public void Complete(string worker, DateTimeOffset now, string? notes)
    {
        if (!IsOpenWork)
        {
            throw new DomainException($"Task {TaskNumber} is {Status.ToString().ToLowerInvariant()}.");
        }
        Status = WarehouseTaskStatus.Completed;
        CompletedAtUtc = now;
        CompletedBy = worker;
        Notes = Guard.Optional(notes, "Notes", 500);
    }

    public void Cancel(string? reason)
    {
        if (!IsOpenWork)
        {
            throw new DomainException($"Task {TaskNumber} is {Status.ToString().ToLowerInvariant()}.");
        }
        Status = WarehouseTaskStatus.Cancelled;
        Notes = Guard.Optional(reason, "Reason", 500);
    }
}

public enum PickListStatus
{
    Open = 1,
    Completed = 2,
    Cancelled = 3,
}

/// <summary>A group of pick tasks for one production order (or one transfer), all going to one destination.</summary>
public class PickList : TenantEntity
{
    private PickList() { }

    public PickList(string pickListNumber, Guid plantId, Guid destinationLocationId, Guid? productionOrderId, string? orderNumber)
    {
        PickListNumber = Guard.Code(pickListNumber, "Pick list number");
        PlantId = plantId;
        DestinationLocationId = destinationLocationId;
        ProductionOrderId = productionOrderId;
        OrderNumber = Guard.Optional(orderNumber, "Order number", 50);
        Status = PickListStatus.Open;
    }

    public string PickListNumber { get; private set; } = default!;
    public Guid PlantId { get; private set; }
    public Guid DestinationLocationId { get; private set; }
    public Guid? ProductionOrderId { get; private set; }
    public string? OrderNumber { get; private set; }
    public PickListStatus Status { get; private set; }
    /// <summary>Quantity that could not be allocated from stock when the list was created (all components together).</summary>
    public decimal ShortQuantity { get; private set; }

    public void RecordShortage(decimal shortQuantity) => ShortQuantity = shortQuantity;

    public void RefreshStatus(IEnumerable<WarehouseTask> tasks)
    {
        if (Status == PickListStatus.Cancelled)
        {
            return;
        }
        var taskList = tasks.ToList();
        var nothingLeftToDo = taskList.All(task => !task.IsOpenWork);
        var anythingPicked = taskList.Any(task => task.Status == WarehouseTaskStatus.Completed);
        Status = nothingLeftToDo && anythingPicked ? PickListStatus.Completed : PickListStatus.Open;
    }

    public void Cancel()
    {
        if (Status == PickListStatus.Completed)
        {
            throw new DomainException("A completed pick list cannot be cancelled.");
        }
        Status = PickListStatus.Cancelled;
    }
}

/// <summary>Where a material should be put away: a fixed bin or preferred location, tried in priority order.</summary>
public class PutawayRule : TenantEntity
{
    private PutawayRule() { }

    public PutawayRule(Guid materialId, Guid storageLocationId, int priority)
    {
        MaterialId = materialId;
        StorageLocationId = storageLocationId;
        Priority = priority;
        IsActive = true;
    }

    public Guid MaterialId { get; private set; }
    public Guid StorageLocationId { get; private set; }
    /// <summary>Lower number is tried first.</summary>
    public int Priority { get; private set; }
    public bool IsActive { get; private set; }

    public void Deactivate() => IsActive = false;
}

/// <summary>Keep a line-side (or other) location between a minimum and a maximum quantity of a material.</summary>
public class ReplenishmentRule : TenantEntity
{
    private ReplenishmentRule() { }

    public ReplenishmentRule(Guid materialId, Guid targetLocationId, decimal minimumQuantity, decimal maximumQuantity)
    {
        MaterialId = materialId;
        TargetLocationId = targetLocationId;
        Configure(minimumQuantity, maximumQuantity);
        IsActive = true;
    }

    public Guid MaterialId { get; private set; }
    public Guid TargetLocationId { get; private set; }
    public decimal MinimumQuantity { get; private set; }
    public decimal MaximumQuantity { get; private set; }
    public bool IsActive { get; private set; }

    public void Configure(decimal minimumQuantity, decimal maximumQuantity)
    {
        Guard.NonNegative(minimumQuantity, "Minimum quantity");
        Guard.Positive(maximumQuantity, "Maximum quantity");
        if (maximumQuantity <= minimumQuantity)
        {
            throw new DomainException("The maximum quantity must be greater than the minimum quantity.");
        }
        MinimumQuantity = minimumQuantity;
        MaximumQuantity = maximumQuantity;
    }

    public void Deactivate() => IsActive = false;

    /// <summary>The quantity to bring in when the stock has fallen to or below the minimum; 0 otherwise.</summary>
    public decimal QuantityNeeded(decimal quantityOnHandAndIncoming)
    {
        return quantityOnHandAndIncoming <= MinimumQuantity ? MaximumQuantity - quantityOnHandAndIncoming : 0m;
    }
}

public enum CountSessionStatus
{
    Counting = 1,
    Review = 2,
    Posted = 3,
    Cancelled = 4,
}

/// <summary>
/// A cycle count: a snapshot of the stock in some locations is taken, workers count (optionally blind, without seeing
/// the book quantity), differences are reviewed and an approver posts them as stock adjustments.
/// </summary>
public class CountSession : TenantEntity
{
    private CountSession() { }

    public CountSession(string sessionNumber, Guid plantId, Guid? warehouseId, Guid? storageLocationId, bool isBlind, decimal tolerancePercent)
    {
        SessionNumber = Guard.Code(sessionNumber, "Count number");
        PlantId = plantId;
        WarehouseId = warehouseId;
        StorageLocationId = storageLocationId;
        IsBlind = isBlind;
        TolerancePercent = Guard.NonNegative(tolerancePercent, "Tolerance");
        Status = CountSessionStatus.Counting;
    }

    public string SessionNumber { get; private set; } = default!;
    public Guid PlantId { get; private set; }
    public Guid? WarehouseId { get; private set; }
    public Guid? StorageLocationId { get; private set; }
    public bool IsBlind { get; private set; }
    /// <summary>Differences up to this percent of the book quantity need no extra attention in the review.</summary>
    public decimal TolerancePercent { get; private set; }
    public CountSessionStatus Status { get; private set; }
    public DateTimeOffset? PostedAtUtc { get; private set; }
    public string? PostedBy { get; private set; }

    public void EnsureCounting()
    {
        if (Status != CountSessionStatus.Counting)
        {
            throw new DomainException($"Count {SessionNumber} is {Status.ToString().ToLowerInvariant()}; counting is closed.");
        }
    }

    public void SubmitForReview()
    {
        EnsureCounting();
        Status = CountSessionStatus.Review;
    }

    public void ReopenCounting()
    {
        if (Status != CountSessionStatus.Review)
        {
            throw new DomainException("Only a count in review can go back to counting.");
        }
        Status = CountSessionStatus.Counting;
    }

    public void MarkPosted(string approver, DateTimeOffset now)
    {
        if (Status != CountSessionStatus.Review)
        {
            throw new DomainException("Submit the count for review before it is posted.");
        }
        Status = CountSessionStatus.Posted;
        PostedAtUtc = now;
        PostedBy = approver;
    }

    public void Cancel()
    {
        if (Status == CountSessionStatus.Posted)
        {
            throw new DomainException("A posted count cannot be cancelled.");
        }
        Status = CountSessionStatus.Cancelled;
    }
}

public class CountLine : TenantEntity
{
    private CountLine() { }

    public CountLine(Guid sessionId, Guid materialId, Guid? lotId, Guid storageLocationId, decimal bookQuantity)
    {
        SessionId = sessionId;
        MaterialId = materialId;
        LotId = lotId;
        StorageLocationId = storageLocationId;
        BookQuantity = bookQuantity;
    }

    public Guid SessionId { get; private set; }
    public Guid MaterialId { get; private set; }
    public Guid? LotId { get; private set; }
    public Guid StorageLocationId { get; private set; }
    /// <summary>Quantity in the system when the count was started.</summary>
    public decimal BookQuantity { get; private set; }
    public decimal? CountedQuantity { get; private set; }
    public string? CountedBy { get; private set; }
    public DateTimeOffset? CountedAtUtc { get; private set; }
    public int CountAttempts { get; private set; }
    public bool IsPosted { get; private set; }

    public decimal? Difference => CountedQuantity is { } counted ? counted - BookQuantity : null;

    public void RecordCount(decimal countedQuantity, string worker, DateTimeOffset now)
    {
        Guard.NonNegative(countedQuantity, "Counted quantity");
        CountedQuantity = countedQuantity;
        CountedBy = worker;
        CountedAtUtc = now;
        CountAttempts += 1;
    }

    public void MarkPosted() => IsPosted = true;

    /// <summary>True when the counted quantity differs from the book quantity by more than the tolerance.</summary>
    public bool ExceedsTolerance(decimal tolerancePercent)
    {
        if (Difference is not { } difference || difference == 0)
        {
            return false;
        }
        if (BookQuantity == 0)
        {
            return true;
        }
        return Math.Abs(difference) / BookQuantity * 100m > tolerancePercent;
    }
}
