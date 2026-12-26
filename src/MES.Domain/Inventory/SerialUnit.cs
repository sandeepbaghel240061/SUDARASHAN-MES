using MES.Domain.Common;

namespace MES.Domain.Inventory;

/// <summary>
/// One individually identified unit of a serial-controlled material (a serial number). It knows where it is
/// (storage location or the production order it was built into), which lot it belongs to, and which order made it.
/// Serial numbers are unique per material.
/// </summary>
public class SerialUnit : TenantEntity
{
    private SerialUnit() { }

    public SerialUnit(
        string serialNumber,
        Guid materialId,
        Guid? lotId,
        Guid storageLocationId,
        Guid? producedByOrderId,
        DateTimeOffset now)
    {
        SerialNumber = Guard.Code(serialNumber, "Serial number");
        if (materialId == Guid.Empty)
        {
            throw new DomainException("A serial number needs a material.");
        }
        MaterialId = materialId;
        LotId = lotId;
        StorageLocationId = storageLocationId;
        ProducedByOrderId = producedByOrderId;
        Status = SerialStatus.InStock;
        LastMovedAtUtc = now;
    }

    public string SerialNumber { get; private set; } = default!;
    public Guid MaterialId { get; private set; }
    public Guid? LotId { get; private set; }
    public SerialStatus Status { get; private set; }
    /// <summary>The location while the unit is in stock or blocked; empty once it is consumed or scrapped.</summary>
    public Guid? StorageLocationId { get; private set; }
    /// <summary>The production order that made this unit, if it was produced here.</summary>
    public Guid? ProducedByOrderId { get; private set; }
    /// <summary>The production order the unit was issued to (built into), while it is consumed.</summary>
    public Guid? ConsumedByOrderId { get; private set; }
    public string? StatusReason { get; private set; }
    public DateTimeOffset LastMovedAtUtc { get; private set; }

    public void MoveTo(Guid storageLocationId, DateTimeOffset now)
    {
        if (Status is not (SerialStatus.InStock or SerialStatus.Blocked))
        {
            throw new DomainException($"Serial number {SerialNumber} is {Status} and is not in stock.");
        }
        StorageLocationId = storageLocationId;
        LastMovedAtUtc = now;
    }

    public void IssueTo(Guid productionOrderId, DateTimeOffset now)
    {
        if (Status == SerialStatus.Blocked)
        {
            throw new DomainException($"Serial number {SerialNumber} is blocked: {StatusReason}");
        }
        if (Status != SerialStatus.InStock)
        {
            throw new DomainException($"Serial number {SerialNumber} is {Status} and cannot be issued.");
        }
        Status = SerialStatus.Consumed;
        ConsumedByOrderId = productionOrderId;
        StorageLocationId = null;
        LastMovedAtUtc = now;
    }

    public void ReturnFrom(Guid productionOrderId, Guid storageLocationId, DateTimeOffset now)
    {
        if (Status != SerialStatus.Consumed || ConsumedByOrderId != productionOrderId)
        {
            throw new DomainException($"Serial number {SerialNumber} was not issued to this order.");
        }
        Status = SerialStatus.InStock;
        ConsumedByOrderId = null;
        StorageLocationId = storageLocationId;
        LastMovedAtUtc = now;
    }

    /// <summary>The unit leaves stock on a shipment. Only a unit in stock can be shipped.</summary>
    public void Ship(string reference, DateTimeOffset now)
    {
        if (Status == SerialStatus.Blocked)
        {
            throw new DomainException($"Serial number {SerialNumber} is blocked: {StatusReason}");
        }
        if (Status != SerialStatus.InStock)
        {
            throw new DomainException($"Serial number {SerialNumber} is {Status} and cannot be shipped.");
        }
        Status = SerialStatus.Shipped;
        StatusReason = Guard.Optional(reference, "Reference", 500);
        StorageLocationId = null;
        LastMovedAtUtc = now;
    }

    public void Scrap(string? reason, DateTimeOffset now)
    {
        if (Status is not (SerialStatus.InStock or SerialStatus.Blocked))
        {
            throw new DomainException($"Serial number {SerialNumber} is {Status} and cannot be scrapped.");
        }
        Status = SerialStatus.Scrapped;
        StatusReason = Guard.Required(reason, "Scrap reason", 500);
        StorageLocationId = null;
        LastMovedAtUtc = now;
    }

    public void Block(string? reason)
    {
        if (Status != SerialStatus.InStock)
        {
            throw new DomainException($"Serial number {SerialNumber} is {Status}; only units in stock can be blocked.");
        }
        Status = SerialStatus.Blocked;
        StatusReason = Guard.Required(reason, "Reason", 500);
    }

    public void Unblock(string? reason)
    {
        if (Status != SerialStatus.Blocked)
        {
            throw new DomainException($"Serial number {SerialNumber} is not blocked.");
        }
        Status = SerialStatus.InStock;
        StatusReason = Guard.Required(reason, "Reason", 500);
    }
}
