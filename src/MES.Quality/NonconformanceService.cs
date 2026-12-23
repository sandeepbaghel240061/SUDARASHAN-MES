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

public interface INonconformanceService
{
    Task<PagedResult<NonconformanceSummaryDto>> ListAsync(
        PageRequest page,
        NonconformanceFilter filter,
        CancellationToken cancellationToken = default);

    Task<NonconformanceDetailDto> GetAsync(Guid nonconformanceId, CancellationToken cancellationToken = default);

    /// <summary>Reports a nonconformance (quality.report). With BlockLot the material lot is blocked as containment.</summary>
    Task<NonconformanceDetailDto> RaiseAsync(RaiseNonconformanceRequest request, CancellationToken cancellationToken = default);

    Task<NonconformanceDetailDto> UpdateAsync(
        Guid nonconformanceId,
        UpdateNonconformanceRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Material review decision (quality.decide). Use as is releases a blocked or quarantined lot; scrap and return
    /// to supplier reject it; rework, repair and regrade keep it blocked until the work is done.
    /// </summary>
    Task<NonconformanceDetailDto> DisposeAsync(
        Guid nonconformanceId,
        DispositionRequest request,
        CancellationToken cancellationToken = default);

    Task<NonconformanceDetailDto> LinkCorrectiveActionAsync(
        Guid nonconformanceId,
        LinkCorrectiveActionRequest request,
        CancellationToken cancellationToken = default);

    Task<NonconformanceDetailDto> CloseAsync(Guid nonconformanceId, string? comment, CancellationToken cancellationToken = default);

    Task<NonconformanceDetailDto> CancelAsync(Guid nonconformanceId, string? reason, CancellationToken cancellationToken = default);
}

/// <summary>Nonconformance reports: containment, material review disposition and closure.</summary>
internal sealed class NonconformanceService(
    QualityData data,
    IAccessGuard guard,
    IAuditTrail audit,
    IReasonCodeRecorder reasonCodeRecorder) : INonconformanceService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<NonconformanceSummaryDto>> ListAsync(
        PageRequest page,
        NonconformanceFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var nonconformances = Db.Nonconformances.AsNoTracking();
        if (filter.Status is { } status)
        {
            nonconformances = nonconformances.Where(nonconformance => nonconformance.Status == status);
        }
        if (filter.OpenOnly)
        {
            nonconformances = nonconformances.Where(nonconformance => nonconformance.Status == NonconformanceStatus.Open
                || nonconformance.Status == NonconformanceStatus.Dispositioned);
        }
        if (filter.Severity is { } severity)
        {
            nonconformances = nonconformances.Where(nonconformance => nonconformance.Severity == severity);
        }
        if (filter.Source is { } source)
        {
            nonconformances = nonconformances.Where(nonconformance => nonconformance.Source == source);
        }
        if (filter.MaterialLotId is { } materialLotId)
        {
            nonconformances = nonconformances.Where(nonconformance => nonconformance.MaterialLotId == materialLotId);
        }
        if (filter.ProductionOrderId is { } productionOrderId)
        {
            nonconformances = nonconformances.Where(nonconformance => nonconformance.ProductionOrderId == productionOrderId);
        }
        if (filter.SupplierId is { } supplierId)
        {
            nonconformances = nonconformances.Where(nonconformance => nonconformance.SupplierId == supplierId);
        }
        if (filter.CorrectiveActionId is { } correctiveActionId)
        {
            nonconformances = nonconformances.Where(nonconformance => nonconformance.CorrectiveActionId == correctiveActionId);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            nonconformances = nonconformances.Where(nonconformance => EF.Functions.Like(nonconformance.Number.ToUpper(), pattern, "\\")
                || EF.Functions.Like(nonconformance.Title.ToUpper(), pattern, "\\"));
        }
        var totalCount = await nonconformances.CountAsync(cancellationToken);
        var pageOfNonconformances = await nonconformances
            .OrderByDescending(nonconformance => nonconformance.ReportedAtUtc)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var summaries = await data.NonconformanceSummariesAsync(pageOfNonconformances, cancellationToken);
        return new PagedResult<NonconformanceSummaryDto>(summaries, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<NonconformanceDetailDto> GetAsync(Guid nonconformanceId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var nonconformance = await Db.Nonconformances
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == nonconformanceId, cancellationToken)
            ?? throw new NotFoundException("Nonconformance", nonconformanceId);
        return await DetailAsync(nonconformance, cancellationToken);
    }

    public async Task<NonconformanceDetailDto> RaiseAsync(
        RaiseNonconformanceRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Report, cancellationToken);
        await data.EnsureDefectCodeAsync(request.DefectCodeId, cancellationToken);
        var materialId = request.MaterialId;
        var supplierId = request.SupplierId;
        var plantId = request.PlantId;
        MaterialLot? lot = null;
        if (request.MaterialLotId is { } materialLotId)
        {
            lot = await Db.MaterialLots.FirstOrDefaultAsync(existingLot => existingLot.Id == materialLotId, cancellationToken)
                ?? throw new ValidationFailedException("materialLotId", "Lot not found.");
            if (materialId is not null && materialId != lot.MaterialId)
            {
                throw new ValidationFailedException("materialLotId", $"Lot {lot.LotNumber} is of another material.");
            }
            materialId = lot.MaterialId;
            supplierId ??= lot.SupplierId;
        }
        if (request.SerialUnitId is { } serialUnitId)
        {
            var serialUnit = await Db.SerialUnits
                .AsNoTracking()
                .FirstOrDefaultAsync(existingSerialUnit => existingSerialUnit.Id == serialUnitId, cancellationToken)
                ?? throw new ValidationFailedException("serialUnitId", "Serial number not found.");
            materialId ??= serialUnit.MaterialId;
        }
        if (request.ProductionOrderId is { } productionOrderId)
        {
            var order = await Db.ProductionOrders
                .AsNoTracking()
                .Include(existingOrder => existingOrder.Operations)
                .FirstOrDefaultAsync(existingOrder => existingOrder.Id == productionOrderId, cancellationToken)
                ?? throw new ValidationFailedException("productionOrderId", "Production order not found.");
            plantId ??= order.PlantId;
            if (request.OrderOperationId is { } orderOperationId
                && order.Operations.All(operation => operation.Id != orderOperationId))
            {
                throw new ValidationFailedException("orderOperationId", $"The operation is not part of order {order.Number}.");
            }
        }
        else if (request.OrderOperationId is not null)
        {
            throw new ValidationFailedException("orderOperationId", "Choose the production order of the operation.");
        }
        if (materialId is { } checkedMaterialId)
        {
            var materialExists = await Db.Materials.AnyAsync(material => material.Id == checkedMaterialId, cancellationToken);
            if (!materialExists)
            {
                throw new ValidationFailedException("materialId", "Material not found.");
            }
        }
        if (supplierId is { } checkedSupplierId)
        {
            var supplierExists = await Db.Suppliers.AnyAsync(supplier => supplier.Id == checkedSupplierId, cancellationToken);
            if (!supplierExists)
            {
                throw new ValidationFailedException("supplierId", "Supplier not found.");
            }
        }
        if (request.CustomerId is { } customerId)
        {
            var customerExists = await Db.Customers.AnyAsync(customer => customer.Id == customerId, cancellationToken);
            if (!customerExists)
            {
                throw new ValidationFailedException("customerId", "Customer not found.");
            }
        }
        var severity = request.Severity;
        if (severity is null && request.DefectCodeId is { } defectCodeId)
        {
            severity = await Db.DefectCodes
                .Where(defectCode => defectCode.Id == defectCodeId)
                .Select(defectCode => (DefectSeverity?)defectCode.DefaultSeverity)
                .FirstOrDefaultAsync(cancellationToken);
        }
        var nonconformanceData = new NonconformanceData(
            request.Title,
            request.Description,
            request.Source,
            severity ?? DefectSeverity.Major,
            request.DefectCodeId,
            plantId,
            materialId,
            request.MaterialLotId,
            request.SerialUnitId,
            request.ProductionOrderId,
            request.OrderOperationId,
            null,
            null,
            supplierId,
            request.CustomerId,
            request.AffectedQuantity,
            request.ContainmentAction);
        var number = await data.NextNonconformanceNumberAsync(cancellationToken);
        var now = data.Now;
        var nonconformance = new Nonconformance(number, nonconformanceData, now, guard.ActorName);
        Db.Nonconformances.Add(nonconformance);
        var reasonResolution = await reasonCodeRecorder.RecordAsync(
            new ReasonCapture(
                ReasonContext.NonconformanceReport,
                request.ReasonCode,
                request.Description,
                new ReasonEventFacts(
                    Quantity: request.AffectedQuantity,
                    PlantId: plantId,
                    MaterialId: materialId,
                    MaterialLotId: request.MaterialLotId,
                    ProductionOrderId: request.ProductionOrderId,
                    OrderOperationId: request.OrderOperationId,
                    NonconformanceId: nonconformance.Id,
                    SourceType: nameof(Nonconformance),
                    SourceId: nonconformance.Id)),
            cancellationToken);
        nonconformance.LinkReasonCode(reasonResolution.ReasonCodeId);
        var containment = "";
        if (request.BlockLot)
        {
            if (lot is null)
            {
                throw new ValidationFailedException("blockLot", "Choose the lot to block.");
            }
            if (lot.Status is LotStatus.Quarantine or LotStatus.Released)
            {
                QualityData.ApplyLotStatus(lot, LotStatus.Blocked, $"Nonconformance {number}", now, guard.ActorName);
                containment = $"; lot {lot.LotNumber} blocked";
            }
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Nonconformance),
            nonconformance.Id.ToString(),
            $"Nonconformance {number} reported ({nonconformance.Severity}, {nonconformance.Source}){containment}");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(nonconformance, cancellationToken);
    }

    public async Task<NonconformanceDetailDto> UpdateAsync(
        Guid nonconformanceId,
        UpdateNonconformanceRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Report, cancellationToken);
        await data.EnsureDefectCodeAsync(request.DefectCodeId, cancellationToken);
        var nonconformance = await LoadAsync(nonconformanceId, cancellationToken);
        if (request.Version is { } expectedVersion)
        {
            Db.ExpectVersion(nonconformance, expectedVersion);
        }
        nonconformance.UpdateInvestigation(
            request.Title,
            request.Description,
            request.Severity,
            request.DefectCodeId,
            request.AffectedQuantity,
            request.ContainmentAction);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(nonconformance, cancellationToken);
    }

    public async Task<NonconformanceDetailDto> DisposeAsync(
        Guid nonconformanceId,
        DispositionRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Decide, cancellationToken);
        var nonconformance = await LoadAsync(nonconformanceId, cancellationToken);
        var now = data.Now;
        nonconformance.Dispose(request.Disposition, request.Reason, now, guard.ActorName);
        var lotEffect = "";
        if (nonconformance.MaterialLotId is { } materialLotId)
        {
            var lot = await Db.MaterialLots.FirstOrDefaultAsync(existingLot => existingLot.Id == materialLotId, cancellationToken);
            if (lot is not null)
            {
                lotEffect = ApplyDispositionToLot(nonconformance, lot, now);
            }
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Nonconformance),
            nonconformance.Id.ToString(),
            $"Nonconformance {nonconformance.Number}: disposition {request.Disposition} ({nonconformance.DispositionReason}){lotEffect}");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(nonconformance, cancellationToken);
    }

    public async Task<NonconformanceDetailDto> LinkCorrectiveActionAsync(
        Guid nonconformanceId,
        LinkCorrectiveActionRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Capa, cancellationToken);
        var nonconformance = await LoadAsync(nonconformanceId, cancellationToken);
        var correctiveAction = await Db.CorrectiveActions
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == request.CorrectiveActionId, cancellationToken)
            ?? throw new ValidationFailedException("correctiveActionId", "CAPA not found.");
        if (correctiveAction.Status == CorrectiveActionStatus.Cancelled)
        {
            throw new ValidationFailedException("correctiveActionId", $"CAPA {correctiveAction.Number} is cancelled.");
        }
        nonconformance.LinkCorrectiveAction(correctiveAction.Id);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(nonconformance, cancellationToken);
    }

    public async Task<NonconformanceDetailDto> CloseAsync(
        Guid nonconformanceId,
        string? comment,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Decide, cancellationToken);
        var nonconformance = await LoadAsync(nonconformanceId, cancellationToken);
        nonconformance.Close(comment, data.Now, guard.ActorName);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Nonconformance),
            nonconformance.Id.ToString(),
            $"Nonconformance {nonconformance.Number} closed ({nonconformance.ClosingComment})");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(nonconformance, cancellationToken);
    }

    public async Task<NonconformanceDetailDto> CancelAsync(
        Guid nonconformanceId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Decide, cancellationToken);
        var nonconformance = await LoadAsync(nonconformanceId, cancellationToken);
        nonconformance.Cancel(reason, data.Now, guard.ActorName);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Nonconformance),
            nonconformance.Id.ToString(),
            $"Nonconformance {nonconformance.Number} cancelled ({nonconformance.ClosingComment})");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(nonconformance, cancellationToken);
    }

    // ---- helpers --------------------------------------------------------------------------------

    private string ApplyDispositionToLot(Nonconformance nonconformance, MaterialLot lot, DateTimeOffset now)
    {
        var reason = $"Nonconformance {nonconformance.Number}: {nonconformance.Disposition}";
        switch (nonconformance.Disposition)
        {
            case NonconformanceDisposition.UseAsIs:
                if (lot.Status is LotStatus.Quarantine or LotStatus.Blocked)
                {
                    QualityData.ApplyLotStatus(lot, LotStatus.Released, reason, now, guard.ActorName);
                    return $"; lot {lot.LotNumber} released";
                }
                return "";
            case NonconformanceDisposition.Scrap:
            case NonconformanceDisposition.ReturnToSupplier:
                if (lot.Status != LotStatus.Rejected)
                {
                    QualityData.ApplyLotStatus(lot, LotStatus.Rejected, reason, now, guard.ActorName);
                    return $"; lot {lot.LotNumber} rejected";
                }
                return "";
            default:
                if (lot.Status is LotStatus.Quarantine or LotStatus.Released)
                {
                    QualityData.ApplyLotStatus(lot, LotStatus.Blocked, reason, now, guard.ActorName);
                    return $"; lot {lot.LotNumber} blocked until the {nonconformance.Disposition} is done";
                }
                return "";
        }
    }

    private async Task<Nonconformance> LoadAsync(Guid nonconformanceId, CancellationToken cancellationToken)
    {
        return await Db.Nonconformances.FirstOrDefaultAsync(existing => existing.Id == nonconformanceId, cancellationToken)
            ?? throw new NotFoundException("Nonconformance", nonconformanceId);
    }

    private async Task<NonconformanceDetailDto> DetailAsync(Nonconformance nonconformance, CancellationToken cancellationToken)
    {
        var summary = (await data.NonconformanceSummariesAsync([nonconformance], cancellationToken))[0];
        string? materialName = null;
        if (nonconformance.MaterialId is { } materialId)
        {
            materialName = (await data.MaterialNamesAsync([materialId], cancellationToken))[materialId].Name;
        }
        LotStatus? lotStatus = null;
        if (nonconformance.MaterialLotId is { } materialLotId)
        {
            lotStatus = await Db.MaterialLots
                .AsNoTracking()
                .Where(lot => lot.Id == materialLotId)
                .Select(lot => (LotStatus?)lot.Status)
                .FirstOrDefaultAsync(cancellationToken);
        }
        string? serialNumber = null;
        if (nonconformance.SerialUnitId is { } serialUnitId)
        {
            serialNumber = await Db.SerialUnits
                .AsNoTracking()
                .Where(serialUnit => serialUnit.Id == serialUnitId)
                .Select(serialUnit => serialUnit.SerialNumber)
                .FirstOrDefaultAsync(cancellationToken);
        }
        string? inspectionLotNumber = null;
        if (nonconformance.InspectionLotId is { } inspectionLotId)
        {
            inspectionLotNumber = await Db.InspectionLots
                .AsNoTracking()
                .Where(inspectionLot => inspectionLot.Id == inspectionLotId)
                .Select(inspectionLot => inspectionLot.Number)
                .FirstOrDefaultAsync(cancellationToken);
        }
        string? customerName = null;
        if (nonconformance.CustomerId is { } customerId)
        {
            customerName = await Db.Customers
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(customer => customer.Id == customerId)
                .Select(customer => customer.Name)
                .FirstOrDefaultAsync(cancellationToken);
        }
        return new NonconformanceDetailDto(
            summary,
            nonconformance.Description,
            nonconformance.ContainmentAction,
            nonconformance.PlantId,
            materialName,
            lotStatus,
            nonconformance.SerialUnitId,
            serialNumber,
            nonconformance.OrderOperationId,
            nonconformance.InspectionLotId,
            inspectionLotNumber,
            nonconformance.CustomerId,
            customerName,
            nonconformance.DispositionReason,
            nonconformance.DispositionedBy,
            nonconformance.DispositionedAtUtc,
            nonconformance.ClosingComment,
            nonconformance.ClosedBy,
            nonconformance.ClosedAtUtc,
            nonconformance.RequiresCorrectiveAction);
    }
}
