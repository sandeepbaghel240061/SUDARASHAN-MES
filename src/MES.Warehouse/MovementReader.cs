using MES.Application.Abstractions;
using MES.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace MES.Warehouse;

/// <summary>
/// Reads stock movements from the live database (PDS) and, for movements older than what the live database keeps,
/// from the historical database (ODS), and turns them into display rows.
/// </summary>
internal sealed class MovementReader(
    InventoryData data,
    IInventoryHistoryArchive archive,
    ICurrentUser currentUser)
{
    private IApplicationDbContext Db => data.Db;

    public async Task<IReadOnlyList<MovementDto>> ReadAsync(MovementFilter filter, CancellationToken cancellationToken)
    {
        var maximumRows = Math.Clamp(filter.MaximumRows, 1, 2000);
        var liveMovements = Db.InventoryMovements.AsNoTracking();
        if (filter.MaterialId is { } materialId)
        {
            liveMovements = liveMovements.Where(movement => movement.MaterialId == materialId);
        }
        if (filter.LotId is { } lotId)
        {
            liveMovements = liveMovements.Where(movement => movement.LotId == lotId);
        }
        if (filter.SerialUnitId is { } serialUnitId)
        {
            liveMovements = liveMovements.Where(movement => movement.SerialUnitId == serialUnitId);
        }
        if (filter.StorageLocationId is { } storageLocationId)
        {
            liveMovements = liveMovements.Where(movement => movement.FromLocationId == storageLocationId
                || movement.ToLocationId == storageLocationId);
        }
        if (filter.ProductionOrderId is { } productionOrderId)
        {
            liveMovements = liveMovements.Where(movement => movement.ProductionOrderId == productionOrderId);
        }
        if (filter.FromUtc is { } fromUtc)
        {
            liveMovements = liveMovements.Where(movement => movement.PostedAtUtc >= fromUtc);
        }
        if (filter.ToUtc is { } toUtc)
        {
            liveMovements = liveMovements.Where(movement => movement.PostedAtUtc <= toUtc);
        }
        var liveRows = await liveMovements
            .OrderByDescending(movement => movement.PostedAtUtc)
            .Take(maximumRows)
            .ToListAsync(cancellationToken);
        var rows = liveRows.Select(movement => (Movement: ToRecord(movement), IsArchived: false)).ToList();

        var liveRowsFillTheRequest = liveRows.Count >= maximumRows;
        if (archive.IsConfigured && !liveRowsFillTheRequest && currentUser.TenantId is { } tenantId)
        {
            var archivedRows = await archive.MovementsAsync(
                new InventoryMovementQuery(
                    tenantId,
                    filter.MaterialId,
                    filter.LotId,
                    filter.SerialUnitId,
                    filter.StorageLocationId,
                    filter.ProductionOrderId,
                    filter.FromUtc,
                    filter.ToUtc,
                    maximumRows),
                cancellationToken);
            var liveIds = liveRows.Select(movement => movement.Id).ToHashSet();
            foreach (var archivedRow in archivedRows)
            {
                if (!liveIds.Contains(archivedRow.Id))
                {
                    rows.Add((archivedRow, true));
                }
            }
        }
        var newestRows = rows
            .OrderByDescending(row => row.Movement.PostedAtUtc)
            .Take(maximumRows)
            .ToList();
        return await MapRecordsAsync(newestRows, cancellationToken);
    }

    public Task<IReadOnlyList<MovementDto>> MapAsync(
        IReadOnlyList<InventoryMovement> movements,
        CancellationToken cancellationToken)
    {
        var rows = movements.Select(movement => (ToRecord(movement), false)).ToList();
        return MapRecordsAsync(rows, cancellationToken);
    }

    public static ArchivedInventoryMovement ToRecord(InventoryMovement movement)
    {
        return new ArchivedInventoryMovement(
            movement.Id,
            movement.TenantId,
            movement.Type.ToString(),
            movement.PlantId,
            movement.MaterialId,
            movement.LotId,
            movement.SerialUnitId,
            movement.FromLocationId,
            movement.ToLocationId,
            movement.Quantity,
            movement.UomId,
            movement.ProductionOrderId,
            movement.OrderComponentId,
            movement.OperationNumber,
            movement.Reason,
            movement.Reference,
            movement.PostedAtUtc,
            movement.PostedBy);
    }

    private async Task<IReadOnlyList<MovementDto>> MapRecordsAsync(
        List<(ArchivedInventoryMovement Movement, bool IsArchived)> rows,
        CancellationToken cancellationToken)
    {
        var materialIds = rows.Select(row => row.Movement.MaterialId).Distinct().ToList();
        var lotIds = rows.Where(row => row.Movement.LotId is not null).Select(row => row.Movement.LotId!.Value).Distinct().ToList();
        var serialUnitIds = rows
            .Where(row => row.Movement.SerialUnitId is not null)
            .Select(row => row.Movement.SerialUnitId!.Value)
            .Distinct()
            .ToList();
        var locationIds = rows
            .SelectMany(row => new[] { row.Movement.FromLocationId, row.Movement.ToLocationId })
            .Where(locationId => locationId is not null)
            .Select(locationId => locationId!.Value)
            .Distinct()
            .ToList();
        var orderIds = rows
            .Where(row => row.Movement.ProductionOrderId is not null)
            .Select(row => row.Movement.ProductionOrderId!.Value)
            .Distinct()
            .ToList();

        var materials = await Db.Materials
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(material => materialIds.Contains(material.Id))
            .ToDictionaryAsync(material => material.Id, material => new { material.Code, material.Name }, cancellationToken);
        var lotNumbers = await Db.MaterialLots
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(lot => lotIds.Contains(lot.Id))
            .ToDictionaryAsync(lot => lot.Id, lot => lot.LotNumber, cancellationToken);
        var serialNumbers = await Db.SerialUnits
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(serialUnit => serialUnitIds.Contains(serialUnit.Id))
            .ToDictionaryAsync(serialUnit => serialUnit.Id, serialUnit => serialUnit.SerialNumber, cancellationToken);
        var locationCodes = await (from location in Db.StorageLocations.AsNoTracking().IgnoreQueryFilters()
                                   join warehouse in Db.Warehouses.AsNoTracking().IgnoreQueryFilters()
                                       on location.WarehouseId equals warehouse.Id
                                   where locationIds.Contains(location.Id)
                                   select new { location.Id, Code = warehouse.Code + "/" + location.Code })
            .ToDictionaryAsync(location => location.Id, location => location.Code, cancellationToken);
        var orderNumbers = await Db.ProductionOrders
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(order => orderIds.Contains(order.Id))
            .ToDictionaryAsync(order => order.Id, order => order.Number, cancellationToken);
        var uomCodes = await data.UomCodesAsync(cancellationToken);

        var movementRows = new List<MovementDto>();
        foreach (var (movement, isArchived) in rows)
        {
            var material = materials.GetValueOrDefault(movement.MaterialId);
            var type = Enum.TryParse<MovementType>(movement.Type, out var parsedType) ? parsedType : 0;
            movementRows.Add(new MovementDto(
                movement.Id,
                type,
                movement.PostedAtUtc,
                movement.PostedBy,
                movement.MaterialId,
                material?.Code ?? "?",
                material?.Name ?? "?",
                movement.LotId,
                movement.LotId is { } lotId ? lotNumbers.GetValueOrDefault(lotId) : null,
                movement.SerialUnitId is { } serialUnitId ? serialNumbers.GetValueOrDefault(serialUnitId) : null,
                movement.FromLocationId is { } fromLocationId ? locationCodes.GetValueOrDefault(fromLocationId) : null,
                movement.ToLocationId is { } toLocationId ? locationCodes.GetValueOrDefault(toLocationId) : null,
                movement.Quantity,
                uomCodes.GetValueOrDefault(movement.UomId, "?"),
                movement.ProductionOrderId,
                movement.ProductionOrderId is { } orderId ? orderNumbers.GetValueOrDefault(orderId) : null,
                movement.OperationNumber,
                movement.Reason,
                movement.Reference,
                isArchived));
        }
        return movementRows;
    }
}
