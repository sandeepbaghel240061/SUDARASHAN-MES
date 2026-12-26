using MES.Configuration;
using MES.Licensing;
using MES.ConfigurationManager.Components;
using MES.ConfigurationManager.Services;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddMesSharedConfiguration();
builder.AddMesHosting("ConfigurationManager");

// Run as a Windows service or a systemd unit when started by one (both calls do nothing otherwise).
builder.Host.UseWindowsService();
builder.Host.UseSystemd();

var locations = ConfigurationLocations.FromEnvironment();
builder.Services.AddMesConfigurationManagement(locations);
builder.Services.AddScoped<ConfigurationSession>();
// Licences are loaded here; the services read them from the licence folder next to the settings file.
builder.Services.AddMesLicensing(locations.RootDirectory, builder.Environment.IsDevelopment());

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices();

var app = builder.Build();
app.UseMesForwardedHeaders();
app.UseMesSecurityHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
}

// The settings hold passwords of the whole system: answer only this computer unless the administrator allows more.
var allowRemoteAccess = app.Configuration.GetValue("ConfigurationManager:AllowRemoteAccess", false);
app.UseMiddleware<LocalAccessMiddleware>(allowRemoteAccess);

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
app.UseAntiforgery();
app.MapStaticAssets();
app.MapHelpPages(MES.Shared.Help.HelpApplication.ConfigurationManager);
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();

/// <summary>Entry point class, public so that tests can start the application.</summary>
public partial class Program;
