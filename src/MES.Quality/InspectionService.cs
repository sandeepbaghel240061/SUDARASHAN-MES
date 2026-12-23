using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Inventory;
using MES.Domain.Quality;
using MES.Domain.ReasonCodes;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Quality;

public interface IInspectionService
{
    Task<PagedResult<InspectionLotSummaryDto>> ListAsync(
        PageRequest page,
        InspectionLotFilter filter,
        CancellationToken cancellationToken = default);

    Task<InspectionLotDetailDto> GetAsync(Guid inspectionLotId, CancellationToken cancellationToken = default);

    /// <summary>Inspection lots and nonconformances of one material lot.</summary>
    Task<LotQualityDto> LotQualityAsync(Guid materialLotId, CancellationToken cancellationToken = default);

    Task<InspectionLotDetailDto> CreateAsync(CreateInspectionLotRequest request, CancellationToken cancellationToken = default);

    Task<InspectionLotDetailDto> RecordMeasurementsAsync(
        Guid inspectionLotId,
        Guid resultId,
        RecordMeasurementsRequest request,
        CancellationToken cancellationToken = default);

    Task<InspectionLotDetailDto> RecordAttributeAsync(
        Guid inspectionLotId,
        Guid resultId,
        RecordAttributeRequest request,
        CancellationToken cancellationToken = default);

