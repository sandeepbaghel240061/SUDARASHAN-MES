using MES.Domain.Common;

namespace MES.Domain.Shipping;

public enum PackUnitKind
{
    Carton = 1,
    Pallet = 2,
    Container = 3,
}

public enum PackUnitStatus
{
    /// <summary>Being packed; contents can be added and removed.</summary>
    Open = 1,

    /// <summary>Closed and sealed; it can be put on a pallet or on a shipment.</summary>
    Closed = 2,

    Shipped = 3,
    Cancelled = 4,
}

/// <summary>
/// A handling unit: a carton, pallet or container. It holds serial-numbered units, a plain quantity of a
/// material, or other (closed) handling units, so that a pallet knows its cartons and every carton its serial numbers.
/// </summary>
public class PackUnit : TenantEntity
{
    private readonly List<PackedSerial> serials = [];

    private PackUnit() { }

    public PackUnit(string number, PackUnitKind kind, string? note)
    {
        Number = Guard.Code(number, "Handling unit number");
        Kind = kind;
        Note = Guard.Optional(note, "Note", 500);
        Status = PackUnitStatus.Open;
    }

    public string Number { get; private set; } = default!;
    public PackUnitKind Kind { get; private set; }
    public PackUnitStatus Status { get; private set; }
    public string? Note { get; private set; }

    /// <summary>The pallet or container this unit is packed into.</summary>
    public Guid? ParentId { get; private set; }

    /// <summary>The shipment this unit leaves with (set on the top-level unit only).</summary>
    public Guid? ShipmentId { get; private set; }

    /// <summary>Plain (not serial-numbered) quantity of a material in this unit.</summary>
    public Guid? MaterialId { get; private set; }
    public string? MaterialCode { get; private set; }
    public decimal Quantity { get; private set; }

    public DateTimeOffset? ClosedAtUtc { get; private set; }

    public IReadOnlyList<PackedSerial> Serials => serials;

    public bool IsOpen => Status == PackUnitStatus.Open;

    public void AddSerial(Guid serialUnitId, string serialNumber, string materialCode)
    {
        RequireOpen();
        if (serials.Any(existing => existing.SerialUnitId == serialUnitId))
        {
            throw new DomainException($"Serial number {serialNumber} is already in {Number}.");
        }
        serials.Add(new PackedSerial(Id, serialUnitId, serialNumber, materialCode));
    }

    public PackedSerial RemoveSerial(string serialNumber)
    {
        RequireOpen();
        var packed = serials.FirstOrDefault(existing => existing.SerialNumber == serialNumber)
            ?? throw new DomainException($"Serial number {serialNumber} is not in {Number}.");
        serials.Remove(packed);
        return packed;
    }

    public void AddQuantity(Guid materialId, string materialCode, decimal quantity)
    {
        RequireOpen();
        if (quantity <= 0 || quantity > 1_000_000)
        {
            throw new DomainException("The quantity must be more than 0 and at most 1,000,000.");
        }
        if (MaterialId is not null && MaterialId != materialId)
        {
            throw new DomainException($"{Number} holds {MaterialCode}; one handling unit holds one material as plain quantity.");
        }
        MaterialId = materialId;
        MaterialCode = materialCode;
        Quantity += quantity;
    }

    public void Close(bool hasChildUnits, DateTimeOffset now)
    {
        RequireOpen();
        if (serials.Count == 0 && Quantity == 0 && !hasChildUnits)
        {
            throw new DomainException($"{Number} is empty and cannot be closed.");
        }
        Status = PackUnitStatus.Closed;
        ClosedAtUtc = now;
    }

    public void Reopen()
    {
        if (Status != PackUnitStatus.Closed || ParentId is not null || ShipmentId is not null)
        {
            throw new DomainException($"{Number} can only be reopened while it is closed and not on a pallet or shipment.");
        }
        Status = PackUnitStatus.Open;
        ClosedAtUtc = null;
    }

    public void PackInto(Guid parentId)
    {
        if (Status != PackUnitStatus.Closed || ParentId is not null || ShipmentId is not null)
        {
            throw new DomainException($"{Number} must be closed and free to be packed into another unit.");
        }
        ParentId = parentId;
    }

