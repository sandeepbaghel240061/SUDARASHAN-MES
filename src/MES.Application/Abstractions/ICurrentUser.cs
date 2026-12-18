namespace MES.Application.Abstractions;

/// <summary>The caller of the current operation (API request or Blazor circuit).</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid? UserId { get; }
    string? UserName { get; }
    Guid? TenantId { get; }
    Guid? SessionId { get; }
}

/// <summary>Resolves the effective permissions of a user (cached, invalidated on change).</summary>
public interface IPermissionService
{
    Task<IReadOnlySet<string>> GetPermissionsAsync(Guid userId, CancellationToken cancellationToken = default);
    void Invalidate(Guid userId);
    void InvalidateAll();
}

/// <summary>
/// Service-layer authorization. Every state-changing application operation calls DemandAsync, so the
/// rules hold no matter which front end (API, Blazor, worker) invokes the service.
/// </summary>
public interface IAccessGuard
{
    Task DemandAsync(string permission, CancellationToken cancellationToken = default);
    Task<bool> HasAsync(string permission, CancellationToken cancellationToken = default);
    /// <summary>The user name to record as the actor of a business action. Throws when anonymous.</summary>
    string ActorName { get; }
}

/// <summary>Writes business and security events to the audit trail (persisted with the next save).</summary>
public interface IAuditTrail
{
    void Record(
        Domain.Audit.AuditAction action,
        string entityType,
        string entityId,
        string description,
        object? details = null);
}
