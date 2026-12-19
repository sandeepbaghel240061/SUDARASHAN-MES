using MES.Application.Abstractions;
using MES.Domain.Quality;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Quality;

public interface IQualityDashboardService
{
    /// <summary>Quality key figures over the last <paramref name="periodDays"/> days.</summary>
    Task<QualityDashboardDto> GetAsync(int periodDays = 30, CancellationToken cancellationToken = default);
}

/// <summary>Quality key figures: inspection workload and acceptance, nonconformances, CAPAs, defect Pareto and supplier scores.</summary>
internal sealed class QualityDashboardService(
    QualityData data,
    IAccessGuard guard) : IQualityDashboardService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<QualityDashboardDto> GetAsync(int periodDays = 30, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var days = Math.Clamp(periodDays, 1, 366);
        var periodStart = data.Now.AddDays(-days);
        var today = data.Today;

        var openInspectionLots = await Db.InspectionLots.CountAsync(
            inspectionLot => inspectionLot.Status != InspectionLotStatus.Decided
                && inspectionLot.Status != InspectionLotStatus.Cancelled,
            cancellationToken);
        var awaitingDecision = await Db.InspectionLots.CountAsync(
            inspectionLot => inspectionLot.Status == InspectionLotStatus.ResultsRecorded,
            cancellationToken);
        var decisions = await Db.InspectionLots
            .AsNoTracking()
            .Where(inspectionLot => inspectionLot.Status == InspectionLotStatus.Decided && inspectionLot.DecidedAtUtc >= periodStart)
            .Select(inspectionLot => new { inspectionLot.Decision, inspectionLot.SupplierId })
            .ToListAsync(cancellationToken);
        var accepted = decisions.Count(decision => decision.Decision is UsageDecision.Accept or UsageDecision.AcceptWithDeviation);
        var rejected = decisions.Count(decision => decision.Decision == UsageDecision.Reject);

        var openNonconformances = await Db.Nonconformances.CountAsync(
            nonconformance => nonconformance.Status == NonconformanceStatus.Open
                || nonconformance.Status == NonconformanceStatus.Dispositioned,
            cancellationToken);
        var openCriticalNonconformances = await Db.Nonconformances.CountAsync(
            nonconformance => (nonconformance.Status == NonconformanceStatus.Open
                    || nonconformance.Status == NonconformanceStatus.Dispositioned)
                && nonconformance.Severity == DefectSeverity.Critical,
            cancellationToken);
        var nonconformancesInPeriod = await Db.Nonconformances
            .AsNoTracking()
            .Where(nonconformance => nonconformance.ReportedAtUtc >= periodStart
                && nonconformance.Status != NonconformanceStatus.Cancelled)
            .Select(nonconformance => new { nonconformance.DefectCodeId, nonconformance.SupplierId })
            .ToListAsync(cancellationToken);

        var openCapas = await Db.CorrectiveActions.CountAsync(
            correctiveAction => correctiveAction.Status != CorrectiveActionStatus.Closed
                && correctiveAction.Status != CorrectiveActionStatus.Cancelled,
            cancellationToken);
        var overdueCapas = await Db.CorrectiveActions.CountAsync(
            correctiveAction => correctiveAction.Status != CorrectiveActionStatus.Closed
                && correctiveAction.Status != CorrectiveActionStatus.Cancelled
                && correctiveAction.DueDate != null
                && correctiveAction.DueDate < today,
            cancellationToken);

        var goodRatePercent = await GoodRatePercentAsync(periodStart, cancellationToken);
        var topDefects = await TopDefectsAsync(periodStart, nonconformancesInPeriod.Select(row => row.DefectCodeId), cancellationToken);
        var suppliers = await SupplierScoresAsync(
            decisions.Select(decision => (decision.SupplierId, decision.Decision)).ToList(),
            nonconformancesInPeriod.Select(row => row.SupplierId).ToList(),
            cancellationToken);
        var waitingLots = await Db.InspectionLots
            .AsNoTracking()
            .Include(inspectionLot => inspectionLot.Results)
            .Where(inspectionLot => inspectionLot.Status != InspectionLotStatus.Decided
                && inspectionLot.Status != InspectionLotStatus.Cancelled)
            .OrderBy(inspectionLot => inspectionLot.CreatedOnUtc)
            .Take(10)
            .ToListAsync(cancellationToken);
        var waitingSummaries = await data.InspectionLotSummariesAsync(waitingLots, cancellationToken);

        return new QualityDashboardDto(
            days,
            openInspectionLots,
            awaitingDecision,
            decisions.Count,
            accepted,
            rejected,
            Percent(accepted, decisions.Count),
            openNonconformances,
            openCriticalNonconformances,
            nonconformancesInPeriod.Count,
            openCapas,
            overdueCapas,
            goodRatePercent,
            topDefects,
            suppliers,
            waitingSummaries);
    }

    /// <summary>Good share of all quantity reported at final (reporting) confirmations in the period.</summary>
    private async Task<decimal?> GoodRatePercentAsync(DateTimeOffset periodStart, CancellationToken cancellationToken)
    {
        var totals = await Db.ProductionOrders
            .AsNoTracking()
            .SelectMany(order => order.Confirmations)
            .Where(confirmation => confirmation.ConfirmedAtUtc >= periodStart)
            .GroupBy(confirmation => 1)
            .Select(group => new
            {
                Good = group.Sum(confirmation => confirmation.GoodQuantity),
                Scrap = group.Sum(confirmation => confirmation.ScrapQuantity),
                Rework = group.Sum(confirmation => confirmation.ReworkQuantity),
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (totals is null)
        {
            return null;
        }
        var processed = totals.Good + totals.Scrap + totals.Rework;
        if (processed <= 0)
        {
            return null;
        }
        return Math.Round(totals.Good * 100m / processed, 1);
    }

    /// <summary>Defect Pareto: defect codes of failed inspection results and of nonconformances in the period.</summary>
    private async Task<List<DefectCountDto>> TopDefectsAsync(
        DateTimeOffset periodStart,
        IEnumerable<Guid?> nonconformanceDefectCodeIds,
        CancellationToken cancellationToken)
    {
        var resultDefectCodeIds = await Db.InspectionLots
            .AsNoTracking()
            .SelectMany(inspectionLot => inspectionLot.Results)
            .Where(result => result.Verdict == InspectionVerdict.Fail
                && result.RecordedAtUtc >= periodStart
                && result.DefectCodeId != null)
            .Select(result => result.DefectCodeId)
            .ToListAsync(cancellationToken);
        var checkpointDefectCodeIds = await Db.QualityMeasurements
            .AsNoTracking()
            .Where(measurement => measurement.Source == MeasurementSource.OperationCheckpoint
                && !measurement.IsConforming
                && measurement.IsValid
                && measurement.RecordedAtUtc >= periodStart
                && measurement.DefectCodeId != null)
            .Select(measurement => measurement.DefectCodeId)
            .ToListAsync(cancellationToken);
        var counts = resultDefectCodeIds
            .Concat(checkpointDefectCodeIds)
            .Concat(nonconformanceDefectCodeIds.Where(defectCodeId => defectCodeId is not null))
            .GroupBy(defectCodeId => defectCodeId!.Value)
            .Select(group => new { DefectCodeId = group.Key, Count = group.Count() })
            .OrderByDescending(row => row.Count)
            .Take(10)
            .ToList();
        var defectCodes = await data.DefectCodesAsync(counts.Select(row => row.DefectCodeId).ToList(), cancellationToken);
        return counts
            .Select(row =>
            {
                var defectCode = defectCodes.GetValueOrDefault(row.DefectCodeId);
                return new DefectCountDto(row.DefectCodeId, defectCode?.Code ?? "?", defectCode?.Name ?? "?", row.Count);
            })
            .ToList();
    }

    private async Task<List<SupplierQualityDto>> SupplierScoresAsync(
        IReadOnlyList<(Guid? SupplierId, UsageDecision? Decision)> decisions,
        IReadOnlyList<Guid?> nonconformanceSupplierIds,
        CancellationToken cancellationToken)
    {
        var supplierIds = decisions
            .Where(decision => decision.SupplierId is not null)
            .Select(decision => decision.SupplierId!.Value)
            .Concat(nonconformanceSupplierIds.Where(supplierId => supplierId is not null).Select(supplierId => supplierId!.Value))
            .Distinct()
            .ToList();
        var supplierNames = await data.SupplierNamesAsync(supplierIds, cancellationToken);
        var scores = new List<SupplierQualityDto>();
        foreach (var supplierId in supplierIds)
        {
            var ofSupplier = decisions.Where(decision => decision.SupplierId == supplierId).ToList();
            var acceptedCount = ofSupplier.Count(decision => decision.Decision is UsageDecision.Accept or UsageDecision.AcceptWithDeviation);
            var rejectedCount = ofSupplier.Count(decision => decision.Decision == UsageDecision.Reject);
            var nonconformanceCount = nonconformanceSupplierIds.Count(nonconformanceSupplierId => nonconformanceSupplierId == supplierId);
            scores.Add(new SupplierQualityDto(
                supplierId,
                supplierNames.GetValueOrDefault(supplierId) ?? "?",
                ofSupplier.Count,
                acceptedCount,
                rejectedCount,
                nonconformanceCount,
                Percent(acceptedCount, ofSupplier.Count)));
        }
        return scores
            .OrderBy(score => score.AcceptanceRatePercent ?? 100)
            .ThenByDescending(score => score.Nonconformances)
            .Take(20)
            .ToList();
    }

    private static decimal? Percent(int part, int total)
    {
        if (total == 0)
        {
            return null;
        }
        return Math.Round(part * 100m / total, 1);
    }
}
