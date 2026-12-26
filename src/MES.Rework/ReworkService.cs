using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.ReasonCodes;
using MES.Domain.Rework;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Rework;

public interface IReworkService
{
    Task<ReworkOrderDto> ReportAsync(ReportReworkRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<ReworkOrderDto>> ListAsync(PageRequest page, ReworkFilter filter, CancellationToken cancellationToken = default);
    Task<ReworkOrderDto> GetAsync(Guid reworkOrderId, CancellationToken cancellationToken = default);
    Task<ReworkOrderDto> DecideAsync(Guid reworkOrderId, DecideReworkRequest request, CancellationToken cancellationToken = default);
    Task<ReworkOrderDto> CompleteStepAsync(Guid reworkOrderId, Guid stepId, CompleteReworkStepRequest request, CancellationToken cancellationToken = default);
    Task<ReworkOrderDto> ReinspectAsync(Guid reworkOrderId, ReinspectReworkRequest request, CancellationToken cancellationToken = default);
    Task<ReworkOrderDto> CancelAsync(Guid reworkOrderId, CancelReworkRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReworkOrderDto>> GetUnitHistoryAsync(string serialNumber, CancellationToken cancellationToken = default);
    Task<ReworkSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
}

internal sealed class ReworkService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IReasonCodeRecorder reasonRecorder,
    IDefectGranularityResolver granularityResolver,
    IFinishedGoodsStock finishedGoodsStock) : IReworkService
{
    private const string NumberPrefix = "RWK";

    public async Task<ReworkOrderDto> ReportAsync(ReportReworkRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rework.Report, cancellationToken);

        var productionOrder = await FindProductionOrderAsync(request.ProductionOrderNumber, cancellationToken);
        var serialUnit = await FindSerialUnitAsync(request.SerialNumber, request.MaterialCode, cancellationToken);
        var materialId = serialUnit?.MaterialId;
        var materialCode = request.MaterialCode?.Trim().ToUpperInvariant();
        if (materialId is null && !string.IsNullOrWhiteSpace(materialCode))
        {
            var material = await db.Materials.AsNoTracking().FirstOrDefaultAsync(existing => existing.Code == materialCode, cancellationToken)
                ?? throw new ValidationFailedException("materialCode", $"Material {materialCode} does not exist.");
            materialId = material.Id;
        }
        else if (materialId is not null)
        {
            materialCode = await db.Materials.AsNoTracking()
                .Where(existing => existing.Id == materialId)
                .Select(existing => existing.Code)
                .FirstAsync(cancellationToken);
        }
        var lotId = serialUnit?.LotId;
        string? lotNumber = null;
        if (!string.IsNullOrWhiteSpace(request.LotNumber))
        {
            var requestedLotNumber = request.LotNumber.Trim();
            var lotsOfNumber = db.MaterialLots.AsNoTracking().Where(existing => existing.LotNumber == requestedLotNumber);
            if (materialId is not null)
            {
                lotsOfNumber = lotsOfNumber.Where(existing => existing.MaterialId == materialId);
            }
            var lot = await lotsOfNumber.FirstOrDefaultAsync(cancellationToken)
                ?? throw new ValidationFailedException("lotNumber", $"Lot {requestedLotNumber} does not exist.");
            lotId = lot.Id;
            lotNumber = lot.LotNumber;
        }
        else if (lotId is not null)
        {
            lotNumber = await db.MaterialLots.AsNoTracking()
                .Where(existing => existing.Id == lotId)
                .Select(existing => existing.LotNumber)
                .FirstOrDefaultAsync(cancellationToken);
        }

        // The level at which defects are logged (rules per product, line or plant): against the order or against units.
        var granularity = await granularityResolver.ResolveAsync(
            productionOrder?.ProductId, productionOrder?.ProductionLineId, productionOrder?.PlantId, cancellationToken);
        if (granularity == MES.Domain.Serialization.DefectGranularity.Unit && serialUnit is null)
        {
            throw new ValidationFailedException("serialNumber", "Defects of this product are logged per unit: give the serial number of the defective unit.");
        }
        if (granularity == MES.Domain.Serialization.DefectGranularity.Order && productionOrder is null)
        {
            throw new ValidationFailedException("productionOrderNumber", "Defects of this product are logged against the production order: give the order number.");
        }

        var reasonCode = string.IsNullOrWhiteSpace(request.ReasonCode) ? null : request.ReasonCode.Trim().ToUpperInvariant();
        var data = new ReworkOrderData(
            request.ProblemDescription,
            serialUnit is null ? request.Quantity : 1,
            reasonCode,
            productionOrder?.Id,
            productionOrder?.Number,
            materialId,
            materialCode,
            serialUnit?.Id,
            serialUnit?.SerialNumber,
            lotId,
            lotNumber,
            request.MaximumAttempts ?? ReworkOrder.DefaultMaximumAttempts);
        var number = await NextNumberAsync(cancellationToken);
        var reworkOrder = new ReworkOrder(number, data, guard.ActorName, clock.UtcNow);

        if (reasonCode is not null)
        {
            var resolution = await reasonRecorder.RecordAsync(
                new ReasonCapture(
                    ReasonContext.ReworkReport,
                    reasonCode,
                    request.ProblemDescription,
                    new ReasonEventFacts(
                        Quantity: reworkOrder.Quantity,
                        MaterialId: materialId,
                        MaterialLotId: lotId,
                        ProductionOrderId: productionOrder?.Id,
                        SourceType: nameof(ReworkOrder),
                        SourceId: reworkOrder.Id)),
                cancellationToken);
            reworkOrder.AttachReasonCode(resolution.ReasonCodeId);
        }
        db.ReworkOrders.Add(reworkOrder);
        audit.Record(AuditAction.BusinessEvent, nameof(ReworkOrder), reworkOrder.Id.ToString(), $"Rework {number} reported: {request.ProblemDescription}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(reworkOrder);
    }

    public async Task<PagedResult<ReworkOrderDto>> ListAsync(PageRequest page, ReworkFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rework.Read, cancellationToken);
        var reworkOrders = db.ReworkOrders.AsNoTracking().Include(order => order.Steps).AsQueryable();
        if (filter.Status is { } status)
        {
            reworkOrders = reworkOrders.Where(order => order.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(filter.ProductionOrderNumber))
        {
            var productionOrderNumber = filter.ProductionOrderNumber.Trim();
            reworkOrders = reworkOrders.Where(order => order.ProductionOrderNumber == productionOrderNumber);
        }
        if (!string.IsNullOrWhiteSpace(filter.SerialNumber))
        {
            var serialNumber = filter.SerialNumber.Trim();
            reworkOrders = reworkOrders.Where(order => order.SerialNumber == serialNumber);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            reworkOrders = reworkOrders.Where(order =>
                EF.Functions.Like(order.Number.ToUpper(), pattern, "\\")
                || EF.Functions.Like(order.ProblemDescription.ToUpper(), pattern, "\\"));
        }
        var total = await reworkOrders.CountAsync(cancellationToken);
        var pageOfOrders = await reworkOrders
            .OrderByDescending(order => order.ReportedAtUtc)
            .ThenByDescending(order => order.Number)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<ReworkOrderDto>(pageOfOrders.Select(ToDto).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<ReworkOrderDto> GetAsync(Guid reworkOrderId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rework.Read, cancellationToken);
        return ToDto(await LoadAsync(reworkOrderId, cancellationToken));
    }

    public async Task<ReworkOrderDto> DecideAsync(Guid reworkOrderId, DecideReworkRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rework.Decide, cancellationToken);
        var reworkOrder = await LoadAsync(reworkOrderId, cancellationToken);
        var stepsBefore = reworkOrder.Steps.Select(step => step.Id).ToHashSet();
        reworkOrder.Decide(request.Disposition, request.Notes, request.Steps ?? [], guard.ActorName, clock.UtcNow);
        foreach (var newStep in reworkOrder.Steps.Where(step => !stepsBefore.Contains(step.Id)))
        {
            db.ReworkSteps.Add(newStep);
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ReworkOrder),
            reworkOrder.Id.ToString(),
            $"Rework {reworkOrder.Number}: decision {request.Disposition} (attempt {reworkOrder.AttemptNumber})");
        await PostScrapToStockAsync(reworkOrder, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(reworkOrder);
    }

    /// <summary>
    /// A scrapped unit that is a serial number in stock leaves the stock (ledger movement Scrap). A unit that is still
    /// in production is not stock, so nothing is posted for it, and a plain quantity is not posted either.
    /// </summary>
    private async Task PostScrapToStockAsync(ReworkOrder reworkOrder, CancellationToken cancellationToken)
    {
        if (reworkOrder.Status != ReworkStatus.Scrapped || string.IsNullOrWhiteSpace(reworkOrder.SerialNumber))
        {
            return;
        }
        await finishedGoodsStock.ScrapSerialIfInStockAsync(
            reworkOrder.SerialNumber,
            $"Rework {reworkOrder.Number} scrapped: {reworkOrder.ClosingNotes ?? reworkOrder.DispositionNotes}",
            reworkOrder.Number,
            cancellationToken);
    }

    public async Task<ReworkOrderDto> CompleteStepAsync(Guid reworkOrderId, Guid stepId, CompleteReworkStepRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rework.Execute, cancellationToken);
        var reworkOrder = await LoadAsync(reworkOrderId, cancellationToken);
        reworkOrder.CompleteStep(stepId, request.ResultNotes, guard.ActorName, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(ReworkOrder), reworkOrder.Id.ToString(), $"Rework {reworkOrder.Number}: step completed");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(reworkOrder);
    }

