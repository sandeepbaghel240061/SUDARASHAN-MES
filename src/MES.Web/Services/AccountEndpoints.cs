using MES.Application.Security;
using MES.Domain.Security;
using MES.Infrastructure.Security;
using MES.Shared.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;

namespace MES.Web.Services;

/// <summary>Form-post endpoints for sign-in and sign-out (cookies cannot be set from an interactive circuit).</summary>
public static class AccountEndpoints
{
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(10);

    public static void MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        app
            .MapPost(
                "/account/login",
                async (
                    [FromForm] string userName,
                    [FromForm] string password,
                    [FromForm] string? mfaCode,
                    [FromForm] string? returnUrl,
                    HttpContext httpContext,
                    IMesAuthenticationService authenticationService) =>
        {
            var client = new ClientInfo(
                ClientType.Web,
                httpContext.Connection.RemoteIpAddress?.ToString(),
                httpContext.Request.Headers.UserAgent.ToString());
            var outcome = await authenticationService.AuthenticateAsync(
                new LoginRequest(userName, password, mfaCode),
                client,
                SessionLifetime);
            var safeReturn = !string.IsNullOrEmpty(returnUrl)
                && returnUrl.StartsWith('/')
                && !returnUrl.StartsWith("//")
                ? returnUrl
                : "/";
            if (!outcome.Succeeded)
            {
                var error = outcome.Result switch
                {
                    LoginResult.MfaRequired => "mfa",
                    LoginResult.InvalidMfaCode => "mfa-invalid",
                    LoginResult.LockedOut => "locked",
                    _ => "invalid",
                };
                return Results.Redirect(
                    $"/account/login?error={error}&user={Uri.EscapeDataString(userName ?? "")}&returnUrl={Uri.EscapeDataString(safeReturn)}");
            }

            var principal = MesPrincipalFactory.Create(
                outcome.UserId!.Value,
                outcome.UserName!,
                outcome.DisplayName ?? outcome.UserName!,
                outcome.TenantId!.Value,
                outcome.SessionId!.Value,
                CookieAuthenticationDefaults.AuthenticationScheme);
            await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
                new AuthenticationProperties
                {
                    IsPersistent = false,
                    ExpiresUtc = DateTimeOffset.UtcNow.Add(SessionLifetime)
                });
            return Results.Redirect(outcome.MustChangePassword ? "/account/profile?mustChange=true" : safeReturn);
        })
            .AllowAnonymous()
            .RequireRateLimiting("login");

        app
            .MapPost(
                "/account/logout",
                async (HttpContext httpContext, IMesAuthenticationService authenticationService) =>
        {
            if (Guid.TryParse(httpContext.User.FindFirst(MesClaimTypes.SessionId)?.Value, out var sessionId))
            {
                await authenticationService.SignOutAsync(sessionId);
            }
            await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Redirect("/account/login");
        })
            .WithMetadata(new RequireAntiforgeryTokenAttribute());
    }
}
