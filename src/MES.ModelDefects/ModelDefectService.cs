using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.ModelDefects;
using MES.Domain.ReasonCodes;
using MES.Domain.Quality;
using MES.Quality;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.ModelDefects;

public interface IModelDefectService
{
    /// <summary>Defect types (from the quality defect catalog) and reasons to choose from when recording.</summary>
    Task<DefectChoicesDto> GetChoicesAsync(CancellationToken cancellationToken = default);

    /// <summary>All models with their number of defects and how many parts are mapped.</summary>
    Task<IReadOnlyList<ModelDefectSummaryDto>> ListModelSummariesAsync(string? search, CancellationToken cancellationToken = default);

    Task<ModelDefectDto> RecordAsync(RecordModelDefectRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<ModelDefectDto>> ListAsync(PageRequest page, ModelDefectFilter filter, CancellationToken cancellationToken = default);
    Task<ModelDefectDto> GetAsync(Guid defectId, CancellationToken cancellationToken = default);

    Task<ModelDefectDto> SetPhotoAsync(Guid defectId, byte[] content, CancellationToken cancellationToken = default);
    Task<ModelDefectPhotoDto> GetPhotoAsync(Guid defectId, CancellationToken cancellationToken = default);

    /// <summary>Reports a nonconformance (NCR) for a defect that has none yet, and links the two.</summary>
    Task<ModelDefectDto> RaiseNonconformanceAsync(Guid defectId, CancellationToken cancellationToken = default);

    Task<ModelDefectDto> ResolveAsync(Guid defectId, ResolveModelDefectRequest request, CancellationToken cancellationToken = default);
    Task<ModelDefectDto> CancelAsync(Guid defectId, ResolveModelDefectRequest request, CancellationToken cancellationToken = default);

    Task<ModelHeatMapDto> GetHeatMapAsync(Guid model3DId, ModelDefectFilter filter, HeatMapMetric metric, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ParetoItemDto>> GetParetoAsync(Guid model3DId, ModelDefectFilter filter, ParetoGrouping grouping, CancellationToken cancellationToken = default);
}

internal sealed class ModelDefectService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IDefectReasonCatalog reasonCatalog,
    IReasonCodeRecorder reasonRecorder,
    INonconformanceService nonconformances) : IModelDefectService
{
    private const string NumberPrefix = "MDF";

    public async Task<DefectChoicesDto> GetChoicesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Read, cancellationToken);
        var defectCodes = await db.DefectCodes
            .AsNoTracking()
            .Where(defectCode => defectCode.IsActive)
            .OrderBy(defectCode => defectCode.Code)
            .ToListAsync(cancellationToken);
        var defectTypes = defectCodes
            .Select(defectCode => new DefectChoiceDto(defectCode.Id, defectCode.Code, defectCode.Name, defectCode.Category, defectCode.DefaultSeverity))
            .ToList();
        var reasons = await reasonCatalog.ListAsync(cancellationToken);
        return new DefectChoicesDto(defectTypes, reasons);
    }

    public async Task<IReadOnlyList<ModelDefectSummaryDto>> ListModelSummariesAsync(string? search, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Read, cancellationToken);
        var models = db.Models3D.AsNoTracking().Where(model => model.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = QueryExtensions.LikePattern(search);
            models = models.Where(model =>
                EF.Functions.Like(model.Code.ToUpper(), pattern, "\\") || EF.Functions.Like(model.Name.ToUpper(), pattern, "\\"));
        }
        var modelList = await models.OrderBy(model => model.Code).Take(200).ToListAsync(cancellationToken);
        var defectCounts = await db.ModelDefects
            .AsNoTracking()
            .Where(defect => defect.Status != ModelDefectStatus.Cancelled)
            .GroupBy(defect => new { defect.Model3DId, defect.Status })
            .Select(group => new { group.Key.Model3DId, group.Key.Status, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var mappedPartCounts = await db.ModelComponentMappings
            .AsNoTracking()
            .Select(mapping => new { mapping.Model3DId, mapping.PartName })
            .Distinct()
            .ToListAsync(cancellationToken);
        var summaries = new List<ModelDefectSummaryDto>();
        foreach (var model in modelList)
        {
            var countsOfModel = defectCounts.Where(entry => entry.Model3DId == model.Id).ToList();
            var openDefects = countsOfModel.Where(entry => entry.Status == ModelDefectStatus.Open).Sum(entry => entry.Count);
            var totalDefects = countsOfModel.Sum(entry => entry.Count);
            var mappedParts = mappedPartCounts.Count(entry => entry.Model3DId == model.Id);
            summaries.Add(new ModelDefectSummaryDto(model.Id, model.Code, model.Name, openDefects, totalDefects, mappedParts, model.PartNameList.Count));
        }
        return summaries;
    }

    public async Task<ModelDefectDto> RecordAsync(RecordModelDefectRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Record, cancellationToken);
        var model = await db.Models3D.AsNoTracking().FirstOrDefaultAsync(existing => existing.Id == request.Model3DId, cancellationToken)
            ?? throw new NotFoundException("3D model", request.Model3DId);
        var partName = (request.PartName ?? string.Empty).Trim();
        if (!model.PartNameList.Contains(partName, StringComparer.Ordinal))
        {
            throw new ValidationFailedException("partName", $"The model {model.Code} has no part named '{partName}'.");
        }
        var defectCode = await db.DefectCodes.AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == request.DefectCodeId && existing.IsActive, cancellationToken)
            ?? throw new ValidationFailedException("defectCodeId", "Choose a defect type from the quality defect catalog.");
        var reasonCode = string.IsNullOrWhiteSpace(request.ReasonCode) ? null : request.ReasonCode.Trim().ToUpperInvariant();

        var context = await ResolveContextAsync(request, cancellationToken);
        request = request with
        {
            ProductionOrderId = context.ProductionOrderId,
            MaterialLotId = context.MaterialLotId,
            SerialUnitId = context.SerialUnitId,
        };
        var mapping = await FindBestMappingAsync(model.Id, partName, cancellationToken);
        var severity = request.Severity ?? defectCode.DefaultSeverity;
        var number = await NextNumberAsync(cancellationToken);
        var occurredAtUtc = request.OccurredAtUtc ?? clock.UtcNow;
        if (occurredAtUtc > clock.UtcNow.AddMinutes(5))
        {
            throw new ValidationFailedException("occurredAtUtc", "The time of the defect cannot be in the future.");
        }

        var data = new ModelDefectData(
            model.Id,
            partName,
            request.MarkerPosition,
            defectCode.Id,
            defectCode.Code,
            reasonCode,
            severity,
            request.Quantity,
            request.Notes,
            occurredAtUtc,
            mapping?.TargetKind,
            mapping?.TargetCode,
            request.ProductionOrderId,
            context.ProductionOrderNumber,
            request.MaterialLotId,
            context.LotNumber,
            request.SerialUnitId,
            context.SerialNumber,
            request.InspectionLotId);
        var defect = new ModelDefect(number, data, guard.ActorName);

        // The shared reason-code module checks the code (exists, active, allowed here, comment given), counts the event
        // for the cross-module Pareto and runs the quality rule of the code, which can raise a nonconformance.
        var resolution = await reasonRecorder.RecordAsync(
            new ReasonCapture(
                ReasonContext.ModelDefect,
                reasonCode,
                request.Notes,
                new ReasonEventFacts(
                    Quantity: request.Quantity,
                    MaterialId: await MappedMaterialIdAsync(mapping, cancellationToken),
                    MaterialLotId: request.MaterialLotId,
                    ProductionOrderId: request.ProductionOrderId,
                    SourceType: nameof(ModelDefect),
                    SourceId: defect.Id)),
            cancellationToken);
        defect.AttachReasonCode(resolution.ReasonCodeId);

        if (resolution.NonconformanceId is { } ruleNonconformanceId)
        {
            // The quality rule of the reason code already reported a nonconformance: link it, do not raise a second one.
            var ruleNonconformance = await db.Nonconformances.FindAsync([ruleNonconformanceId], cancellationToken);
            if (ruleNonconformance is not null)
            {
                defect.LinkNonconformance(ruleNonconformance.Id, ruleNonconformance.Number);
            }
        }
        else if (request.RaiseNonconformance)
        {
            var nonconformance = await RaiseNonconformanceForAsync(defect, model.Code, mapping, cancellationToken);
            defect.LinkNonconformance(nonconformance.Nonconformance.Id, nonconformance.Nonconformance.Number);
        }
        db.ModelDefects.Add(defect);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ModelDefect),
            defect.Id.ToString(),
            $"Defect {number} ({defect.DefectTypeCode}, {defect.Severity}) recorded on part {partName} of model {model.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(defect, model.Code);
    }

    public async Task<PagedResult<ModelDefectDto>> ListAsync(PageRequest page, ModelDefectFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Read, cancellationToken);
        var defects = ApplyFilter(db.ModelDefects.AsNoTracking(), filter);
        var total = await defects.CountAsync(cancellationToken);
        var pageOfDefects = await defects
            .OrderByDescending(defect => defect.OccurredAtUtc)
            .ThenByDescending(defect => defect.Number)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var modelCodes = await ModelCodesAsync(pageOfDefects.Select(defect => defect.Model3DId).Distinct().ToList(), cancellationToken);
        var items = pageOfDefects.Select(defect => ToDto(defect, modelCodes.GetValueOrDefault(defect.Model3DId, string.Empty))).ToList();
        return new PagedResult<ModelDefectDto>(items, total, page.SafePage, page.SafePageSize);
    }

    public async Task<ModelDefectDto> GetAsync(Guid defectId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Read, cancellationToken);
        var defect = await LoadDefectAsync(defectId, track: false, cancellationToken);
        return await ToDtoAsync(defect, cancellationToken);
    }

    public async Task<ModelDefectDto> SetPhotoAsync(Guid defectId, byte[] content, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Record, cancellationToken);
        var contentType = ImageFileKind.Detect(content)
            ?? throw new ValidationFailedException("photo", "The photo must be a PNG, JPEG or WebP image.");
        var defect = await LoadDefectAsync(defectId, track: true, cancellationToken);
        var existingPhoto = await db.ModelDefectPhotos.FirstOrDefaultAsync(photo => photo.ModelDefectId == defectId, cancellationToken);
        try
        {
            if (existingPhoto is null)
            {
                db.ModelDefectPhotos.Add(new ModelDefectPhoto(defectId, contentType, content));
            }
            else
            {
                existingPhoto.Replace(contentType, content);
            }
        }
        catch (Domain.Common.DomainException exception)
        {
            throw new ValidationFailedException("photo", exception.Message);
        }
        defect.MarkPhotoStored();
        audit.Record(AuditAction.Updated, nameof(ModelDefect), defect.Id.ToString(), $"Photo added to defect {defect.Number}");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(defect, cancellationToken);
    }

    public async Task<ModelDefectPhotoDto> GetPhotoAsync(Guid defectId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Read, cancellationToken);
        var photo = await db.ModelDefectPhotos.AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.ModelDefectId == defectId, cancellationToken)
            ?? throw new NotFoundException("Defect photo", defectId);
        return new ModelDefectPhotoDto(photo.ContentType, photo.Bytes);
    }

    public async Task<ModelDefectDto> RaiseNonconformanceAsync(Guid defectId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Record, cancellationToken);
        var defect = await LoadDefectAsync(defectId, track: true, cancellationToken);
        if (defect.NonconformanceId is not null)
        {
            throw new ConflictException($"Defect {defect.Number} is already linked to nonconformance {defect.NonconformanceNumber}.");
        }
        var modelCode = (await ModelCodesAsync([defect.Model3DId], cancellationToken)).GetValueOrDefault(defect.Model3DId, string.Empty);
        var mapping = defect.ComponentKind is { } kind && defect.ComponentCode is { } code
            ? new ModelComponentMapping(defect.Model3DId, defect.PartName, kind, code, null, ComponentMappingSource.Manual, null)
            : null;
        var nonconformance = await RaiseNonconformanceForAsync(defect, modelCode, mapping, cancellationToken);
        defect.LinkNonconformance(nonconformance.Nonconformance.Id, nonconformance.Nonconformance.Number);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ModelDefect),
            defect.Id.ToString(),
            $"Defect {defect.Number} linked to nonconformance {nonconformance.Nonconformance.Number}");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(defect, cancellationToken);
    }

    public async Task<ModelDefectDto> ResolveAsync(Guid defectId, ResolveModelDefectRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Resolve, cancellationToken);
        var defect = await LoadDefectAsync(defectId, track: true, cancellationToken);
        defect.Resolve(request.Comment, clock.UtcNow, guard.ActorName);
        audit.Record(AuditAction.BusinessEvent, nameof(ModelDefect), defect.Id.ToString(), $"Defect {defect.Number} resolved ({defect.ResolutionComment})");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(defect, cancellationToken);
    }

    public async Task<ModelDefectDto> CancelAsync(Guid defectId, ResolveModelDefectRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Resolve, cancellationToken);
        var defect = await LoadDefectAsync(defectId, track: true, cancellationToken);
        defect.Cancel(request.Comment, clock.UtcNow, guard.ActorName);
        audit.Record(AuditAction.BusinessEvent, nameof(ModelDefect), defect.Id.ToString(), $"Defect {defect.Number} cancelled ({defect.ResolutionComment})");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(defect, cancellationToken);
    }

    public async Task<ModelHeatMapDto> GetHeatMapAsync(
        Guid model3DId,
        ModelDefectFilter filter,
        HeatMapMetric metric,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Read, cancellationToken);
        var model = await db.Models3D.AsNoTracking().FirstOrDefaultAsync(existing => existing.Id == model3DId, cancellationToken)
            ?? throw new NotFoundException("3D model", model3DId);
        var rows = await AnalysisRowsAsync(model3DId, filter, cancellationToken);
        var parts = DefectAnalysis.BuildHeatMap(model.PartNameList, rows, metric);
        return new ModelHeatMapDto(model.Id, metric, rows.Count, parts);
    }

    public async Task<IReadOnlyList<ParetoItemDto>> GetParetoAsync(
        Guid model3DId,
        ModelDefectFilter filter,
        ParetoGrouping grouping,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Read, cancellationToken);
        var modelExists = await db.Models3D.AsNoTracking().AnyAsync(existing => existing.Id == model3DId, cancellationToken);
        if (!modelExists)
        {
            throw new NotFoundException("3D model", model3DId);
        }
        var rows = await AnalysisRowsAsync(model3DId, filter, cancellationToken);
        return DefectAnalysis.BuildPareto(rows, grouping);
    }

    // ---- helpers ----------------------------------------------------------------------------------

    /// <summary>Cancelled defects never count. Status filter in the request is ignored for analysis except Resolved/Open.</summary>
    private async Task<IReadOnlyList<DefectAnalysisRow>> AnalysisRowsAsync(Guid model3DId, ModelDefectFilter filter, CancellationToken cancellationToken)
    {
        var scopedFilter = filter with { Model3DId = model3DId };
        var defects = ApplyFilter(db.ModelDefects.AsNoTracking(), scopedFilter);
        if (scopedFilter.Status is null)
        {
            defects = defects.Where(defect => defect.Status != ModelDefectStatus.Cancelled);
        }
        return await defects
            .Select(defect => new DefectAnalysisRow(
                defect.PartName, defect.DefectTypeCode, defect.ReasonCode, defect.Severity, defect.Quantity, defect.ComponentCode))
            .ToListAsync(cancellationToken);
    }

    private static IQueryable<ModelDefect> ApplyFilter(IQueryable<ModelDefect> defects, ModelDefectFilter filter)
    {
        if (filter.Model3DId is { } model3DId)
        {
            defects = defects.Where(defect => defect.Model3DId == model3DId);
        }
        if (!string.IsNullOrWhiteSpace(filter.PartName))
        {
            var partName = filter.PartName.Trim();
            defects = defects.Where(defect => defect.PartName == partName);
        }
        if (filter.From is { } from)
        {
            defects = defects.Where(defect => defect.OccurredAtUtc >= from);
        }
        if (filter.To is { } to)
        {
            defects = defects.Where(defect => defect.OccurredAtUtc < to);
        }
        if (!string.IsNullOrWhiteSpace(filter.ProductionOrderNumber))
        {
            var orderNumber = filter.ProductionOrderNumber.Trim();
            defects = defects.Where(defect => defect.ProductionOrderNumber == orderNumber);
        }
        if (!string.IsNullOrWhiteSpace(filter.LotNumber))
        {
            var lotNumber = filter.LotNumber.Trim();
            defects = defects.Where(defect => defect.LotNumber == lotNumber);
        }
        if (!string.IsNullOrWhiteSpace(filter.SerialNumber))
        {
            var serialNumber = filter.SerialNumber.Trim();
            defects = defects.Where(defect => defect.SerialNumber == serialNumber);
        }
        if (filter.Status is { } status)
        {
            defects = defects.Where(defect => defect.Status == status);
        }
        if (filter.Severity is { } severity)
        {
            defects = defects.Where(defect => defect.Severity == severity);
        }
        return defects;
    }

    private sealed record DefectContext(
        Guid? ProductionOrderId,
        string? ProductionOrderNumber,
        Guid? MaterialLotId,
        string? LotNumber,
        Guid? SerialUnitId,
        string? SerialNumber);

    /// <summary>
    /// Checks the order, lot, serial number and inspection lot of a defect and returns their ids and numbers. Each can be
    /// given by id or by number (what an inspector reads from the paperwork or scans).
    /// </summary>
    private async Task<DefectContext> ResolveContextAsync(RecordModelDefectRequest request, CancellationToken cancellationToken)
    {
        var productionOrderId = request.ProductionOrderId;
        var productionOrderNumber = (string?)null;
        if (productionOrderId is null && !string.IsNullOrWhiteSpace(request.ProductionOrderNumber))
        {
            var wantedNumber = request.ProductionOrderNumber.Trim().ToUpperInvariant();
            var found = await db.ProductionOrders.AsNoTracking()
                .Where(order => order.Number == wantedNumber).Select(order => new { order.Id, order.Number }).FirstOrDefaultAsync(cancellationToken)
                ?? throw new ValidationFailedException("productionOrderNumber", $"Production order {wantedNumber} not found.");
            productionOrderId = found.Id;
            productionOrderNumber = found.Number;
        }
        else if (productionOrderId is { } orderId)
        {
            productionOrderNumber = await db.ProductionOrders.AsNoTracking()
                .Where(order => order.Id == orderId).Select(order => order.Number).FirstOrDefaultAsync(cancellationToken)
                ?? throw new ValidationFailedException("productionOrderId", "Production order not found.");
        }

        var materialLotId = request.MaterialLotId;
        var lotNumber = (string?)null;
        if (materialLotId is null && !string.IsNullOrWhiteSpace(request.MaterialLotNumber))
        {
            var wantedLotNumber = request.MaterialLotNumber.Trim();
            var lots = await db.MaterialLots.AsNoTracking()
                .Where(lot => lot.LotNumber == wantedLotNumber).Select(lot => new { lot.Id, lot.LotNumber }).Take(2).ToListAsync(cancellationToken);
            if (lots.Count == 0)
            {
                throw new ValidationFailedException("materialLotNumber", $"Lot {wantedLotNumber} not found.");
            }
            if (lots.Count > 1)
            {
                throw new ValidationFailedException("materialLotNumber", $"Lot number {wantedLotNumber} exists for more than one material; choose the lot by its id.");
            }
            materialLotId = lots[0].Id;
            lotNumber = lots[0].LotNumber;
        }
        else if (materialLotId is { } lotId)
        {
            lotNumber = await db.MaterialLots.AsNoTracking()
                .Where(lot => lot.Id == lotId).Select(lot => lot.LotNumber).FirstOrDefaultAsync(cancellationToken)
                ?? throw new ValidationFailedException("materialLotId", "Lot not found.");
        }

        var serialUnitId = request.SerialUnitId;
        var serialNumber = (string?)null;
        if (serialUnitId is null && !string.IsNullOrWhiteSpace(request.SerialNumber))
        {
            var wantedSerialNumber = request.SerialNumber.Trim();
            var serials = await db.SerialUnits.AsNoTracking()
                .Where(serialUnit => serialUnit.SerialNumber == wantedSerialNumber)
                .Select(serialUnit => new { serialUnit.Id, serialUnit.SerialNumber }).Take(2).ToListAsync(cancellationToken);
            if (serials.Count == 0)
            {
                throw new ValidationFailedException("serialNumber", $"Serial number {wantedSerialNumber} not found.");
            }
            if (serials.Count > 1)
            {
                throw new ValidationFailedException("serialNumber", $"Serial number {wantedSerialNumber} exists for more than one material; choose it by its id.");
            }
            serialUnitId = serials[0].Id;
            serialNumber = serials[0].SerialNumber;
        }
        else if (serialUnitId is { } serialId)
        {
            serialNumber = await db.SerialUnits.AsNoTracking()
                .Where(serialUnit => serialUnit.Id == serialId).Select(serialUnit => serialUnit.SerialNumber).FirstOrDefaultAsync(cancellationToken)
                ?? throw new ValidationFailedException("serialUnitId", "Serial number not found.");
        }

        if (request.InspectionLotId is { } inspectionLotId)
        {
            var inspectionLotExists = await db.InspectionLots.AsNoTracking().AnyAsync(lot => lot.Id == inspectionLotId, cancellationToken);
            if (!inspectionLotExists)
            {
                throw new ValidationFailedException("inspectionLotId", "Inspection lot not found.");
            }
        }
        return new DefectContext(productionOrderId, productionOrderNumber, materialLotId, lotNumber, serialUnitId, serialNumber);
    }

    /// <summary>The mapping of a part that describes it best: a BOM component first, then any other.</summary>
    private async Task<ModelComponentMapping?> FindBestMappingAsync(Guid model3DId, string partName, CancellationToken cancellationToken)
    {
        var mappings = await db.ModelComponentMappings.AsNoTracking()
            .Where(mapping => mapping.Model3DId == model3DId && mapping.PartName == partName)
            .OrderBy(mapping => mapping.TargetKind)
            .ToListAsync(cancellationToken);
        return mappings.FirstOrDefault();
    }

    private async Task<NonconformanceDetailDto> RaiseNonconformanceForAsync(
        ModelDefect defect,
        string modelCode,
        ModelComponentMapping? mapping,
        CancellationToken cancellationToken)
    {
        // The material of a mapped BOM component is given only when no lot is named: the lot decides the material.
        var materialId = defect.MaterialLotId is null ? await MappedMaterialIdAsync(mapping, cancellationToken) : null;
        var description = $"Found on part '{defect.PartName}' of 3D model {modelCode}"
            + (defect.MarkerPosition is null ? "" : $" at {defect.MarkerPosition}")
            + $". Defect type {defect.DefectTypeCode}"
            + (defect.ReasonCode is null ? "" : $", reason {defect.ReasonCode}")
            + (string.IsNullOrWhiteSpace(defect.Notes) ? "." : $". {defect.Notes}");
        var request = new RaiseNonconformanceRequest(
            $"3D defect {defect.Number}: {defect.PartName}",
            description,
            NonconformanceSource.InProcess,
            defect.Severity,
            defect.DefectCodeId,
            null,
            materialId,
            defect.MaterialLotId,
            defect.SerialUnitId,
            defect.ProductionOrderId,
            null,
            null,
            null,
            defect.Quantity,
            null);
        return await nonconformances.RaiseAsync(request, cancellationToken);
    }

    /// <summary>The material a part stands for, when it is mapped to a BOM component.</summary>
    private async Task<Guid?> MappedMaterialIdAsync(ModelComponentMapping? mapping, CancellationToken cancellationToken)
    {
        if (mapping is not { TargetKind: ComponentTargetKind.BomComponent })
        {
            return null;
        }
        var materialCode = mapping.TargetCode;
        return await db.Materials.AsNoTracking()
            .Where(material => material.Code == materialCode).Select(material => (Guid?)material.Id).FirstOrDefaultAsync(cancellationToken);
    }

    private Task<string> NextNumberAsync(CancellationToken cancellationToken)
    {
        var storedNumbers = db.ModelDefects.IgnoreQueryFilters().Select(defect => defect.Number);
        var pendingNumbers = db.ModelDefects.Local.Select(defect => defect.Number);
        return DocumentNumbering.NextAsync(NumberPrefix, clock.UtcNow, storedNumbers, pendingNumbers, cancellationToken);
    }

    private async Task<ModelDefect> LoadDefectAsync(Guid defectId, bool track, CancellationToken cancellationToken)
    {
        var defects = track ? db.ModelDefects.AsQueryable() : db.ModelDefects.AsNoTracking();
        return await defects.FirstOrDefaultAsync(existing => existing.Id == defectId, cancellationToken)
            ?? throw new NotFoundException("Model defect", defectId);
    }

    private async Task<Dictionary<Guid, string>> ModelCodesAsync(IReadOnlyCollection<Guid> modelIds, CancellationToken cancellationToken)
    {
        return await db.Models3D.AsNoTracking()
            .Where(model => modelIds.Contains(model.Id))
            .ToDictionaryAsync(model => model.Id, model => model.Code, cancellationToken);
    }

    private async Task<ModelDefectDto> ToDtoAsync(ModelDefect defect, CancellationToken cancellationToken)
    {
        var modelCodes = await ModelCodesAsync([defect.Model3DId], cancellationToken);
        return ToDto(defect, modelCodes.GetValueOrDefault(defect.Model3DId, string.Empty));
    }

    private static ModelDefectDto ToDto(ModelDefect defect, string modelCode) => new(
        defect.Id,
        defect.Number,
        defect.Model3DId,
        modelCode,
        defect.PartName,
        defect.MarkerPosition,
        defect.DefectTypeCode,
        defect.ReasonCode,
        defect.Severity,
        defect.Quantity,
        defect.Notes,
        defect.OccurredAtUtc,
        defect.Status,
        defect.ReportedBy,
        defect.ComponentKind,
        defect.ComponentCode,
        defect.ProductionOrderNumber,
        defect.LotNumber,
        defect.SerialNumber,
        defect.InspectionLotId,
        defect.NonconformanceId,
        defect.NonconformanceNumber,
        defect.HasPhoto,
        defect.ResolutionComment);
}

/// <summary>Recognizes image files by their first bytes (the file name and the header sent by the browser are not trusted).</summary>
internal static class ImageFileKind
{
    public static string? Detect(byte[] content)
    {
        if (content.Length >= 8 && content[0] == 0x89 && content[1] == 0x50 && content[2] == 0x4E && content[3] == 0x47)
        {
            return "image/png";
        }
        if (content.Length >= 3 && content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF)
        {
            return "image/jpeg";
        }
        var isRiff = content.Length >= 12 && content[0] == 'R' && content[1] == 'I' && content[2] == 'F' && content[3] == 'F';
        if (isRiff && content[8] == 'W' && content[9] == 'E' && content[10] == 'B' && content[11] == 'P')
        {
            return "image/webp";
        }
        return null;
    }
}
