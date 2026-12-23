using MES.Domain.Common;

namespace MES.Domain.Integration;

/// <summary>How long to wait between delivery attempts and when to give up.</summary>
public static class IntegrationRetryPolicy
{
    public const int DefaultMaximumAttempts = 6;

    private static readonly TimeSpan[] Delays =
    [
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(15),
        TimeSpan.FromHours(1),
        TimeSpan.FromHours(6),
    ];

    /// <summary>The wait after the given number of failed attempts (1 = after the first failure).</summary>
    public static TimeSpan DelayAfterAttempt(int failedAttempts)
    {
        var index = Math.Clamp(failedAttempts - 1, 0, Delays.Length - 1);
        return Delays[index];
    }

    /// <summary>
    /// A permanent error will not get better by trying again: the other system refused the content (4xx), except
    /// "request timeout" (408), "too many requests" (429) and "locked" (423).
    /// </summary>
    public static bool IsPermanentHttpFailure(int statusCode)
    {
        var isClientError = statusCode is >= 400 and < 500;
        var isRetryable = statusCode is 408 or 423 or 429;
        return isClientError && !isRetryable;
    }
}

/// <summary>
/// One message that moved, or should move, between the MES and an external system. Outbound messages are written
/// in the same database transaction as the business change that caused them (the outbox pattern), so a message is
/// never lost and never sent for a change that was rolled back. The sender delivers them with retries.
/// Succeeded and dead messages older than the live window move to the historical database (ODS).
/// </summary>
public class IntegrationMessage : TenantEntity
{
    private IntegrationMessage() { }

    private IntegrationMessage(
        Guid connectionId,
        Guid? flowId,
        IntegrationDirection direction,
        IntegrationEntityType entityType,
        string eventType,
        string? businessKey,
        string? idempotencyKey,
        string payload,
        DateTimeOffset now)
    {
        ConnectionId = connectionId;
        FlowId = flowId;
        Direction = direction;
        EntityType = entityType;
        EventType = Guard.Required(eventType, "Event type", 100);
        BusinessKey = Guard.Optional(businessKey, "Business key", 100);
        IdempotencyKey = Guard.Optional(idempotencyKey, "Idempotency key", 200);
        Payload = payload ?? throw new DomainException("A message needs a payload.");
        Status = IntegrationMessageStatus.Pending;
        NextAttemptAtUtc = now;
        ReceivedAtUtc = now;
    }

    public Guid ConnectionId { get; private set; }
    public Guid? FlowId { get; private set; }
    public IntegrationDirection Direction { get; private set; }
    public IntegrationEntityType EntityType { get; private set; }
    public string EventType { get; private set; } = default!;

    /// <summary>The business object the message is about (order number, material number); for searching.</summary>
    public string? BusinessKey { get; private set; }

    /// <summary>
    /// Inbound: the sender's own id of the message; a repeated key is recognised and not processed twice.
    /// Outbound: sent to the other system in the Idempotency-Key header so it can ignore a repeated delivery.
    /// </summary>
    public string? IdempotencyKey { get; private set; }

    /// <summary>The JSON document: as received (inbound) or as sent (outbound, after field mapping).</summary>
    public string Payload { get; private set; } = default!;

    public IntegrationMessageStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTimeOffset ReceivedAtUtc { get; private set; }
    public DateTimeOffset? NextAttemptAtUtc { get; private set; }
    public DateTimeOffset? LastAttemptAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public int? ResponseStatusCode { get; private set; }
    public string? ErrorMessage { get; private set; }

    /// <summary>
    /// Outbound status events: fingerprint of the content without time and reason. A new event with the same
    /// fingerprint as the previous one for the same object is not worth sending and is not written.
    /// </summary>
    public string? ContentHash { get; private set; }

    /// <summary>What the processing created or changed (for example the order number of an imported order).</summary>
    public string? ResultReference { get; private set; }

    public static IntegrationMessage CreateOutbound(
        Guid connectionId,
        Guid flowId,
        IntegrationEntityType entityType,
        string eventType,
        string? businessKey,
        string payload,
        DateTimeOffset now,
        string? contentHash = null)
    {
        var message = new IntegrationMessage(
            connectionId,
            flowId,
            IntegrationDirection.Outbound,
            entityType,
            eventType,
            businessKey,
            null,
            payload,
            now);
        // The message id doubles as the idempotency key of the delivery.
        message.IdempotencyKey = message.Id.ToString();
        message.ContentHash = Guard.Optional(contentHash, "Content hash", 64);
        return message;
    }

