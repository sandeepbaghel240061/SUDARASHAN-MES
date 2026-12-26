using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace MES.Warehouse;

/// <summary>
/// Goods issue for shipments and scrap of finished serial numbers, posted through the same ledger as every other
/// stock movement (movement types GoodsIssue and Scrap). A serial number must be in stock to leave it.
/// </summary>
internal sealed class FinishedGoodsStock(
    InventoryData data,
    StockLedger ledger,
    IAccessGuard guard,
    IAuditTrail audit,
    MES.Shared.Time.IClock clock) : IFinishedGoodsStock
{
    public bool PostsStock => true;

    public async Task ShipSerialAsync(string serialNumber, string shipmentNumber, CancellationToken cancellationToken = default)
    {
        var serialUnit = await FindSerialUnitAsync(serialNumber, cancellationToken)
            ?? throw new ValidationFailedException("serialNumber", $"Serial number {serialNumber} is not in stock, so it cannot be shipped.");
        if (serialUnit.Status != SerialStatus.InStock)
        {
            throw new ConflictException($"Serial number {serialUnit.SerialNumber} is {serialUnit.Status} and cannot be shipped.");
        }
        var locationId = serialUnit.StorageLocationId
            ?? throw new ConflictException($"Serial number {serialUnit.SerialNumber} has no storage location.");
        var material = await data.MaterialAsync(serialUnit.MaterialId, cancellationToken);
        await ledger.TakeAsync(
            new MovementData(MovementType.GoodsIssue, material.Id, serialUnit.LotId, serialUnit.Id, locationId, null, 1, material.BaseUomId,
                Reason: $"Shipment {shipmentNumber}", Reference: shipmentNumber),
            guard.ActorName,
            cancellationToken);
        serialUnit.Ship($"Shipment {shipmentNumber}", clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(SerialUnit), serialUnit.Id.ToString(), $"Serial number {serialUnit.SerialNumber} issued to shipment {shipmentNumber}");
    }

    public async Task ShipQuantityAsync(string materialCode, decimal quantity, string shipmentNumber, CancellationToken cancellationToken = default)
    {
        var code = (materialCode ?? string.Empty).Trim().ToUpperInvariant();
        var material = await data.Db.Materials.FirstOrDefaultAsync(existing => existing.Code == code, cancellationToken)
            ?? throw new ValidationFailedException("materialCode", $"Material {code} does not exist.");
        var balances = await data.Db.StockBalances
            .Where(balance => balance.MaterialId == material.Id && balance.Quantity > 0)
            .OrderByDescending(balance => balance.Quantity)
            .ToListAsync(cancellationToken);
        var available = balances.Sum(balance => balance.Quantity);
        if (available < quantity)
        {
            throw new ConflictException($"Only {available:0.######} of {code} is in stock; {quantity:0.######} cannot be shipped.");
        }
        var stillToTake = quantity;
        foreach (var balance in balances)
        {
            if (stillToTake <= 0)
            {
                break;
            }
            var quantityFromThisBalance = Math.Min(balance.Quantity, stillToTake);
            await ledger.TakeAsync(
                new MovementData(MovementType.GoodsIssue, material.Id, balance.LotId, null, balance.StorageLocationId, null, quantityFromThisBalance, material.BaseUomId,
                    Reason: $"Shipment {shipmentNumber}", Reference: shipmentNumber),
                guard.ActorName,
                cancellationToken);
            stillToTake -= quantityFromThisBalance;
        }
        audit.Record(AuditAction.BusinessEvent, "Material", material.Id.ToString(), $"{quantity:0.######} of {code} issued to shipment {shipmentNumber}");
    }

    public async Task<bool> ScrapSerialIfInStockAsync(string serialNumber, string reason, string reference, CancellationToken cancellationToken = default)
    {
        var serialUnit = await FindSerialUnitAsync(serialNumber, cancellationToken);
        if (serialUnit is null || serialUnit.Status is not (SerialStatus.InStock or SerialStatus.Blocked) || serialUnit.StorageLocationId is not { } locationId)
        {
            return false;
        }
        var material = await data.MaterialAsync(serialUnit.MaterialId, cancellationToken);
        await ledger.TakeAsync(
            new MovementData(MovementType.Scrap, material.Id, serialUnit.LotId, serialUnit.Id, locationId, null, 1, material.BaseUomId,
                Reason: reason, Reference: reference),
            guard.ActorName,
            cancellationToken);
        serialUnit.Scrap(reason, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(SerialUnit), serialUnit.Id.ToString(), $"Serial number {serialUnit.SerialNumber} scrapped from stock ({reason})");
        return true;
    }

    private async Task<SerialUnit?> FindSerialUnitAsync(string serialNumber, CancellationToken cancellationToken)
    {
        var number = (serialNumber ?? string.Empty).Trim().ToUpperInvariant();
        return await data.Db.SerialUnits.FirstOrDefaultAsync(existing => existing.SerialNumber == number, cancellationToken);
    }
}
