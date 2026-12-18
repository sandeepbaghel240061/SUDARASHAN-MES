using MES.Domain.Common;

namespace MES.Domain.Security;

public enum LoginResult
{
    Succeeded = 1,
    InvalidCredentials = 2,
    LockedOut = 3,
    Inactive = 4,
    MfaRequired = 5,
    InvalidMfaCode = 6,
}

public enum ClientType
{
    Web = 1,
    Api = 2,
}

/// <summary>Append-only login history (successes and failures).</summary>
public class LoginAttempt : Entity
{
    private LoginAttempt() { }

    public LoginAttempt(
        Guid? tenantId,
        Guid? userId,
        string userName,
        LoginResult result,
        ClientType client,
        string? ipAddress,
        string? userAgent,
        DateTimeOffset occurredAtUtc)
    {
        TenantId = tenantId;
        UserId = userId;
        UserName = userName.Length > 256 ? userName[..256] : userName;
        Result = result;
        Client = client;
        IpAddress = ipAddress;
        UserAgent = userAgent is { Length: > 512 } ? userAgent[..512] : userAgent;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid? TenantId { get; private set; }
    public Guid? UserId { get; private set; }
    public string UserName { get; private set; } = default!;
    public LoginResult Result { get; private set; }
    public ClientType Client { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
}

/// <summary>A signed-in session. Revoking it invalidates the cookie or token that carries its id.</summary>
public class UserSession : Entity
{
    private UserSession() { }

    public UserSession(
        Guid tenantId,
        Guid userId,
        ClientType client,
        string? ipAddress,
        string? userAgent,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc)
    {
        TenantId = tenantId;
        UserId = userId;
        Client = client;
        IpAddress = ipAddress;
        UserAgent = userAgent is { Length: > 512 } ? userAgent[..512] : userAgent;
        CreatedAtUtc = createdAtUtc;
        LastSeenAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public ClientType Client { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset LastSeenAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? RevokedBy { get; private set; }
    public string? RevocationReason { get; private set; }
    /// <summary>SHA-256 hash of the current refresh token (API sessions only).</summary>
    public string? RefreshTokenHash { get; private set; }

    public bool IsActive(DateTimeOffset now) => RevokedAtUtc is null && ExpiresAtUtc > now;

    public void Touch(DateTimeOffset now) => LastSeenAtUtc = now;

    public void RotateRefreshToken(string hash, DateTimeOffset newExpiry)
    {
        RefreshTokenHash = hash;
        ExpiresAtUtc = newExpiry;
    }

    public void Revoke(string by, string reason, DateTimeOffset now)
    {
        if (RevokedAtUtc is not null)
        {
            return;
        }
        RevokedAtUtc = now;
        RevokedBy = by;
        RevocationReason = reason.Length > 200 ? reason[..200] : reason;
    }
}
