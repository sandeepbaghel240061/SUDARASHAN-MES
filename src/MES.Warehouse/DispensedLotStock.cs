using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace MES.Warehouse;

/// <summary>
/// Takes material weighed into a recipe batch out of the stock of its lot (movement type IssueToBatch). The stock
/// is taken from the locations that hold the lot, the largest balance first. A weighing is refused when the lot
/// does not hold enough stock.
/// </summary>
internal sealed class DispensedLotStock(
    InventoryData data,
    StockLedger ledger,
    IAccessGuard guard,
    IAuditTrail audit) : IDispensedLotStock
{
    public bool PostsStock => true;

    public async Task ConsumeAsync(DispensedLotUse use, CancellationToken cancellationToken = default)
    {
        var lot = await data.Db.MaterialLots
            .FirstOrDefaultAsync(existing => existing.LotNumber == use.LotNumber, cancellationToken)
            ?? throw new ValidationFailedException("lotNumber", $"Lot {use.LotNumber} does not exist.");
        var balances = await data.Db.StockBalances
            .Where(balance => balance.LotId == lot.Id && balance.Quantity > 0)
            .OrderByDescending(balance => balance.Quantity)
            .ToListAsync(cancellationToken);
        var available = balances.Sum(balance => balance.Quantity);
        if (available < use.Quantity)
        {
            throw new ConflictException(
                $"Lot {use.LotNumber} holds {available:0.######} in stock; {use.Quantity:0.######} cannot be weighed out of it.");
        }

        var material = await data.MaterialAsync(lot.MaterialId, cancellationToken);
        var stillToTake = use.Quantity;
        foreach (var balance in balances)
        {
            if (stillToTake <= 0)
            {
                break;
            }
            var quantityFromThisBalance = Math.Min(balance.Quantity, stillToTake);
            var movementData = new MovementData(
                MovementType.IssueToBatch,
                lot.MaterialId,
                lot.Id,
                null,
                balance.StorageLocationId,
                null,
                quantityFromThisBalance,
                material.BaseUomId,
                Reason: $"Recipe batch {use.BatchNumber}",
                Reference: use.BatchNumber);
            var movement = await ledger.TakeAsync(movementData, guard.ActorName, cancellationToken);
            audit.Record(
                AuditAction.BusinessEvent,
                nameof(StockBalance),
                movement.Id.ToString(),
                $"Weighed {quantityFromThisBalance:0.######} of {use.MaterialCode} lot {use.LotNumber} into batch {use.BatchNumber}");
            stillToTake -= quantityFromThisBalance;
        }
    }
}
