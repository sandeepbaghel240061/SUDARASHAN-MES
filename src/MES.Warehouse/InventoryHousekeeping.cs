using MES.Application.Abstractions;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.Warehouse;

/// <summary>Settings of the inventory module (configuration section "Inventory").</summary>
public sealed class InventoryOptions
{
    public const string Section = "Inventory";

    /// <summary>Run the inventory housekeeping in this host (enable it in exactly one host, by default the API).</summary>
    public bool RunHousekeeping { get; set; } = true;

    public int HousekeepingIntervalSeconds { get; set; } = 300;

    /// <summary>Stock movements stay this many days in the live database (PDS) before they move to the historical database (ODS).</summary>
    public int LiveMovementDays { get; set; } = 90;

    /// <summary>Movements moved to the historical database per round.</summary>
    public int ArchiveBatchSize { get; set; } = 5000;
}

public interface IInventoryHousekeeping
{
    /// <summary>One round of background work for the current tenant (the caller sets the tenant).</summary>
    Task<InventoryHousekeepingResult> RunAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Periodic inventory work: marks released lots whose expiry date has passed as Expired, and moves stock movements
/// older than <see cref="InventoryOptions.LiveMovementDays"/> from the live database (PDS) to the historical
/// database (ODS). Without a historical database the movements stay in the live database: the stock ledger is never
/// deleted. Stock balances, lots, serial numbers and genealogy links always stay in the live database.
/// </summary>
internal sealed class InventoryHousekeeping(
    IApplicationDbContext dbContext,
    IInventoryHistoryArchive archive,
    IClock clock,
    IOptions<InventoryOptions> options) : IInventoryHousekeeping
{
    public async Task<InventoryHousekeepingResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var lotsExpired = await ExpireLotsAsync(cancellationToken);
        var movementsArchived = await ArchiveOldMovementsAsync(cancellationToken);
        return new InventoryHousekeepingResult(lotsExpired, movementsArchived);
    }

    private async Task<int> ExpireLotsAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var dueLots = await dbContext.MaterialLots
            .Where(lot => lot.Status == Domain.Inventory.LotStatus.Released
                && lot.ExpiresOn != null
                && lot.ExpiresOn < today)
            .Take(1000)
            .ToListAsync(cancellationToken);
        var expiredCount = 0;
        foreach (var lot in dueLots)
        {
            if (lot.ExpireIfDue(now))
            {
                expiredCount = expiredCount + 1;
            }
        }
        if (expiredCount > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        return expiredCount;
    }

    private async Task<int> ArchiveOldMovementsAsync(CancellationToken cancellationToken)
    {
        if (!archive.IsConfigured)
        {
            return 0;
        }
        var settings = options.Value;
        var liveCutoff = clock.UtcNow.AddDays(-Math.Max(1, settings.LiveMovementDays));
        var batchSize = Math.Max(100, settings.ArchiveBatchSize);
        var oldMovements = await dbContext.InventoryMovements
            .AsNoTracking()
            .Where(movement => movement.PostedAtUtc < liveCutoff)
            .OrderBy(movement => movement.PostedAtUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        if (oldMovements.Count == 0)
        {
            return 0;
        }
        var archivedMovements = oldMovements.Select(MovementReader.ToRecord).ToList();
        // Write to the archive first; only then remove from the live database. A failure in between leaves the
        // movement in both, and the next round skips the copy that is already archived.
        await archive.ArchiveAsync(archivedMovements, cancellationToken);
        var movedIds = oldMovements.Select(movement => movement.Id).ToList();
        await dbContext.InventoryMovements
            .Where(movement => movedIds.Contains(movement.Id))
            .ExecuteDeleteAsync(cancellationToken);
        return oldMovements.Count;
    }
}

/// <summary>Runs <see cref="IInventoryHousekeeping"/> for every active tenant at a fixed interval.</summary>
internal sealed class InventoryHousekeepingService(
    IServiceScopeFactory scopeFactory,
    IOptions<InventoryOptions> options,
    ILogger<InventoryHousekeepingService> logger) : BackgroundService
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
            logger.LogWarning("Inventory housekeeping could not list tenants: {Error}", exception.Message);
            return;
        }

        foreach (var tenantId in tenantIds)
        {
            try
            {
                await using var tenantServiceScope = scopeFactory.CreateAsyncScope();
                var tenantScope = tenantServiceScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
                tenantScope.Enter(tenantId, "system:inventory-housekeeping");
                var housekeeping = tenantServiceScope.ServiceProvider.GetRequiredService<IInventoryHousekeeping>();
                var result = await housekeeping.RunAsync(stoppingToken);
                if (result.LotsExpired > 0 || result.MovementsArchived > 0)
                {
                    logger.LogInformation("Inventory housekeeping for tenant {TenantId}: {Result}", tenantId, result);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Inventory housekeeping failed for tenant {TenantId}.", tenantId);
            }
        }
    }
}
