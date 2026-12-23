using MES.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.Production;

/// <summary>
/// Runs the production housekeeping (archiving of finished orders to the historical database) for every active
/// tenant at a fixed interval.
/// </summary>
internal sealed class ProductionHousekeepingService(
    IServiceScopeFactory scopeFactory,
    IOptions<ProductionOptions> options,
    ILogger<ProductionHousekeepingService> logger) : BackgroundService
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
            logger.LogWarning("Production housekeeping could not list tenants: {Error}", exception.Message);
            return;
        }

        foreach (var tenantId in tenantIds)
        {
            try
            {
                await using var tenantServiceScope = scopeFactory.CreateAsyncScope();
                var tenantScope = tenantServiceScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
                tenantScope.Enter(tenantId, "system:production-housekeeping");
                var archiveService = tenantServiceScope.ServiceProvider.GetRequiredService<OrderArchiveService>();
                var result = await archiveService.ArchiveFinishedOrdersAsync(null, stoppingToken);
                if (result.ArchivedCount > 0 || result.FailedCount > 0)
                {
                    logger.LogInformation("Production housekeeping for tenant {TenantId}: {Result}", tenantId, result);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Production housekeeping failed for tenant {TenantId}.", tenantId);
            }
        }
    }
}
