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
    /// <summary>How long a portal sign-in lasts (setting Portal:SessionHours, default 10 hours).</summary>
    public static TimeSpan SessionLifetimeOf(IConfiguration configuration)
    {
        return TimeSpan.FromHours(configuration.GetValue("Portal:SessionHours", 10));
    }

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
                    IAntiforgery antiforgery,
                    IConfiguration configuration,
                    IMesAuthenticationService authenticationService) =>
        {
            var sessionLifetime = SessionLifetimeOf(configuration);
            var safeReturn = !string.IsNullOrEmpty(returnUrl)
                && returnUrl.StartsWith('/')
                && !returnUrl.StartsWith("//")
                ? returnUrl
                : "/";

            // The antiforgery token on the sign-in form is tied to whoever was signed in when the form was shown.
            // If that changed before the form was posted (signed in or out in another tab, session expired, or the
            // browser Back button showed an old copy of the page), the token no longer matches. We check it here
            // ourselves so the person gets the sign-in page again with a clear message instead of an error page.
            var antiforgeryTokenIsValid = await antiforgery.IsRequestValidAsync(httpContext);
            if (!antiforgeryTokenIsValid)
            {
                return RedirectToLoginPage("expired", userName, safeReturn);
            }

            var client = new ClientInfo(
                ClientType.Web,
                httpContext.Connection.RemoteIpAddress?.ToString(),
                httpContext.Request.Headers.UserAgent.ToString());
            var outcome = await authenticationService.AuthenticateAsync(
                new LoginRequest(userName, password, mfaCode),
                client,
                sessionLifetime);

            if (!outcome.Succeeded)
            {
                var error = outcome.Result switch
                {
                    LoginResult.MfaRequired => "mfa",
                    LoginResult.InvalidMfaCode => "mfa-invalid",
                    LoginResult.LockedOut => "locked",
                    _ => "invalid",
                };
                return RedirectToLoginPage(error, userName, safeReturn);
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
                    ExpiresUtc = DateTimeOffset.UtcNow.Add(sessionLifetime)
                });
            return Results.Redirect(outcome.MustChangePassword ? "/account/profile?mustChange=true" : safeReturn);
        })
            .AllowAnonymous()
            .RequireRateLimiting("login")
            // Antiforgery is validated inside the handler (see above) so a stale token shows a friendly message.
            .DisableAntiforgery();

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

    private static IResult RedirectToLoginPage(string errorCode, string? userName, string returnUrl)
    {
        var encodedUserName = Uri.EscapeDataString(userName ?? "");
        var encodedReturnUrl = Uri.EscapeDataString(returnUrl);
        var loginPageUrl = $"/account/login?error={errorCode}&user={encodedUserName}&returnUrl={encodedReturnUrl}";
        return Results.Redirect(loginPageUrl);
    }
}
