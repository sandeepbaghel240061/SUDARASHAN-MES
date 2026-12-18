using MES.Application.Abstractions;
using MES.Domain.Quality;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.Quality;

/// <summary>Settings of the quality module (configuration section "Quality").</summary>
public sealed class QualityOptions
{
    public const string Section = "Quality";

    /// <summary>Run the quality housekeeping in this host (enable it in exactly one host, by default the API).</summary>
    public bool RunHousekeeping { get; set; } = true;

    public int HousekeepingIntervalSeconds { get; set; } = 900;

    /// <summary>Measurements stay this many days in the live database (PDS) before they move to the historical database (ODS).</summary>
    public int LiveMeasurementDays { get; set; } = 180;

    /// <summary>Measurements moved to the historical database per round.</summary>
    public int ArchiveBatchSize { get; set; } = 5000;
}

public sealed record QualityHousekeepingResult(int MeasurementsArchived);

public interface IQualityHousekeeping
{
    /// <summary>One round of background work for the current tenant (the caller sets the tenant).</summary>
    Task<QualityHousekeepingResult> RunAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Moves quality measurements older than <see cref="QualityOptions.LiveMeasurementDays"/> from the live database
/// (PDS) to the historical database (ODS). Measurements of inspection lots that are still open stay live. Without a
/// historical database nothing is moved: measurements are never deleted. Inspection lots, results,
/// nonconformances and CAPAs always stay in the live database.
/// </summary>
internal sealed class QualityHousekeeping(
    IApplicationDbContext dbContext,
    IQualityHistoryArchive archive,
    IClock clock,
    IOptions<QualityOptions> options) : IQualityHousekeeping
{
    public async Task<QualityHousekeepingResult> RunAsync(CancellationToken cancellationToken = default)
    {
        if (!archive.IsConfigured)
        {
            return new QualityHousekeepingResult(0);
        }
        var settings = options.Value;
        var liveCutoff = clock.UtcNow.AddDays(-Math.Max(1, settings.LiveMeasurementDays));
        var batchSize = Math.Max(100, settings.ArchiveBatchSize);
        var openInspectionLotIds = dbContext.InspectionLots
            .Where(inspectionLot => inspectionLot.Status != InspectionLotStatus.Decided
                && inspectionLot.Status != InspectionLotStatus.Cancelled)
            .Select(inspectionLot => (Guid?)inspectionLot.Id);
        var oldMeasurements = await dbContext.QualityMeasurements
            .AsNoTracking()
            .Where(measurement => measurement.RecordedAtUtc < liveCutoff
                && !openInspectionLotIds.Contains(measurement.InspectionLotId))
            .OrderBy(measurement => measurement.RecordedAtUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        if (oldMeasurements.Count == 0)
        {
            return new QualityHousekeepingResult(0);
        }
        var archivedMeasurements = oldMeasurements.Select(MeasurementReader.ToRecord).ToList();
        // Write to the archive first; only then remove from the live database. A failure in between leaves the
        // measurement in both, and the next round skips the copy that is already archived.
        await archive.ArchiveAsync(archivedMeasurements, cancellationToken);
        var movedIds = oldMeasurements.Select(measurement => measurement.Id).ToList();
        await dbContext.QualityMeasurements
            .Where(measurement => movedIds.Contains(measurement.Id))
            .ExecuteDeleteAsync(cancellationToken);
        return new QualityHousekeepingResult(oldMeasurements.Count);
    }
}

/// <summary>Runs <see cref="IQualityHousekeeping"/> for every active tenant at a fixed interval.</summary>
internal sealed class QualityHousekeepingService(
    IServiceScopeFactory scopeFactory,
    IOptions<QualityOptions> options,
    ILogger<QualityHousekeepingService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(10, options.Value.HousekeepingIntervalSeconds));
        using var timer = new PeriodicTimer(interval);
        do
        {
            await RunForAllTenantsAsync(stoppingToken);
        }
        while (await WaitForNextRoundAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitForNextRoundAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private async Task RunForAllTenantsAsync(CancellationToken stoppingToken)
    {
        IReadOnlyList<Guid> tenantIds;
        try
        {
            await using var listScope = scopeFactory.CreateAsyncScope();
            var tenantScope = listScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
            tenantIds = await tenantScope.ActiveTenantIdsAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            logger.LogWarning("Quality housekeeping could not list tenants: {Error}", exception.Message);
            return;
        }

        foreach (var tenantId in tenantIds)
        {
            try
            {
                await using var tenantServiceScope = scopeFactory.CreateAsyncScope();
                var tenantScope = tenantServiceScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
                tenantScope.Enter(tenantId, "system:quality-housekeeping");
                var housekeeping = tenantServiceScope.ServiceProvider.GetRequiredService<IQualityHousekeeping>();
                var result = await housekeeping.RunAsync(stoppingToken);
                if (result.MeasurementsArchived > 0)
                {
                    logger.LogInformation("Quality housekeeping for tenant {TenantId}: {Result}", tenantId, result);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Quality housekeeping failed for tenant {TenantId}.", tenantId);
            }
        }
    }
}
