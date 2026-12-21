using MES.Domain.Common;

namespace MES.Domain.Inventory;

/// <summary>
/// A lot (batch) of one material: a quantity made or delivered together that shares its origin, dates and quality
/// status. Lots are the unit of traceability: every issue to a production order and every production receipt names
/// the lot, so the genealogy can be followed backwards (what went into it) and forwards (where it went).
/// <para>
/// Status rules: Quarantine → Released, Blocked or Rejected; Released → Blocked, Expired or Rejected;
/// Blocked → Released or Rejected; Expired → Rejected; Rejected is final. Every change needs a reason.
/// </para>
/// </summary>
public class MaterialLot : TenantEntity
{
    private MaterialLot() { }

    private MaterialLot(
        string lotNumber,
        Guid materialId,
        LotOrigin origin,
        LotStatus initialStatus,
        DateOnly? manufacturedOn,
        DateOnly? expiresOn,
        string? notes,
        DateTimeOffset now,
        string actor)
    {
        LotNumber = Guard.Code(lotNumber, "Lot number");
        if (materialId == Guid.Empty)
        {
            throw new DomainException("A lot needs a material.");
        }
        if (initialStatus is not (LotStatus.Quarantine or LotStatus.Released))
        {
            throw new DomainException("A new lot starts in Quarantine or Released.");
        }
        if (manufacturedOn is not null && expiresOn is not null && expiresOn < manufacturedOn)
        {
            throw new DomainException("The expiry date cannot be before the manufacturing date.");
        }
        MaterialId = materialId;
        Origin = origin;
        Status = initialStatus;
        ManufacturedOn = manufacturedOn;
        ExpiresOn = expiresOn;
        Notes = Guard.Optional(notes, "Notes", 1000);
        StatusChangedAtUtc = now;
        StatusChangedBy = actor;
        CreatedFirstAtUtc = now;
    }

    public string LotNumber { get; private set; } = default!;
    public Guid MaterialId { get; private set; }
    public LotOrigin Origin { get; private set; }
    public LotStatus Status { get; private set; }
    public string? StatusReason { get; private set; }
    public DateTimeOffset StatusChangedAtUtc { get; private set; }
    public string StatusChangedBy { get; private set; } = default!;
    /// <summary>When the lot first came into stock. Used for first-in, first-out when lots have no expiry date.</summary>
    public DateTimeOffset CreatedFirstAtUtc { get; private set; }
    public DateOnly? ManufacturedOn { get; private set; }
    public DateOnly? ExpiresOn { get; private set; }
    public Guid? SupplierId { get; private set; }
    /// <summary>The lot or batch number printed by the supplier.</summary>
    public string? SupplierLotNumber { get; private set; }
    /// <summary>Delivery note, purchase order or other document of the receipt.</summary>
    public string? ReceiptReference { get; private set; }
    /// <summary>For produced lots: the production order that made the lot.</summary>
    public Guid? ProductionOrderId { get; private set; }
    /// <summary>Total quantity booked into stock under this lot by receipts (base unit of the material).</summary>
    public decimal ReceivedQuantity { get; private set; }
    public string? Notes { get; private set; }

    /// <summary>A lot from a supplier delivery.</summary>
    public static MaterialLot Receive(
        string lotNumber,
        Guid materialId,
        Guid? supplierId,
        string? supplierLotNumber,
        string? receiptReference,
        DateOnly? manufacturedOn,
        DateOnly? expiresOn,
        bool releaseOnReceipt,
        string? notes,
        DateTimeOffset now,
        string actor)
    {
        var initialStatus = releaseOnReceipt ? LotStatus.Released : LotStatus.Quarantine;
        var lot = new MaterialLot(
            lotNumber,
            materialId,
            LotOrigin.Received,
            initialStatus,
            manufacturedOn,
            expiresOn,
            notes,
            now,
            actor);
        lot.SupplierId = supplierId;
        lot.SupplierLotNumber = Guard.Optional(supplierLotNumber, "Supplier lot number", 100);
        lot.ReceiptReference = Guard.Optional(receiptReference, "Receipt reference", 100);
        if (releaseOnReceipt)
        {
            lot.StatusReason = "Released on receipt";
        }
        return lot;
    }

