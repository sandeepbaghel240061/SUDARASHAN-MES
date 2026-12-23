using MES.Domain.Integration;
using MES.Domain.Production;

namespace MES.Application.Abstractions;

/// <summary>
/// Lets the production module tell the external systems what happened, without knowing anything about them. The
/// integration module turns each call into outbound messages for every active outbound flow of that kind. The
/// messages are added to the caller's unit of work, so they are saved together with the business change (or not
/// at all). Without the integration module nothing happens.
/// </summary>
public interface IOutboundEventPublisher
{
    /// <summary>A production order was created or changed status or progress.</summary>
    Task OrderChangedAsync(ProductionOrder order, string reason, CancellationToken cancellationToken = default);

    /// <summary>Good, scrap or rework quantity was reported on an operation (also a reversal).</summary>
    Task ConfirmationReportedAsync(
        ProductionOrder order,
        ProductionConfirmation confirmation,
        CancellationToken cancellationToken = default);
}

internal sealed class NoOutboundEventPublisher : IOutboundEventPublisher
{
    public Task OrderChangedAsync(ProductionOrder order, string reason, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task ConfirmationReportedAsync(
        ProductionOrder order,
        ProductionConfirmation confirmation,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}

/// <summary>An integration message as it is kept in the historical database (enum values as text).</summary>
public sealed record ArchivedIntegrationMessage(
    Guid Id,
    Guid TenantId,
    Guid ConnectionId,
    string ConnectionCode,
    string Direction,
    string EntityType,
    string EventType,
    string? BusinessKey,
    string? IdempotencyKey,
    string Payload,
    string Status,
    int AttemptCount,
    DateTimeOffset ReceivedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    int? ResponseStatusCode,
    string? ErrorMessage,
    string? ResultReference);

/// <summary>
/// Where finished integration messages go when they are older than the live window. Live production database
/// (PDS) = open and recent messages; historical database (ODS) = the finished ones, for audit and reporting.
/// </summary>
public interface IIntegrationHistoryArchive
{
    bool IsConfigured { get; }

    /// <summary>Writes the messages; ones already archived (same id) are skipped, so a retry is safe.</summary>
    Task ArchiveAsync(IReadOnlyList<ArchivedIntegrationMessage> messages, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ArchivedIntegrationMessage>> MessagesAsync(
        Guid tenantId,
        string? businessKey,
        int maximumRows,
        CancellationToken cancellationToken = default);
}
