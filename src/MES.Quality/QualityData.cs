using MES.Application.Abstractions;
using MES.Domain.Inventory;
using MES.Domain.Quality;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Quality;

/// <summary>Shared lookups, numbering and mapping of the quality services.</summary>
internal sealed class QualityData(IApplicationDbContext dbContext, IClock clock)
{
    public const string InspectionLotPrefix = "IL";
    public const string NonconformancePrefix = "NC";
    public const string CorrectiveActionPrefix = "CA";

    public IApplicationDbContext Db => dbContext;

    public DateTimeOffset Now => clock.UtcNow;

    public DateOnly Today => DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);

    // ---- numbering ------------------------------------------------------------------------------

    public Task<string> NextInspectionLotNumberAsync(CancellationToken cancellationToken)
    {
        var numbers = dbContext.InspectionLots.IgnoreQueryFilters().Select(inspectionLot => inspectionLot.Number);
        return NextNumberAsync(InspectionLotPrefix, numbers, cancellationToken);
    }

    public Task<string> NextNonconformanceNumberAsync(CancellationToken cancellationToken)
    {
        var numbers = dbContext.Nonconformances.IgnoreQueryFilters().Select(nonconformance => nonconformance.Number);
        return NextNumberAsync(NonconformancePrefix, numbers, cancellationToken);
    }

    public Task<string> NextCorrectiveActionNumberAsync(CancellationToken cancellationToken)
    {
        var numbers = dbContext.CorrectiveActions.IgnoreQueryFilters().Select(correctiveAction => correctiveAction.Number);
        return NextNumberAsync(CorrectiveActionPrefix, numbers, cancellationToken);
    }

    /// <summary>
    /// Next number in the form PREFIX-yyyy-00001. Numbers already added in this unit of work count too, so one save
    /// can create several records. The unique index on the number protects against races between users.
    /// </summary>
    private async Task<string> NextNumberAsync(string prefix, IQueryable<string> existingNumbers, CancellationToken cancellationToken)
    {
        var stem = $"{prefix}-{clock.UtcNow:yyyy}-";
        var storedNumbers = await existingNumbers
            .Where(number => number.StartsWith(stem))
            .ToListAsync(cancellationToken);
        var pendingNumbers = PendingNumbers(prefix);
        var highestNumber = 0;
        foreach (var number in storedNumbers.Concat(pendingNumbers))
        {
            if (!number.StartsWith(stem, StringComparison.Ordinal))
            {
                continue;
            }
            if (int.TryParse(number[stem.Length..], out var parsedNumber) && parsedNumber > highestNumber)
            {
                highestNumber = parsedNumber;
            }
        }
        return $"{stem}{highestNumber + 1:00000}";
    }

    private IEnumerable<string> PendingNumbers(string prefix)
    {
        switch (prefix)
        {
            case InspectionLotPrefix:
                return dbContext.InspectionLots.Local.Select(inspectionLot => inspectionLot.Number);
            case NonconformancePrefix:
                return dbContext.Nonconformances.Local.Select(nonconformance => nonconformance.Number);
            default:
                return dbContext.CorrectiveActions.Local.Select(correctiveAction => correctiveAction.Number);
        }
    }

    // ---- mapping: inspection lots ---------------------------------------------------------------

    public async Task<List<InspectionLotSummaryDto>> InspectionLotSummariesAsync(
        IReadOnlyList<InspectionLot> inspectionLots,
        CancellationToken cancellationToken)
    {
        var materialIds = inspectionLots.Select(inspectionLot => inspectionLot.MaterialId).Distinct().ToList();
        var lotIds = inspectionLots
            .Where(inspectionLot => inspectionLot.MaterialLotId is not null)
            .Select(inspectionLot => inspectionLot.MaterialLotId!.Value)
            .Distinct()
            .ToList();
        var orderIds = inspectionLots
            .Where(inspectionLot => inspectionLot.ProductionOrderId is not null)
            .Select(inspectionLot => inspectionLot.ProductionOrderId!.Value)
            .Distinct()
            .ToList();
        var supplierIds = inspectionLots
            .Where(inspectionLot => inspectionLot.SupplierId is not null)
            .Select(inspectionLot => inspectionLot.SupplierId!.Value)
            .Distinct()
            .ToList();
        var uomIds = inspectionLots
            .Where(inspectionLot => inspectionLot.UomId is not null)
            .Select(inspectionLot => inspectionLot.UomId!.Value)
            .Distinct()
            .ToList();
        var materials = await MaterialNamesAsync(materialIds, cancellationToken);
        var lots = await dbContext.MaterialLots
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(lot => lotIds.Contains(lot.Id))
            .Select(lot => new { lot.Id, lot.LotNumber, lot.Status })
            .ToDictionaryAsync(lot => lot.Id, cancellationToken);
        var orderNumbers = await OrderNumbersAsync(orderIds, cancellationToken);
        var supplierNames = await SupplierNamesAsync(supplierIds, cancellationToken);
        var uomCodes = await UomCodesAsync(uomIds, cancellationToken);

        var summaries = new List<InspectionLotSummaryDto>();
        foreach (var inspectionLot in inspectionLots)
        {
            var material = materials.GetValueOrDefault(inspectionLot.MaterialId);
            var lot = inspectionLot.MaterialLotId is { } lotId ? lots.GetValueOrDefault(lotId) : null;
            summaries.Add(new InspectionLotSummaryDto(
                inspectionLot.Id,
                inspectionLot.Number,
                inspectionLot.InspectionType,
                inspectionLot.Status,
                inspectionLot.Verdict,
                inspectionLot.Decision,
                inspectionLot.MaterialId,
                material.Code,
                material.Name,
                inspectionLot.MaterialLotId,
                lot?.LotNumber,
                lot?.Status,
                inspectionLot.ProductionOrderId,
                inspectionLot.ProductionOrderId is { } orderId ? orderNumbers.GetValueOrDefault(orderId) : null,
                inspectionLot.SupplierId,
                inspectionLot.SupplierId is { } supplierId ? supplierNames.GetValueOrDefault(supplierId) : null,
                inspectionLot.PlantId,
                inspectionLot.LotQuantity,
                inspectionLot.UomId is { } uomId ? uomCodes.GetValueOrDefault(uomId) : null,
                inspectionLot.PlanCode,
                inspectionLot.PlanVersion,
                inspectionLot.Reference,
                inspectionLot.Results.Count(result => result.Verdict is not null),
                inspectionLot.Results.Count,
                inspectionLot.CreatedOnUtc,
                inspectionLot.CreatedByName,
                inspectionLot.DecidedBy,
                inspectionLot.DecidedAtUtc,
                inspectionLot.Version));
        }
        return summaries;
    }

    // ---- mapping: nonconformances ---------------------------------------------------------------

    public async Task<List<NonconformanceSummaryDto>> NonconformanceSummariesAsync(
        IReadOnlyList<Nonconformance> nonconformances,
        CancellationToken cancellationToken)
    {
        var materialIds = nonconformances
            .Where(nonconformance => nonconformance.MaterialId is not null)
            .Select(nonconformance => nonconformance.MaterialId!.Value)
            .Distinct()
            .ToList();
        var lotIds = nonconformances
            .Where(nonconformance => nonconformance.MaterialLotId is not null)
            .Select(nonconformance => nonconformance.MaterialLotId!.Value)
            .Distinct()
            .ToList();
        var orderIds = nonconformances
            .Where(nonconformance => nonconformance.ProductionOrderId is not null)
            .Select(nonconformance => nonconformance.ProductionOrderId!.Value)
            .Distinct()
            .ToList();
        var supplierIds = nonconformances
            .Where(nonconformance => nonconformance.SupplierId is not null)
            .Select(nonconformance => nonconformance.SupplierId!.Value)
            .Distinct()
            .ToList();
        var defectCodeIds = nonconformances
            .Where(nonconformance => nonconformance.DefectCodeId is not null)
            .Select(nonconformance => nonconformance.DefectCodeId!.Value)
            .Distinct()
            .ToList();
        var correctiveActionIds = nonconformances
            .Where(nonconformance => nonconformance.CorrectiveActionId is not null)
            .Select(nonconformance => nonconformance.CorrectiveActionId!.Value)
            .Distinct()
            .ToList();
        var materials = await MaterialNamesAsync(materialIds, cancellationToken);
        var lotNumbers = await LotNumbersAsync(lotIds, cancellationToken);
        var orderNumbers = await OrderNumbersAsync(orderIds, cancellationToken);
        var supplierNames = await SupplierNamesAsync(supplierIds, cancellationToken);
        var defectCodes = await DefectCodesAsync(defectCodeIds, cancellationToken);
        var correctiveActionNumbers = await dbContext.CorrectiveActions
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(correctiveAction => correctiveActionIds.Contains(correctiveAction.Id))
            .ToDictionaryAsync(correctiveAction => correctiveAction.Id, correctiveAction => correctiveAction.Number, cancellationToken);

        var summaries = new List<NonconformanceSummaryDto>();
        foreach (var nonconformance in nonconformances)
        {
            string? materialCode = null;
            if (nonconformance.MaterialId is { } materialId)
            {
                materialCode = materials.GetValueOrDefault(materialId).Code;
            }
            summaries.Add(new NonconformanceSummaryDto(
                nonconformance.Id,
                nonconformance.Number,
                nonconformance.Title,
                nonconformance.Source,
                nonconformance.Severity,
                nonconformance.Status,
                nonconformance.Disposition,
                nonconformance.DefectCodeId,
                nonconformance.DefectCodeId is { } defectCodeId ? defectCodes.GetValueOrDefault(defectCodeId)?.Code : null,
                nonconformance.MaterialId,
                materialCode,
                nonconformance.MaterialLotId,
                nonconformance.MaterialLotId is { } lotId ? lotNumbers.GetValueOrDefault(lotId) : null,
                nonconformance.ProductionOrderId,
                nonconformance.ProductionOrderId is { } orderId ? orderNumbers.GetValueOrDefault(orderId) : null,
                nonconformance.SupplierId,
                nonconformance.SupplierId is { } supplierId ? supplierNames.GetValueOrDefault(supplierId) : null,
                nonconformance.AffectedQuantity,
                nonconformance.ReportedAtUtc,
                nonconformance.ReportedBy,
                nonconformance.CorrectiveActionId,
                nonconformance.CorrectiveActionId is { } correctiveActionId
                    ? correctiveActionNumbers.GetValueOrDefault(correctiveActionId)
                    : null,
                nonconformance.Version));
        }
        return summaries;
    }

    // ---- name lookups ---------------------------------------------------------------------------

    public async Task<Dictionary<Guid, (string Code, string Name)>> MaterialNamesAsync(
        IReadOnlyCollection<Guid> materialIds,
        CancellationToken cancellationToken)
    {
        var materials = await dbContext.Materials
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(material => materialIds.Contains(material.Id))
            .Select(material => new { material.Id, material.Code, material.Name })
            .ToListAsync(cancellationToken);
        var names = new Dictionary<Guid, (string Code, string Name)>();
        foreach (var material in materials)
        {
            names[material.Id] = (material.Code, material.Name);
        }
        foreach (var materialId in materialIds)
        {
            if (!names.ContainsKey(materialId))
            {
                names[materialId] = ("?", "?");
            }
        }
        return names;
    }

    public Task<Dictionary<Guid, string>> LotNumbersAsync(IReadOnlyCollection<Guid> lotIds, CancellationToken cancellationToken)
    {
        return dbContext.MaterialLots
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(lot => lotIds.Contains(lot.Id))
            .ToDictionaryAsync(lot => lot.Id, lot => lot.LotNumber, cancellationToken);
    }

    public Task<Dictionary<Guid, string>> OrderNumbersAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken cancellationToken)
    {
        return dbContext.ProductionOrders
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(order => orderIds.Contains(order.Id))
            .ToDictionaryAsync(order => order.Id, order => order.Number, cancellationToken);
    }

    public Task<Dictionary<Guid, string>> SupplierNamesAsync(IReadOnlyCollection<Guid> supplierIds, CancellationToken cancellationToken)
    {
        return dbContext.Suppliers
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(supplier => supplierIds.Contains(supplier.Id))
            .ToDictionaryAsync(supplier => supplier.Id, supplier => supplier.Name, cancellationToken);
    }

    public Task<Dictionary<Guid, string>> UomCodesAsync(IReadOnlyCollection<Guid> uomIds, CancellationToken cancellationToken)
    {
        return dbContext.UnitsOfMeasure
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(unit => uomIds.Contains(unit.Id))
            .ToDictionaryAsync(unit => unit.Id, unit => unit.Code, cancellationToken);
    }

    public Task<Dictionary<Guid, DefectCode>> DefectCodesAsync(IReadOnlyCollection<Guid> defectCodeIds, CancellationToken cancellationToken)
    {
        return dbContext.DefectCodes
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(defectCode => defectCodeIds.Contains(defectCode.Id))
            .ToDictionaryAsync(defectCode => defectCode.Id, cancellationToken);
    }

    /// <summary>Checks that a defect code exists and is active (null passes).</summary>
    public async Task EnsureDefectCodeAsync(Guid? defectCodeId, CancellationToken cancellationToken)
    {
        if (defectCodeId is not { } id)
        {
            return;
        }
        var exists = await dbContext.DefectCodes.AnyAsync(
            defectCode => defectCode.Id == id && defectCode.IsActive,
            cancellationToken);
        if (!exists)
        {
            throw new Application.Common.ValidationFailedException("defectCodeId", "Defect code not found or inactive.");
        }
    }

    /// <summary>Changes the status of a material lot as a quality decision; returns false when nothing had to change.</summary>
    public static bool ApplyLotStatus(MaterialLot lot, LotStatus target, string reason, DateTimeOffset now, string actor)
    {
        if (lot.Status == target)
        {
            return false;
        }
        lot.ChangeStatus(target, reason, now, actor);
        return true;
    }
}
