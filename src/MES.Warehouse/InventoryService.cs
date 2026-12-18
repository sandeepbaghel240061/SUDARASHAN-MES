using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Inventory;
using MES.Domain.MasterData;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Warehouse;

public interface IInventoryService
{
    Task<IReadOnlyList<MaterialOptionDto>> MaterialOptionsAsync(
        string? search,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LocationOptionDto>> LocationsAsync(Guid? plantId, CancellationToken cancellationToken = default);

    Task<PagedResult<StockRowDto>> StockAsync(
        PageRequest page,
        StockFilter filter,
        CancellationToken cancellationToken = default);

    Task<ReceiptResultDto> ReceiveGoodsAsync(GoodsReceiptRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MovementDto>> TransferAsync(TransferRequest request, CancellationToken cancellationToken = default);
    Task<MovementDto?> CountAsync(StockCountRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MovementDto>> ScrapAsync(ScrapRequest request, CancellationToken cancellationToken = default);

    /// <summary>Stock movements, newest first, from the live database and (for older ones) the historical database.</summary>
    Task<IReadOnlyList<MovementDto>> MovementsAsync(MovementFilter filter, CancellationToken cancellationToken = default);
}

/// <summary>
/// Stock in storage locations: goods receipts (creating lots and serial numbers), transfers, stock counts, scrap and
/// the movement history.
/// </summary>
internal sealed class InventoryService(
    InventoryData data,
    StockLedger ledger,
    MovementReader movementReader,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IQualityInspectionRequests qualityInspectionRequests) : IInventoryService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<IReadOnlyList<MaterialOptionDto>> MaterialOptionsAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Read, cancellationToken);
        var materials = Db.Materials
            .AsNoTracking()
            .Where(material => material.Status == MaterialStatus.Active || material.Status == MaterialStatus.Blocked);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = QueryExtensions.LikePattern(search);
            materials = materials.Where(material => EF.Functions.Like(material.Code.ToUpper(), pattern, "\\")
                || EF.Functions.Like(material.Name.ToUpper(), pattern, "\\"));
        }
        return await (from material in materials
                      join unit in Db.UnitsOfMeasure on material.BaseUomId equals unit.Id
                      orderby material.Code
                      select new MaterialOptionDto(
                          material.Id,
                          material.Code,
                          material.Name,
                          material.BaseUomId,
                          unit.Code,
                          material.IsLotControlled,
                          material.IsSerialControlled,
                          material.ShelfLifeDays))
            .Take(200)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LocationOptionDto>> LocationsAsync(
        Guid? plantId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Read, cancellationToken);
        return await (from location in Db.StorageLocations.AsNoTracking()
                      join warehouse in Db.Warehouses.AsNoTracking() on location.WarehouseId equals warehouse.Id
                      join plant in Db.Plants.AsNoTracking() on warehouse.PlantId equals plant.Id
                      where location.IsActive && warehouse.IsActive && (plantId == null || warehouse.PlantId == plantId)
                      orderby plant.Code, warehouse.Code, location.Code
                      select new LocationOptionDto(
                          location.Id,
                          location.Code,
                          location.Name,
                          location.Type,
                          location.IsBlocked,
                          warehouse.Id,
                          warehouse.Code,
                          warehouse.Type,
                          plant.Id,
                          plant.Code))
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<StockRowDto>> StockAsync(
        PageRequest page,
        StockFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Read, cancellationToken);
        var balances = Db.StockBalances.AsNoTracking().Where(balance => balance.Quantity > 0);
        if (filter.PlantId is { } plantId)
        {
            balances = balances.Where(balance => balance.PlantId == plantId);
        }
        if (filter.WarehouseId is { } warehouseId)
        {
            balances = balances.Where(balance => balance.WarehouseId == warehouseId);
        }
        if (filter.StorageLocationId is { } storageLocationId)
        {
            balances = balances.Where(balance => balance.StorageLocationId == storageLocationId);
        }
        if (filter.MaterialId is { } materialId)
        {
            balances = balances.Where(balance => balance.MaterialId == materialId);
        }
        if (filter.LotId is { } lotId)
        {
            balances = balances.Where(balance => balance.LotId == lotId);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            var matchingMaterialIds = Db.Materials
                .Where(material => EF.Functions.Like(material.Code.ToUpper(), pattern, "\\")
                    || EF.Functions.Like(material.Name.ToUpper(), pattern, "\\"))
                .Select(material => material.Id);
            var matchingLotIds = Db.MaterialLots
                .Where(lot => EF.Functions.Like(lot.LotNumber.ToUpper(), pattern, "\\"))
                .Select(lot => (Guid?)lot.Id);
            balances = balances.Where(balance => matchingMaterialIds.Contains(balance.MaterialId)
                || matchingLotIds.Contains(balance.LotId));
        }
        var rows = await data.StockRowsAsync(balances, cancellationToken);
        if (filter.UsableOnly)
        {
            rows = rows.Where(row => row.IsUsable).ToList();
        }
        var pageItems = rows.Skip(page.Skip).Take(page.SafePageSize).ToList();
        return new PagedResult<StockRowDto>(pageItems, rows.Count, page.SafePage, page.SafePageSize);
    }

    public async Task<ReceiptResultDto> ReceiveGoodsAsync(
        GoodsReceiptRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Move, cancellationToken);
        var material = await data.MaterialAsync(request.MaterialId, cancellationToken);
        if (material.Status != MaterialStatus.Active)
        {
            throw new ValidationFailedException(
                "materialId",
                $"Material {material.Code} is {material.Status}; only active materials can be received.");
        }
        InputGuard.Positive(request.Quantity, "Quantity");
        var serialNumbers = CleanSerialNumbers(request.SerialNumbers);
        CheckSerialQuantity(material, request.Quantity, serialNumbers.Count);
        if (request.SupplierId is { } supplierId)
        {
            var supplierExists = await Db.Suppliers.AnyAsync(supplier => supplier.Id == supplierId, cancellationToken);
            if (!supplierExists)
            {
                throw new ValidationFailedException("supplierId", "Supplier not found.");
            }
        }

        var now = clock.UtcNow;
        MaterialLot? lot = null;
        var lotIsNeeded = material.IsLotControlled || !string.IsNullOrWhiteSpace(request.LotNumber);
        if (lotIsNeeded)
        {
            lot = await ReceivedLotAsync(material, request, now, cancellationToken);
            lot.AddReceivedQuantity(request.Quantity);
        }

        var location = await data.LocationAsync(request.StorageLocationId, cancellationToken);
        InventoryMovement? firstMovement = null;
        if (serialNumbers.Count == 0)
        {
            firstMovement = await ledger.PutAsync(
                new MovementData(
                    MovementType.GoodsReceipt,
                    material.Id,
                    lot?.Id,
                    null,
                    null,
                    location.Id,
                    request.Quantity,
                    material.BaseUomId,
                    Reference: request.Reference),
                guard.ActorName,
                cancellationToken);
        }
        else
        {
            await EnsureSerialNumbersAreNewAsync(material, serialNumbers, cancellationToken);
            foreach (var serialNumber in serialNumbers)
            {
                var serialUnit = new SerialUnit(serialNumber, material.Id, lot?.Id, location.Id, null, now);
                Db.SerialUnits.Add(serialUnit);
                var movement = await ledger.PutAsync(
                    new MovementData(
                        MovementType.GoodsReceipt,
                        material.Id,
                        lot?.Id,
                        serialUnit.Id,
                        null,
                        location.Id,
                        1,
                        material.BaseUomId,
                        Reference: request.Reference),
                    guard.ActorName,
                    cancellationToken);
                firstMovement ??= movement;
            }
        }
        if (lot is not null)
        {
            // A lot received into quarantine gets an incoming inspection lot when an inspection plan applies.
            await qualityInspectionRequests.LotReceivedAsync(
                new LotReceipt(lot, request.Quantity, location.PlantId, request.SupplierId, null, request.Reference),
                cancellationToken);
        }
        await Db.SaveChangesAsync(cancellationToken);
        return new ReceiptResultDto(firstMovement!.Id, lot?.Id, lot?.LotNumber, lot?.Status, serialNumbers);
    }

    public async Task<IReadOnlyList<MovementDto>> TransferAsync(
        TransferRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Move, cancellationToken);
        var material = await data.MaterialAsync(request.MaterialId, cancellationToken);
        InputGuard.Positive(request.Quantity, "Quantity");
        var lot = await LotOfMaterialAsync(material, request.LotId, cancellationToken);
        var movements = new List<InventoryMovement>();
        var serialUnits = await SerialUnitsForMovementAsync(
            material,
            lot,
            request.FromLocationId,
            request.Quantity,
            request.SerialUnitIds,
            cancellationToken);
        if (serialUnits.Count == 0)
        {
            movements.Add(await ledger.TransferAsync(
                new MovementData(
                    MovementType.Transfer,
                    material.Id,
                    lot?.Id,
                    null,
                    request.FromLocationId,
                    request.ToLocationId,
                    request.Quantity,
                    material.BaseUomId,
                    Reason: request.Reason,
                    Reference: request.Reference),
                guard.ActorName,
                cancellationToken));
        }
        else
        {
            foreach (var serialUnit in serialUnits)
            {
                movements.Add(await ledger.TransferAsync(
                    new MovementData(
                        MovementType.Transfer,
                        material.Id,
                        serialUnit.LotId,
                        serialUnit.Id,
                        request.FromLocationId,
                        request.ToLocationId,
                        1,
                        material.BaseUomId,
                        Reason: request.Reason,
                        Reference: request.Reference),
                    guard.ActorName,
                    cancellationToken));
                serialUnit.MoveTo(request.ToLocationId, clock.UtcNow);
            }
        }
        await Db.SaveChangesAsync(cancellationToken);
        return await movementReader.MapAsync(movements, cancellationToken);
    }

    public async Task<MovementDto?> CountAsync(StockCountRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Adjust, cancellationToken);
        var material = await data.MaterialAsync(request.MaterialId, cancellationToken);
        if (material.IsSerialControlled)
        {
            throw new ValidationFailedException(
                "materialId",
                $"Material {material.Code} is serial-controlled. Correct its stock by receiving or scrapping serial numbers.");
        }
        InputGuard.NonNegative(request.CountedQuantity, "Counted quantity");
        var reason = InputGuard.Required(request.Reason, "Reason", 500);
        var lot = await LotOfMaterialAsync(material, request.LotId, cancellationToken);
        var bookQuantity = await ledger.QuantityAsync(material.Id, lot?.Id, request.StorageLocationId, cancellationToken);
        var difference = request.CountedQuantity - bookQuantity;
        if (difference == 0)
        {
            return null;
        }
        InventoryMovement movement;
        if (difference > 0)
        {
            movement = await ledger.PutAsync(
                new MovementData(
                    MovementType.AdjustmentIn,
                    material.Id,
                    lot?.Id,
                    null,
                    null,
                    request.StorageLocationId,
                    difference,
                    material.BaseUomId,
                    Reason: reason,
                    Reference: request.Reference),
                guard.ActorName,
                cancellationToken);
        }
        else
        {
            movement = await ledger.TakeAsync(
                new MovementData(
                    MovementType.AdjustmentOut,
                    material.Id,
                    lot?.Id,
                    null,
                    request.StorageLocationId,
                    null,
                    -difference,
                    material.BaseUomId,
                    Reason: reason,
                    Reference: request.Reference),
                guard.ActorName,
                cancellationToken);
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(StockBalance),
            movement.Id.ToString(),
            $"Stock count of {material.Code}{(lot is null ? "" : " lot " + lot.LotNumber)}: book {bookQuantity:0.######}, counted {request.CountedQuantity:0.######} ({reason})");
        await Db.SaveChangesAsync(cancellationToken);
        return (await movementReader.MapAsync([movement], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<MovementDto>> ScrapAsync(
        ScrapRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Adjust, cancellationToken);
        var material = await data.MaterialAsync(request.MaterialId, cancellationToken);
        InputGuard.Positive(request.Quantity, "Quantity");
        var reason = InputGuard.Required(request.Reason, "Scrap reason", 500);
        var lot = await LotOfMaterialAsync(material, request.LotId, cancellationToken);
        var serialUnits = await SerialUnitsForMovementAsync(
            material,
            lot,
            request.StorageLocationId,
            request.Quantity,
            request.SerialUnitIds,
            cancellationToken);
        var movements = new List<InventoryMovement>();
        if (serialUnits.Count == 0)
        {
            movements.Add(await ledger.TakeAsync(
                new MovementData(
                    MovementType.Scrap,
                    material.Id,
                    lot?.Id,
                    null,
                    request.StorageLocationId,
                    null,
                    request.Quantity,
                    material.BaseUomId,
                    Reason: reason),
                guard.ActorName,
                cancellationToken));
        }
        else
        {
            foreach (var serialUnit in serialUnits)
            {
                movements.Add(await ledger.TakeAsync(
                    new MovementData(
                        MovementType.Scrap,
                        material.Id,
                        serialUnit.LotId,
                        serialUnit.Id,
                        request.StorageLocationId,
                        null,
                        1,
                        material.BaseUomId,
                        Reason: reason),
                    guard.ActorName,
                    cancellationToken));
                serialUnit.Scrap(reason, clock.UtcNow);
            }
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(StockBalance),
            movements[0].Id.ToString(),
            $"Scrapped {request.Quantity:0.######} of {material.Code}{(lot is null ? "" : " lot " + lot.LotNumber)} ({reason})");
        await Db.SaveChangesAsync(cancellationToken);
        return await movementReader.MapAsync(movements, cancellationToken);
    }

    public async Task<IReadOnlyList<MovementDto>> MovementsAsync(
        MovementFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Read, cancellationToken);
        return await movementReader.ReadAsync(filter, cancellationToken);
    }

    // ---- helpers --------------------------------------------------------------------------------

    /// <summary>The lot for a goods receipt: an existing received lot with this number, or a new one.</summary>
    private async Task<MaterialLot> ReceivedLotAsync(
        Material material,
        GoodsReceiptRequest request,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var lotNumber = string.IsNullOrWhiteSpace(request.LotNumber)
            ? await data.NextLotNumberAsync(cancellationToken)
            : MES.Domain.Common.Guard.Code(request.LotNumber, "Lot number");
        var existingLot = await Db.MaterialLots.FirstOrDefaultAsync(
            lot => lot.MaterialId == material.Id && lot.LotNumber == lotNumber,
            cancellationToken);
        if (existingLot is not null)
        {
            if (existingLot.Origin != LotOrigin.Received)
            {
                throw new ValidationFailedException(
                    "lotNumber",
                    $"Lot {lotNumber} of {material.Code} was produced here; receive goods under another lot number.");
            }
            if (existingLot.Status is LotStatus.Rejected or LotStatus.Expired)
            {
                throw new ValidationFailedException(
                    "lotNumber",
                    $"Lot {lotNumber} is {existingLot.Status}; receive the goods under another lot number.");
            }
            return existingLot;
        }
        var expiresOn = request.ExpiresOn;
        if (expiresOn is null && material.ShelfLifeDays is { } shelfLifeDays)
        {
            var startDate = request.ManufacturedOn ?? DateOnly.FromDateTime(now.UtcDateTime);
            expiresOn = startDate.AddDays(shelfLifeDays);
        }
        var newLot = MaterialLot.Receive(
            lotNumber,
            material.Id,
            request.SupplierId,
            request.SupplierLotNumber,
            request.Reference,
            request.ManufacturedOn,
            expiresOn,
            request.ReleaseOnReceipt,
            request.Notes,
            now,
            guard.ActorName);
        Db.MaterialLots.Add(newLot);
        return newLot;
    }

    /// <summary>The lot a movement names, checked against the material; required for lot-controlled materials.</summary>
    private async Task<MaterialLot?> LotOfMaterialAsync(
        Material material,
        Guid? lotId,
        CancellationToken cancellationToken)
    {
        if (lotId is null)
        {
            if (material.IsLotControlled)
            {
                throw new ValidationFailedException(
                    "lotId",
                    $"Material {material.Code} is lot-controlled; choose a lot.");
            }
            return null;
        }
        var lot = await Db.MaterialLots.FirstOrDefaultAsync(existingLot => existingLot.Id == lotId, cancellationToken);
        if (lot is null || lot.MaterialId != material.Id)
        {
            throw new ValidationFailedException("lotId", $"The lot does not belong to material {material.Code}.");
        }
        return lot;
    }

    /// <summary>
    /// For serial-controlled materials: the serial numbers being moved, checked against material, lot, location and
    /// quantity. Empty for other materials.
    /// </summary>
    private async Task<List<SerialUnit>> SerialUnitsForMovementAsync(
        Material material,
        MaterialLot? lot,
        Guid storageLocationId,
        decimal quantity,
        IReadOnlyList<Guid>? serialUnitIds,
        CancellationToken cancellationToken)
    {
        if (!material.IsSerialControlled)
        {
            return [];
        }
        var requestedIds = (serialUnitIds ?? []).Distinct().ToList();
        CheckSerialQuantity(material, quantity, requestedIds.Count);
        var serialUnits = await Db.SerialUnits
            .Where(serialUnit => requestedIds.Contains(serialUnit.Id))
            .ToListAsync(cancellationToken);
        foreach (var serialUnit in serialUnits)
        {
            if (serialUnit.MaterialId != material.Id)
            {
                throw new ValidationFailedException(
                    "serialUnitIds",
                    $"Serial number {serialUnit.SerialNumber} is not of material {material.Code}.");
            }
            if (lot is not null && serialUnit.LotId != lot.Id)
            {
                throw new ValidationFailedException(
                    "serialUnitIds",
                    $"Serial number {serialUnit.SerialNumber} is not in lot {lot.LotNumber}.");
            }
            if (serialUnit.StorageLocationId != storageLocationId)
            {
                throw new ValidationFailedException(
                    "serialUnitIds",
                    $"Serial number {serialUnit.SerialNumber} is not in the chosen location.");
            }
        }
        if (serialUnits.Count != requestedIds.Count)
        {
            throw new ValidationFailedException("serialUnitIds", "One or more serial numbers were not found.");
        }
        return serialUnits;
    }

    private async Task EnsureSerialNumbersAreNewAsync(
        Material material,
        IReadOnlyList<string> serialNumbers,
        CancellationToken cancellationToken)
    {
        var existingSerialNumbers = await Db.SerialUnits
            .Where(serialUnit => serialUnit.MaterialId == material.Id && serialNumbers.Contains(serialUnit.SerialNumber))
            .Select(serialUnit => serialUnit.SerialNumber)
            .ToListAsync(cancellationToken);
        if (existingSerialNumbers.Count > 0)
        {
            throw new ValidationFailedException(
                "serialNumbers",
                $"Serial numbers already exist for {material.Code}: {string.Join(", ", existingSerialNumbers)}.");
        }
    }

    /// <summary>Trims, upper-cases and de-duplicates serial numbers, and checks their format.</summary>
    internal static List<string> CleanSerialNumbers(IReadOnlyList<string>? serialNumbers)
    {
        var cleanedSerialNumbers = new List<string>();
        foreach (var serialNumber in serialNumbers ?? [])
        {
            if (string.IsNullOrWhiteSpace(serialNumber))
            {
                continue;
            }
            var cleanedSerialNumber = MES.Domain.Common.Guard.Code(serialNumber, "Serial number");
            if (cleanedSerialNumbers.Contains(cleanedSerialNumber))
            {
                throw new ValidationFailedException(
                    "serialNumbers",
                    $"Serial number {cleanedSerialNumber} is listed twice.");
            }
            cleanedSerialNumbers.Add(cleanedSerialNumber);
        }
        return cleanedSerialNumbers;
    }

    internal static void CheckSerialQuantity(Material material, decimal quantity, int serialNumberCount)
    {
        if (!material.IsSerialControlled)
        {
            if (serialNumberCount > 0)
            {
                throw new ValidationFailedException(
                    "serialNumbers",
                    $"Material {material.Code} is not serial-controlled; leave the serial numbers empty.");
            }
            return;
        }
        if (decimal.Truncate(quantity) != quantity)
        {
            throw new ValidationFailedException(
                "quantity",
                $"Material {material.Code} is serial-controlled; the quantity must be a whole number.");
        }
        if (serialNumberCount != quantity)
        {
            throw new ValidationFailedException(
                "serialNumbers",
                $"Material {material.Code} is serial-controlled: give exactly one serial number per unit ({quantity:0} expected, {serialNumberCount} given).");
        }
    }
}