    public void Unpack()
    {
        if (ParentId is null || Status != PackUnitStatus.Closed)
        {
            throw new DomainException($"{Number} is not packed into another unit.");
        }
        ParentId = null;
    }

    public void AssignToShipment(Guid shipmentId)
    {
        if (Status != PackUnitStatus.Closed || ParentId is not null || ShipmentId is not null)
        {
            throw new DomainException($"{Number} must be closed, not on a pallet and not on another shipment.");
        }
        ShipmentId = shipmentId;
    }

    public void RemoveFromShipment()
    {
        if (Status != PackUnitStatus.Closed || ShipmentId is null)
        {
            throw new DomainException($"{Number} is not on an open shipment.");
        }
        ShipmentId = null;
    }

    public void MarkShipped()
    {
        if (Status != PackUnitStatus.Closed)
        {
            throw new DomainException($"{Number} is {Status}; only closed units can be shipped.");
        }
        Status = PackUnitStatus.Shipped;
    }

    public void MarkChildShipped()
    {
        Status = PackUnitStatus.Shipped;
    }

    public void Cancel()
    {
        if (Status is PackUnitStatus.Shipped or PackUnitStatus.Cancelled || ParentId is not null || ShipmentId is not null)
        {
            throw new DomainException($"{Number} cannot be cancelled (it is {Status}, or is on a pallet or shipment).");
        }
        serials.Clear();
        Status = PackUnitStatus.Cancelled;
    }

    private void RequireOpen()
    {
        if (!IsOpen)
        {
            throw new DomainException($"{Number} is {Status}; reopen it to change its contents.");
        }
    }
}

/// <summary>One serial-numbered unit inside a handling unit.</summary>
public class PackedSerial : AuditableEntity
{
    private PackedSerial() { }

    internal PackedSerial(Guid packUnitId, Guid serialUnitId, string serialNumber, string materialCode)
    {
        PackUnitId = packUnitId;
        SerialUnitId = serialUnitId;
        SerialNumber = serialNumber;
        MaterialCode = materialCode;
    }

    public Guid PackUnitId { get; private set; }
    public Guid SerialUnitId { get; private set; }
    public string SerialNumber { get; private set; } = default!;
    public string MaterialCode { get; private set; } = default!;
}

public enum ShipmentStatus
{
    Planned = 1,
    Shipped = 2,
    Cancelled = 3,
}

/// <summary>A delivery: closed handling units that leave together to one customer with one carrier.</summary>
public class Shipment : TenantEntity
{
    private Shipment() { }

    public Shipment(string number, Guid? customerId, string? customerCode, string? carrier, string? reference)
    {
        Number = Guard.Code(number, "Shipment number");
        CustomerId = customerId;
        CustomerCode = customerCode;
        Carrier = Guard.Optional(carrier, "Carrier", 100);
        Reference = Guard.Optional(reference, "Reference", 100);
        Status = ShipmentStatus.Planned;
    }

    public string Number { get; private set; } = default!;
    public ShipmentStatus Status { get; private set; }
    public Guid? CustomerId { get; private set; }
    public string? CustomerCode { get; private set; }
    public string? Carrier { get; private set; }
    public string? Reference { get; private set; }
    public string? TrackingNumber { get; private set; }
    public DateTimeOffset? ShippedAtUtc { get; private set; }
    public string? ShippedBy { get; private set; }

    public bool IsPlanned => Status == ShipmentStatus.Planned;

    public void Ship(string? trackingNumber, string shippedBy, DateTimeOffset now, int unitCount)
    {
        if (!IsPlanned)
        {
            throw new DomainException($"Shipment {Number} is {Status}.");
        }
        if (unitCount == 0)
        {
            throw new DomainException($"Shipment {Number} has no handling units.");
        }
        TrackingNumber = Guard.Optional(trackingNumber, "Tracking number", 100);
        ShippedBy = shippedBy;
        ShippedAtUtc = now;
        Status = ShipmentStatus.Shipped;
    }

    public void Cancel()
    {
        if (!IsPlanned)
        {
            throw new DomainException($"Shipment {Number} is {Status} and cannot be cancelled.");
        }
        Status = ShipmentStatus.Cancelled;
    }
}
