using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Inventory;
using MES.Domain.MasterData;
using MES.Domain.Organization;
using MES.Domain.Wms;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Wms;

internal sealed record MaterialInfo(Guid Id, string Code, string Name, string UomCode, bool IsLotControlled, bool IsSerialControlled);

internal sealed record LocationInfo(Guid Id, string Code, bool IsBlocked, StorageLocationType Type, Guid WarehouseId, Guid PlantId);

/// <summary>Looks up names of materials, lots and locations for the screens, and creates document numbers.</summary>
internal sealed class WmsLookup(IApplicationDbContext db, IClock clock)
{
    /// <summary>Configuration parameter: percent a delivery line may be over-delivered. Per plant or global; default 0.</summary>
    public const string OverDeliveryToleranceKey = "wms.receiving.overdelivery.percent";

    public string NewNumber(string prefix)
    {
        var timestamp = clock.UtcNow.ToString("yyMMddHHmmss");
        var uniquePart = Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        return $"{prefix}-{timestamp}-{uniquePart}";
    }

    public async Task<Dictionary<Guid, MaterialInfo>> MaterialsAsync(IEnumerable<Guid> materialIds, CancellationToken cancellationToken)
    {
        var ids = materialIds.Distinct().ToList();
        var materials = await db.Materials.AsNoTracking()
            .Where(material => ids.Contains(material.Id))
            .ToListAsync(cancellationToken);
        var uomIds = materials.Select(material => material.BaseUomId).Distinct().ToList();
        var uomCodes = await db.UnitsOfMeasure.AsNoTracking()
            .Where(uom => uomIds.Contains(uom.Id))
            .ToDictionaryAsync(uom => uom.Id, uom => uom.Code, cancellationToken);
        return materials.ToDictionary(
            material => material.Id,
            material => new MaterialInfo(
                material.Id,
                material.Code,
                material.Name,
                uomCodes.GetValueOrDefault(material.BaseUomId, ""),
                material.IsLotControlled,
                material.IsSerialControlled));
    }

    public async Task<MaterialInfo> MaterialAsync(Guid materialId, CancellationToken cancellationToken)
    {
        var materials = await MaterialsAsync([materialId], cancellationToken);
        return materials.GetValueOrDefault(materialId)
            ?? throw new ValidationFailedException("materialId", "Material not found.");
    }

    public async Task<Dictionary<Guid, LocationInfo>> LocationsAsync(IEnumerable<Guid> locationIds, CancellationToken cancellationToken)
    {
        var ids = locationIds.Distinct().ToList();
        var rows = await (from location in db.StorageLocations.AsNoTracking()
                          join warehouse in db.Warehouses.AsNoTracking() on location.WarehouseId equals warehouse.Id
                          where ids.Contains(location.Id)
                          select new LocationInfo(location.Id, location.Code, location.IsBlocked, location.Type, warehouse.Id, warehouse.PlantId))
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(row => row.Id);
    }

    public async Task<LocationInfo> LocationAsync(Guid locationId, string field, CancellationToken cancellationToken)
    {
        var locations = await LocationsAsync([locationId], cancellationToken);
        return locations.GetValueOrDefault(locationId)
            ?? throw new ValidationFailedException(field, "Storage location not found.");
    }

    public async Task<Dictionary<Guid, string>> LotNumbersAsync(IEnumerable<Guid?> lotIds, CancellationToken cancellationToken)
    {
        var ids = lotIds.Where(lotId => lotId.HasValue).Select(lotId => lotId!.Value).Distinct().ToList();
        return await db.MaterialLots.AsNoTracking()
            .Where(lot => ids.Contains(lot.Id))
            .ToDictionaryAsync(lot => lot.Id, lot => lot.LotNumber, cancellationToken);
    }

    public async Task<decimal> OverDeliveryTolerancePercentAsync(Guid plantId, CancellationToken cancellationToken)
    {
        var parameters = await db.ConfigurationParameters.AsNoTracking()
            .Where(parameter => parameter.Key == OverDeliveryToleranceKey)
            .Select(parameter => new { parameter.Scope, parameter.ScopeId, parameter.Value })
            .ToListAsync(cancellationToken);
        var plantValue = parameters.FirstOrDefault(parameter => parameter.Scope == MES.Domain.Configuration.ConfigurationScope.Plant && parameter.ScopeId == plantId)?.Value;
        var globalValue = parameters.FirstOrDefault(parameter => parameter.Scope == MES.Domain.Configuration.ConfigurationScope.Global)?.Value;
        var text = plantValue ?? globalValue;
        return decimal.TryParse(text, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var percent) && percent >= 0
            ? percent
            : 0m;
    }

    /// <summary>
    /// Quantity of a material (and lot) that open tasks already plan to take out of a location. Stock that is
    /// promised to a task is not offered to another one.
    /// </summary>
    public async Task<Dictionary<(Guid MaterialId, Guid? LotId, Guid LocationId), decimal>> ReservedQuantitiesAsync(CancellationToken cancellationToken)
    {
        var openTasks = await db.WarehouseTasks.AsNoTracking()
            .Where(task => task.Status == WarehouseTaskStatus.Open || task.Status == WarehouseTaskStatus.InProgress)
            .Select(task => new { task.MaterialId, task.LotId, task.FromLocationId, task.Quantity })
            .ToListAsync(cancellationToken);
        return openTasks
            .GroupBy(task => (task.MaterialId, task.LotId, task.FromLocationId))
            .ToDictionary(group => group.Key, group => group.Sum(task => task.Quantity));
    }
}
