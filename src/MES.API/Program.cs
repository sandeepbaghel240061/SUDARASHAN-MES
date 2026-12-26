using MES.Configuration;
using MES.Licensing;
using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using MES.API.Endpoints;
using MES.API.Infrastructure;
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
using MES.Deployment;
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
using MES.Infrastructure.Licensing;
using MES.Infrastructure.Persistence;
using MES.Infrastructure.Security;
using MES.Infrastructure.Seeding;
using MES.Shared.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

// Settings saved by the Configuration Manager (shared settings file); environment variables and the command line still win.
builder.Configuration.AddMesSharedConfiguration();
builder.AddMesHosting("Api");

// Run as a Windows service or a systemd unit when started by one (both calls do nothing otherwise).
builder.Host.UseWindowsService();
builder.Host.UseSystemd();

// ---- services ---------------------------------------------------------------------------------
builder.Services.AddHttpContextAccessor();
builder.Services.AddMesInfrastructure(builder.Configuration);
// Licence: read from the licence folder of the shared configuration directory; limits are checked inside the services.
builder.Services.AddMesLicensing(ConfigurationLocations.FromEnvironment().RootDirectory, builder.Environment.IsDevelopment());
builder.Services.AddMesLicenceLimitGate();
builder.Services.AddMesEngineering();
builder.Services.Configure<ProductionOptions>(builder.Configuration.GetSection(ProductionOptions.Section));
builder.Services.AddMesProduction();
builder.Services.AddMesProductionHousekeeping(
    builder.Configuration.GetValue($"{ProductionOptions.Section}:RunHousekeeping", true));
builder.Services.Configure<InventoryOptions>(builder.Configuration.GetSection(InventoryOptions.Section));
builder.Services.AddMesWarehouse();
builder.Services.AddMesWarehouseHousekeeping(
    builder.Configuration.GetValue($"{InventoryOptions.Section}:RunHousekeeping", true));
builder.Services.AddMesTraceability();
builder.Services.Configure<QualityOptions>(builder.Configuration.GetSection(QualityOptions.Section));
builder.Services.AddMesQuality();
builder.Services.Configure<ReasonCodeOptions>(builder.Configuration.GetSection(ReasonCodeOptions.Section));
builder.Services.AddMesReasonCodes();
builder.Services.AddMesReasonCodeHousekeeping(
    builder.Configuration.GetValue($"{ReasonCodeOptions.Section}:RunHousekeeping", true));
builder.Services.AddMesQualityHousekeeping(
    builder.Configuration.GetValue($"{QualityOptions.Section}:RunHousekeeping", true));
builder.Services.Configure<MaintenanceOptions>(builder.Configuration.GetSection(MaintenanceOptions.Section));
builder.Services.AddMesMaintenance();
builder.Services.AddMesMaintenanceHousekeeping(
    builder.Configuration.GetValue($"{MaintenanceOptions.Section}:RunHousekeeping", true));
builder.Services.AddMesWorkforce();
builder.Services.Configure<IntegrationOptions>(builder.Configuration.GetSection(IntegrationOptions.Section));
builder.Services.AddMesIntegration();
builder.Services.AddMesAutomotive();
builder.Services.AddMesPharmaceutical();
builder.Services.AddMesElectronicRecords();
builder.Services.AddMesDeployment(builder.Configuration);
builder.Services.AddMesDeploymentHousekeeping(
    builder.Configuration.GetValue($"{DeploymentSettings.Section}:RunHousekeeping", true));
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
builder.Services.AddOptions<MES.Reporting.ReportDeliveryOptions>().Bind(builder.Configuration.GetSection("Reporting"));
builder.Services.AddMesReportDelivery(builder.Configuration.GetValue("Reporting:RunScheduledDelivery", true));
builder.Services.Configure<MES.Application.Abstractions.ESignatureOptions>(builder.Configuration.GetSection(MES.Application.Abstractions.ESignatureOptions.Section));
builder.Services.Configure<MES.Reporting.ReportingOptions>(builder.Configuration.GetSection(MES.Reporting.ReportingOptions.Section));
builder.Services.Configure<MES.Application.Spreadsheets.SpreadsheetOptions>(builder.Configuration.GetSection(MES.Application.Spreadsheets.SpreadsheetOptions.Section));
builder.Services.Configure<AnalyticsOptions>(builder.Configuration.GetSection(AnalyticsOptions.Section));
builder.Services.AddMesAnalytics();
builder.Services.AddMesIntegrationHousekeeping(
    builder.Configuration.GetValue($"{IntegrationOptions.Section}:RunHousekeeping", true));