    Task<InspectionLotDetailDto> ResetResultAsync(
        Guid inspectionLotId,
        Guid resultId,
        string? reason,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The usage decision. Accept releases a material lot in quarantine; reject rejects the lot and opens a
    /// nonconformance; accept with deviation releases the lot under a concession recorded as a nonconformance.
    /// </summary>
    Task<InspectionLotDetailDto> DecideAsync(
        Guid inspectionLotId,
        UsageDecisionRequest request,
        CancellationToken cancellationToken = default);

    Task<InspectionLotDetailDto> CancelAsync(Guid inspectionLotId, string? reason, CancellationToken cancellationToken = default);
}

/// <summary>Inspection lots: results recording, usage decisions and their effect on material lots.</summary>
internal sealed class InspectionService(
    QualityData data,
    InspectionLotFactory factory,
    MeasurementReader measurementReader,
    IAccessGuard guard,
    IAuditTrail audit,
    IReasonCodeRecorder reasonCodeRecorder) : IInspectionService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<InspectionLotSummaryDto>> ListAsync(
        PageRequest page,
        InspectionLotFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var inspectionLots = Filtered(filter);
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
            inspectionLots = inspectionLots.Where(inspectionLot => EF.Functions.Like(inspectionLot.Number.ToUpper(), pattern, "\\")
                || matchingMaterialIds.Contains(inspectionLot.MaterialId)
                || matchingLotIds.Contains(inspectionLot.MaterialLotId));
        }
        var totalCount = await inspectionLots.CountAsync(cancellationToken);
        var pageOfLots = await inspectionLots
            .Include(inspectionLot => inspectionLot.Results)
            .OrderByDescending(inspectionLot => inspectionLot.CreatedOnUtc)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
        var summaries = await data.InspectionLotSummariesAsync(pageOfLots, cancellationToken);
        return new PagedResult<InspectionLotSummaryDto>(summaries, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<InspectionLotDetailDto> GetAsync(Guid inspectionLotId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var inspectionLot = await Db.InspectionLots
            .AsNoTracking()
            .Include(existing => existing.Results)
            .FirstOrDefaultAsync(existing => existing.Id == inspectionLotId, cancellationToken)
            ?? throw new NotFoundException("Inspection lot", inspectionLotId);
        return await DetailAsync(inspectionLot, cancellationToken);
    }

    public async Task<LotQualityDto> LotQualityAsync(Guid materialLotId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var inspectionLots = await Db.InspectionLots
            .AsNoTracking()
            .Include(inspectionLot => inspectionLot.Results)
            .Where(inspectionLot => inspectionLot.MaterialLotId == materialLotId)
            .OrderByDescending(inspectionLot => inspectionLot.CreatedOnUtc)
            .ToListAsync(cancellationToken);
        var nonconformances = await Db.Nonconformances
            .AsNoTracking()
            .Where(nonconformance => nonconformance.MaterialLotId == materialLotId)
            .OrderByDescending(nonconformance => nonconformance.ReportedAtUtc)
            .ToListAsync(cancellationToken);
        return new LotQualityDto(
            await data.InspectionLotSummariesAsync(inspectionLots, cancellationToken),
            await data.NonconformanceSummariesAsync(nonconformances, cancellationToken));
    }

    public async Task<InspectionLotDetailDto> CreateAsync(
        CreateInspectionLotRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Inspect, cancellationToken);
        if (request.LotQuantity <= 0)
        {
            throw new ValidationFailedException("lotQuantity", "Lot quantity must be greater than zero.");
        }
        var plan = await Db.InspectionPlans
            .AsNoTracking()
            .Include(existing => existing.Characteristics)
            .FirstOrDefaultAsync(existing => existing.Id == request.InspectionPlanId, cancellationToken)
            ?? throw new ValidationFailedException("inspectionPlanId", "Inspection plan not found.");
        if (plan.InspectionType != request.InspectionType)
        {
            throw new ValidationFailedException(
                "inspectionPlanId",
                $"Plan {plan.Code} is an {plan.InspectionType} plan, not {request.InspectionType}.");
        }
        Guid? supplierId = null;
        Guid? productionOrderId = request.ProductionOrderId;
        Guid? plantId = request.PlantId;
        if (request.MaterialLotId is { } materialLotId)
        {
            var lot = await Db.MaterialLots
                .AsNoTracking()
                .FirstOrDefaultAsync(existingLot => existingLot.Id == materialLotId, cancellationToken)
                ?? throw new ValidationFailedException("materialLotId", "Lot not found.");
            if (lot.MaterialId != request.MaterialId)
            {
                throw new ValidationFailedException("materialLotId", $"Lot {lot.LotNumber} is of another material.");
            }
            supplierId = lot.SupplierId;
            productionOrderId ??= lot.ProductionOrderId;
        }
        if (productionOrderId is { } orderId)
        {
            var order = await Db.ProductionOrders
                .AsNoTracking()
                .Where(existingOrder => existingOrder.Id == orderId)
                .Select(existingOrder => new { existingOrder.PlantId })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new ValidationFailedException("productionOrderId", "Production order not found.");
            plantId ??= order.PlantId;
        }
        var unitId = await Db.Materials
            .AsNoTracking()
            .Where(material => material.Id == request.MaterialId)
            .Select(material => (Guid?)material.BaseUomId)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new ValidationFailedException("materialId", "Material not found.");
        var subject = new InspectionLotSubject(
            request.InspectionType,
            request.MaterialId,
            plantId,
            request.MaterialLotId,
            productionOrderId,
            supplierId,
            request.LotQuantity,
            unitId,
            request.Reference);
        var inspectionLot = await factory.CreateAsync(subject, plan, guard.ActorName, cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(inspectionLot, cancellationToken);
    }

    public async Task<InspectionLotDetailDto> RecordMeasurementsAsync(
        Guid inspectionLotId,
        Guid resultId,
        RecordMeasurementsRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Inspect, cancellationToken);
        await data.EnsureDefectCodeAsync(request.DefectCodeId, cancellationToken);
        var inspectionLot = await LoadAsync(inspectionLotId, cancellationToken);
        var values = request.Values ?? [];
        var now = data.Now;
        var result = inspectionLot.RecordMeasurements(
            resultId,
            values,
            request.DefectCodeId,
            request.Comment,
            now,
            guard.ActorName);
        for (var index = 0; index < values.Count; index++)
        {
            string? serialNumber = null;
            if (request.SerialNumbers is { } serialNumbers && index < serialNumbers.Count)
            {
                serialNumber = serialNumbers[index];
            }
            var measurement = new QualityMeasurement(
                ContextOf(inspectionLot, result),
                index + 1,
                values[index],
                null,
                serialNumber,
                request.DefectCodeId,
                null,
                now,
                guard.ActorName);
            Db.QualityMeasurements.Add(measurement);
        }
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(inspectionLot, cancellationToken);
    }

