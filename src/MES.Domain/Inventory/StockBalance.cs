using MES.Domain.Common;

namespace MES.Domain.Inventory;

/// <summary>
/// Quantity on hand of one material (and lot, when the material is lot-controlled) in one storage location, in the
/// material's base unit. Balances change only through movements of the inventory ledger and never go negative.
/// The plant and warehouse are stored with the balance so stock can be listed per plant without joins.
/// </summary>
public class StockBalance : Entity, ITenantScoped, IVersioned
{
    private StockBalance() { }

    public StockBalance(Guid materialId, Guid? lotId, Guid storageLocationId, Guid warehouseId, Guid plantId)
    {
        MaterialId = materialId;
        LotId = lotId;
        StorageLocationId = storageLocationId;
        WarehouseId = warehouseId;
        PlantId = plantId;
    }

    public Guid TenantId { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public Guid MaterialId { get; private set; }
    public Guid? LotId { get; private set; }
    public Guid StorageLocationId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid PlantId { get; private set; }
    public decimal Quantity { get; private set; }
    public DateTimeOffset? LastMovementAtUtc { get; private set; }

    public void Add(decimal quantity, DateTimeOffset now)
    {
        Guard.Positive(quantity, "Quantity");
        Quantity = Quantity + quantity;
        LastMovementAtUtc = now;
    }

    public void Remove(decimal quantity, DateTimeOffset now)
    {
        Guard.Positive(quantity, "Quantity");
        if (quantity > Quantity)
        {
            throw new DomainException(
                $"Only {Quantity:0.######} is in stock at this location; {quantity:0.######} cannot be taken.");
        }
        Quantity = Quantity - quantity;
        LastMovementAtUtc = now;
    }
}
