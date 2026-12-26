using MES.Configuration;
using MES.Infrastructure;
using MES.Infrastructure.Archive;
using MES.Infrastructure.Seeding;
using MES.ReportingClient.Components;
using MES.ReportingClient.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddMesSharedConfiguration();
builder.AddMesHosting("ReportingClient");

// Run as a Windows service or a systemd unit when started by one (both calls do nothing otherwise).
builder.Host.UseWindowsService();
builder.Host.UseSystemd();

builder.Services.Configure<ReportingClientOptions>(builder.Configuration.GetSection(ReportingClientOptions.Section));

// The ONLY database this application knows is the historical database (ODS, connection string "MesArchive").
// There is no connection string, context or sign-in for the live production database (PDS) here.
var archiveConnectionString = builder.Configuration.GetConnectionString(MES.Infrastructure.DependencyInjection.ArchiveConnectionStringName);
if (string.IsNullOrWhiteSpace(archiveConnectionString))
{
    throw new InvalidOperationException("Connection string 'MesArchive' (the historical database, ODS) is not configured.");
}

var databaseOptions = builder.Configuration.GetSection(DatabaseOptions.Section).Get<DatabaseOptions>() ?? new DatabaseOptions();
var commandTimeoutSeconds = builder.Configuration.GetValue($"{ReportingClientOptions.Section}:CommandTimeoutSeconds", 30);

// A pool re-uses ready-made contexts, which saves allocation work on every request.
builder.Services.AddDbContextPool<MesArchiveDbContext>(contextOptions =>
{
    MES.Infrastructure.DependencyInjection.ConfigureArchiveProvider(contextOptions, databaseOptions.EffectiveArchiveProvider, archiveConnectionString);
    // Reports never change data: no change tracking at all (the command time limit is set per request).
    contextOptions.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
});
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<OdsReportService>();
builder.Services.AddScoped<ReportingSession>();
builder.Services.AddHealthChecks().AddDbContextCheck<MesArchiveDbContext>("ods");

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices();

var app = builder.Build();
app.UseMesForwardedHeaders();
app.UseMesSecurityHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
}

app.UseMiddleware<AccessKeyMiddleware>();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapHealthChecks("/health");

var reports = app.MapGroup("/api/reports");

reports.MapGet("/", (OdsReportService reportService) => Results.Ok(reportService.ListDatasets()));

reports.MapGet("/{dataset}", async (
    string dataset, OdsReportService reportService, DateTimeOffset? from, DateTimeOffset? to,
    int? pageSize, string? cursor, Guid? machineId, CancellationToken cancellationToken) =>
{
    try
    {
        var page = await reportService.QueryAsync(dataset, new ReportRequest(from, to, pageSize, cursor, machineId), cancellationToken);
        return Results.Ok(page);
    }
    catch (ReportRequestException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

reports.MapGet("/{dataset}/summary", async (
    string dataset, OdsReportService reportService, DateTimeOffset? from, DateTimeOffset? to,
    Guid? machineId, CancellationToken cancellationToken) =>
{
    try
    {
        var summary = await reportService.SummarizeAsync(dataset, new ReportRequest(from, to, null, null, machineId), cancellationToken);
        return Results.Ok(summary);
    }
    catch (ReportRequestException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

reports.MapGet("/{dataset}/export.csv", async (
    string dataset, HttpContext httpContext, OdsReportService reportService, DateTimeOffset? from, DateTimeOffset? to,
    Guid? machineId, CancellationToken cancellationToken) =>
{
    try
    {
        // Validate before the first byte is sent, so a wrong request still gets a proper 400.
        reportService.Validate(dataset, new ReportRequest(from, to, null, null, machineId));
    }
    catch (ReportRequestException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }

    httpContext.Response.ContentType = "text/csv; charset=utf-8";
    httpContext.Response.Headers.ContentDisposition = $"attachment; filename=\"{dataset}.csv\"";
    await reportService.WriteCsvAsync(dataset, new ReportRequest(from, to, null, null, machineId), httpContext.Response.Body, cancellationToken);
    return Results.Empty;
});

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
