using MES.Application.Common;
using MES.Domain.Inventory;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Warehouse;

/// <summary>
/// Posts stock movements for one unit of work: it changes the stock balances, writes the ledger lines and keeps the
/// genealogy links of production orders. Nothing is saved here; the calling service saves everything (stock, ledger,
/// genealogy and the production order) in one transaction.
/// </summary>
internal sealed class StockLedger(InventoryData data, IClock clock)
{
    private readonly Dictionary<(Guid MaterialId, Guid? LotId, Guid LocationId), StockBalance> _balances = [];
    private readonly Dictionary<(Guid OrderId, Guid ComponentId, Guid? LotId, Guid? SerialUnitId), GenealogyLink> _links = [];

    /// <summary>Puts stock into the movement's target location (receipts, returns, positive adjustments).</summary>
    public async Task<InventoryMovement> PutAsync(MovementData movementData, string actor, CancellationToken cancellationToken)
    {
        var targetLocationId = movementData.ToLocationId
            ?? throw new ValidationFailedException("storageLocationId", "Choose a target storage location.");
        var targetLocation = await data.LocationAsync(targetLocationId, cancellationToken);
        EnsureCanReceive(targetLocation);
        var now = clock.UtcNow;
        var balance = await BalanceAsync(
            movementData.MaterialId,
            movementData.LotId,
            targetLocation,
            createWhenMissing: true,
            cancellationToken);
        balance!.Add(movementData.Quantity, now);
        return AddMovement(movementData, targetLocation.PlantId, now, actor);
    }

    /// <summary>
    /// Takes stock out of the movement's source location (issues, backflush, scrap, negative adjustments).
    /// Issues to production also need an unblocked location.
    /// </summary>
    public async Task<InventoryMovement> TakeAsync(MovementData movementData, string actor, CancellationToken cancellationToken)
    {
        var sourceLocationId = movementData.FromLocationId
            ?? throw new ValidationFailedException("storageLocationId", "Choose a source storage location.");
        var sourceLocation = await data.LocationAsync(sourceLocationId, cancellationToken);
        var isIssueToProduction = movementData.Type is MovementType.IssueToOrder or MovementType.Backflush;
        if (isIssueToProduction && sourceLocation.IsBlocked)
        {
            throw new ValidationFailedException(
                "storageLocationId",
                $"Storage location {sourceLocation.Code} is blocked; material cannot be issued from it.");
        }
        var now = clock.UtcNow;
        var balance = await BalanceAsync(
            movementData.MaterialId,
            movementData.LotId,
            sourceLocation,
            createWhenMissing: false,
            cancellationToken);
        if (balance is null)
        {
            throw new ValidationFailedException(
                "quantity",
                $"There is no stock of this material{(movementData.LotId is null ? "" : " and lot")} in location {sourceLocation.Code}.");
        }
        balance.Remove(movementData.Quantity, now);
        return AddMovement(movementData, sourceLocation.PlantId, now, actor);
    }

    /// <summary>Moves stock from one location to another within the same plant.</summary>
    public async Task<InventoryMovement> TransferAsync(
        MovementData movementData,
        string actor,
        CancellationToken cancellationToken)
    {
        var sourceLocation = await data.LocationAsync(movementData.FromLocationId!.Value, cancellationToken);
        var targetLocation = await data.LocationAsync(movementData.ToLocationId!.Value, cancellationToken);
        if (sourceLocation.PlantId != targetLocation.PlantId)
        {
            throw new ValidationFailedException(
                "toLocationId",
                "Stock can only be transferred between locations of the same plant.");
        }
        EnsureCanReceive(targetLocation);
        var now = clock.UtcNow;
        var sourceBalance = await BalanceAsync(
            movementData.MaterialId,
            movementData.LotId,
            sourceLocation,
            createWhenMissing: false,
            cancellationToken);
        if (sourceBalance is null)
        {
            throw new ValidationFailedException(
                "quantity",
                $"There is no stock of this material{(movementData.LotId is null ? "" : " and lot")} in location {sourceLocation.Code}.");
        }
        sourceBalance.Remove(movementData.Quantity, now);
        var targetBalance = await BalanceAsync(
            movementData.MaterialId,
            movementData.LotId,
            targetLocation,
            createWhenMissing: true,
            cancellationToken);
        targetBalance!.Add(movementData.Quantity, now);
        return AddMovement(movementData, sourceLocation.PlantId, now, actor);
    }

