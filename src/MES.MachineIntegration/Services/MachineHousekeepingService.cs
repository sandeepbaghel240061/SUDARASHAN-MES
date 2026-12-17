using MES.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.MachineIntegration.Services;

/// <summary>
/// Runs <see cref="IMachineHousekeeping"/> for every active tenant at a fixed interval. Enable it in exactly one
/// host (by default the API, which also receives the gateway uploads).
/// </summary>
internal sealed class MachineHousekeepingService(
    IServiceScopeFactory scopeFactory,
    IOptions<MachineIntegrationOptions> options,
    ILogger<MachineHousekeepingService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(5, options.Value.HousekeepingIntervalSeconds));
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
            logger.LogWarning("Machine housekeeping could not list tenants: {Error}", exception.Message);
            return;
        }

        foreach (var tenantId in tenantIds)
        {
            try
            {
                await using var tenantServiceScope = scopeFactory.CreateAsyncScope();
                var tenantScope = tenantServiceScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
                tenantScope.Enter(tenantId, "system:machine-housekeeping");
                var housekeeping = tenantServiceScope.ServiceProvider.GetRequiredService<IMachineHousekeeping>();
                var result = await housekeeping.RunAsync(stoppingToken);
                var didSomething = result.AndonEscalations > 0
                    || result.ConnectionsMarkedOffline > 0
                    || result.WriteCommandsExpired > 0
                    || result.RowsArchived > 0
                    || result.RowsDeleted > 0
                    || result.EmailsSent > 0;
                if (didSomething)
                {
                    logger.LogInformation("Machine housekeeping for tenant {TenantId}: {Result}", tenantId, result);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Machine housekeeping failed for tenant {TenantId}.", tenantId);
            }
        }
    }
}
