using MES.Configuration;
using Microsoft.AspNetCore.DataProtection;
using MES.ProcessBuilder.Components;
using MES.ProcessBuilder.Services;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

// Settings saved by the Configuration Manager (shared settings file); environment variables and the command line still win.
builder.Configuration.AddMesSharedConfiguration();
builder.AddMesHosting("ProcessBuilder");

// Run as a Windows service or a systemd unit when started by one (both calls do nothing otherwise).
builder.Host.UseWindowsService();
builder.Host.UseSystemd();

// Keep the cookie and anti-forgery keys on disk so that restarts and several instances share them.
var dataProtectionKeysDirectory = builder.Configuration["DataProtection:KeysDirectory"];
if (!string.IsNullOrWhiteSpace(dataProtectionKeysDirectory))
{
    builder.Services
        .AddDataProtection()
        .SetApplicationName("sudarashan-mes-process-builder")
        .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysDirectory));
}

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices();

// One session per browser tab (circuit): who is signed in and the access token of the MES API.
builder.Services.AddSingleton<CollaborationHub>();
builder.Services.AddScoped<BuilderSession>();
builder.Services.AddScoped<MesApiClient>();
builder.Services.AddHttpClient(
    MesApiClient.HttpClientName,
    (serviceProvider, httpClient) =>
    {
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        var baseUrl = configuration["MesApi:BaseUrl"]
            ?? throw new InvalidOperationException("Set MesApi:BaseUrl to the address of the MES API.");
        httpClient.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        httpClient.Timeout = TimeSpan.FromSeconds(60);
    });

var app = builder.Build();
app.UseMesForwardedHeaders();
app.UseMesSecurityHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
    app.UseHsts();
}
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
app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapHelpPages(MES.Shared.Help.HelpApplication.ProcessBuilder);
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
