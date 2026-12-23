using MES.Application.Abstractions;
using MES.MachineIntegration.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.MachineIntegration.Integrator;

/// <summary>
/// Runs <see cref="IActionProcessor"/> for every active tenant, every second by default. Enable it in exactly one
/// host (by default the API). When the host stops, the groups that run on shut-down are carried out first.
/// </summary>
internal sealed class ActionProcessorService(
    IServiceScopeFactory scopeFactory,
    IOptions<MachineIntegrationOptions> options,
    ILogger<ActionProcessorService> logger) : BackgroundService
{
    private static readonly TimeSpan HousekeepingEvery = TimeSpan.FromMinutes(1);

    private readonly HashSet<Guid> _tenantsStarted = [];
    private DateTimeOffset _lastHousekeepingUtc = DateTimeOffset.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, options.Value.Integrator.ProcessorIntervalSeconds));
        using var timer = new PeriodicTimer(interval);
        do
        {
            var includeHousekeeping = DateTimeOffset.UtcNow - _lastHousekeepingUtc >= HousekeepingEvery;
            if (includeHousekeeping)
            {
                _lastHousekeepingUtc = DateTimeOffset.UtcNow;
            }
            await RunForAllTenantsAsync(includeHousekeeping, stoppingToken);
        }
        while (await WaitForNextRoundAsync(timer, stoppingToken));
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        // Stop the timer first, then run the shut-down groups. The caller's token limits how long this may take.
        await base.StopAsync(cancellationToken);
        await RunShutdownForAllTenantsAsync(cancellationToken);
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

    private async Task<IReadOnlyList<Guid>> ListTenantsAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var listScope = scopeFactory.CreateAsyncScope();
            var tenantScope = listScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
            return await tenantScope.ActiveTenantIdsAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return [];
        }
        catch (Exception exception)
        {
            logger.LogWarning("The action processor could not list tenants: {Error}", exception.Message);
            return [];
        }
    }

    private async Task RunForAllTenantsAsync(bool includeHousekeeping, CancellationToken stoppingToken)
    {
        foreach (var tenantId in await ListTenantsAsync(stoppingToken))
        {
            try
            {
                await using var tenantServiceScope = scopeFactory.CreateAsyncScope();
                var tenantScope = tenantServiceScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
                tenantScope.Enter(tenantId, "system:integrator");
                var processor = tenantServiceScope.ServiceProvider.GetRequiredService<IActionProcessor>();
                var isFirstRound = _tenantsStarted.Add(tenantId);
                var result = await processor.RunAsync(isFirstRound, includeHousekeeping, stoppingToken);
                if (result.DidAnything)
                {
                    logger.LogDebug("Action processor for tenant {TenantId}: {Result}", tenantId, result);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "The action processor failed for tenant {TenantId}.", tenantId);
            }
        }
    }

    private async Task RunShutdownForAllTenantsAsync(CancellationToken cancellationToken)
    {
        foreach (var tenantId in await ListTenantsAsync(cancellationToken))
        {
            try
            {
                await using var tenantServiceScope = scopeFactory.CreateAsyncScope();
                var tenantScope = tenantServiceScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
                tenantScope.Enter(tenantId, "system:integrator");
                var processor = tenantServiceScope.ServiceProvider.GetRequiredService<IActionProcessor>();
                await processor.RunShutdownAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "The shut-down actions failed for tenant {TenantId}.", tenantId);
            }
        }
    }
}