    public static IntegrationMessage CreateInbound(
        Guid connectionId,
        Guid? flowId,
        IntegrationEntityType entityType,
        string? businessKey,
        string? idempotencyKey,
        string payload,
        DateTimeOffset now)
    {
        return new IntegrationMessage(
            connectionId,
            flowId,
            IntegrationDirection.Inbound,
            entityType,
            $"{entityType}.received",
            businessKey,
            idempotencyKey,
            payload,
            now);
    }

    /// <summary>Records that an attempt is starting.</summary>
    public void BeginAttempt(DateTimeOffset now)
    {
        if (Status is IntegrationMessageStatus.Succeeded or IntegrationMessageStatus.Discarded)
        {
            throw new DomainException("The message is already finished.");
        }
        AttemptCount++;
        LastAttemptAtUtc = now;
    }

    public void Succeed(int? responseStatusCode, string? resultReference, DateTimeOffset now)
    {
        Status = IntegrationMessageStatus.Succeeded;
        ResponseStatusCode = responseStatusCode;
        ResultReference = Guard.Optional(resultReference, "Result reference", 200);
        ErrorMessage = null;
        NextAttemptAtUtc = null;
        CompletedAtUtc = now;
    }

    /// <summary>
    /// Records a failed attempt. A permanent failure, or reaching the attempt limit, makes the message a dead letter;
    /// otherwise the next attempt is planned after the back-off delay.
    /// </summary>
    public void Fail(
        string error,
        int? responseStatusCode,
        bool isPermanent,
        int maximumAttempts,
        DateTimeOffset now)
    {
        ErrorMessage = Truncate(error, 2000);
        ResponseStatusCode = responseStatusCode;
        if (isPermanent || AttemptCount >= maximumAttempts)
        {
            Status = IntegrationMessageStatus.DeadLetter;
            NextAttemptAtUtc = null;
            CompletedAtUtc = now;
            return;
        }
        Status = IntegrationMessageStatus.Failed;
        NextAttemptAtUtc = now + IntegrationRetryPolicy.DelayAfterAttempt(AttemptCount);
    }

    /// <summary>
    /// Records that an incoming document could not be applied. There is no automatic retry: the sender's data or
    /// the MES master data has to be corrected first, then a person retries.
    /// </summary>
    public void FailInbound(string error, DateTimeOffset now)
    {
        ErrorMessage = Truncate(error, 2000);
        Status = IntegrationMessageStatus.Failed;
        NextAttemptAtUtc = null;
        CompletedAtUtc = null;
        LastAttemptAtUtc = now;
    }

    /// <summary>A person asks for another round of attempts for a failed or dead message.</summary>
    public void Requeue(DateTimeOffset now)
    {
        if (Status is not (IntegrationMessageStatus.Failed or IntegrationMessageStatus.DeadLetter))
        {
            throw new DomainException("Only failed or dead messages can be retried.");
        }
        Status = IntegrationMessageStatus.Pending;
        ErrorMessage = null;
        AttemptCount = 0;
        NextAttemptAtUtc = now;
        CompletedAtUtc = null;
    }

    /// <summary>A person gives up on the message.</summary>
    public void Discard(string reason, DateTimeOffset now)
    {
        if (Status is IntegrationMessageStatus.Succeeded or IntegrationMessageStatus.Discarded)
        {
            throw new DomainException("The message is already finished.");
        }
        Status = IntegrationMessageStatus.Discarded;
        ErrorMessage = Truncate("Discarded: " + Guard.Required(reason, "Reason", 500), 2000);
        NextAttemptAtUtc = null;
        CompletedAtUtc = now;
    }

    public bool IsFinished => Status is IntegrationMessageStatus.Succeeded or IntegrationMessageStatus.Discarded
        or IntegrationMessageStatus.DeadLetter;

    private static string Truncate(string text, int maximumLength)
    {
        return text.Length <= maximumLength ? text : text[..maximumLength];
    }
}
