using MES.Configuration;
using MES.Licensing;
using MES.Infrastructure.Licensing;
using Microsoft.AspNetCore.DataProtection;
using System.Threading.RateLimiting;
using MES.Application.Security;
using MES.Engineering;
using MES.MachineIntegration;
using MES.MachineIntegration.Services;
using MES.Notification;
using MES.Production;
using MES.Automotive;
using MES.Analytics;
using MES.Electronics;
using MES.ModelDefects;
using MES.Kitting;
using MES.ProductProjects;
using MES.Serialization;
using MES.Energy;
using MES.Wms;
using MES.ShopSupport;
using MES.Dispensing;
using MES.Operations;
using MES.SupplierQuality;
using MES.DocumentControl;
using MES.Recipes;
using MES.Shipping;
using MES.Rework;
using MES.Models3D;
using MES.Integration;
using MES.ElectronicRecords;
using MES.Pharmaceutical;
using MES.Reporting;
using MES.Maintenance;
using MES.ProcessEngine;
using MES.RuleEngine;
using MES.Quality;
using MES.ReasonCodes;
using MES.Workforce;
using MES.Traceability;
using MES.Warehouse;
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

// Settings saved by the Configuration Manager (shared settings file); environment variables and the command line still win.
builder.Configuration.AddMesSharedConfiguration();
builder.AddMesHosting("Portal");

// Run as a Windows service or a systemd unit when started by one (both calls do nothing otherwise).
builder.Host.UseWindowsService();
builder.Host.UseSystemd();

// Keep the cookie and anti-forgery keys on disk so that restarts and several instances share them.
var dataProtectionKeysDirectory = builder.Configuration["DataProtection:KeysDirectory"];
if (!string.IsNullOrWhiteSpace(dataProtectionKeysDirectory))
{
    builder.Services
        .AddDataProtection()
        .SetApplicationName("sudarashan-mes-web")
        .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysDirectory));
}

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices();
builder.Services.AddHttpContextAccessor();

builder.Services.AddMesInfrastructure(builder.Configuration);
// Licence: the portal reads the same licence files as the API (shared configuration directory).
builder.Services.AddMesLicensing(ConfigurationLocations.FromEnvironment().RootDirectory, builder.Environment.IsDevelopment());
builder.Services.AddMesLicenceLimitGate();
builder.Services.AddMesEngineering();
builder.Services.Configure<ProductionOptions>(builder.Configuration.GetSection(ProductionOptions.Section));
builder.Services.AddMesProduction();
builder.Services.AddMesProductionHousekeeping(
    builder.Configuration.GetValue($"{ProductionOptions.Section}:RunHousekeeping", false));
builder.Services.Configure<InventoryOptions>(builder.Configuration.GetSection(InventoryOptions.Section));
builder.Services.AddMesWarehouse();
builder.Services.AddMesWarehouseHousekeeping(
    builder.Configuration.GetValue($"{InventoryOptions.Section}:RunHousekeeping", false));
builder.Services.AddMesTraceability();
builder.Services.Configure<QualityOptions>(builder.Configuration.GetSection(QualityOptions.Section));
builder.Services.AddMesQuality();
builder.Services.Configure<ReasonCodeOptions>(builder.Configuration.GetSection(ReasonCodeOptions.Section));
builder.Services.AddMesReasonCodes();
builder.Services.AddMesReasonCodeHousekeeping(
    builder.Configuration.GetValue($"{ReasonCodeOptions.Section}:RunHousekeeping", false));
builder.Services.AddMesQualityHousekeeping(
    builder.Configuration.GetValue($"{QualityOptions.Section}:RunHousekeeping", false));
builder.Services.Configure<MaintenanceOptions>(builder.Configuration.GetSection(MaintenanceOptions.Section));
builder.Services.AddMesMaintenance();
builder.Services.AddMesMaintenanceHousekeeping(
    builder.Configuration.GetValue($"{MaintenanceOptions.Section}:RunHousekeeping", false));
builder.Services.AddMesWorkforce();
builder.Services.Configure<IntegrationOptions>(builder.Configuration.GetSection(IntegrationOptions.Section));
builder.Services.AddMesIntegration();
builder.Services.AddMesAutomotive();
builder.Services.AddMesPharmaceutical();
builder.Services.AddMesElectronicRecords();
builder.Services.AddMesElectronics();
builder.Services.AddMesModels3D(builder.Configuration.GetValue("Models3D:MaxFileMegabytes", 50));
builder.Services.AddMesModelDefects();
builder.Services.AddMesRework();
builder.Services.AddMesKitting();
builder.Services.AddMesSerialization();
builder.Services.AddMesProductProjects();
builder.Services.AddMesShipping();
builder.Services.AddMesRecipes();
builder.Services.AddMesEnergy();
builder.Services.AddMesWms();
builder.Services.AddMesShopSupport();
builder.Services.AddMesDispensing();
builder.Services.AddMesOperations();
builder.Services.AddMesSupplierQuality();
builder.Services.AddMesDocumentControl();
builder.Services.AddMesReporting();
builder.Services.Configure<MES.Application.Abstractions.ESignatureOptions>(builder.Configuration.GetSection(MES.Application.Abstractions.ESignatureOptions.Section));
builder.Services.Configure<MES.Reporting.ReportingOptions>(builder.Configuration.GetSection(MES.Reporting.ReportingOptions.Section));
builder.Services.Configure<MES.Application.Spreadsheets.SpreadsheetOptions>(builder.Configuration.GetSection(MES.Application.Spreadsheets.SpreadsheetOptions.Section));
builder.Services.Configure<AnalyticsOptions>(builder.Configuration.GetSection(AnalyticsOptions.Section));
builder.Services.AddMesAnalytics();
builder.Services.AddMesIntegrationHousekeeping(
    builder.Configuration.GetValue($"{IntegrationOptions.Section}:RunHousekeeping", false));