/// <summary>Guard helpers that raise validation errors (HTTP 400) instead of domain errors.</summary>
internal static class InputGuard
{
    public static void Positive(decimal value, string field)
    {
        if (value <= 0)
        {
            throw new ValidationFailedException(ToCamelCase(field), $"{field} must be greater than zero.");
        }
    }

    public static void NonNegative(decimal value, string field)
    {
        if (value < 0)
        {
            throw new ValidationFailedException(ToCamelCase(field), $"{field} cannot be negative.");
        }
    }

    public static string Required(string? value, string field, int maximumLength)
    {
        var trimmedValue = (value ?? string.Empty).Trim();
        if (trimmedValue.Length == 0)
        {
            throw new ValidationFailedException(ToCamelCase(field), $"{field} is required.");
        }
        if (trimmedValue.Length > maximumLength)
        {
            throw new ValidationFailedException(
                ToCamelCase(field),
                $"{field} must be at most {maximumLength} characters.");
        }
        return trimmedValue;
    }

    private static string ToCamelCase(string field)
    {
        var words = field.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var camelCase = words[0].ToLowerInvariant();
        for (var index = 1; index < words.Length; index++)
        {
            camelCase = camelCase + char.ToUpperInvariant(words[index][0]) + words[index][1..].ToLowerInvariant();
        }
        return camelCase;
    }
}
