using MES.Application.Abstractions;
using MES.Domain.Audit;
using MES.Domain.Inventory;

namespace MES.Warehouse;

/// <summary>Posts spare parts used on maintenance work orders as stock issues (movement type IssueToMaintenance).</summary>
internal sealed class SparePartStock(
    InventoryData data,
    StockLedger ledger,
    IAccessGuard guard,
    IAuditTrail audit) : ISparePartStock
{
    public bool PostsStock => true;

    public async Task IssueAsync(SparePartIssue issue, CancellationToken cancellationToken = default)
    {
        var material = await data.MaterialAsync(issue.MaterialId, cancellationToken);
        var movementData = new MovementData(
            MovementType.IssueToMaintenance,
            material.Id,
            issue.LotId,
            null,
            issue.StorageLocationId,
            null,
            issue.Quantity,
            material.BaseUomId,
            Reason: $"Maintenance work order {issue.WorkOrderNumber}",
            Reference: issue.WorkOrderNumber);
        var movement = await ledger.TakeAsync(movementData, guard.ActorName, cancellationToken);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(StockBalance),
            movement.Id.ToString(),
            $"Issued {issue.Quantity:0.######} of {material.Code} to maintenance work order {issue.WorkOrderNumber}");
    }
}
