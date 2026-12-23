using MES.API.Infrastructure;
using MES.Application.Abstractions;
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
        var group = api.MapGroup("/auth").WithTags("Authentication");

        group
            .MapPost(
                "/login",
                async Task<Results<Ok<TokenResponse>, ProblemHttpResult>> (
                    LoginRequest request,
                    HttpContext httpContext,
                    IMesAuthenticationService authenticationService,
                    TokenService tokens,
                    IOptions<JwtOptions> jwt,
                    CancellationToken cancellationToken) =>
            {
                var client = new ClientInfo(
                    ClientType.Api,
                    httpContext.Connection.RemoteIpAddress?.ToString(),
                    httpContext.Request.Headers.UserAgent.ToString());
                var lifetime = TimeSpan.FromDays(jwt.Value.RefreshTokenDays);
                var outcome = await authenticationService.AuthenticateAsync(
                    request,
                    client,
                    lifetime,
                    cancellationToken);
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
                    return TypedResults.Problem(
                        detail,
                        statusCode: StatusCodes.Status401Unauthorized,
                        title: "Sign-in failed",
                        extensions: new Dictionary<string, object?> { ["code"] = code });
                }
                return TypedResults.Ok(await tokens.IssueAsync(outcome, cancellationToken));
            })
            .AllowAnonymous()
            .RequireRateLimiting("login")
            .WithSummary("Sign in with user name and password (plus TOTP code when MFA is enabled).");

        group
            .MapPost(
                "/refresh",
                async Task<Results<Ok<TokenResponse>, UnauthorizedHttpResult>> (
                    RefreshRequest request,
                    IMesAuthenticationService authenticationService,
                    TokenService tokens,
                    CancellationToken cancellationToken) =>
            {
                var outcome = await authenticationService.FindByRefreshTokenAsync(
                    request.RefreshToken ?? "",
                    cancellationToken);
                return outcome is null
                    ? TypedResults.Unauthorized()
                    : TypedResults.Ok(await tokens.IssueAsync(outcome, cancellationToken));
            })
            .AllowAnonymous()
            .RequireRateLimiting("login")
            .WithSummary("Exchange a refresh token for a new token pair. The old refresh token stops working.");

        group
            .MapPost(
                "/logout",
                async (
                    IPrincipalAccessor principal,
                    IMesAuthenticationService authenticationService,
                    MES.Application.Abstractions.ICurrentUser user,
                    CancellationToken cancellationToken) =>
            {
                if (user.SessionId is { } sessionId)
                {
                    await authenticationService.SignOutAsync(sessionId, cancellationToken);
                }
                return TypedResults.NoContent();
            })
            .RequireAuthorization()
            .WithSummary("End the current session; its access and refresh tokens are rejected from now on.");

        group
            .MapGet(
                "/me",
                (
                    IMesAuthenticationService authenticationService,
                    CancellationToken cancellationToken) => authenticationService.GetProfileAsync(cancellationToken))
            .RequireAuthorization();

        group
            .MapGet(
                "/permissions",
                async (
                    ICurrentUser currentUser,
                    IPermissionService permissionService,
                    CancellationToken cancellationToken) =>
                {
                    if (currentUser.UserId is not { } userId)
                    {
                        throw new UnauthenticatedException();
                    }
                    var permissionNames = await permissionService.GetPermissionsAsync(userId, cancellationToken);
                    return permissionNames.Order().ToList();
                })
            .RequireAuthorization()
            .WithSummary("The permissions of the signed-in user (separate applications use them to hide buttons).");

        group
            .MapPost(
                "/change-password",
                async (
                    ChangePasswordRequest changePasswordRequest,
                    IMesAuthenticationService authenticationService,
                    CancellationToken cancellationToken) =>
        {
            await authenticationService.ChangeOwnPasswordAsync(changePasswordRequest, cancellationToken);
            return TypedResults.NoContent();
        })
            .RequireAuthorization();

        group
            .MapPost(
                "/mfa/setup",
                (
                    IMesAuthenticationService authenticationService,
                    CancellationToken cancellationToken) => authenticationService.BeginMfaSetupAsync(cancellationToken))
            .RequireAuthorization()
            .WithSummary("Get the authenticator key and otpauth:// URI to register in an authenticator app.");
        group
            .MapPost(
                "/mfa/enable",
                async (
                    MfaCodeRequest mfaCodeRequest,
                    IMesAuthenticationService authenticationService,
                    CancellationToken cancellationToken) =>
        {
            await authenticationService.EnableMfaAsync(mfaCodeRequest, cancellationToken);
            return TypedResults.NoContent();
        })
            .RequireAuthorization();
        group
            .MapPost(
                "/mfa/disable",
                async (
                    MfaCodeRequest mfaCodeRequest,
                    IMesAuthenticationService authenticationService,
                    CancellationToken cancellationToken) =>
        {
            await authenticationService.DisableMfaAsync(mfaCodeRequest, cancellationToken);
            return TypedResults.NoContent();
        })
            .RequireAuthorization();

        return api;
    }
}
