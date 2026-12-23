using MES.Application.Abstractions;
using MES.Domain.ReasonCodes;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.ReasonCodes;

public sealed record ReasonCodeHousekeepingResult(int UsagesArchived);

public interface IReasonCodeHousekeeping
{
    /// <summary>One round of background work for the current tenant (the caller sets the tenant).</summary>
    Task<ReasonCodeHousekeepingResult> RunAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Moves recorded reasons older than <see cref="ReasonCodeOptions.LiveUsageDays"/> from the live database (PDS) to
/// the historical database (ODS). Without a historical database nothing is moved: rows are never deleted. The
/// catalog itself and the nonconformances always stay live.
/// </summary>
internal sealed class ReasonCodeHousekeeping(
    IApplicationDbContext dbContext,
    IReasonCodeHistoryArchive archive,
    IClock clock,
    IOptions<ReasonCodeOptions> options) : IReasonCodeHousekeeping
{
    public async Task<ReasonCodeHousekeepingResult> RunAsync(CancellationToken cancellationToken = default)
    {
        if (!archive.IsConfigured)
        {
            return new ReasonCodeHousekeepingResult(0);
        }
        var settings = options.Value;
        var liveCutoff = clock.UtcNow.AddDays(-Math.Max(1, settings.LiveUsageDays));
        var batchSize = Math.Max(100, settings.ArchiveBatchSize);
        var oldUsages = await dbContext.ReasonCodeUsages
            .AsNoTracking()
            .Where(usage => usage.OccurredAtUtc < liveCutoff)
            .OrderBy(usage => usage.OccurredAtUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        if (oldUsages.Count == 0)
        {
            return new ReasonCodeHousekeepingResult(0);
        }
        var archivedUsages = oldUsages.Select(ToRecord).ToList();
        // Write to the archive first; only then remove from the live database. A failure in between leaves the
        // row in both, and the next round skips the copy that is already archived.
        await archive.ArchiveAsync(archivedUsages, cancellationToken);
        var movedIds = oldUsages.Select(usage => usage.Id).ToList();
        await dbContext.ReasonCodeUsages
            .Where(usage => movedIds.Contains(usage.Id))
            .ExecuteDeleteAsync(cancellationToken);
        return new ReasonCodeHousekeepingResult(oldUsages.Count);
    }

    private static ArchivedReasonUsage ToRecord(ReasonCodeUsage usage)
    {
        return new ArchivedReasonUsage(
            usage.Id,
            usage.TenantId,
            usage.ReasonCodeId,
            usage.Code,
            usage.Name,
            usage.Category.ToString(),
            usage.ParentCode,
            usage.Context.ToString(),
            usage.OccurredAtUtc,
            usage.RecordedBy,
            usage.Comment,
            usage.Quantity,
            usage.Minutes,
            usage.PlantId,
            usage.MaterialId,
            usage.MaterialLotId,
            usage.ProductionOrderId,
            usage.OrderOperationId,
            usage.MachineId,
            usage.MaintenanceWorkOrderId,
            usage.NonconformanceId,
            usage.SourceType,
            usage.SourceId);
    }
}

/// <summary>Runs <see cref="IReasonCodeHousekeeping"/> for every active tenant at a fixed interval.</summary>
internal sealed class ReasonCodeHousekeepingService(
    IServiceScopeFactory scopeFactory,
    IOptions<ReasonCodeOptions> options,
    ILogger<ReasonCodeHousekeepingService> logger) : BackgroundService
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
            logger.LogWarning("Reason code housekeeping could not list tenants: {Error}", exception.Message);
            return;
        }

        foreach (var tenantId in tenantIds)
        {
            try
            {
                await using var tenantServiceScope = scopeFactory.CreateAsyncScope();
                var tenantScope = tenantServiceScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
                tenantScope.Enter(tenantId, "system:reasoncodes-housekeeping");
                var housekeeping = tenantServiceScope.ServiceProvider.GetRequiredService<IReasonCodeHousekeeping>();
                var result = await housekeeping.RunAsync(stoppingToken);
                if (result.UsagesArchived > 0)
                {
                    logger.LogInformation("Reason code housekeeping for tenant {TenantId}: {Result}", tenantId, result);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Reason code housekeeping failed for tenant {TenantId}.", tenantId);
            }
        }
    }
}
