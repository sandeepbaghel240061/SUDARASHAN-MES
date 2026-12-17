using System.Security.Claims;
using MES.Application.Abstractions;
using MES.Shared.Security;

namespace MES.Infrastructure.Security;

/// <summary>
/// Holds the principal for the current unit of work. Hosts fill it: the API from HttpContext,
/// Blazor Server from the circuit's authentication state, background jobs explicitly.
/// </summary>
public interface IPrincipalAccessor
{
    ClaimsPrincipal? Principal { get; set; }
}

public class PrincipalAccessor : IPrincipalAccessor
{
    public virtual ClaimsPrincipal? Principal { get; set; }
}

internal sealed class CurrentUser(IPrincipalAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? P => accessor.Principal;

    public bool IsAuthenticated => P?.Identity?.IsAuthenticated == true && UserId is not null;

    public Guid? UserId => Guid.TryParse(
        P?.FindFirstValue(ClaimTypes.NameIdentifier) ?? P?.FindFirstValue("sub"),
        out var id)
        ? id
        : null;

    public string? UserName => P?.FindFirstValue(ClaimTypes.Name) ?? P?.FindFirstValue("unique_name");
    public Guid? TenantId => Guid.TryParse(P?.FindFirstValue(MesClaimTypes.TenantId), out var id) ? id : null;
    public Guid? SessionId => Guid.TryParse(P?.FindFirstValue(MesClaimTypes.SessionId), out var id) ? id : null;
}

/// <summary>Tenant used by query filters: an explicit override (seeding, jobs) or the signed-in user's tenant.</summary>
public interface ITenantContext
{
    Guid? TenantId { get; }
    IDisposable Use(Guid tenantId);
}

internal sealed class TenantContext(ICurrentUser user) : ITenantContext
{
    private Guid? _override;

    public Guid? TenantId => _override ?? user.TenantId;

    public IDisposable Use(Guid tenantId)
    {
        var previous = _override;
        _override = tenantId;
        return new Restore(() => _override = previous);
    }

    private sealed class Restore(Action action) : IDisposable
    {
        public void Dispose() => action();
    }
}

/// <summary>Builds the claims carried by a cookie or token. Permissions are not embedded; they are looked up live.</summary>
public static class MesPrincipalFactory
{
    public static ClaimsPrincipal Create(
        Guid userId,
        string userName,
        string displayName,
        Guid tenantId,
        Guid sessionId,
        string authenticationType)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, userName),
            new Claim(MesClaimTypes.DisplayName, displayName),
            new Claim(MesClaimTypes.TenantId, tenantId.ToString()),
            new Claim(MesClaimTypes.SessionId, sessionId.ToString()),
        ], authenticationType, ClaimTypes.Name, ClaimTypes.Role);
        return new ClaimsPrincipal(identity);
    }
}
