using MES.Application.Abstractions;
using MES.Domain.Quality;
using MES.Shared.Security;

namespace MES.Quality;

/// <summary>
/// Opens quality nonconformances for business rules and processes. The nonconformance is added to the caller's
/// unit of work and saved with it.
/// </summary>
internal sealed class DeviationReporter(QualityData data, IAccessGuard guard) : IDeviationReporter
{
    public bool IsAvailable => true;

    public async Task<string?> ReportAsync(DeviationReport report, CancellationToken cancellationToken = default)
    {
        var nonconformanceData = new NonconformanceData(
            report.Title,
            report.Description,
            NonconformanceSource.InProcess,
            report.Severity,
            null,
            report.PlantId,
            report.MaterialId,
            report.MaterialLotId,
            null,
            report.ProductionOrderId,
            report.OrderOperationId,
            null,
            null,
            null,
            null,
            report.AffectedQuantity,
            null);
        var number = await data.NextNonconformanceNumberAsync(cancellationToken);
        data.Db.Nonconformances.Add(new Nonconformance(number, nonconformanceData, data.Now, guard.ActorName));
        return number;
    }
}
