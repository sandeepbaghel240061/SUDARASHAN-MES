using System.Security.Claims;
using MES.Application.Security;
using MES.Infrastructure.Security;
using MES.Shared.Security;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace MES.Web.Services;

/// <summary>
/// Principal for the current Blazor circuit (or the current HTTP request during static rendering).
/// Set by <see cref="PrincipalCircuitHandler"/> or explicitly by <see cref="Backend"/>.
/// </summary>
public sealed class WebPrincipalAccessor(IHttpContextAccessor httpContext) : PrincipalAccessor
{
    private ClaimsPrincipal? _principal;

    public override ClaimsPrincipal? Principal
    {
        get => _principal ?? httpContext.HttpContext?.User;
        set => _principal = value;
    }
}

/// <summary>Copies the circuit's authentication state into the principal accessor and keeps it current.</summary>
public sealed class PrincipalCircuitHandler(
    AuthenticationStateProvider authenticationService,
    IPrincipalAccessor accessor) : CircuitHandler, IDisposable
{
    public override async Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        accessor.Principal = (await authenticationService.GetAuthenticationStateAsync()).User;
        authenticationService.AuthenticationStateChanged += OnChanged;
    }

    private async void OnChanged(Task<AuthenticationState> task)
    {
        try
        {
            accessor.Principal = (await task).User;
        }
        catch
        {
            accessor.Principal = null;
        }
    }

    public void Dispose() => authenticationService.AuthenticationStateChanged -= OnChanged;
}

/// <summary>
/// Re-checks the server-side session every minute while a circuit is open, so revoked sessions,
/// deactivated users and sign-outs elsewhere end live UI sessions too.
/// </summary>
public sealed class SessionRevalidatingStateProvider(ILoggerFactory loggerFactory, IServiceScopeFactory scopes)
    : RevalidatingServerAuthenticationStateProvider(loggerFactory)
{
    protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(1);

    protected override async Task<bool> ValidateAuthenticationStateAsync(
        AuthenticationState state,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(state.User.FindFirstValue(MesClaimTypes.SessionId), out var sessionId))
        {
            return false;
        }
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider
            .GetRequiredService<IMesAuthenticationService>()
            .IsSessionActiveAsync(sessionId, cancellationToken);
    }
}
