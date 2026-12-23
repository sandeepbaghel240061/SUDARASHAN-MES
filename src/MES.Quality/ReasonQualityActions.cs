using MES.Application.Abstractions;
using MES.Domain.Audit;
using MES.Domain.Inventory;
using MES.Domain.Quality;
using MES.Domain.ReasonCodes;
using Microsoft.EntityFrameworkCore;

namespace MES.Quality;

/// <summary>
/// The quality side of the shared reason catalog. When another module records a reason code that has a quality rule
/// (a scrap, a hold, a machine stop, a rejected lot), this raises a nonconformance that points to the reason and,
/// where the rule says so, blocks the material lot as containment. While a nonconformance for the same reason and
/// the same order or lot is still open, the new event is added to it instead of raising a second one.
/// </summary>
internal sealed class ReasonQualityActions(
    QualityData data,
    IAccessGuard guard,
    IAuditTrail audit) : IReasonQualityActions
{
    private const int LongestTitle = 200;

    public async Task<Guid?> RaiseFromReasonAsync(ReasonQualityTrigger trigger, CancellationToken cancellationToken = default)
    {
        var reasonCode = trigger.ReasonCode;
        var facts = trigger.Facts;
        var db = data.Db;

        var openCase = await FindOpenCaseAsync(reasonCode, facts, cancellationToken);
        if (openCase is not null)
        {
            var addedQuantity = facts.Quantity ?? 0;
            if (addedQuantity > 0)
            {
                openCase.UpdateInvestigation(
                    openCase.Title,
                    openCase.Description,
                    openCase.Severity,
                    openCase.DefectCodeId,
                    (openCase.AffectedQuantity ?? 0) + addedQuantity,
                    openCase.ContainmentAction);
            }
            audit.Record(
                AuditAction.BusinessEvent,
                nameof(Nonconformance),
                openCase.Id.ToString(),
                $"Nonconformance {openCase.Number}: reason {reasonCode.Code} recorded again ({trigger.Context})");
            return openCase.Id;
        }

        Guid? materialId = facts.MaterialId;
        Guid? supplierId = null;
        MaterialLot? lot = null;
        if (facts.MaterialLotId is { } lotId)
        {
            lot = await db.MaterialLots.FirstOrDefaultAsync(existingLot => existingLot.Id == lotId, cancellationToken);
            if (lot is not null)
            {
                materialId = lot.MaterialId;
                supplierId = lot.SupplierId;
            }
        }
        var title = $"{reasonCode.Name} ({DescribeContext(trigger.Context)})";
        if (title.Length > LongestTitle)
        {
            title = title[..LongestTitle];
        }
        var description = string.IsNullOrWhiteSpace(trigger.Comment)
            ? $"Raised automatically by reason code {reasonCode.Code}."
            : $"Raised automatically by reason code {reasonCode.Code}. Comment: {trigger.Comment}";
        var nonconformanceData = new NonconformanceData(
            title,
            description,
            SourceOf(trigger.Context),
            reasonCode.Severity,
            reasonCode.QualityDefectCodeId,
            facts.PlantId,
            materialId,
            lot?.Id,
            null,
            facts.ProductionOrderId,
            facts.OrderOperationId,
            null,
            null,
            supplierId,
            null,
            facts.Quantity,
            null);
        var number = await data.NextNonconformanceNumberAsync(cancellationToken);
        var nonconformance = new Nonconformance(number, nonconformanceData, data.Now, guard.ActorName);
        nonconformance.LinkReasonCode(reasonCode.Id);
        db.Nonconformances.Add(nonconformance);

        var containment = "";
        // A lot status change blocks (or rejects) the lot itself; the nonconformance only has to exist.
        if (reasonCode.QualityAction == ReasonQualityAction.RaiseNonconformanceAndBlockLot
            && trigger.Context != ReasonContext.LotStatusChange
            && lot is not null
            && lot.Status is LotStatus.Quarantine or LotStatus.Released)
        {
            QualityData.ApplyLotStatus(lot, LotStatus.Blocked, $"Nonconformance {number} ({reasonCode.Code})", data.Now, guard.ActorName);
            containment = $"; lot {lot.LotNumber} blocked";
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Nonconformance),
            nonconformance.Id.ToString(),
            $"Nonconformance {number} raised from reason {reasonCode.Code} ({trigger.Context}){containment}");
        return nonconformance.Id;
    }

    private async Task<Nonconformance?> FindOpenCaseAsync(
        ReasonCode reasonCode,
        ReasonEventFacts facts,
        CancellationToken cancellationToken)
    {
        if (facts.ProductionOrderId is null && facts.MaterialLotId is null)
        {
            return null;
        }
        var productionOrderId = facts.ProductionOrderId;
        var materialLotId = facts.MaterialLotId;
        var candidates = data.Db.Nonconformances.Where(nonconformance =>
            nonconformance.ReasonCodeId == reasonCode.Id && nonconformance.Status == NonconformanceStatus.Open);
        if (productionOrderId is not null)
        {
            candidates = candidates.Where(nonconformance => nonconformance.ProductionOrderId == productionOrderId);
        }
        else
        {
            candidates = candidates.Where(nonconformance => nonconformance.MaterialLotId == materialLotId);
        }
        return await candidates.OrderByDescending(nonconformance => nonconformance.ReportedAtUtc).FirstOrDefaultAsync(cancellationToken);
    }

    private static NonconformanceSource SourceOf(ReasonContext context)
    {
        return context switch
        {
            ReasonContext.LotStatusChange => NonconformanceSource.IncomingInspection,
            ReasonContext.InspectionDecision => NonconformanceSource.FinalInspection,
            ReasonContext.NonconformanceReport => NonconformanceSource.Other,
            _ => NonconformanceSource.InProcess,
        };
    }

    private static string DescribeContext(ReasonContext context)
    {
        return context switch
        {
            ReasonContext.ScrapReport => "scrap",
            ReasonContext.ReworkReport => "rework",
            ReasonContext.OrderHold => "order hold",
            ReasonContext.OrderCancel => "order cancelled",
            ReasonContext.OrderShortClose => "order closed short",
            ReasonContext.OperationPause => "operation paused",
            ReasonContext.MachineDowntime => "machine stop",
            ReasonContext.LotStatusChange => "lot status",
            ReasonContext.MaintenanceHold => "maintenance hold",
            ReasonContext.MaintenanceCancel => "maintenance cancelled",
            ReasonContext.NonconformanceReport => "nonconformance",
            ReasonContext.InspectionDecision => "inspection decision",
            _ => context.ToString(),
        };
    }
}
