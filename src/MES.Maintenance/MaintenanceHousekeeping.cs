using MES.Application.Abstractions;
using MES.Domain.Maintenance;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.Maintenance;

/// <summary>Settings of the maintenance module (configuration section "Maintenance").</summary>
public sealed class MaintenanceOptions
{
    public const string Section = "Maintenance";

    /// <summary>Run the maintenance housekeeping in this host (enable it in exactly one host, by default the API).</summary>
    public bool RunHousekeeping { get; set; } = true;

    public int HousekeepingIntervalSeconds { get; set; } = 900;

    /// <summary>Create work orders for due maintenance plans automatically.</summary>
    public bool GenerateWorkOrders { get; set; } = true;

    /// <summary>Tool usage records stay this many days in the live database (PDS) before they move to the historical database (ODS).</summary>
    public int LiveToolUsageDays { get; set; } = 180;

    /// <summary>Tool usage records moved to the historical database per round.</summary>
    public int ArchiveBatchSize { get; set; } = 5000;
}

public sealed record MaintenanceHousekeepingResult(int WorkOrdersCreated, int ToolUsageArchived);

public interface IMaintenanceHousekeeping
{
    /// <summary>One round of background work for the current tenant (the caller sets the tenant).</summary>
    Task<MaintenanceHousekeepingResult> RunAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Creates the work orders of due maintenance plans and moves tool usage records older than
/// <see cref="MaintenanceOptions.LiveToolUsageDays"/> from the live database (PDS) to the historical database (ODS).
/// Work orders, plans and calibration records always stay in the live database. Without a historical database
/// nothing is moved: usage records are never deleted.
/// </summary>
internal sealed class MaintenanceHousekeeping(
    IApplicationDbContext dbContext,
    WorkOrderGenerator generator,
    IToolUsageArchive archive,
    IClock clock,
    IOptions<MaintenanceOptions> options) : IMaintenanceHousekeeping
{
    private const string SystemActor = "system:maintenance";

    public async Task<MaintenanceHousekeepingResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var workOrdersCreated = 0;
        if (settings.GenerateWorkOrders)
        {
            var createdWorkOrders = await generator.GenerateDueAsync(SystemActor, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            workOrdersCreated = createdWorkOrders.Count;
        }
        var toolUsageArchived = await ArchiveToolUsageAsync(settings, cancellationToken);
        return new MaintenanceHousekeepingResult(workOrdersCreated, toolUsageArchived);
    }

    private async Task<int> ArchiveToolUsageAsync(MaintenanceOptions settings, CancellationToken cancellationToken)
    {
        if (!archive.IsConfigured)
        {
            return 0;
        }
        var liveCutoff = clock.UtcNow.AddDays(-Math.Max(1, settings.LiveToolUsageDays));
        var batchSize = Math.Max(100, settings.ArchiveBatchSize);
        var oldUsage = await dbContext.ToolUsageRecords
            .AsNoTracking()
            .Where(usage => usage.RecordedAtUtc < liveCutoff)
            .OrderBy(usage => usage.RecordedAtUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        if (oldUsage.Count == 0)
        {
            return 0;
        }
        var archivedUsage = oldUsage.Select(ToArchived).ToList();
        // Write to the archive first; only then remove from the live database. A failure in between leaves the
        // record in both, and the next round skips the copy that is already archived.
        await archive.ArchiveAsync(archivedUsage, cancellationToken);
        var movedIds = oldUsage.Select(usage => usage.Id).ToList();
        await dbContext.ToolUsageRecords
            .Where(usage => movedIds.Contains(usage.Id))
            .ExecuteDeleteAsync(cancellationToken);
        return oldUsage.Count;
    }

    private static ArchivedToolUsage ToArchived(ToolUsageRecord usage)
    {
        return new ArchivedToolUsage(
            usage.Id,
            usage.TenantId,
            usage.ToolId,
            usage.Quantity,
            usage.UsageCountAfter,
            usage.ProductionOrderId,
            usage.OrderNumber,
            usage.OrderOperationId,
            usage.OperationNumber,
            usage.MachineId,
            usage.OperatorId,
            usage.RecordedAtUtc,
            usage.RecordedBy);
    }
}

/// <summary>Runs <see cref="IMaintenanceHousekeeping"/> for every active tenant at a fixed interval.</summary>
internal sealed class MaintenanceHousekeepingService(
    IServiceScopeFactory scopeFactory,
    IOptions<MaintenanceOptions> options,
    ILogger<MaintenanceHousekeepingService> logger) : BackgroundService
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
            logger.LogWarning("Maintenance housekeeping could not list tenants: {Error}", exception.Message);
            return;
        }

        foreach (var tenantId in tenantIds)
        {
            try
            {
                await using var tenantServiceScope = scopeFactory.CreateAsyncScope();
                var tenantScope = tenantServiceScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
                tenantScope.Enter(tenantId, "system:maintenance-housekeeping");
                var housekeeping = tenantServiceScope.ServiceProvider.GetRequiredService<IMaintenanceHousekeeping>();
                var result = await housekeeping.RunAsync(stoppingToken);
                if (result.WorkOrdersCreated > 0 || result.ToolUsageArchived > 0)
                {
                    logger.LogInformation("Maintenance housekeeping for tenant {TenantId}: {Result}", tenantId, result);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Maintenance housekeeping failed for tenant {TenantId}.", tenantId);
            }
        }
    }
}