builder.Services.Configure<ProcessEngineOptions>(builder.Configuration.GetSection(ProcessEngineOptions.Section));
builder.Services.AddMesProcessEngine();
builder.Services.AddMesProcessEngineHousekeeping(
    builder.Configuration.GetValue($"{ProcessEngineOptions.Section}:RunHousekeeping", true));
builder.Services.Configure<RuleEngineOptions>(builder.Configuration.GetSection(RuleEngineOptions.Section));
builder.Services.AddMesRuleEngine();
builder.Services.AddMesRuleEngineHousekeeping(
    builder.Configuration.GetValue($"{RuleEngineOptions.Section}:RunHousekeeping", true));
builder.Services.AddSignalR();
builder.Services.AddScoped<ILiveUpdatePublisher, SignalRLiveUpdates>();
builder.Services.Configure<MachineIntegrationOptions>(builder.Configuration.GetSection(MachineIntegrationOptions.Section));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.Section));
builder.Services.AddMesNotification();
builder.Services.AddMesMachineIntegration();
builder.Services.AddMesMachineHousekeeping(
    builder.Configuration.GetValue($"{MachineIntegrationOptions.Section}:RunHousekeeping", true));
builder.Services.AddMesActionProcessor(
    builder.Configuration.GetValue(
        $"{MachineIntegrationOptions.Section}:Integrator:RunProcessor",
        builder.Configuration.GetValue($"{MachineIntegrationOptions.Section}:RunHousekeeping", true)));
builder.Services.AddScoped<IPrincipalAccessor, HttpPrincipalAccessor>();
builder.Services.AddScoped<ICorrelationIdAccessor, HttpCorrelationIdAccessor>();
builder.Services.AddScoped<TokenService>();

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Section));
var jwt = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(jwtBearerOptions =>
    {
        jwtBearerOptions.MapInboundClaims = false;
        jwtBearerOptions.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = jwt.Key(),
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.Name,
        };
        jwtBearerOptions.Events = new JwtBearerEvents
        {
            // Browsers cannot send headers on a WebSocket, so the live updates hub accepts the token in the query string.
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"].ToString();
                var isHubRequest = context.HttpContext.Request.Path.StartsWithSegments("/hubs");
                if (isHubRequest && !string.IsNullOrEmpty(accessToken))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            },
            // A token is only as valid as its server-side session: revocation, sign-out and
            // user deactivation take effect immediately (within the 30 s session cache).
            OnTokenValidated = async context =>
            {
                var sessionIdClaim = context.Principal?.FindFirstValue(MesClaimTypes.SessionId);
                var authenticationService = context.HttpContext.RequestServices.GetRequiredService<IMesAuthenticationService>();
                if (!Guid.TryParse(sessionIdClaim, out var sessionId)
                    || !await authenticationService.IsSessionActiveAsync(sessionId, context.HttpContext.RequestAborted))
                {
                    context.Fail("Session is no longer active.");
                }
            },
        };
    });
builder.Services.AddAuthorization();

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

