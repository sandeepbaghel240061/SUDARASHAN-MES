using MES.Domain.Integration;

namespace MES.Integration;

public sealed record ConnectionDto(
    Guid Id,
    string Code,
    string Name,
    IntegrationSystemType SystemType,
    string? Description,
    string? BaseUrl,
    IntegrationAuthMode AuthMode,
    string? AuthHeaderName,
    string? SecretName,
    /// <summary>True when the host configuration holds a value for the named secret (the value is never shown).</summary>
    bool SecretConfigured,
    int TimeoutSeconds,
    bool IsActive,
    DateTimeOffset? LastTestedAtUtc,
    bool? LastTestSucceeded,
    string? LastTestMessage,
    int OpenMessages,
    int DeadMessages,
    Guid Version);

public sealed record ConnectionRequest(
    string Code,
    string Name,
    IntegrationSystemType SystemType,
    string? Description,
    string? BaseUrl,
    IntegrationAuthMode AuthMode,
    string? AuthHeaderName,
    string? SecretName,
    int TimeoutSeconds = 30,
    Guid? Version = null);

public sealed record ConnectionTestResultDto(bool Succeeded, int? StatusCode, string Message);

public sealed record FlowFieldDto(
    int Sequence,
    string SourcePath,
    string TargetField,
    FieldTransform Transform,
    bool IsRequired,
    string? DefaultValue,
    string? LookupTable);

public sealed record FlowFieldRequest(
    string SourcePath,
    string TargetField,
    FieldTransform Transform = FieldTransform.None,
    bool IsRequired = false,
    string? DefaultValue = null,
    string? LookupTable = null);

public sealed record FlowDto(
    Guid Id,
    Guid ConnectionId,
    string ConnectionCode,
    string Name,
    IntegrationDirection Direction,
    IntegrationEntityType EntityType,
    string? RelativeUrl,
    string HttpMethod,
    bool IsActive,
    IReadOnlyList<FlowFieldDto> Fields,
    Guid Version);

public sealed record FlowRequest(
    Guid ConnectionId,
    string Name,
    IntegrationDirection Direction,
    IntegrationEntityType EntityType,
    string? RelativeUrl,
    string HttpMethod,
    IReadOnlyList<FlowFieldRequest> Fields,
    Guid? Version = null);

public sealed record MessageSummaryDto(
    Guid Id,
    Guid ConnectionId,
    string ConnectionCode,
    IntegrationDirection Direction,
    IntegrationEntityType EntityType,
    string EventType,
    string? BusinessKey,
    IntegrationMessageStatus Status,
    int AttemptCount,
    DateTimeOffset ReceivedAtUtc,
    DateTimeOffset? NextAttemptAtUtc,
    DateTimeOffset? CompletedAtUtc,
    int? ResponseStatusCode,
    string? ErrorMessage,
    string? ResultReference);

public sealed record MessageDto(
    MessageSummaryDto Summary,
    string? IdempotencyKey,
    string Payload,
    DateTimeOffset? LastAttemptAtUtc,
    Guid Version);

public sealed record MessageFilter(
    Guid? ConnectionId = null,
    IntegrationDirection? Direction = null,
    IntegrationMessageStatus? Status = null,
    IntegrationEntityType? EntityType = null,
    string? BusinessKey = null);

public sealed record DiscardMessageRequest(string Reason);

public sealed record StatusCountDto(IntegrationMessageStatus Status, int Count);

public sealed record IntegrationSummaryDto(
    int ActiveConnections,
    int ActiveFlows,
    IReadOnlyList<StatusCountDto> OutboundByStatus,
    IReadOnlyList<StatusCountDto> InboundByStatus,
    DateTimeOffset? OldestOpenOutboundAtUtc);

/// <summary>What happened to a document sent into the MES.</summary>
public sealed record InboundResultDto(
    Guid MessageId,
    IntegrationMessageStatus Status,
    string? ResultReference,
    string Message,
    bool IsDuplicate);

/// <summary>The outcome of one delivery round.</summary>
public sealed record DeliveryRoundResult(int Delivered, int Failed, int DeadLettered);
