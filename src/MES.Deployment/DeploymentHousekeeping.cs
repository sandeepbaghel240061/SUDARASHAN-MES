using MES.Application.Abstractions;
using MES.Domain.Deployment;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.Deployment;

public sealed record DeploymentHousekeepingResult(int ScheduledActionsRun, int NotificationsSent, int NotificationsDropped, int ServicesChecked = 0);

public interface IDeploymentHousekeeping
{
    /// <summary>One round of background work for the current tenant (the caller sets the tenant).</summary>
    Task<DeploymentHousekeepingResult> RunAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Background work of the Global Process Manager: checks the health of every registered service, runs deployments whose scheduled time has come, and tells the
/// primary site about deployments it has not heard of yet. Notifications that cannot be delivered for several
/// days are dropped, as the primary site does when its own message queue holds them too long.
/// </summary>
internal sealed class DeploymentHousekeeping(
    IApplicationDbContext db,
    DeploymentExecutor executor,
    DeploymentServiceHub serviceHub,
    IClock clock) : IDeploymentHousekeeping
{
    private const int RoundLimit = 20;

    public async Task<DeploymentHousekeepingResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;
        var dueActions = await db.DeploymentActions
            .Include(action => action.Results)
            .Where(action => action.Status == DeploymentActionStatus.Scheduled && action.ScheduledForUtc != null && action.ScheduledForUtc <= now)
            .OrderBy(action => action.ScheduledForUtc)
            .Take(RoundLimit)
            .ToListAsync(cancellationToken);
        foreach (var action in dueActions)
        {
            await executor.RunAsync(action, cancellationToken);
        }

        var sent = 0;
        var dropped = 0;
        var pendingNotifications = await db.DeploymentActions
            .Where(action => action.PrimaryNotificationNeeded && action.Status == DeploymentActionStatus.Succeeded)
            .OrderBy(action => action.ProcessedAtUtc)
            .Take(RoundLimit)
            .ToListAsync(cancellationToken);
        var retentionLimit = now.AddDays(-executor.NotificationRetentionDays);
        foreach (var action in pendingNotifications)
        {
            if (action.ProcessedAtUtc < retentionLimit)
            {
                action.NotePrimaryNotified(now);
                dropped++;
                continue;
            }
            await executor.TryNotifyPrimaryAsync(action, cancellationToken);
            if (!action.PrimaryNotificationNeeded)
            {
                sent++;
            }
        }
        if (dropped > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        var servicesChecked = await serviceHub.CheckDueServicesAsync(cancellationToken);
        return new DeploymentHousekeepingResult(dueActions.Count, sent, dropped, servicesChecked);
    }
}

internal sealed class DeploymentHousekeepingService(
    IServiceScopeFactory scopeFactory,
    IOptions<DeploymentSettings> settings,
    ILogger<DeploymentHousekeepingService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(5, settings.Value.HousekeepingIntervalSeconds));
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
            logger.LogWarning("Deployment housekeeping could not list tenants: {Error}", exception.Message);
            return;
        }
        foreach (var tenantId in tenantIds)
        {
            try
            {
                await using var tenantServiceScope = scopeFactory.CreateAsyncScope();
                var tenantScope = tenantServiceScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
                tenantScope.Enter(tenantId, "system:deployment");
                var housekeeping = tenantServiceScope.ServiceProvider.GetRequiredService<IDeploymentHousekeeping>();
                var result = await housekeeping.RunAsync(stoppingToken);
                if (result.ScheduledActionsRun + result.NotificationsSent + result.NotificationsDropped > 0)
                {
                    logger.LogInformation("Deployment housekeeping for tenant {TenantId}: {Result}", tenantId, result);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Deployment housekeeping failed for tenant {TenantId}.", tenantId);
            }
        }
    }
}
