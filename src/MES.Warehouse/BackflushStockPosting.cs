using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Engineering;
using MES.Domain.Inventory;
using MES.Domain.Organization;
using MES.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace MES.Warehouse;

/// <summary>
/// Posts the stock of backflushed components when production is reported (and puts it back when a report is
/// reversed), for plants whose backflush mode is <see cref="BackflushMode.PostStock"/>. Stock is taken from the
/// plant's line-side locations, earliest expiry first; a report is refused when line-side stock is short.
/// </summary>
internal sealed class BackflushStockPosting(
    InventoryData data,
    StockLedger ledger,
    IAccessGuard guard) : IOrderMaterialPosting
{
    private IApplicationDbContext Db => data.Db;

    public async Task PostBackflushAsync(
        ProductionOrder order,
        int operationNumber,
        IReadOnlyList<ComponentConsumptionChange> changes,
        CancellationToken cancellationToken = default)
    {
        var mode = await data.BackflushModeAsync(order.PlantId, cancellationToken);
        if (mode != BackflushMode.PostStock)
        {
            return;
        }
        var lineSideLocationIds = await LineSideLocationIdsAsync(order.PlantId, cancellationToken);
        var shortages = new List<string>();
        foreach (var change in changes)
        {
            var component = order.Components.First(orderComponent => orderComponent.Id == change.OrderComponentId);
            if (component.Category != BomItemCategory.Stock)
            {
                continue;
            }
            var material = await data.MaterialAsync(component.MaterialId, cancellationToken);
            if (material.IsSerialControlled)
            {
                throw new ValidationFailedException(
                    "materialId",
                    $"Component {material.Code} is serial-controlled and cannot be backflushed. Issue its serial numbers to the order instead.");
            }
            var baseQuantity = await data.ConvertAsync(
                Math.Abs(change.QuantityChange),
                component.UomId,
                material.BaseUomId,
                cancellationToken);
            if (baseQuantity == 0)
            {
                continue;
            }
            if (change.QuantityChange > 0)
            {
                var shortage = await TakeFromLineSideAsync(
                    order,
                    component,
                    material.Id,
                    material.Code,
                    material.BaseUomId,
                    baseQuantity,
                    operationNumber,
                    lineSideLocationIds,
                    cancellationToken);
                if (shortage is not null)
                {
                    shortages.Add(shortage);
                }
            }
            else
            {
                await PutBackToLineSideAsync(
                    order,
                    component,
                    material.Id,
                    material.BaseUomId,
                    baseQuantity,
                    operationNumber,
                    lineSideLocationIds,
                    cancellationToken);
            }
        }
        if (shortages.Count > 0)
        {
            throw new ValidationFailedException(
                "quantity",
                "Not enough usable line-side stock to backflush: " + string.Join("; ", shortages)
                + ". Move stock to a line-side location first.");
        }
    }

    /// <summary>Takes the quantity earliest expiry first. Returns a shortage message instead of posting when stock is short.</summary>
    private async Task<string?> TakeFromLineSideAsync(
        ProductionOrder order,
        OrderComponent component,
        Guid materialId,
        string materialCode,
        Guid baseUomId,
        decimal baseQuantity,
        int operationNumber,
        IReadOnlyCollection<Guid> lineSideLocationIds,
        CancellationToken cancellationToken)
    {
        var today = data.Today;
        var balances = await (from balance in Db.StockBalances
                              join lotJoin in Db.MaterialLots on balance.LotId equals lotJoin.Id into lots
                              from lot in lots.DefaultIfEmpty()
                              where balance.MaterialId == materialId
                                  && lineSideLocationIds.Contains(balance.StorageLocationId)
                                  && balance.Quantity > 0
                              select new
                              {
                                  balance.Id,
                                  balance.LotId,
                                  balance.StorageLocationId,
                                  balance.Quantity,
                                  LotStatus = lot == null ? (LotStatus?)null : lot.Status,
                                  ExpiresOn = lot == null ? null : lot.ExpiresOn,
                                  FirstReceivedAtUtc = lot == null ? (DateTimeOffset?)null : lot.CreatedFirstAtUtc,
                              })
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var candidates = new List<PickCandidate>();
        var locationOfBalance = new Dictionary<Guid, Guid>();
        foreach (var balance in balances)
        {
            var isUsable = balance.LotId is null
                || (balance.LotStatus == LotStatus.Released && (balance.ExpiresOn is null || balance.ExpiresOn >= today));
            if (!isUsable)
            {
                continue;
            }
            candidates.Add(new PickCandidate(
                balance.Id,
                balance.LotId,
                balance.Quantity,
                balance.ExpiresOn,
                balance.FirstReceivedAtUtc ?? DateTimeOffset.MinValue));
            locationOfBalance[balance.Id] = balance.StorageLocationId;
        }
        var pickResult = StockPicking.FirstExpiryFirstOut(candidates, baseQuantity);
        if (!pickResult.IsComplete)
        {
            return $"{materialCode} needs {baseQuantity:0.######}, line-side has {baseQuantity - pickResult.ShortQuantity:0.######}";
        }
        foreach (var pick in pickResult.Picks)
        {
            await ledger.TakeAsync(
                new MovementData(
                    MovementType.Backflush,
                    materialId,
                    pick.LotId,
                    null,
                    locationOfBalance[pick.BalanceId],
                    null,
                    pick.Quantity,
                    baseUomId,
                    ProductionOrderId: order.Id,
                    OrderComponentId: component.Id,
                    OperationNumber: operationNumber,
                    Reference: order.Number),
                guard.ActorName,
                cancellationToken);
            await ledger.LinkConsumptionAsync(
                order.Id,
                component.Id,
                materialId,
                pick.LotId,
                null,
                baseUomId,
                pick.Quantity,
                cancellationToken);
        }
        return null;
    }

    /// <summary>Puts reversed consumption back, most recently consumed lots first, into the first line-side location.</summary>
    private async Task PutBackToLineSideAsync(
        ProductionOrder order,
        OrderComponent component,
        Guid materialId,
        Guid baseUomId,
        decimal baseQuantity,
        int operationNumber,
        IReadOnlyList<Guid> lineSideLocationIds,
        CancellationToken cancellationToken)
    {
        var links = await Db.GenealogyLinks
            .AsNoTracking()
            .Where(link => link.ProductionOrderId == order.Id
                && link.OrderComponentId == component.Id
                && link.SerialUnitId == null
                && link.Quantity > 0)
            .OrderByDescending(link => link.LastLinkedAtUtc)
            .ToListAsync(cancellationToken);
        var targetLocationId = lineSideLocationIds[0];
        var remainingQuantity = baseQuantity;
        foreach (var link in links)
        {
            if (remainingQuantity == 0)
            {
                break;
            }
            var quantityToReturn = Math.Min(link.Quantity, remainingQuantity);
            await ledger.LinkConsumptionAsync(
                order.Id,
                component.Id,
                materialId,
                link.LotId,
                null,
                baseUomId,
                -quantityToReturn,
                cancellationToken);
            await ledger.PutAsync(
                new MovementData(
                    MovementType.BackflushReversal,
                    materialId,
                    link.LotId,
                    null,
                    null,
                    targetLocationId,
                    quantityToReturn,
                    baseUomId,
                    ProductionOrderId: order.Id,
                    OrderComponentId: component.Id,
                    OperationNumber: operationNumber,
                    Reason: "Production report reversed",
                    Reference: order.Number),
                guard.ActorName,
                cancellationToken);
            remainingQuantity = remainingQuantity - quantityToReturn;
        }
        // Consumption that was recorded before stock posting was switched on has no stock to put back.
    }

    private async Task<List<Guid>> LineSideLocationIdsAsync(Guid plantId, CancellationToken cancellationToken)
    {
        var locationIds = await (from location in Db.StorageLocations.AsNoTracking()
                                 join warehouse in Db.Warehouses.AsNoTracking() on location.WarehouseId equals warehouse.Id
                                 where warehouse.PlantId == plantId
                                     && warehouse.IsActive
                                     && location.IsActive
                                     && !location.IsBlocked
                                     && location.Type == StorageLocationType.LineSide
                                 orderby warehouse.Code, location.Code
                                 select location.Id)
            .ToListAsync(cancellationToken);
        if (locationIds.Count == 0)
        {
            throw new ValidationFailedException(
                "storageLocationId",
                "Backflush posts stock in this plant, but the plant has no active line-side storage location. Create one (type Line side) under Organization.");
        }
        return locationIds;
    }
}
