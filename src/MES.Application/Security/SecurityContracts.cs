using MES.Domain.Security;
using MES.Shared.Paging;

namespace MES.Application.Security;

public sealed record UserDto(
    Guid Id,
    string UserName,
    string Email,
    string DisplayName,
    string? PhoneNumber,
    bool IsActive,
    bool IsLockedOut,
    bool MfaEnabled,
    bool MustChangePassword,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? LastLoginAtUtc,
    IReadOnlyList<string> Roles);
public sealed record CreateUserRequest(
    string UserName,
    string Email,
    string DisplayName,
    string? PhoneNumber,
    string Password,
    IReadOnlyList<string> Roles,
    bool MustChangePassword = true);
public sealed record UpdateUserRequest(string Email, string DisplayName, string? PhoneNumber);
public sealed record ResetPasswordRequest(string NewPassword, bool MustChangePassword = true);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record SetRolesRequest(IReadOnlyList<string> Roles);

public sealed record RoleDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsSystemRole,
    int UserCount,
    IReadOnlyList<string> Permissions);
public sealed record RoleRequest(string Name, string? Description);
public sealed record SetPermissionsRequest(IReadOnlyList<string> Permissions);

public sealed record LoginAttemptDto(
    Guid Id,
    Guid? UserId,
    string UserName,
    LoginResult Result,
    ClientType Client,
    string? IpAddress,
    string? UserAgent,
    DateTimeOffset OccurredAtUtc);
public sealed record SessionDto(
    Guid Id,
    Guid UserId,
    string UserName,
    ClientType Client,
    string? IpAddress,
    string? UserAgent,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset LastSeenAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? RevokedAtUtc,
    string? RevokedBy,
    bool IsActive);

public sealed record MfaSetupDto(string SharedKey, string AuthenticatorUri);
public sealed record MfaCodeRequest(string Code);

public sealed record LoginRequest(string UserName, string Password, string? MfaCode);
public sealed record ClientInfo(ClientType Client, string? IpAddress, string? UserAgent);

/// <summary>Outcome of a credential check. On success a server-side session was created.</summary>
public sealed record AuthenticationOutcome(
    LoginResult Result,
    Guid? UserId,
    Guid? TenantId,
    Guid? SessionId,
    string? UserName,
    string? DisplayName,
    bool MustChangePassword)
{
    public bool Succeeded => Result == LoginResult.Succeeded;
}

/// <summary>Credential verification, session lifecycle and self-service security.</summary>
public interface IMesAuthenticationService
{
    Task<AuthenticationOutcome> AuthenticateAsync(
        LoginRequest request,
        ClientInfo client,
        TimeSpan sessionLifetime,
        CancellationToken cancellationToken = default);

    /// <summary>Validates a session id (cached briefly). Returns false when revoked, expired or the user is inactive.</summary>
    Task<bool> IsSessionActiveAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task SignOutAsync(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>Stores the hash of a new refresh token on an API session and extends it.</summary>
    Task SetRefreshTokenAsync(
        Guid sessionId,
        string refreshToken,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken = default);

    /// <summary>Finds the active session that owns this refresh token, or null.</summary>
    Task<AuthenticationOutcome?> FindByRefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);

    Task ChangeOwnPasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);
    Task<MfaSetupDto> BeginMfaSetupAsync(CancellationToken cancellationToken = default);
    Task EnableMfaAsync(MfaCodeRequest request, CancellationToken cancellationToken = default);
    Task DisableMfaAsync(MfaCodeRequest request, CancellationToken cancellationToken = default);
    Task<UserDto> GetProfileAsync(CancellationToken cancellationToken = default);
}

public interface IUserAdministrationService
{
    Task<PagedResult<UserDto>> ListAsync(PageRequest page, CancellationToken cancellationToken = default);
    Task<UserDto> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserDto> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default);
    Task<UserDto> UnlockAsync(Guid id, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(Guid id, ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task<UserDto> SetRolesAsync(Guid id, SetRolesRequest request, CancellationToken cancellationToken = default);
    Task ResetMfaAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<LoginAttemptDto>> GetLoginHistoryAsync(
        Guid? userId,
        PageRequest page,
        CancellationToken cancellationToken = default);

    Task<PagedResult<SessionDto>> GetSessionsAsync(
        Guid? userId,
        bool activeOnly,
        PageRequest page,
        CancellationToken cancellationToken = default);

    Task RevokeSessionAsync(Guid sessionId, string reason, CancellationToken cancellationToken = default);
}

public interface IRoleService
{
    Task<IReadOnlyList<RoleDto>> ListAsync(CancellationToken cancellationToken = default);
    Task<RoleDto> CreateAsync(RoleRequest request, CancellationToken cancellationToken = default);
    Task<RoleDto> UpdateAsync(Guid id, RoleRequest request, CancellationToken cancellationToken = default);

    Task<RoleDto> SetPermissionsAsync(
        Guid id,
        SetPermissionsRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