    /// <summary>The current balance of a material and lot in a location (0 when there is none).</summary>
    public async Task<decimal> QuantityAsync(
        Guid materialId,
        Guid? lotId,
        Guid storageLocationId,
        CancellationToken cancellationToken)
    {
        var location = await data.LocationAsync(storageLocationId, cancellationToken);
        var balance = await BalanceAsync(materialId, lotId, location, createWhenMissing: false, cancellationToken);
        return balance?.Quantity ?? 0;
    }

    /// <summary>Adds (positive) or removes (negative) consumption of a lot or serial number on an order's genealogy.</summary>
    public async Task LinkConsumptionAsync(
        Guid productionOrderId,
        Guid orderComponentId,
        Guid materialId,
        Guid? lotId,
        Guid? serialUnitId,
        Guid baseUomId,
        decimal quantityChange,
        CancellationToken cancellationToken)
    {
        if (quantityChange == 0)
        {
            return;
        }
        var key = (productionOrderId, orderComponentId, lotId, serialUnitId);
        if (!_links.TryGetValue(key, out var link))
        {
            link = await data.Db.GenealogyLinks.FirstOrDefaultAsync(
                existingLink => existingLink.ProductionOrderId == productionOrderId
                    && existingLink.OrderComponentId == orderComponentId
                    && existingLink.LotId == lotId
                    && existingLink.SerialUnitId == serialUnitId,
                cancellationToken);
            if (link is null)
            {
                if (quantityChange < 0)
                {
                    throw new ValidationFailedException(
                        "lotId",
                        "This lot or serial number was not consumed by the order component, so it cannot be returned.");
                }
                link = new GenealogyLink(
                    productionOrderId,
                    orderComponentId,
                    materialId,
                    lotId,
                    serialUnitId,
                    baseUomId,
                    clock.UtcNow);
                data.Db.GenealogyLinks.Add(link);
            }
            _links[key] = link;
        }
        if (quantityChange > 0)
        {
            link.AddConsumption(quantityChange, clock.UtcNow);
        }
        else
        {
            link.RemoveConsumption(-quantityChange, clock.UtcNow);
        }
    }

    private static void EnsureCanReceive(LocationInfo location)
    {
        if (!location.IsActive || !location.WarehouseIsActive)
        {
            throw new ValidationFailedException(
                "storageLocationId",
                $"Storage location {location.Code} (warehouse {location.WarehouseCode}) is inactive.");
        }
        if (location.IsBlocked)
        {
            throw new ValidationFailedException(
                "storageLocationId",
                $"Storage location {location.Code} is blocked; stock cannot be put into it.");
        }
    }

    private InventoryMovement AddMovement(MovementData movementData, Guid plantId, DateTimeOffset now, string actor)
    {
        var movement = new InventoryMovement(movementData, plantId, now, actor);
        data.Db.InventoryMovements.Add(movement);
        return movement;
    }

    private async Task<StockBalance?> BalanceAsync(
        Guid materialId,
        Guid? lotId,
        LocationInfo location,
        bool createWhenMissing,
        CancellationToken cancellationToken)
    {
        var key = (materialId, lotId, location.Id);
        if (_balances.TryGetValue(key, out var cachedBalance))
        {
            return cachedBalance;
        }
        var balance = await data.Db.StockBalances.FirstOrDefaultAsync(
            existingBalance => existingBalance.MaterialId == materialId
                && existingBalance.LotId == lotId
                && existingBalance.StorageLocationId == location.Id,
            cancellationToken);
        if (balance is null)
        {
            if (!createWhenMissing)
            {
                return null;
            }
            balance = new StockBalance(materialId, lotId, location.Id, location.WarehouseId, location.PlantId);
            data.Db.StockBalances.Add(balance);
        }
        _balances[key] = balance;
        return balance;
    }
}
