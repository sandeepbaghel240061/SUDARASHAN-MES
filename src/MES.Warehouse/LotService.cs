using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Inventory;
using MES.Domain.ReasonCodes;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Warehouse;

public interface ILotService
{
    Task<PagedResult<LotSummaryDto>> ListLotsAsync(
        PageRequest page,
        LotFilter filter,
        CancellationToken cancellationToken = default);

    Task<LotDetailDto> GetLotAsync(Guid lotId, CancellationToken cancellationToken = default);

    /// <summary>Quality decision on a lot: release, block, reject (or mark expired).</summary>
    Task<LotDetailDto> ChangeLotStatusAsync(
        Guid lotId,
        LotStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<LotDetailDto> ChangeExpiryDateAsync(
        Guid lotId,
        LotExpiryRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResult<SerialDto>> ListSerialNumbersAsync(
        PageRequest page,
        SerialFilter filter,
        CancellationToken cancellationToken = default);

    Task<SerialDto> GetSerialNumberAsync(Guid serialUnitId, CancellationToken cancellationToken = default);

    Task<SerialDto> ChangeSerialStatusAsync(
        Guid serialUnitId,
        SerialStatusRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>Lots (batches) and serial numbers: lists, details and quality decisions.</summary>
internal sealed class LotService(
    InventoryData data,
    MovementReader movementReader,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IReasonCodeRecorder reasonCodeRecorder) : ILotService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<LotSummaryDto>> ListLotsAsync(
        PageRequest page,
        LotFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Read, cancellationToken);
        var lots = Db.MaterialLots.AsNoTracking();
        if (filter.MaterialId is { } materialId)
        {
            lots = lots.Where(lot => lot.MaterialId == materialId);
        }
        if (filter.Status is { } status)
        {
            lots = lots.Where(lot => lot.Status == status);
        }
        if (filter.ExpiringWithinDays is { } expiringWithinDays)
        {
            var lastExpiryDate = data.Today.AddDays(expiringWithinDays);
            lots = lots.Where(lot => lot.ExpiresOn != null && lot.ExpiresOn <= lastExpiryDate);
        }
        if (filter.OnlyWithStock)
        {
            lots = lots.Where(lot => Db.StockBalances.Any(balance => balance.LotId == lot.Id && balance.Quantity > 0));
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            var matchingMaterialIds = Db.Materials
                .Where(material => EF.Functions.Like(material.Code.ToUpper(), pattern, "\\")
                    || EF.Functions.Like(material.Name.ToUpper(), pattern, "\\"))
                .Select(material => material.Id);
            lots = lots.Where(lot => EF.Functions.Like(lot.LotNumber.ToUpper(), pattern, "\\")
                || (lot.SupplierLotNumber != null && EF.Functions.Like(lot.SupplierLotNumber.ToUpper(), pattern, "\\"))
                || matchingMaterialIds.Contains(lot.MaterialId));
        }
        var totalCount = await lots.CountAsync(cancellationToken);
        var pageOfLots = await lots
            .OrderByDescending(lot => lot.CreatedFirstAtUtc)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var summaries = await SummariesAsync(pageOfLots, cancellationToken);
        return new PagedResult<LotSummaryDto>(summaries, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<LotDetailDto> GetLotAsync(Guid lotId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Read, cancellationToken);
        var lot = await Db.MaterialLots
            .AsNoTracking()
            .FirstOrDefaultAsync(existingLot => existingLot.Id == lotId, cancellationToken)
            ?? throw new NotFoundException("Lot", lotId);
        return await DetailAsync(lot, cancellationToken);
    }

    public async Task<LotDetailDto> ChangeLotStatusAsync(
        Guid lotId,
        LotStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Release, cancellationToken);
        var lot = await Db.MaterialLots.FirstOrDefaultAsync(existingLot => existingLot.Id == lotId, cancellationToken)
            ?? throw new NotFoundException("Lot", lotId);
        if (request.Version is { } expectedVersion)
        {
            Db.ExpectVersion(lot, expectedVersion);
        }
        if (request.Status == LotStatus.Released)
        {
            // While an inspection lot is open, the release is the usage decision of that inspection.
            var openInspectionNumber = await Db.InspectionLots
                .Where(inspectionLot => inspectionLot.MaterialLotId == lot.Id
                    && inspectionLot.Status != MES.Domain.Quality.InspectionLotStatus.Decided
                    && inspectionLot.Status != MES.Domain.Quality.InspectionLotStatus.Cancelled)
                .Select(inspectionLot => inspectionLot.Number)
                .FirstOrDefaultAsync(cancellationToken);
            if (openInspectionNumber is not null)
            {
                throw new DomainException(
                    $"Lot {lot.LotNumber} is being inspected in inspection lot {openInspectionNumber}; release it with the usage decision there.");
            }
        }
        var previousStatus = lot.Status;
        // Blocking, rejecting or putting a lot back to quarantine is a reason event of the shared catalog.
        var isNegativeChange = request.Status is LotStatus.Blocked or LotStatus.Rejected or LotStatus.Quarantine;
        var reasonText = request.Reason;
        if (isNegativeChange || !string.IsNullOrWhiteSpace(request.ReasonCode))
        {
            var resolution = await reasonCodeRecorder.RecordAsync(
                new ReasonCapture(
                    ReasonContext.LotStatusChange,
                    request.ReasonCode,
                    request.Reason,
                    new ReasonEventFacts(
                        MaterialId: lot.MaterialId,
                        MaterialLotId: lot.Id,
                        SourceType: nameof(MaterialLot),
                        SourceId: lot.Id)),
                cancellationToken);
            reasonText = resolution.Text;
        }
        lot.ChangeStatus(request.Status, reasonText, clock.UtcNow, guard.ActorName);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(MaterialLot),
            lot.Id.ToString(),
            $"Lot {lot.LotNumber}: {previousStatus} → {lot.Status} ({lot.StatusReason})");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(lot, cancellationToken);
    }

    public async Task<LotDetailDto> ChangeExpiryDateAsync(
        Guid lotId,
        LotExpiryRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Release, cancellationToken);
        var lot = await Db.MaterialLots.FirstOrDefaultAsync(existingLot => existingLot.Id == lotId, cancellationToken)
            ?? throw new NotFoundException("Lot", lotId);
        if (request.Version is { } expectedVersion)
        {
            Db.ExpectVersion(lot, expectedVersion);
        }
        var previousExpiryDate = lot.ExpiresOn;
        lot.ChangeExpiryDate(request.ExpiresOn, request.Reason, clock.UtcNow, guard.ActorName);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(MaterialLot),
            lot.Id.ToString(),
            $"Lot {lot.LotNumber}: expiry date {previousExpiryDate?.ToString("yyyy-MM-dd") ?? "none"} → {lot.ExpiresOn?.ToString("yyyy-MM-dd") ?? "none"} ({lot.StatusReason})");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(lot, cancellationToken);
    }

    public async Task<PagedResult<SerialDto>> ListSerialNumbersAsync(
        PageRequest page,
        SerialFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Read, cancellationToken);
        var serialUnits = Db.SerialUnits.AsNoTracking();
        if (filter.MaterialId is { } materialId)
        {
            serialUnits = serialUnits.Where(serialUnit => serialUnit.MaterialId == materialId);
        }
        if (filter.LotId is { } lotId)
        {
            serialUnits = serialUnits.Where(serialUnit => serialUnit.LotId == lotId);
        }
        if (filter.Status is { } status)
        {
            serialUnits = serialUnits.Where(serialUnit => serialUnit.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            serialUnits = serialUnits.Where(
                serialUnit => EF.Functions.Like(serialUnit.SerialNumber.ToUpper(), pattern, "\\"));
        }
        var totalCount = await serialUnits.CountAsync(cancellationToken);
        var pageOfSerialUnits = await serialUnits
            .OrderBy(serialUnit => serialUnit.SerialNumber)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var serialRows = await SerialRowsAsync(pageOfSerialUnits, cancellationToken);
        return new PagedResult<SerialDto>(serialRows, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<SerialDto> GetSerialNumberAsync(Guid serialUnitId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Read, cancellationToken);
        var serialUnit = await Db.SerialUnits
            .AsNoTracking()
            .FirstOrDefaultAsync(existingSerialUnit => existingSerialUnit.Id == serialUnitId, cancellationToken)
            ?? throw new NotFoundException("Serial number", serialUnitId);
        return (await SerialRowsAsync([serialUnit], cancellationToken))[0];
    }

    public async Task<SerialDto> ChangeSerialStatusAsync(
        Guid serialUnitId,
        SerialStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Release, cancellationToken);
        var serialUnit = await Db.SerialUnits.FirstOrDefaultAsync(
            existingSerialUnit => existingSerialUnit.Id == serialUnitId,
            cancellationToken)
            ?? throw new NotFoundException("Serial number", serialUnitId);
        if (request.Blocked)
        {
            serialUnit.Block(request.Reason);
        }
        else
        {
            serialUnit.Unblock(request.Reason);
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(SerialUnit),
            serialUnit.Id.ToString(),
            $"Serial number {serialUnit.SerialNumber} {(request.Blocked ? "blocked" : "unblocked")} ({serialUnit.StatusReason})");
        await Db.SaveChangesAsync(cancellationToken);
        return (await SerialRowsAsync([serialUnit], cancellationToken))[0];
    }

    // ---- mapping --------------------------------------------------------------------------------

    private async Task<LotDetailDto> DetailAsync(MaterialLot lot, CancellationToken cancellationToken)
    {
        var summary = (await SummariesAsync([lot], cancellationToken))[0];
        var stock = await data.StockRowsAsync(
            Db.StockBalances.AsNoTracking().Where(balance => balance.LotId == lot.Id && balance.Quantity > 0),
            cancellationToken);
        var serialUnits = await Db.SerialUnits
            .AsNoTracking()
            .Where(serialUnit => serialUnit.LotId == lot.Id)
            .OrderBy(serialUnit => serialUnit.SerialNumber)
            .Take(500)
            .ToListAsync(cancellationToken);
        var serialRows = await SerialRowsAsync(serialUnits, cancellationToken);
        var recentMovements = await movementReader.ReadAsync(
            new MovementFilter(LotId: lot.Id, MaximumRows: 100),
            cancellationToken);
        return new LotDetailDto(
            summary,
            lot.ReceiptReference,
            lot.ReceivedQuantity,
            lot.StatusChangedAtUtc,
            lot.StatusChangedBy,
            lot.Notes,
            stock,
            serialRows,
            recentMovements);
    }

    private async Task<List<LotSummaryDto>> SummariesAsync(
        IReadOnlyList<MaterialLot> lots,
        CancellationToken cancellationToken)
    {
        var lotIds = lots.Select(lot => lot.Id).ToList();
        var materialIds = lots.Select(lot => lot.MaterialId).Distinct().ToList();
        var supplierIds = lots
            .Where(lot => lot.SupplierId is not null)
            .Select(lot => lot.SupplierId!.Value)
            .Distinct()
            .ToList();
        var orderIds = lots
            .Where(lot => lot.ProductionOrderId is not null)
            .Select(lot => lot.ProductionOrderId!.Value)
            .Distinct()
            .ToList();
        var materials = await (from material in Db.Materials.AsNoTracking().IgnoreQueryFilters()
                               join unit in Db.UnitsOfMeasure.AsNoTracking().IgnoreQueryFilters()
                                   on material.BaseUomId equals unit.Id
                               where materialIds.Contains(material.Id)
                               select new { material.Id, material.Code, material.Name, UomCode = unit.Code })
            .ToDictionaryAsync(material => material.Id, cancellationToken);
        var supplierNames = await Db.Suppliers
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(supplier => supplierIds.Contains(supplier.Id))
            .ToDictionaryAsync(supplier => supplier.Id, supplier => supplier.Name, cancellationToken);
        var orderNumbers = await Db.ProductionOrders
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(order => orderIds.Contains(order.Id))
            .ToDictionaryAsync(order => order.Id, order => order.Number, cancellationToken);
        var quantitiesOnHand = await Db.StockBalances
            .AsNoTracking()
            .Where(balance => balance.LotId != null && lotIds.Contains(balance.LotId.Value))
            .GroupBy(balance => balance.LotId!.Value)
            .Select(group => new { LotId = group.Key, Quantity = group.Sum(balance => balance.Quantity) })
            .ToDictionaryAsync(row => row.LotId, row => row.Quantity, cancellationToken);

        var summaries = new List<LotSummaryDto>();
        foreach (var lot in lots)
        {
            var material = materials.GetValueOrDefault(lot.MaterialId);
            summaries.Add(new LotSummaryDto(
                lot.Id,
                lot.LotNumber,
                lot.MaterialId,
                material?.Code ?? "?",
                material?.Name ?? "?",
                lot.Origin,
                lot.Status,
                lot.StatusReason,
                lot.ManufacturedOn,
                lot.ExpiresOn,
                lot.SupplierId is { } supplierId ? supplierNames.GetValueOrDefault(supplierId) : null,
                lot.SupplierLotNumber,
                lot.ProductionOrderId,
                lot.ProductionOrderId is { } orderId ? orderNumbers.GetValueOrDefault(orderId) : null,
                quantitiesOnHand.GetValueOrDefault(lot.Id),
                material?.UomCode ?? "?",
                lot.CreatedFirstAtUtc,
                lot.Version));
        }
        return summaries;
    }

    internal async Task<List<SerialDto>> SerialRowsAsync(
        IReadOnlyList<SerialUnit> serialUnits,
        CancellationToken cancellationToken)
    {
        var materialIds = serialUnits.Select(serialUnit => serialUnit.MaterialId).Distinct().ToList();
        var lotIds = serialUnits
            .Where(serialUnit => serialUnit.LotId is not null)
            .Select(serialUnit => serialUnit.LotId!.Value)
            .Distinct()
            .ToList();
        var locationIds = serialUnits
            .Where(serialUnit => serialUnit.StorageLocationId is not null)
            .Select(serialUnit => serialUnit.StorageLocationId!.Value)
            .Distinct()
            .ToList();
        var orderIds = serialUnits
            .SelectMany(serialUnit => new[] { serialUnit.ProducedByOrderId, serialUnit.ConsumedByOrderId })
            .Where(orderId => orderId is not null)
            .Select(orderId => orderId!.Value)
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

        var serialRows = new List<SerialDto>();
        foreach (var serialUnit in serialUnits)
        {
            var material = materials.GetValueOrDefault(serialUnit.MaterialId);
            serialRows.Add(new SerialDto(
                serialUnit.Id,
                serialUnit.SerialNumber,
                serialUnit.MaterialId,
                material?.Code ?? "?",
                material?.Name ?? "?",
                serialUnit.LotId,
                serialUnit.LotId is { } lotId ? lotNumbers.GetValueOrDefault(lotId) : null,
                serialUnit.Status,
                serialUnit.StatusReason,
                serialUnit.StorageLocationId,
                serialUnit.StorageLocationId is { } locationId ? locationCodes.GetValueOrDefault(locationId) : null,
                serialUnit.ProducedByOrderId,
                serialUnit.ProducedByOrderId is { } producedByOrderId ? orderNumbers.GetValueOrDefault(producedByOrderId) : null,
                serialUnit.ConsumedByOrderId,
                serialUnit.ConsumedByOrderId is { } consumedByOrderId ? orderNumbers.GetValueOrDefault(consumedByOrderId) : null,
                serialUnit.LastMovedAtUtc));
        }
        return serialRows;
    }
}