    public async Task<ReworkOrderDto> ReinspectAsync(Guid reworkOrderId, ReinspectReworkRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rework.Reinspect, cancellationToken);
        var reworkOrder = await LoadAsync(reworkOrderId, cancellationToken);
        reworkOrder.Reinspect(request.Passed, request.Notes, guard.ActorName, clock.UtcNow);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ReworkOrder),
            reworkOrder.Id.ToString(),
            $"Rework {reworkOrder.Number}: re-inspection {(request.Passed ? "passed" : "failed")}, status now {reworkOrder.Status}");
        await PostScrapToStockAsync(reworkOrder, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(reworkOrder);
    }

    public async Task<ReworkOrderDto> CancelAsync(Guid reworkOrderId, CancelReworkRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rework.Decide, cancellationToken);
        var reworkOrder = await LoadAsync(reworkOrderId, cancellationToken);
        reworkOrder.Cancel(request.Reason, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(ReworkOrder), reworkOrder.Id.ToString(), $"Rework {reworkOrder.Number} cancelled: {request.Reason}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(reworkOrder);
    }

    public async Task<IReadOnlyList<ReworkOrderDto>> GetUnitHistoryAsync(string serialNumber, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rework.Read, cancellationToken);
        var number = (serialNumber ?? string.Empty).Trim().ToUpperInvariant();
        var orders = await db.ReworkOrders.AsNoTracking().Include(order => order.Steps)
            .Where(order => order.SerialNumber == number)
            .OrderBy(order => order.ReportedAtUtc)
            .ToListAsync(cancellationToken);
        return orders.Select(ToDto).ToList();
    }

    public async Task<ReworkSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rework.Read, cancellationToken);
        var rows = await db.ReworkOrders.AsNoTracking()
            .Select(order => new { order.Status, order.Quantity, order.AttemptNumber, order.ReasonCode })
            .ToListAsync(cancellationToken);
        int CountOf(ReworkStatus status) => rows.Count(row => row.Status == status);
        var topReasons = rows
            .Where(row => row.ReasonCode is not null)
            .GroupBy(row => row.ReasonCode!)
            .Select(group => new ReworkReasonCountDto(group.Key, group.Count(), group.Sum(row => row.Quantity)))
            .OrderByDescending(reason => reason.Orders)
            .ThenBy(reason => reason.ReasonCode)
            .Take(10)
            .ToList();
        return new ReworkSummaryDto(
            CountOf(ReworkStatus.Open),
            CountOf(ReworkStatus.InProgress),
            CountOf(ReworkStatus.AwaitingReinspection),
            CountOf(ReworkStatus.Completed),
            CountOf(ReworkStatus.Scrapped),
            CountOf(ReworkStatus.Cancelled),
            rows.Count(row => row.AttemptNumber > 1),
            rows.Where(row => row.Status == ReworkStatus.Scrapped).Sum(row => row.Quantity),
            rows.Where(row => row.Status == ReworkStatus.Completed).Sum(row => row.Quantity),
            topReasons);
    }

    // ---- helpers -------------------------------------------------------------------------------

    private async Task<MES.Domain.Production.ProductionOrder?> FindProductionOrderAsync(string? productionOrderNumber, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(productionOrderNumber))
        {
            return null;
        }
        var number = productionOrderNumber.Trim();
        return await db.ProductionOrders.AsNoTracking().FirstOrDefaultAsync(existing => existing.Number == number, cancellationToken)
            ?? throw new ValidationFailedException("productionOrderNumber", $"Production order {number} does not exist.");
    }

    private async Task<MES.Domain.Inventory.SerialUnit?> FindSerialUnitAsync(string? serialNumber, string? materialCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(serialNumber))
        {
            return null;
        }
        var number = serialNumber.Trim();
        var candidates = db.SerialUnits.AsNoTracking().Where(existing => existing.SerialNumber == number);
        if (!string.IsNullOrWhiteSpace(materialCode))
        {
            var code = materialCode.Trim().ToUpperInvariant();
            candidates = candidates.Where(existing => db.Materials.Any(material => material.Id == existing.MaterialId && material.Code == code));
        }
        var matches = await candidates.Take(2).ToListAsync(cancellationToken);
        return matches.Count switch
        {
            0 => throw new ValidationFailedException("serialNumber", $"Serial number {number} does not exist."),
            1 => matches[0],
            _ => throw new ValidationFailedException("serialNumber", $"Serial number {number} exists for several materials; give the material code."),
        };
    }

    private Task<string> NextNumberAsync(CancellationToken cancellationToken)
    {
        var storedNumbers = db.ReworkOrders.IgnoreQueryFilters().Select(order => order.Number);
        var pendingNumbers = db.ReworkOrders.Local.Select(order => order.Number);
        return DocumentNumbering.NextAsync(NumberPrefix, clock.UtcNow, storedNumbers, pendingNumbers, cancellationToken);
    }

    private async Task<ReworkOrder> LoadAsync(Guid reworkOrderId, CancellationToken cancellationToken)
    {
        return await db.ReworkOrders.Include(order => order.Steps).FirstOrDefaultAsync(order => order.Id == reworkOrderId, cancellationToken)
            ?? throw new NotFoundException("Rework order", reworkOrderId);
    }

    private static ReworkOrderDto ToDto(ReworkOrder order) => new(
        order.Id,
        order.Number,
        order.Status,
        order.Disposition,
        order.ProblemDescription,
        order.Quantity,
        order.ReasonCode,
        order.ProductionOrderNumber,
        order.MaterialCode,
        order.SerialNumber,
        order.LotNumber,
        order.AttemptNumber,
        order.MaximumAttempts,
        order.DispositionNotes,
        order.DecidedBy,
        order.DecidedAtUtc,
        order.ReportedBy,
        order.ReportedAtUtc,
        order.ClosedAtUtc,
        order.ClosingNotes,
        order.Steps
            .OrderBy(step => step.AttemptNumber)
            .ThenBy(step => step.Sequence)
            .Select(step => new ReworkStepDto(step.Id, step.AttemptNumber, step.Sequence, step.Instruction, step.IsDone, step.CompletedAtUtc, step.CompletedBy, step.ResultNotes))
            .ToList());
}
