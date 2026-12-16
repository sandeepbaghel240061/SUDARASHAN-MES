using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using MES.API.Endpoints;
using MES.API.Infrastructure;
using MES.Application.Security;
using MES.Engineering;
using MES.Production;
using MES.Infrastructure;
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

// ---- services ---------------------------------------------------------------------------------
builder.Services.AddHttpContextAccessor();
builder.Services.AddMesInfrastructure(builder.Configuration);
builder.Services.AddMesEngineering();
builder.Services.AddMesProduction();
builder.Services.AddScoped<IPrincipalAccessor, HttpPrincipalAccessor>();
builder.Services.AddScoped<ICorrelationIdAccessor, HttpCorrelationIdAccessor>();
builder.Services.AddScoped<TokenService>();

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Section));
var jwt = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = jwt.Key(),
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.Name,
        };
        o.Events = new JwtBearerEvents
        {
            // A token is only as valid as its server-side session: revocation, sign-out and
            // user deactivation take effect immediately (within the 30 s session cache).
            OnTokenValidated = async ctx =>
            {
                var sid = ctx.Principal?.FindFirstValue(MesClaimTypes.SessionId);
                var auth = ctx.HttpContext.RequestServices.GetRequiredService<IMesAuthenticationService>();
                if (!Guid.TryParse(sid, out var sessionId) || !await auth.IsSessionActiveAsync(sessionId, ctx.HttpContext.RequestAborted))
                    ctx.Fail("Session is no longer active.");
            },
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("Security:LoginRateLimitPerMinute", 20), Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();
builder.Services.AddOpenApi("v1", o =>
{
    o.AddDocumentTransformer((doc, _, _) =>
    {
        doc.Info.Title = "SUDARASHAN-MES API";
        doc.Info.Version = "v1";
        doc.Info.Description = "Phase 1 foundation (authentication, organization, configuration, master data, users, roles, audit) and Phase 2 product engineering (BOMs, routings, engineering change orders, equipment and resources). " +
                               "Authenticate with POST /api/v1/auth/login and send the access token as 'Authorization: Bearer <token>'.";
        return Task.CompletedTask;
    });
});

builder.Services.AddCors(o => o.AddPolicy("configured", p =>
{
    var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    if (origins.Length > 0) p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
}));

var otlp = builder.Configuration["OpenTelemetry:OtlpEndpoint"];
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("sudarashan-mes-api"))
    .WithTracing(t =>
    {
        t.AddAspNetCoreInstrumentation();
        if (!string.IsNullOrWhiteSpace(otlp)) t.AddOtlpExporter(e => e.Endpoint = new Uri(otlp));
    })
    .WithMetrics(m =>
    {
        m.AddAspNetCoreInstrumentation();
        if (!string.IsNullOrWhiteSpace(otlp)) m.AddOtlpExporter(e => e.Endpoint = new Uri(otlp));
    });

var app = builder.Build();

// ---- pipeline ---------------------------------------------------------------------------------
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseCors("configured");
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapOpenApi("/openapi/{documentName}.json");
if (app.Configuration.GetValue("Swagger:Enabled", app.Environment.IsDevelopment()))
{
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/openapi/v1.json", "SUDARASHAN-MES API v1");
        o.RoutePrefix = "swagger";
    });
}

app.MapHealthChecks("/health").AllowAnonymous();

var api = app.MapGroup("/api/v1").RequireAuthorization();
api.MapAuthEndpoints();
api.MapOrganizationEndpoints();
api.MapConfigurationEndpoints();
api.MapMasterDataEndpoints();
api.MapSecurityEndpoints();
api.MapEngineeringEndpoints();
api.MapProductionEndpoints();

if (!app.Configuration.GetValue("Database:SkipInitialization", false))
    await app.Services.GetRequiredService<DatabaseInitializer>().InitializeAsync();

app.Run();

/// <summary>Entry point marker for WebApplicationFactory in integration tests.</summary>
public partial class Program;
