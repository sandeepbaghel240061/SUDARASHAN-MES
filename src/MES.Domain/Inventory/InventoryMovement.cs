using MES.Domain.Common;

namespace MES.Domain.Inventory;

/// <summary>The values of one stock movement.</summary>
public sealed record MovementData(
    MovementType Type,
    Guid MaterialId,
    Guid? LotId,
    Guid? SerialUnitId,
    Guid? FromLocationId,
    Guid? ToLocationId,
    decimal Quantity,
    Guid UomId,
    Guid? ProductionOrderId = null,
    Guid? OrderComponentId = null,
    int? OperationNumber = null,
    string? Reason = null,
    string? Reference = null);

/// <summary>
/// One line of the inventory ledger. Movements are written once and never changed or deleted; a wrong movement is
/// corrected by another movement (a return, a transfer back or a stock adjustment). The ledger is high volume:
/// movements older than the live retention period are moved to the historical database (ODS).
/// <para>Quantities are positive and in the material's base unit. The type says which way the stock went.</para>
/// </summary>
public class InventoryMovement : Entity, ITenantScoped
{
    private InventoryMovement() { }

    public InventoryMovement(MovementData movementData, Guid plantId, DateTimeOffset now, string actor)
    {
        Guard.Positive(movementData.Quantity, "Quantity");
        var needsSource = NeedsSourceLocation(movementData.Type);
        var needsTarget = NeedsTargetLocation(movementData.Type);
        if (needsSource && movementData.FromLocationId is null)
        {
            throw new DomainException($"A {movementData.Type} movement needs a source location.");
        }
        if (needsTarget && movementData.ToLocationId is null)
        {
            throw new DomainException($"A {movementData.Type} movement needs a target location.");
        }
        if (movementData.Type == MovementType.Transfer && movementData.FromLocationId == movementData.ToLocationId)
        {
            throw new DomainException("Source and target location of a transfer must be different.");
        }
        var isOrderMovement = movementData.Type is MovementType.IssueToOrder
            or MovementType.ReturnFromOrder
            or MovementType.Backflush
            or MovementType.BackflushReversal
            or MovementType.ProductionReceipt;
        if (isOrderMovement && movementData.ProductionOrderId is null)
        {
            throw new DomainException($"A {movementData.Type} movement needs a production order.");
        }
        Type = movementData.Type;
        PlantId = plantId;
        MaterialId = movementData.MaterialId;
        LotId = movementData.LotId;
        SerialUnitId = movementData.SerialUnitId;
        FromLocationId = needsSource ? movementData.FromLocationId : null;
        ToLocationId = needsTarget ? movementData.ToLocationId : null;
        Quantity = movementData.Quantity;
        UomId = movementData.UomId;
        ProductionOrderId = movementData.ProductionOrderId;
        OrderComponentId = movementData.OrderComponentId;
        OperationNumber = movementData.OperationNumber;
        Reason = Guard.Optional(movementData.Reason, "Reason", 500);
        Reference = Guard.Optional(movementData.Reference, "Reference", 100);
        PostedAtUtc = now;
        PostedBy = actor;
    }

    public Guid TenantId { get; set; }
    public MovementType Type { get; private set; }
    public Guid PlantId { get; private set; }
    public Guid MaterialId { get; private set; }
    public Guid? LotId { get; private set; }
    public Guid? SerialUnitId { get; private set; }
    public Guid? FromLocationId { get; private set; }
    public Guid? ToLocationId { get; private set; }
    public decimal Quantity { get; private set; }
    public Guid UomId { get; private set; }
    public Guid? ProductionOrderId { get; private set; }
    public Guid? OrderComponentId { get; private set; }
    public int? OperationNumber { get; private set; }
    public string? Reason { get; private set; }
    /// <summary>Delivery note, count document or other external reference.</summary>
    public string? Reference { get; private set; }
    public DateTimeOffset PostedAtUtc { get; private set; }
    public string PostedBy { get; private set; } = default!;

    /// <summary>Movement types that take stock out of a location.</summary>
    public static bool NeedsSourceLocation(MovementType type)
    {
        return type is MovementType.Transfer
            or MovementType.IssueToOrder
            or MovementType.Backflush
            or MovementType.Scrap
            or MovementType.AdjustmentOut
            or MovementType.IssueToMaintenance
            or MovementType.IssueToBatch
            or MovementType.GoodsIssue;
    }

    /// <summary>Movement types that put stock into a location.</summary>
    public static bool NeedsTargetLocation(MovementType type)
    {
        return type is MovementType.GoodsReceipt
            or MovementType.Transfer
            or MovementType.ReturnFromOrder
            or MovementType.BackflushReversal
            or MovementType.ProductionReceipt
            or MovementType.AdjustmentIn;
    }
}
