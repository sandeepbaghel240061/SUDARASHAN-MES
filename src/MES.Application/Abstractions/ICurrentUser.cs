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

/// <summary>A user who can receive notifications.</summary>
public sealed record DirectoryUser(Guid UserId, string UserName, string DisplayName, string? Email);

/// <summary>Looks up active users of the current tenant, for notifications and escalation.</summary>
public interface IUserDirectory
{
    /// <summary>Active users holding the role (matched by name, without regard to case).</summary>
    Task<IReadOnlyList<DirectoryUser>> ActiveUsersInRoleAsync(string roleName, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> RoleNamesAsync(CancellationToken cancellationToken = default);

    /// <summary>The names of the roles a user holds.</summary>
    Task<IReadOnlyList<string>> RoleNamesOfUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