builder.Services.ConfigureHttpJsonOptions(
    jsonOptions => jsonOptions.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();
builder.Services.AddOpenApi("v1", openApiOptions =>
{
    openApiOptions.AddDocumentTransformer((doc, _, _) =>
    {
        doc.Info.Title = "SUDARASHAN-MES API";
        doc.Info.Version = "v1";
        doc.Info.Description = "Phase 1 foundation (authentication, organization, configuration, master data, users, roles, audit) and Phase 2 product engineering (BOMs, routings, engineering change orders, equipment and resources), " +
                               "Phase 4 production execution and Phase 5 machine integration (edge gateways, machine connections, live monitoring, alarms, Andon, notifications). " +
                               "Edge gateways use /api/v1/edge with the X-Gateway-Key header instead of a user token. " +
                               "Authenticate with POST /api/v1/auth/login and send the access token as 'Authorization: Bearer <token>'.";
        return Task.CompletedTask;
    });
});

builder.Services.AddCors(corsOptions => corsOptions.AddPolicy("configured", corsPolicyBuilder =>
{
    var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    if (origins.Length > 0)
    {
        corsPolicyBuilder.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
    }
}));

var otlp = builder.Configuration["OpenTelemetry:OtlpEndpoint"];
builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(resourceBuilder => resourceBuilder.AddService("sudarashan-mes-api"))
    .WithTracing(tracerProviderBuilder =>
    {
        tracerProviderBuilder.AddAspNetCoreInstrumentation();
        if (!string.IsNullOrWhiteSpace(otlp))
        {
            tracerProviderBuilder.AddOtlpExporter(otlpExporterOptions => otlpExporterOptions.Endpoint = new Uri(otlp));
        }
    })
    .WithMetrics(meterProviderBuilder =>
    {
        meterProviderBuilder.AddAspNetCoreInstrumentation();
        if (!string.IsNullOrWhiteSpace(otlp))
        {
            meterProviderBuilder.AddOtlpExporter(otlpExporterOptions => otlpExporterOptions.Endpoint = new Uri(otlp));
        }
    });

var app = builder.Build();
app.UseMesForwardedHeaders();
app.UseMesSecurityHeaders();

// ---- pipeline ---------------------------------------------------------------------------------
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
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
app.UseCors("configured");
app.UseMiddleware<LicenceEnforcementMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapOpenApi("/openapi/{documentName}.json");
if (app.Configuration.GetValue("Swagger:Enabled", app.Environment.IsDevelopment()))
{
    app.UseSwaggerUI(swaggerUIOptions =>
    {
        swaggerUIOptions.SwaggerEndpoint("/openapi/v1.json", "SUDARASHAN-MES API v1");
        swaggerUIOptions.RoutePrefix = "swagger";
    });
}

app.MapHealthChecks("/health").AllowAnonymous();

var api = app.MapGroup("/api/v1").RequireAuthorization();
api.MapAuthEndpoints();
api.MapLicenceEndpoints();
api.MapOrganizationEndpoints();
api.MapConfigurationEndpoints();
api.MapMasterDataEndpoints();
api.MapExcelEndpoints();
api.MapSecurityEndpoints();
api.MapEngineeringEndpoints();
api.MapProductionEndpoints();
api.MapMachineEndpoints();
api.MapIntegratorEndpoints();
api.MapInventoryEndpoints();
api.MapQualityEndpoints();
api.MapReasonCodeEndpoints();
api.MapMaintenanceEndpoints();
api.MapWorkforceEndpoints();
api.MapProcessEndpoints();
api.MapCustomEndpoints();
api.MapIntegrationEndpoints();
api.MapIndustryEndpoints();
api.MapElectronicRecordEndpoints();
api.MapModel3DEndpoints();
api.MapModelDefectEndpoints();
api.MapReworkEndpoints();
api.MapKitEndpoints();
api.MapSerializationEndpoints();
api.MapProductProjectEndpoints();
api.MapShippingEndpoints();
api.MapRecipeEndpoints();
api.MapEnergyEndpoints();
api.MapWmsEndpoints();
api.MapShopSupportEndpoints();
api.MapDispensingEndpoints();
api.MapOperationsEndpoints();
api.MapSupplierQualityEndpoints();
api.MapDocumentControlEndpoints();
api.MapDeploymentEndpoints();
api.MapReportingEndpoints();
api.MapAnalyticsEndpoints();
app.MapEdgeEndpoints();
app.MapHub<ShopFloorHub>("/hubs/shopfloor");

if (!app.Configuration.GetValue("Database:SkipInitialization", false))
{
    await app.Services.GetRequiredService<DatabaseInitializer>().InitializeAsync();
}

// "Initialize and exit" is for deployments with several instances (Kubernetes): one job prepares the databases,
// then the instances start with Database:SkipInitialization=true.
if (app.Configuration.GetValue("Database:InitializeAndExit", false))
{
    app.Logger.LogInformation("The databases are initialized. Exiting because Database:InitializeAndExit is set.");
    return;
}

app.Run();

/// <summary>Entry point marker for WebApplicationFactory in integration tests.</summary>
public partial class Program;
