using MES.Domain.Common;

namespace MES.Domain.Kitting;

public enum KitStatus
{
    /// <summary>Created from the order's open component quantities; nothing picked yet.</summary>
    Planned = 1,

    /// <summary>Some material is picked.</summary>
    Picking = 2,

    /// <summary>Every line is fully picked and waits in the staging area.</summary>
    Staged = 3,

    /// <summary>The picked material was issued to the production order.</summary>
    Issued = 4,

    Cancelled = 5,
}

/// <summary>The facts of one kit line when the kit is created.</summary>
public sealed record KitLineData(
    Guid ComponentId,
    int ItemNumber,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    decimal RequiredQuantity,
    string UomCode,
    bool IsLotControlled,
    decimal ShortQuantityAtCreation,
    bool IsBackflushed = false);

/// <summary>
/// The material for one production order, picked together and staged next to the line before the order starts.
/// One line per BOM component with an open quantity. Picking records quantity, lot and the storage location it is
/// taken from; issuing the kit posts the stock issue to the order (genealogy and consumption) for every line.
/// </summary>
public class Kit : TenantEntity
{
    private readonly List<KitLine> lines = [];

    private Kit() { }

    public Kit(string number, Guid productionOrderId, string productionOrderNumber, string? stagingArea, DateTimeOffset? requiredByUtc, IEnumerable<KitLineData> lineData)
    {
        Number = Guard.Code(number, "Kit number");
        ProductionOrderId = productionOrderId;
        ProductionOrderNumber = Guard.Required(productionOrderNumber, "Order number", 50);
        StagingArea = Guard.Optional(stagingArea, "Staging area", 100);
        RequiredByUtc = requiredByUtc;
        foreach (var data in lineData)
        {
            lines.Add(new KitLine(Id, data));
        }
        if (lines.Count == 0)
        {
            throw new DomainException("The order has no open component quantity; there is nothing to kit.");
        }
        Status = KitStatus.Planned;
    }

    public string Number { get; private set; } = default!;
    public Guid ProductionOrderId { get; private set; }
    public string ProductionOrderNumber { get; private set; } = default!;
    public string? StagingArea { get; private set; }
    public DateTimeOffset? RequiredByUtc { get; private set; }
    public KitStatus Status { get; private set; }
    public DateTimeOffset? IssuedAtUtc { get; private set; }
    public string? CancelReason { get; private set; }

    public IReadOnlyList<KitLine> Lines => lines;

    public bool IsComplete => lines.All(line => line.PickedQuantity >= line.RequiredQuantity);
    public bool IsOpen => Status is KitStatus.Planned or KitStatus.Picking or KitStatus.Staged;

    /// <summary>Records material picked for one line. More than the required quantity is refused.</summary>
    public void Pick(Guid lineId, decimal quantity, Guid fromStorageLocationId, Guid? lotId, string? lotNumber)
    {
        if (!IsOpen)
        {
            throw new DomainException($"Kit {Number} is {Status}; nothing can be picked.");
        }
        var line = lines.FirstOrDefault(existing => existing.Id == lineId)
            ?? throw new DomainException("This line does not belong to the kit.");
        line.Pick(quantity, fromStorageLocationId, lotId, lotNumber);
        Status = IsComplete ? KitStatus.Staged : KitStatus.Picking;
    }

    /// <summary>Undoes picks of a line, for example when the material was taken elsewhere.</summary>
    public void ClearPick(Guid lineId)
    {
        if (!IsOpen)
        {
            throw new DomainException($"Kit {Number} is {Status}.");
        }
        var line = lines.FirstOrDefault(existing => existing.Id == lineId)
            ?? throw new DomainException("This line does not belong to the kit.");
        line.ClearPick();
        Status = lines.Any(existing => existing.PickedQuantity > 0) ? KitStatus.Picking : KitStatus.Planned;
    }

    public void MarkIssued(DateTimeOffset now)
    {
        if (Status != KitStatus.Staged)
        {
            throw new DomainException($"Kit {Number} is {Status}; only a fully picked (Staged) kit can be issued.");
        }
        Status = KitStatus.Issued;
        IssuedAtUtc = now;
    }

    public void Cancel(string reason)
    {
        if (!IsOpen)
        {
            throw new DomainException($"Kit {Number} is {Status} and cannot be cancelled.");
        }
        CancelReason = Guard.Required(reason, "Reason", 500);
        Status = KitStatus.Cancelled;
    }
}

public class KitLine : AuditableEntity
{
    private KitLine() { }

    internal KitLine(Guid kitId, KitLineData data)
    {
        KitId = kitId;
        ComponentId = data.ComponentId;
        ItemNumber = data.ItemNumber;
        MaterialId = data.MaterialId;
        MaterialCode = data.MaterialCode;
        MaterialName = data.MaterialName;
        RequiredQuantity = data.RequiredQuantity;
        UomCode = data.UomCode;
        IsLotControlled = data.IsLotControlled;
        ShortQuantityAtCreation = data.ShortQuantityAtCreation;
        IsBackflushed = data.IsBackflushed;
    }

    public Guid KitId { get; private set; }
    public Guid ComponentId { get; private set; }
    public int ItemNumber { get; private set; }
    public Guid MaterialId { get; private set; }
    public string MaterialCode { get; private set; } = default!;
    public string MaterialName { get; private set; } = default!;
    public decimal RequiredQuantity { get; private set; }
    public string UomCode { get; private set; } = default!;
    public bool IsLotControlled { get; private set; }

    /// <summary>How much of the line was not available in the plant when the kit was created (shortage warning).</summary>
    public decimal ShortQuantityAtCreation { get; private set; }
    /// <summary>A backflushed component is staged but not issued with the kit; it is consumed when production is confirmed.</summary>
    public bool IsBackflushed { get; private set; }
    public decimal PickedQuantity { get; private set; }
    public Guid? FromStorageLocationId { get; private set; }
    public Guid? LotId { get; private set; }
    public string? LotNumber { get; private set; }

    public decimal RemainingQuantity => Math.Max(0, RequiredQuantity - PickedQuantity);

    internal void Pick(decimal quantity, Guid fromStorageLocationId, Guid? lotId, string? lotNumber)
    {
        if (quantity <= 0)
        {
            throw new DomainException("The picked quantity must be more than 0.");
        }
        if (quantity > RemainingQuantity)
        {
            throw new DomainException($"Only {RemainingQuantity:0.###} {UomCode} of {MaterialCode} is still to be picked.");
        }
        if (IsLotControlled && lotId is null)
        {
            throw new DomainException($"{MaterialCode} is lot controlled; give the lot that was picked.");
        }
        var changesSource = PickedQuantity > 0 && (FromStorageLocationId != fromStorageLocationId || LotId != lotId);
        if (changesSource)
        {
            throw new DomainException("A line is picked from one location and lot; clear the picks first to change the source.");
        }
        FromStorageLocationId = fromStorageLocationId;
        LotId = lotId;
        LotNumber = lotNumber;
        PickedQuantity += quantity;
    }

    internal void ClearPick()
    {
        PickedQuantity = 0;
        FromStorageLocationId = null;
        LotId = null;
        LotNumber = null;
    }
}