    public async Task<InspectionLotDetailDto> RecordAttributeAsync(
        Guid inspectionLotId,
        Guid resultId,
        RecordAttributeRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Inspect, cancellationToken);
        await data.EnsureDefectCodeAsync(request.DefectCodeId, cancellationToken);
        var inspectionLot = await LoadAsync(inspectionLotId, cancellationToken);
        var now = data.Now;
        var result = inspectionLot.RecordAttribute(
            resultId,
            request.InspectedCount,
            request.DefectiveCount,
            request.DefectCodeId,
            request.Comment,
            now,
            guard.ActorName);
        // One summary measurement keeps the attribute result in the measurement history as well.
        var measurement = new QualityMeasurement(
            ContextOf(inspectionLot, result),
            1,
            null,
            result.Verdict == InspectionVerdict.Pass,
            null,
            request.DefectCodeId,
            $"{request.DefectiveCount} of {request.InspectedCount} defective",
            now,
            guard.ActorName);
        Db.QualityMeasurements.Add(measurement);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(inspectionLot, cancellationToken);
    }

    public async Task<InspectionLotDetailDto> ResetResultAsync(
        Guid inspectionLotId,
        Guid resultId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Inspect, cancellationToken);
        var inspectionLot = await LoadAsync(inspectionLotId, cancellationToken);
        var result = inspectionLot.ResetResult(resultId, reason, guard.ActorName);
        var earlierMeasurements = await Db.QualityMeasurements
            .Where(measurement => measurement.InspectionResultId == resultId && measurement.IsValid)
            .ToListAsync(cancellationToken);
        foreach (var measurement in earlierMeasurements)
        {
            measurement.Invalidate();
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(InspectionLot),
            inspectionLot.Id.ToString(),
            $"Inspection lot {inspectionLot.Number}: result of {result.Name} reset ({result.LastResetReason}); {earlierMeasurements.Count} measurement(s) marked invalid");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(inspectionLot, cancellationToken);
    }

    public async Task<InspectionLotDetailDto> DecideAsync(
        Guid inspectionLotId,
        UsageDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Decide, cancellationToken);
        var inspectionLot = await LoadAsync(inspectionLotId, cancellationToken);
        if (request.Version is { } expectedVersion)
        {
            Db.ExpectVersion(inspectionLot, expectedVersion);
        }
        var now = data.Now;
        var actor = guard.ActorName;
        inspectionLot.Decide(request.Decision, request.Reason, now, actor);

        MaterialLot? materialLot = null;
        if (inspectionLot.MaterialLotId is { } materialLotId)
        {
            materialLot = await Db.MaterialLots.FirstOrDefaultAsync(lot => lot.Id == materialLotId, cancellationToken);
        }
        var lotEffect = "";
        switch (request.Decision)
        {
            case UsageDecision.Accept:
            case UsageDecision.AcceptWithDeviation:
                lotEffect = ReleaseLot(inspectionLot, materialLot, now, actor);
                break;
            case UsageDecision.Reject:
                lotEffect = RejectLot(inspectionLot, materialLot, now, actor);
                break;
        }
        if (request.Decision is UsageDecision.Reject or UsageDecision.AcceptWithDeviation)
        {
            var nonconformance = await OpenNonconformanceAsync(inspectionLot, materialLot, now, actor, cancellationToken);
            inspectionLot.LinkNonconformance(nonconformance.Id);
            lotEffect = lotEffect + $"; nonconformance {nonconformance.Number} opened";
            var reasonResolution = await reasonCodeRecorder.RecordAsync(
                new ReasonCapture(
                    ReasonContext.InspectionDecision,
                    request.ReasonCode,
                    request.Reason,
                    new ReasonEventFacts(
                        MaterialId: inspectionLot.MaterialId,
                        MaterialLotId: inspectionLot.MaterialLotId,
                        NonconformanceId: nonconformance.Id,
                        SourceType: nameof(InspectionLot),
                        SourceId: inspectionLot.Id)),
                cancellationToken);
            nonconformance.LinkReasonCode(reasonResolution.ReasonCodeId);
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(InspectionLot),
            inspectionLot.Id.ToString(),
            $"Inspection lot {inspectionLot.Number}: usage decision {request.Decision}{lotEffect}");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(inspectionLot, cancellationToken);
    }

    public async Task<InspectionLotDetailDto> CancelAsync(
        Guid inspectionLotId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Decide, cancellationToken);
        var inspectionLot = await LoadAsync(inspectionLotId, cancellationToken);
        inspectionLot.Cancel(reason);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(InspectionLot),
            inspectionLot.Id.ToString(),
            $"Inspection lot {inspectionLot.Number} cancelled ({inspectionLot.CancelReason})");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(inspectionLot, cancellationToken);
    }

    // ---- decision effects -----------------------------------------------------------------------

    private static string ReleaseLot(InspectionLot inspectionLot, MaterialLot? materialLot, DateTimeOffset now, string actor)
    {
        if (materialLot is null)
        {
            return "";
        }
        if (materialLot.Status != LotStatus.Quarantine)
        {
            // A blocked lot stays blocked: the block may come from a recall or another nonconformance.
            return $"; lot {materialLot.LotNumber} left {materialLot.Status}";
        }
        var reason = $"Inspection lot {inspectionLot.Number}: {inspectionLot.Decision}";
        QualityData.ApplyLotStatus(materialLot, LotStatus.Released, reason, now, actor);
        return $"; lot {materialLot.LotNumber} released";
    }

    private static string RejectLot(InspectionLot inspectionLot, MaterialLot? materialLot, DateTimeOffset now, string actor)
    {
        if (materialLot is null || materialLot.Status == LotStatus.Rejected)
        {
            return "";
        }
        var reason = $"Inspection lot {inspectionLot.Number} rejected: {inspectionLot.DecisionReason}";
        if (reason.Length > 500)
        {
            reason = reason[..500];
        }
        QualityData.ApplyLotStatus(materialLot, LotStatus.Rejected, reason, now, actor);
        return $"; lot {materialLot.LotNumber} rejected";
    }

    private async Task<Nonconformance> OpenNonconformanceAsync(
        InspectionLot inspectionLot,
        MaterialLot? materialLot,
        DateTimeOffset now,
        string actor,
        CancellationToken cancellationToken)
    {
        var failedResults = inspectionLot.Results
            .Where(result => result.Verdict == InspectionVerdict.Fail)
            .OrderBy(result => result.Severity)
            .ToList();
        var worstFailure = failedResults.FirstOrDefault();
        DefectSeverity severity;
        if (worstFailure is not null)
        {
            severity = worstFailure.Severity;
        }
        else if (inspectionLot.Decision == UsageDecision.Reject)
        {
            severity = DefectSeverity.Major;
        }
        else
        {
            severity = DefectSeverity.Minor;
        }
        var failedNames = string.Join(", ", failedResults.Select(result => $"{result.Name} ({result.DefectiveCount} of {result.InspectedCount} defective)"));
        var isRejected = inspectionLot.Decision == UsageDecision.Reject;
        var title = isRejected
            ? $"Inspection lot {inspectionLot.Number} rejected"
            : $"Inspection lot {inspectionLot.Number} accepted with deviation";
        var description = (failedNames.Length > 0 ? $"Failed: {failedNames}. " : "") + inspectionLot.DecisionReason;
        var nonconformanceData = new NonconformanceData(
            title,
            description,
            SourceOf(inspectionLot.InspectionType),
            severity,
            worstFailure?.DefectCodeId,
            inspectionLot.PlantId,
            inspectionLot.MaterialId,
            inspectionLot.MaterialLotId,
            null,
            inspectionLot.ProductionOrderId,
            null,
            inspectionLot.Id,
            null,
            inspectionLot.SupplierId,
            null,
            inspectionLot.LotQuantity,
            isRejected
                ? (materialLot is null ? "Rejected by usage decision" : $"Lot {materialLot.LotNumber} rejected by usage decision")
                : null);
        var number = await data.NextNonconformanceNumberAsync(cancellationToken);
        var nonconformance = new Nonconformance(number, nonconformanceData, now, actor);
        if (!isRejected)
        {
            // The concession is the disposition: the material is used as it is.
            nonconformance.Dispose(NonconformanceDisposition.UseAsIs, inspectionLot.DecisionReason, now, actor);
        }
        Db.Nonconformances.Add(nonconformance);
        return nonconformance;
    }

    private static NonconformanceSource SourceOf(InspectionType inspectionType)
    {
        switch (inspectionType)
        {
            case InspectionType.Incoming:
                return NonconformanceSource.IncomingInspection;
            case InspectionType.Final:
                return NonconformanceSource.FinalInspection;
            default:
                return NonconformanceSource.InProcess;
        }
    }

    // ---- helpers --------------------------------------------------------------------------------

    private IQueryable<InspectionLot> Filtered(InspectionLotFilter filter)
    {
        var inspectionLots = Db.InspectionLots.AsNoTracking();
        if (filter.Status is { } status)
        {
            inspectionLots = inspectionLots.Where(inspectionLot => inspectionLot.Status == status);
        }
        if (filter.OpenOnly)
        {
            inspectionLots = inspectionLots.Where(inspectionLot => inspectionLot.Status != InspectionLotStatus.Decided
                && inspectionLot.Status != InspectionLotStatus.Cancelled);
        }
        if (filter.InspectionType is { } inspectionType)
        {
            inspectionLots = inspectionLots.Where(inspectionLot => inspectionLot.InspectionType == inspectionType);
        }
        if (filter.MaterialId is { } materialId)
        {
            inspectionLots = inspectionLots.Where(inspectionLot => inspectionLot.MaterialId == materialId);
        }
        if (filter.MaterialLotId is { } materialLotId)
        {
            inspectionLots = inspectionLots.Where(inspectionLot => inspectionLot.MaterialLotId == materialLotId);
        }
        if (filter.ProductionOrderId is { } productionOrderId)
        {
            inspectionLots = inspectionLots.Where(inspectionLot => inspectionLot.ProductionOrderId == productionOrderId);
        }
        return inspectionLots;
    }

    private async Task<InspectionLot> LoadAsync(Guid inspectionLotId, CancellationToken cancellationToken)
    {
        return await Db.InspectionLots
            .Include(existing => existing.Results)
            .FirstOrDefaultAsync(existing => existing.Id == inspectionLotId, cancellationToken)
            ?? throw new NotFoundException("Inspection lot", inspectionLotId);
    }

    private static MeasurementContext ContextOf(InspectionLot inspectionLot, InspectionResult result)
    {
        return new MeasurementContext(
            MeasurementSource.InspectionLot,
            inspectionLot.MaterialId,
            inspectionLot.PlantId,
            inspectionLot.Id,
            result.Id,
            result.InspectionCharacteristicId,
            inspectionLot.ProductionOrderId,
            null,
            null,
            null,
            result.Name,
            result.LowerLimit,
            result.UpperLimit);
    }

    private async Task<InspectionLotDetailDto> DetailAsync(InspectionLot inspectionLot, CancellationToken cancellationToken)
    {
        var summary = (await data.InspectionLotSummariesAsync([inspectionLot], cancellationToken))[0];
        var measurementRows = await measurementReader.ReadAsync(
            new QualityMeasurementQuery(Guid.Empty, null, null, inspectionLot.Id, null, null, null, false, 5000),
            cancellationToken);
        var measurementsByResult = measurementRows
            .Where(row => row.Measurement.InspectionResultId is not null)
            .GroupBy(row => row.Measurement.InspectionResultId!.Value)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.Measurement.RecordedAtUtc)
                .ThenBy(row => row.Measurement.SampleNumber)
                .Select(MeasurementReader.ToDto)
                .ToList());
        var defectCodeIds = inspectionLot.Results
            .Where(result => result.DefectCodeId is not null)
            .Select(result => result.DefectCodeId!.Value)
            .Distinct()
            .ToList();
        var uomIds = inspectionLot.Results
            .Where(result => result.UomId is not null)
            .Select(result => result.UomId!.Value)
            .Distinct()
            .ToList();
        var defectCodes = await data.DefectCodesAsync(defectCodeIds, cancellationToken);
        var uomCodes = await data.UomCodesAsync(uomIds, cancellationToken);
        var results = new List<InspectionResultDto>();
        foreach (var result in inspectionLot.Results.OrderBy(existing => existing.Sequence))
        {
            results.Add(new InspectionResultDto(
                result.Id,
                result.Sequence,
                result.Name,
                result.Type,
                result.NominalValue,
                result.LowerLimit,
                result.UpperLimit,
                result.UomId is { } uomId ? uomCodes.GetValueOrDefault(uomId) : null,
                result.Severity,
                result.IsMandatory,
                result.IsSpcRelevant,
                result.InspectionMethod,
                result.Instructions,
                result.SampleSize,
                result.AcceptanceNumber,
                result.InspectedCount,
                result.DefectiveCount,
                result.MeanValue,
                result.MinimumValue,
                result.MaximumValue,
                result.Verdict,
                result.DefectCodeId,
                result.DefectCodeId is { } defectCodeId ? defectCodes.GetValueOrDefault(defectCodeId)?.Code : null,
                result.Comment,
                result.RecordedBy,
                result.RecordedAtUtc,
                result.ResetCount,
                result.LastResetReason,
                measurementsByResult.GetValueOrDefault(result.Id) ?? []));
        }
        string? nonconformanceNumber = null;
        if (inspectionLot.NonconformanceId is { } nonconformanceId)
        {
            nonconformanceNumber = await Db.Nonconformances
                .AsNoTracking()
                .Where(nonconformance => nonconformance.Id == nonconformanceId)
                .Select(nonconformance => nonconformance.Number)
                .FirstOrDefaultAsync(cancellationToken);
        }
        return new InspectionLotDetailDto(
            summary,
            inspectionLot.DecisionReason,
            inspectionLot.CancelReason,
            inspectionLot.NonconformanceId,
            nonconformanceNumber,
            results);
    }
}
