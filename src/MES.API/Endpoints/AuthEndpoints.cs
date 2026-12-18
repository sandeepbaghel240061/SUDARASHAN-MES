using MES.API.Infrastructure;
using MES.Application.Common;
using MES.Application.Security;
using MES.Domain.Security;
using MES.Infrastructure.Security;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace MES.API.Endpoints;

public sealed record RefreshRequest(string RefreshToken);

internal static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/auth").WithTags("Authentication");

        g.MapPost("/login", async Task<Results<Ok<TokenResponse>, ProblemHttpResult>> (LoginRequest request, HttpContext http,
                IMesAuthenticationService auth, TokenService tokens, IOptions<JwtOptions> jwt, CancellationToken ct) =>
            {
                var client = new ClientInfo(ClientType.Api, http.Connection.RemoteIpAddress?.ToString(), http.Request.Headers.UserAgent.ToString());
                var lifetime = TimeSpan.FromDays(jwt.Value.RefreshTokenDays);
                var outcome = await auth.AuthenticateAsync(request, client, lifetime, ct);
                if (!outcome.Succeeded)
                {
                    // One message for every credential failure so accounts cannot be enumerated.
                    var (code, detail) = outcome.Result switch
                    {
                        LoginResult.MfaRequired => ("mfa_required", "Enter the code from your authenticator app."),
                        LoginResult.InvalidMfaCode => ("mfa_invalid", "The authenticator code is not valid."),
                        LoginResult.LockedOut => ("locked_out", "The account is temporarily locked. Try again later or contact an administrator."),
                        _ => ("invalid_credentials", "The user name or password is incorrect, or the account is disabled."),
                    };
                    return TypedResults.Problem(detail, statusCode: StatusCodes.Status401Unauthorized, title: "Sign-in failed",
                        extensions: new Dictionary<string, object?> { ["code"] = code });
                }
                return TypedResults.Ok(await tokens.IssueAsync(outcome, ct));
            })
            .AllowAnonymous()
            .RequireRateLimiting("login")
            .WithSummary("Sign in with user name and password (plus TOTP code when MFA is enabled).");

        g.MapPost("/refresh", async Task<Results<Ok<TokenResponse>, UnauthorizedHttpResult>> (RefreshRequest request, IMesAuthenticationService auth, TokenService tokens, CancellationToken ct) =>
            {
                var outcome = await auth.FindByRefreshTokenAsync(request.RefreshToken ?? "", ct);
                return outcome is null ? TypedResults.Unauthorized() : TypedResults.Ok(await tokens.IssueAsync(outcome, ct));
            })
            .AllowAnonymous()
            .RequireRateLimiting("login")
            .WithSummary("Exchange a refresh token for a new token pair. The old refresh token stops working.");

        g.MapPost("/logout", async (IPrincipalAccessor principal, IMesAuthenticationService auth, MES.Application.Abstractions.ICurrentUser user, CancellationToken ct) =>
            {
                if (user.SessionId is { } sid) await auth.SignOutAsync(sid, ct);
                return TypedResults.NoContent();
            })
            .RequireAuthorization()
            .WithSummary("End the current session; its access and refresh tokens are rejected from now on.");

        g.MapGet("/me", (IMesAuthenticationService auth, CancellationToken ct) => auth.GetProfileAsync(ct)).RequireAuthorization();

        g.MapPost("/change-password", async (ChangePasswordRequest r, IMesAuthenticationService auth, CancellationToken ct) =>
        {
            await auth.ChangeOwnPasswordAsync(r, ct);
            return TypedResults.NoContent();
        }).RequireAuthorization();

        g.MapPost("/mfa/setup", (IMesAuthenticationService auth, CancellationToken ct) => auth.BeginMfaSetupAsync(ct)).RequireAuthorization()
            .WithSummary("Get the authenticator key and otpauth:// URI to register in an authenticator app.");
        g.MapPost("/mfa/enable", async (MfaCodeRequest r, IMesAuthenticationService auth, CancellationToken ct) =>
        {
            await auth.EnableMfaAsync(r, ct);
            return TypedResults.NoContent();
        }).RequireAuthorization();
        g.MapPost("/mfa/disable", async (MfaCodeRequest r, IMesAuthenticationService auth, CancellationToken ct) =>
        {
            await auth.DisableMfaAsync(r, ct);
            return TypedResults.NoContent();
        }).RequireAuthorization();

        return api;
    }
}