builder.Services.Configure<ProcessEngineOptions>(builder.Configuration.GetSection(ProcessEngineOptions.Section));
builder.Services.AddMesProcessEngine();
builder.Services.AddMesProcessEngineHousekeeping(
    builder.Configuration.GetValue($"{ProcessEngineOptions.Section}:RunHousekeeping", false));
builder.Services.Configure<RuleEngineOptions>(builder.Configuration.GetSection(RuleEngineOptions.Section));
builder.Services.AddMesRuleEngine();
builder.Services.AddMesRuleEngineHousekeeping(
    builder.Configuration.GetValue($"{RuleEngineOptions.Section}:RunHousekeeping", false));
builder.Services.Configure<MachineIntegrationOptions>(builder.Configuration.GetSection(MachineIntegrationOptions.Section));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.Section));
builder.Services.AddMesNotification();
builder.Services.AddMesMachineIntegration();
// Andon escalation, offline detection, history archiving and e-mail normally run in the API host. Turn this on
// only when the web application runs without the API (one host must run it, never both).
builder.Services.AddMesMachineHousekeeping(
    builder.Configuration.GetValue($"{MachineIntegrationOptions.Section}:RunHousekeeping", false));
builder.Services.AddScoped<IPrincipalAccessor, WebPrincipalAccessor>();
builder.Services.AddScoped<CircuitHandler, PrincipalCircuitHandler>();
builder.Services.AddScoped<Backend>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(cookieAuthenticationOptions =>
    {
        cookieAuthenticationOptions.LoginPath = "/account/login";
        cookieAuthenticationOptions.AccessDeniedPath = "/account/access-denied";
        cookieAuthenticationOptions.Cookie.Name = "sudarashan.mes.auth";
        cookieAuthenticationOptions.Cookie.HttpOnly = true;
        cookieAuthenticationOptions.Cookie.SameSite = SameSiteMode.Strict;
        // Behind a reverse proxy that ends TLS, set Portal:CookieSecure to Always.
        cookieAuthenticationOptions.Cookie.SecurePolicy = Enum.TryParse<CookieSecurePolicy>(
            builder.Configuration["Portal:CookieSecure"], ignoreCase: true, out var configuredSecurePolicy)
            ? configuredSecurePolicy
            : CookieSecurePolicy.SameAsRequest;
        cookieAuthenticationOptions.SlidingExpiration = true;
        cookieAuthenticationOptions.ExpireTimeSpan = AccountEndpoints.SessionLifetimeOf(builder.Configuration);
        cookieAuthenticationOptions.Events.OnValidatePrincipal = async context =>
        {
            // The cookie is only valid while its server-side session is active.
            var sessionIdClaim = context.Principal?.FindFirst(MesClaimTypes.SessionId)?.Value;
            var authenticationService = context.HttpContext.RequestServices.GetRequiredService<IMesAuthenticationService>();
            if (!Guid.TryParse(sessionIdClaim, out var sessionId)
                || !await authenticationService.IsSessionActiveAsync(sessionId))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, SessionRevalidatingStateProvider>();

builder.Services.AddRateLimiter(rateLimiterOptions =>
{
    rateLimiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    rateLimiterOptions.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = builder.Configuration.GetValue("Security:LoginRateLimitPerMinute", 20),
            Window = TimeSpan.FromMinutes(1)
        }));
});

var app = builder.Build();
app.UseMesForwardedHeaders();
app.UseMesSecurityHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
// Tell the Global Process Manager hub which version this service is (it reads the header when it checks health).
var serviceVersion = typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Mes-Version"] = serviceVersion;
        return Task.CompletedTask;
    });
    await next();
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapAccountEndpoints();
app.MapOfflineTerminal();
app.MapModel3DFile();
app.MapModelDefectPhoto();
app.MapHelpPages(MES.Shared.Help.HelpApplication.Portal);

// The Global Process Manager moved into its own application: old /deployment links go there.
app.MapGet("/deployment/{**path}", (string? path, IConfiguration configuration) =>
{
    var globalProcessManagerUrl = (configuration["GlobalProcessManager:Url"] ?? "http://localhost:5103").TrimEnd('/');
    var newPath = string.IsNullOrWhiteSpace(path) ? "" : "/" + path.Trim('/');
    return Results.Redirect(globalProcessManagerUrl + newPath);
}).AllowAnonymous();
app.MapHealthChecks("/health").AllowAnonymous();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

if (!app.Configuration.GetValue("Database:SkipInitialization", false))
{
    await app.Services.GetRequiredService<DatabaseInitializer>().InitializeAsync();
}

app.Run();
