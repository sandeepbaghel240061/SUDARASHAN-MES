using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Configuration;
using MES.Domain.Inventory;
using MES.Domain.MasterData;
using MES.Domain.Organization;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Warehouse;

/// <summary>A storage location with its warehouse and plant.</summary>
internal sealed record LocationInfo(
    Guid Id,
    string Code,
    string Name,
    StorageLocationType Type,
    bool IsBlocked,
    bool IsActive,
    Guid WarehouseId,
    string WarehouseCode,
    bool WarehouseIsActive,
    Guid PlantId)
{
    public bool CanReceive => IsActive && WarehouseIsActive && !IsBlocked;
}

/// <summary>Shared lookups and query helpers of the inventory services.</summary>
internal sealed class InventoryData(IApplicationDbContext dbContext, IClock clock)
{
    /// <summary>Configuration parameter that chooses the <see cref="BackflushMode"/> per plant or globally.</summary>
    public const string BackflushModeParameterKey = "inventory.backflush.mode";

    private readonly Dictionary<Guid, LocationInfo> _locations = [];
    private UomConverter? _converter;
    private Dictionary<Guid, string>? _uomCodes;

    public IApplicationDbContext Db => dbContext;

    public DateOnly Today => DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);

    public async Task<Material> MaterialAsync(Guid materialId, CancellationToken cancellationToken)
    {
        var material = await dbContext.Materials
            .AsNoTracking()
            .FirstOrDefaultAsync(existingMaterial => existingMaterial.Id == materialId, cancellationToken);
        if (material is null)
        {
            throw new ValidationFailedException("materialId", "Material not found.");
        }
        return material;
    }

    public async Task<LocationInfo> LocationAsync(Guid storageLocationId, CancellationToken cancellationToken)
    {
        if (_locations.TryGetValue(storageLocationId, out var cachedLocation))
        {
            return cachedLocation;
        }
        var location = await (from storageLocation in dbContext.StorageLocations.AsNoTracking()
                              join warehouse in dbContext.Warehouses.AsNoTracking()
                                  on storageLocation.WarehouseId equals warehouse.Id
                              where storageLocation.Id == storageLocationId
                              select new LocationInfo(
                                  storageLocation.Id,
                                  storageLocation.Code,
                                  storageLocation.Name,
                                  storageLocation.Type,
                                  storageLocation.IsBlocked,
                                  storageLocation.IsActive,
                                  warehouse.Id,
                                  warehouse.Code,
                                  warehouse.IsActive,
                                  warehouse.PlantId))
            .FirstOrDefaultAsync(cancellationToken);
        if (location is null)
        {
            throw new ValidationFailedException("storageLocationId", "Storage location not found.");
        }
        _locations[storageLocationId] = location;
        return location;
    }

    public async Task<UomConverter> ConverterAsync(CancellationToken cancellationToken)
    {
        if (_converter is null)
        {
            var conversions = await dbContext.UomConversions.AsNoTracking().ToListAsync(cancellationToken);
            _converter = new UomConverter(conversions);
        }
        return _converter;
    }

    /// <summary>Converts a quantity to another unit, rounded to 6 decimals.</summary>
    public async Task<decimal> ConvertAsync(
        decimal quantity,
        Guid fromUomId,
        Guid toUomId,
        CancellationToken cancellationToken)
    {
        if (fromUomId == toUomId)
        {
            return quantity;
        }
        var converter = await ConverterAsync(cancellationToken);
        var factor = converter.FindFactor(fromUomId, toUomId);
        if (factor is null)
        {
            var codes = await UomCodesAsync(cancellationToken);
            throw new ValidationFailedException(
                "quantity",
                $"No unit conversion is defined from {codes.GetValueOrDefault(fromUomId, "?")} to {codes.GetValueOrDefault(toUomId, "?")}.");
        }
        return Math.Round(quantity * factor.Value, 6, MidpointRounding.AwayFromZero);
    }

    public async Task<Dictionary<Guid, string>> UomCodesAsync(CancellationToken cancellationToken)
    {
        _uomCodes ??= await dbContext.UnitsOfMeasure
            .AsNoTracking()
            .ToDictionaryAsync(unitOfMeasure => unitOfMeasure.Id, unitOfMeasure => unitOfMeasure.Code, cancellationToken);
        return _uomCodes;
    }

    /// <summary>The backflush mode of a plant: the plant parameter, else the global one, else record-only.</summary>
    public async Task<BackflushMode> BackflushModeAsync(Guid plantId, CancellationToken cancellationToken)
    {
        var parameters = await dbContext.ConfigurationParameters
            .AsNoTracking()
            .Where(parameter => parameter.Key == BackflushModeParameterKey)
            .Select(parameter => new { parameter.Scope, parameter.ScopeId, parameter.Value })
            .ToListAsync(cancellationToken);
        var plantParameter = parameters.FirstOrDefault(
            parameter => parameter.Scope == ConfigurationScope.Plant && parameter.ScopeId == plantId);
        var globalParameter = parameters.FirstOrDefault(
            parameter => parameter.Scope == ConfigurationScope.Global);
        var value = plantParameter?.Value ?? globalParameter?.Value;
        if (value is not null && Enum.TryParse<BackflushMode>(value.Trim(), ignoreCase: true, out var mode))
        {
            return mode;
        }
        return BackflushMode.RecordOnly;
    }

    /// <summary>Next generated lot number in the form LOT-yyyyMMdd-0001 (the unique index protects against races).</summary>
    public async Task<string> NextLotNumberAsync(CancellationToken cancellationToken)
    {
        var stem = $"LOT-{clock.UtcNow:yyyyMMdd}-";
        var lotNumbers = await dbContext.MaterialLots
            .IgnoreQueryFilters()
            .Where(lot => lot.LotNumber.StartsWith(stem))
            .Select(lot => lot.LotNumber)
            .ToListAsync(cancellationToken);
        var highestNumber = 0;
        foreach (var lotNumber in lotNumbers)
        {
            if (int.TryParse(lotNumber[stem.Length..], out var parsedNumber) && parsedNumber > highestNumber)
            {
                highestNumber = parsedNumber;
            }
        }
        return $"{stem}{highestNumber + 1:0000}";
    }

    /// <summary>Stock rows for a filtered set of balances, with material, lot, location and plant details.</summary>
    public async Task<List<StockRowDto>> StockRowsAsync(
        IQueryable<StockBalance> balances,
        CancellationToken cancellationToken)
    {
        var rows = await (from balance in balances
                          join material in dbContext.Materials on balance.MaterialId equals material.Id
                          join unit in dbContext.UnitsOfMeasure on material.BaseUomId equals unit.Id
                          join location in dbContext.StorageLocations on balance.StorageLocationId equals location.Id
                          join warehouse in dbContext.Warehouses on balance.WarehouseId equals warehouse.Id
                          join plant in dbContext.Plants on balance.PlantId equals plant.Id
                          join lotJoin in dbContext.MaterialLots on balance.LotId equals lotJoin.Id into lots
                          from lot in lots.DefaultIfEmpty()
                          orderby material.Code, warehouse.Code, location.Code
                          select new
                          {
                              balance.Id,
                              balance.MaterialId,
                              MaterialCode = material.Code,
                              MaterialName = material.Name,
                              balance.LotId,
                              LotNumber = lot == null ? null : lot.LotNumber,
                              LotStatus = lot == null ? (LotStatus?)null : lot.Status,
                              ExpiresOn = lot == null ? null : lot.ExpiresOn,
                              balance.StorageLocationId,
                              LocationCode = location.Code,
                              LocationName = location.Name,
                              LocationType = location.Type,
                              LocationIsBlocked = location.IsBlocked,
                              balance.WarehouseId,
                              WarehouseCode = warehouse.Code,
                              balance.PlantId,
                              PlantCode = plant.Code,
                              balance.Quantity,
                              UomCode = unit.Code,
                              balance.LastMovementAtUtc,
                          })
            .ToListAsync(cancellationToken);
        var today = Today;
        var stockRows = new List<StockRowDto>();
        foreach (var row in rows)
        {
            var lotIsUsable = row.LotId is null
                || (row.LotStatus == LotStatus.Released && (row.ExpiresOn is null || row.ExpiresOn >= today));
            var isUsable = lotIsUsable && !row.LocationIsBlocked;
            stockRows.Add(new StockRowDto(
                row.Id,
                row.MaterialId,
                row.MaterialCode,
                row.MaterialName,
                row.LotId,
                row.LotNumber,
                row.LotStatus,
                row.ExpiresOn,
                row.StorageLocationId,
                row.LocationCode,
                row.LocationName,
                row.LocationType,
                row.LocationIsBlocked,
                row.WarehouseId,
                row.WarehouseCode,
                row.PlantId,
                row.PlantCode,
                row.Quantity,
                row.UomCode,
                isUsable,
                row.LastMovementAtUtc));
        }
        return stockRows;
    }
}
