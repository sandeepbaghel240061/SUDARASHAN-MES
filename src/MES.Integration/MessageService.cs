using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Integration;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Integration;

public interface IMessageService
{
    Task<PagedResult<MessageSummaryDto>> ListAsync(
        PageRequest page,
        MessageFilter filter,
        CancellationToken cancellationToken = default);

    Task<MessageDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Messages of the business object (for example an order number) that were already moved to the historical
    /// database (ODS), newest first.
    /// </summary>
    Task<IReadOnlyList<ArchivedIntegrationMessage>> ArchivedAsync(
        string businessKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Outbound: sends again as soon as possible. Inbound: processes the document again now, as the person who
    /// asks (their permissions apply), for example after the missing master data was created.
    /// </summary>
    Task<MessageDto> RetryAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MessageDto> DiscardAsync(Guid id, DiscardMessageRequest request, CancellationToken cancellationToken = default);

    Task<IntegrationSummaryDto> SummaryAsync(CancellationToken cancellationToken = default);

    /// <summary>Delivers the due outbound messages now instead of waiting for the next round of the sender.</summary>
    Task<DeliveryRoundResult> DeliverNowAsync(CancellationToken cancellationToken = default);
}

/// <summary>The message log: search, inspect, retry and discard.</summary>
internal sealed class MessageService(
    IntegrationData data,
    IAccessGuard guard,
    IAuditTrail audit,
    IInboundProcessor inboundProcessor,
    IOutboundDelivery delivery,
    IIntegrationHistoryArchive archive) : IMessageService
{
    private const int MaximumArchivedRows = 200;

    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<MessageSummaryDto>> ListAsync(
        PageRequest page,
        MessageFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Read, cancellationToken);
        var query = Db.IntegrationMessages.AsNoTracking().AsQueryable();
        if (filter.ConnectionId is { } connectionId)
        {
            query = query.Where(message => message.ConnectionId == connectionId);
        }
        if (filter.Direction is { } direction)
        {
            query = query.Where(message => message.Direction == direction);
        }
        if (filter.Status is { } status)
        {
            query = query.Where(message => message.Status == status);
        }
        if (filter.EntityType is { } entityType)
        {
            query = query.Where(message => message.EntityType == entityType);
        }
        if (!string.IsNullOrWhiteSpace(filter.BusinessKey))
        {
            var businessKey = filter.BusinessKey.Trim();
            query = query.Where(message => message.BusinessKey == businessKey);
        }
        var totalCount = await query.CountAsync(cancellationToken);
        var messages = await query
            .OrderByDescending(message => message.ReceivedAtUtc)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var connectionCodes = await ConnectionCodesAsync(cancellationToken);
        var items = messages
            .Select(message => IntegrationData.ToSummary(message, connectionCodes.GetValueOrDefault(message.ConnectionId, "?")))
            .ToList();
        return new PagedResult<MessageSummaryDto>(items, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<MessageDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Read, cancellationToken);
        var message = await LoadAsync(id, cancellationToken);
        return await ToDtoAsync(message, cancellationToken);
    }

    public async Task<IReadOnlyList<ArchivedIntegrationMessage>> ArchivedAsync(
        string businessKey,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Read, cancellationToken);
        var tenantId = await Db.IntegrationConnections
            .AsNoTracking()
            .Select(connection => connection.TenantId)
            .FirstOrDefaultAsync(cancellationToken);
        if (tenantId == Guid.Empty)
        {
            return [];
        }
        return await archive.MessagesAsync(tenantId, businessKey, MaximumArchivedRows, cancellationToken);
    }

    public async Task<MessageDto> RetryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Operate, cancellationToken);
        var message = await LoadAsync(id, cancellationToken);
        message.Requeue(data.Now);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(IntegrationMessage),
            message.Id.ToString(),
            $"Integration message {message.EventType} {message.BusinessKey} queued for another attempt");
        await Db.SaveChangesAsync(cancellationToken);
        if (message.Direction == IntegrationDirection.Inbound)
        {
            message = await inboundProcessor.ProcessAsync(message.Id, cancellationToken);
        }
        return await ToDtoAsync(message, cancellationToken);
    }

    public async Task<MessageDto> DiscardAsync(
        Guid id,
        DiscardMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Operate, cancellationToken);
        var message = await LoadAsync(id, cancellationToken);
        message.Discard(request.Reason, data.Now);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(IntegrationMessage),
            message.Id.ToString(),
            $"Integration message {message.EventType} {message.BusinessKey} discarded: {request.Reason}");
        await Db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(message, cancellationToken);
    }

    public async Task<IntegrationSummaryDto> SummaryAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Read, cancellationToken);
        var activeConnections = await Db.IntegrationConnections.CountAsync(connection => connection.IsActive, cancellationToken);
        var activeFlows = await Db.IntegrationFlows.CountAsync(flow => flow.IsActive, cancellationToken);
        var counts = await Db.IntegrationMessages
            .AsNoTracking()
            .GroupBy(message => new { message.Direction, message.Status })
            .Select(group => new { group.Key.Direction, group.Key.Status, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var oldestOpen = await Db.IntegrationMessages
            .AsNoTracking()
            .Where(message => message.Direction == IntegrationDirection.Outbound
                && (message.Status == IntegrationMessageStatus.Pending || message.Status == IntegrationMessageStatus.Failed))
            .OrderBy(message => message.ReceivedAtUtc)
            .Select(message => (DateTimeOffset?)message.ReceivedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        return new IntegrationSummaryDto(
            activeConnections,
            activeFlows,
            CountsOf(counts.Where(row => row.Direction == IntegrationDirection.Outbound).Select(row => (row.Status, row.Count))),
            CountsOf(counts.Where(row => row.Direction == IntegrationDirection.Inbound).Select(row => (row.Status, row.Count))),
            oldestOpen);
    }

    public async Task<DeliveryRoundResult> DeliverNowAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Operate, cancellationToken);
        return await delivery.DeliverDueAsync(cancellationToken);
    }

    private static IReadOnlyList<StatusCountDto> CountsOf(IEnumerable<(IntegrationMessageStatus Status, int Count)> rows)
    {
        return rows
            .OrderBy(row => row.Status)
            .Select(row => new StatusCountDto(row.Status, row.Count))
            .ToList();
    }

    private async Task<IntegrationMessage> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        return await Db.IntegrationMessages.FirstOrDefaultAsync(message => message.Id == id, cancellationToken)
            ?? throw new NotFoundException("Message", id);
    }

    private async Task<MessageDto> ToDtoAsync(IntegrationMessage message, CancellationToken cancellationToken)
    {
        var connectionCodes = await ConnectionCodesAsync(cancellationToken);
        var summary = IntegrationData.ToSummary(message, connectionCodes.GetValueOrDefault(message.ConnectionId, "?"));
        return new MessageDto(summary, message.IdempotencyKey, message.Payload, message.LastAttemptAtUtc, message.Version);
    }

    private async Task<Dictionary<Guid, string>> ConnectionCodesAsync(CancellationToken cancellationToken)
    {
        return await Db.IntegrationConnections
            .AsNoTracking()
            .ToDictionaryAsync(connection => connection.Id, connection => connection.Code, cancellationToken);
    }
}
