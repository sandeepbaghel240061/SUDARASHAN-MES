using MES.Domain.Common;

namespace MES.Domain.Inventory;

/// <summary>
/// Genealogy record: a material (lot or serial number) that went into a production order, with the net quantity
/// (issues and backflushes minus returns and reversals). Together with the lots and serial numbers the order
/// produced, these links form the genealogy graph that backward and forward traces follow.
/// <para>
/// There is one link per order, material, lot and serial number, so the table stays small and stays in the live
/// database (PDS) for fast recall queries even after the stock movements have moved to the historical database.
/// </para>
/// </summary>
public class GenealogyLink : Entity, ITenantScoped
{
    private GenealogyLink() { }

    public GenealogyLink(
        Guid productionOrderId,
        Guid orderComponentId,
        Guid materialId,
        Guid? lotId,
        Guid? serialUnitId,
        Guid uomId,
        DateTimeOffset now)
    {
        if (productionOrderId == Guid.Empty)
        {
            throw new DomainException("A genealogy link needs a production order.");
        }
        ProductionOrderId = productionOrderId;
        OrderComponentId = orderComponentId;
        MaterialId = materialId;
        LotId = lotId;
        SerialUnitId = serialUnitId;
        UomId = uomId;
        FirstLinkedAtUtc = now;
        LastLinkedAtUtc = now;
    }

    public Guid TenantId { get; set; }
    public Guid ProductionOrderId { get; private set; }
    public Guid OrderComponentId { get; private set; }
    public Guid MaterialId { get; private set; }
    public Guid? LotId { get; private set; }
    public Guid? SerialUnitId { get; private set; }
    /// <summary>Net quantity consumed, in the material's base unit.</summary>
    public decimal Quantity { get; private set; }
    public Guid UomId { get; private set; }
    public DateTimeOffset FirstLinkedAtUtc { get; private set; }
    public DateTimeOffset LastLinkedAtUtc { get; private set; }

    public void AddConsumption(decimal quantity, DateTimeOffset now)
    {
        Guard.Positive(quantity, "Quantity");
        Quantity = Quantity + quantity;
        LastLinkedAtUtc = now;
    }

    public void RemoveConsumption(decimal quantity, DateTimeOffset now)
    {
        Guard.Positive(quantity, "Quantity");
        if (quantity > Quantity)
        {
            throw new DomainException(
                $"Only {Quantity:0.######} of this lot was consumed by the order; {quantity:0.######} cannot be returned.");
        }
        Quantity = Quantity - quantity;
        LastLinkedAtUtc = now;
    }
}