    /// <summary>A lot made by a production order.</summary>
    public static MaterialLot Produce(
        string lotNumber,
        Guid materialId,
        Guid productionOrderId,
        DateOnly manufacturedOn,
        DateOnly? expiresOn,
        bool releaseOnReceipt,
        string? notes,
        DateTimeOffset now,
        string actor)
    {
        if (productionOrderId == Guid.Empty)
        {
            throw new DomainException("A produced lot needs its production order.");
        }
        var initialStatus = releaseOnReceipt ? LotStatus.Released : LotStatus.Quarantine;
        var lot = new MaterialLot(
            lotNumber,
            materialId,
            LotOrigin.Produced,
            initialStatus,
            manufacturedOn,
            expiresOn,
            notes,
            now,
            actor);
        lot.ProductionOrderId = productionOrderId;
        if (releaseOnReceipt)
        {
            lot.StatusReason = "Released on receipt";
        }
        return lot;
    }

    /// <summary>True when the lot is released and its expiry date (if any) has not passed.</summary>
    public bool IsUsable(DateOnly today)
    {
        if (Status != LotStatus.Released)
        {
            return false;
        }
        if (ExpiresOn is { } expiryDate && expiryDate < today)
        {
            return false;
        }
        return true;
    }

    /// <summary>Records quantity booked into stock under this lot by a receipt.</summary>
    public void AddReceivedQuantity(decimal quantity)
    {
        Guard.Positive(quantity, "Received quantity");
        ReceivedQuantity = ReceivedQuantity + quantity;
    }

    /// <summary>Takes back quantity of a receipt that was reversed or corrected.</summary>
    public void ReduceReceivedQuantity(decimal quantity)
    {
        Guard.Positive(quantity, "Quantity");
        if (quantity > ReceivedQuantity)
        {
            throw new DomainException($"Lot {LotNumber} has only {ReceivedQuantity:0.###} received.");
        }
        ReceivedQuantity = ReceivedQuantity - quantity;
    }

    public void ChangeStatus(LotStatus target, string? reason, DateTimeOffset now, string actor)
    {
        if (target == Status)
        {
            throw new DomainException($"Lot {LotNumber} is already {Status}.");
        }
        var isAllowed = IsAllowedTransition(Status, target);
        if (!isAllowed)
        {
            throw new DomainException($"Lot {LotNumber} cannot move from {Status} to {target}.");
        }
        if (target == LotStatus.Released && ExpiresOn is { } expiryDate && expiryDate < DateOnly.FromDateTime(now.UtcDateTime))
        {
            throw new DomainException($"Lot {LotNumber} expired on {expiryDate:yyyy-MM-dd} and cannot be released.");
        }
        var checkedReason = Guard.Required(reason, "Reason", 500);
        Status = target;
        StatusReason = checkedReason;
        StatusChangedAtUtc = now;
        StatusChangedBy = actor;
    }

    private static bool IsAllowedTransition(LotStatus current, LotStatus target)
    {
        switch (current, target)
        {
            case (LotStatus.Quarantine, LotStatus.Released):
            case (LotStatus.Quarantine, LotStatus.Blocked):
            case (LotStatus.Quarantine, LotStatus.Rejected):
            case (LotStatus.Released, LotStatus.Blocked):
            case (LotStatus.Released, LotStatus.Expired):
            case (LotStatus.Released, LotStatus.Rejected):
            case (LotStatus.Blocked, LotStatus.Released):
            case (LotStatus.Blocked, LotStatus.Rejected):
            case (LotStatus.Expired, LotStatus.Rejected):
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Marks a released lot whose expiry date has passed as Expired (run by the inventory housekeeping).
    /// Returns false when nothing changed.
    /// </summary>
    public bool ExpireIfDue(DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        if (Status != LotStatus.Released)
        {
            return false;
        }
        if (ExpiresOn is not { } expiryDate || expiryDate >= today)
        {
            return false;
        }
        Status = LotStatus.Expired;
        StatusReason = $"Expiry date {expiryDate:yyyy-MM-dd} passed";
        StatusChangedAtUtc = now;
        StatusChangedBy = "system";
        return true;
    }

    /// <summary>Changes the expiry date (for example after a retest). An expired lot must be retested and re-received instead.</summary>
    public void ChangeExpiryDate(DateOnly? expiresOn, string? reason, DateTimeOffset now, string actor)
    {
        if (Status is LotStatus.Rejected or LotStatus.Expired)
        {
            throw new DomainException($"Lot {LotNumber} is {Status}; its expiry date cannot be changed.");
        }
        if (ManufacturedOn is not null && expiresOn is not null && expiresOn < ManufacturedOn)
        {
            throw new DomainException("The expiry date cannot be before the manufacturing date.");
        }
        var checkedReason = Guard.Required(reason, "Reason", 500);
        ExpiresOn = expiresOn;
        StatusReason = checkedReason;
        StatusChangedAtUtc = now;
        StatusChangedBy = actor;
    }
}
