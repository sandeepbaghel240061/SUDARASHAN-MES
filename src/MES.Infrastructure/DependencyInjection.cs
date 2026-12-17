using MES.Application;
using MES.Application.Abstractions;
using MES.Application.Security;
using MES.Infrastructure.Identity;
using MES.Infrastructure.Persistence;
using MES.Infrastructure.Security;
using MES.Infrastructure.Seeding;
using MES.Shared.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MES.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Mes";

    /// <summary>
    /// Registers persistence (PostgreSQL or SQL Server), Identity, security services and the application layer.
    /// Hosts must register an <see cref="IPrincipalAccessor"/> suited to them (HTTP request or Blazor circuit).
    /// </summary>
    public static IServiceCollection AddMesInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddMesApplication();
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.Section));
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.Section));

        var dbOptions = configuration.GetSection(DatabaseOptions.Section).Get<DatabaseOptions>()
            ?? new DatabaseOptions();
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

        services.AddDbContext<MesDbContext>(options => ConfigureProvider(
            options,
            dbOptions.Provider,
            connectionString));
        services.AddScoped<IApplicationDbContext>(
            serviceProvider => serviceProvider.GetRequiredService<MesDbContext>());

        services.AddMemoryCache();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IAuditTrail, AuditTrail>();
        services.AddScoped<IMesAuthenticationService, AuthenticationService>();
        services.AddScoped<IUserAdministrationService, UserAdministrationService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddSingleton<DatabaseInitializer>();

        var password = configuration.GetSection("Security:Password");
        services
            .AddIdentityCore<MesUser>(identityOptions =>
            {
                identityOptions.User.RequireUniqueEmail = true;
                identityOptions.Password.RequiredLength = password.GetValue("RequiredLength", 10);
                identityOptions.Password.RequireDigit = password.GetValue("RequireDigit", true);
                identityOptions.Password.RequireUppercase = password.GetValue("RequireUppercase", true);
                identityOptions.Password.RequireLowercase = password.GetValue("RequireLowercase", true);
                identityOptions.Password.RequireNonAlphanumeric = password.GetValue("RequireNonAlphanumeric", true);
                identityOptions.Lockout.AllowedForNewUsers = true;
                identityOptions.Lockout.MaxFailedAccessAttempts = configuration.GetValue(
                    "Security:Lockout:MaxFailedAttempts",
                    5);
                identityOptions.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(configuration.GetValue(
                    "Security:Lockout:Minutes",
                    15));
            })
            .AddRoles<MesRole>()
            .AddEntityFrameworkStores<MesDbContext>()
            .AddDefaultTokenProviders();

        services.AddHealthChecks().AddDbContextCheck<MesDbContext>("database");
        return services;
    }

    public static void ConfigureProvider(
        DbContextOptionsBuilder options,
        DatabaseProvider provider,
        string connectionString)
    {
        switch (provider)
        {
            case DatabaseProvider.SqlServer:
                options.UseSqlServer(
                    connectionString,
                    sql => sql
                        .MigrationsAssembly("MES.Migrations.SqlServer")
                        .MigrationsHistoryTable("__EFMigrationsHistory", Schemas.Configuration));
                break;
            default:
                options.UseNpgsql(
                    connectionString,
                    pageResult => pageResult
                        .MigrationsAssembly("MES.Migrations.PostgreSql")
                        .MigrationsHistoryTable("__EFMigrationsHistory", Schemas.Configuration));
                break;
        }
    }
}
