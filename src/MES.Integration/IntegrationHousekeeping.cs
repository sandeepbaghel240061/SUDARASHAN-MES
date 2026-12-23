using MES.Application.Abstractions;
using MES.Domain.Integration;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.Integration;

public sealed record IntegrationHousekeepingResult(int Delivered, int Failed, int DeadLettered, int Archived);

public interface IIntegrationHousekeeping
{
    /// <summary>One round of background work for the current tenant (the caller sets the tenant).</summary>
    Task<IntegrationHousekeepingResult> RunAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Delivers the outbound messages that are due and moves finished messages older than
/// <see cref="IntegrationOptions.LiveMessageDays"/> from the live database (PDS) to the historical database (ODS).
/// Open messages and failed inbound messages always stay in the live database. Without a historical database
/// nothing is moved: messages are never deleted.
/// </summary>
internal sealed class IntegrationHousekeeping(
    IApplicationDbContext dbContext,
    IOutboundDelivery delivery,
    IIntegrationHistoryArchive archive,
    IClock clock,
    IOptions<IntegrationOptions> options) : IIntegrationHousekeeping
{
    public async Task<IntegrationHousekeepingResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var deliveryResult = await delivery.DeliverDueAsync(cancellationToken);
        var archivedCount = await ArchiveFinishedMessagesAsync(options.Value, cancellationToken);
        return new IntegrationHousekeepingResult(
            deliveryResult.Delivered,
            deliveryResult.Failed,
            deliveryResult.DeadLettered,
            archivedCount);
    }

    private async Task<int> ArchiveFinishedMessagesAsync(IntegrationOptions settings, CancellationToken cancellationToken)
    {
        if (!archive.IsConfigured)
        {
            return 0;
        }
        var liveCutoff = clock.UtcNow.AddDays(-Math.Max(1, settings.LiveMessageDays));
        var batchSize = Math.Max(100, settings.ArchiveBatchSize);
        var oldMessages = await dbContext.IntegrationMessages
            .AsNoTracking()
            .Where(message => message.CompletedAtUtc != null
                && message.CompletedAtUtc < liveCutoff
                && (message.Status == IntegrationMessageStatus.Succeeded
                    || message.Status == IntegrationMessageStatus.Discarded
                    || message.Status == IntegrationMessageStatus.DeadLetter))
            .OrderBy(message => message.CompletedAtUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        if (oldMessages.Count == 0)
        {
            return 0;
        }
        var connectionCodes = await dbContext.IntegrationConnections
            .AsNoTracking()
            .IgnoreQueryFilters()
            .ToDictionaryAsync(connection => connection.Id, connection => connection.Code, cancellationToken);
        var archivedMessages = oldMessages
            .Select(message => ToArchived(message, connectionCodes.GetValueOrDefault(message.ConnectionId, "?")))
            .ToList();

        // Write to the archive first; only then remove from the live database. A failure in between leaves the
        // message in both, and the next round skips the copy that is already archived.
        await archive.ArchiveAsync(archivedMessages, cancellationToken);
        var movedIds = oldMessages.Select(message => message.Id).ToList();
        await dbContext.IntegrationMessages
            .Where(message => movedIds.Contains(message.Id))
            .ExecuteDeleteAsync(cancellationToken);
        return oldMessages.Count;
    }

    internal static ArchivedIntegrationMessage ToArchived(IntegrationMessage message, string connectionCode)
    {
        return new ArchivedIntegrationMessage(
            message.Id,
            message.TenantId,
            message.ConnectionId,
            connectionCode,
            message.Direction.ToString(),
            message.EntityType.ToString(),
            message.EventType,
            message.BusinessKey,
            message.IdempotencyKey,
            message.Payload,
            message.Status.ToString(),
            message.AttemptCount,
            message.ReceivedAtUtc,
            message.CompletedAtUtc,
            message.ResponseStatusCode,
            message.ErrorMessage,
            message.ResultReference);
    }
}

/// <summary>Runs <see cref="IIntegrationHousekeeping"/> for every active tenant at a fixed interval.</summary>
internal sealed class IntegrationHousekeepingService(
    IServiceScopeFactory scopeFactory,
    IOptions<IntegrationOptions> options,
    ILogger<IntegrationHousekeepingService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(2, options.Value.IntervalSeconds));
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
            logger.LogWarning("Integration housekeeping could not list tenants: {Error}", exception.Message);
            return;
        }

        foreach (var tenantId in tenantIds)
        {
            try
            {
                await using var tenantServiceScope = scopeFactory.CreateAsyncScope();
                var tenantScope = tenantServiceScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
                tenantScope.Enter(tenantId, "system:integration");
                var housekeeping = tenantServiceScope.ServiceProvider.GetRequiredService<IIntegrationHousekeeping>();
                var result = await housekeeping.RunAsync(stoppingToken);
                if (result.Delivered > 0 || result.Failed > 0 || result.DeadLettered > 0 || result.Archived > 0)
                {
                    logger.LogInformation("Integration housekeeping for tenant {TenantId}: {Result}", tenantId, result);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Integration housekeeping failed for tenant {TenantId}.", tenantId);
            }
        }
    }
}
