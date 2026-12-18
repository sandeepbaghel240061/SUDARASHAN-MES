using System.Threading.RateLimiting;
using MES.Application.Security;
using MES.Engineering;
using MES.Production;
using MES.Infrastructure;
using MES.Infrastructure.Security;
using MES.Infrastructure.Seeding;
using MES.Shared.Security;
using MES.Web.Components;
using MES.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Server.Circuits;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices();
builder.Services.AddHttpContextAccessor();

builder.Services.AddMesInfrastructure(builder.Configuration);
builder.Services.AddMesEngineering();
builder.Services.AddMesProduction();
builder.Services.AddScoped<IPrincipalAccessor, WebPrincipalAccessor>();
builder.Services.AddScoped<CircuitHandler, PrincipalCircuitHandler>();
builder.Services.AddScoped<Backend>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/account/login";
        o.AccessDeniedPath = "/account/access-denied";
        o.Cookie.Name = "sudarashan.mes.auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.SlidingExpiration = true;
        o.ExpireTimeSpan = AccountEndpoints.SessionLifetime;
        o.Events.OnValidatePrincipal = async ctx =>
        {
            // The cookie is only valid while its server-side session is active.
            var sid = ctx.Principal?.FindFirst(MesClaimTypes.SessionId)?.Value;
            var auth = ctx.HttpContext.RequestServices.GetRequiredService<IMesAuthenticationService>();
            if (!Guid.TryParse(sid, out var sessionId) || !await auth.IsSessionActiveAsync(sessionId))
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, SessionRevalidatingStateProvider>();

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("Security:LoginRateLimitPerMinute", 20), Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapAccountEndpoints();
app.MapHealthChecks("/health").AllowAnonymous();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

if (!app.Configuration.GetValue("Database:SkipInitialization", false))
    await app.Services.GetRequiredService<DatabaseInitializer>().InitializeAsync();

app.Run();
