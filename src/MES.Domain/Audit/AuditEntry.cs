using MES.Domain.Common;

namespace MES.Domain.Audit;

public enum AuditAction
{
    Created = 1,
    Updated = 2,
    Deleted = 3,
    /// <summary>Security-relevant event that is not a plain row change (password reset, role grant, session revoke...).</summary>
    SecurityEvent = 4,
    /// <summary>Business event such as approval or release.</summary>
    BusinessEvent = 5,
}

/// <summary>
/// Immutable audit record (ALCOA+: attributable, legible, contemporaneous, original, accurate).
/// Written in the same transaction as the change it describes; updates and deletes are rejected.
/// </summary>
public class AuditEntry : Entity
{
    private AuditEntry() { }

    public AuditEntry(
        Guid? tenantId,
        string? userId,
        string? userName,
        AuditAction action,
        string entityType,
        string entityId,
        string? changes,
        string? reason,
        string? correlationId,
        DateTimeOffset occurredAtUtc)
    {
        TenantId = tenantId;
        UserId = userId;
        UserName = userName;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        Changes = changes;
        Reason = reason;
        CorrelationId = correlationId;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid? TenantId { get; private set; }
    public string? UserId { get; private set; }
    public string? UserName { get; private set; }
    public AuditAction Action { get; private set; }
    public string EntityType { get; private set; } = default!;
    public string EntityId { get; private set; } = default!;
    /// <summary>JSON object: { "Property": { "old": ..., "new": ... } }.</summary>
    public string? Changes { get; private set; }
    public string? Reason { get; private set; }
    public string? CorrelationId { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
}
