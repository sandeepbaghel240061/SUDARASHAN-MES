using MES.Application.Organization;
using MES.Application;
using MES.Application.Abstractions;
using MES.Application.Security;
using MES.Infrastructure.Archive;
using MES.Infrastructure.Identity;
using MES.Infrastructure.Persistence;
using MES.Infrastructure.Security;
using MES.Infrastructure.Seeding;
using MES.Shared.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oracle.EntityFrameworkCore.Infrastructure;

namespace MES.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Mes";

    /// <summary>
    /// Connection string name of the archive (ODS) database. It is only configured for now; nothing reads it yet.
    /// </summary>
    public const string ArchiveConnectionStringName = "MesArchive";

    /// <summary>
    /// Registers persistence (PostgreSQL or SQL Server), Identity, security services and the application layer.
    /// Hosts must register an <see cref="IPrincipalAccessor"/> suited to them (HTTP request or Blazor circuit).
    /// </summary>
    public static IServiceCollection AddMesInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddMesApplication();
        services.AddSingleton<MES.Application.Spreadsheets.IWorkbookCodec, MES.Infrastructure.Spreadsheets.ClosedXmlWorkbookCodec>();
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.Section));
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.Section));

        var dbOptions = configuration.GetSection(DatabaseOptions.Section).Get<DatabaseOptions>()
            ?? new DatabaseOptions();
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

        services.AddDbContext<MesDbContext>((serviceProvider, options) =>
        {
            ConfigureProvider(options, dbOptions.Provider, connectionString);
            // With an ended licence, people cannot change data in the portal either (see AddMesLicenceLimitGate).
            var licenceWriteGuard = serviceProvider.GetService<MES.Infrastructure.Licensing.LicenceWriteInterceptor>();
            if (licenceWriteGuard is not null)
            {
                options.AddInterceptors(licenceWriteGuard);
            }
        });
        services.AddScoped<IApplicationDbContext>(
            serviceProvider => serviceProvider.GetRequiredService<MesDbContext>());

        // Historical database (ODS): optional. Machine history older than the live window moves there.
        var archiveConnectionString = configuration.GetConnectionString(ArchiveConnectionStringName);
        if (string.IsNullOrWhiteSpace(archiveConnectionString))
        {
            services.AddScoped<IMachineHistoryArchive, NoMachineHistoryArchive>();
            services.AddScoped<IInventoryHistoryArchive, NoInventoryHistoryArchive>();
            services.AddScoped<IQualityHistoryArchive, NoQualityHistoryArchive>();
            services.AddScoped<IReasonCodeHistoryArchive, NoReasonCodeHistoryArchive>();
            services.AddScoped<IToolUsageArchive, NoToolUsageArchive>();
            services.AddScoped<IProcessHistoryArchive, NoProcessHistoryArchive>();
            services.AddScoped<IIntegrationHistoryArchive, NoIntegrationHistoryArchive>();
            services.AddScoped<IActionExecutionArchive, NoActionExecutionArchive>();
            services.AddScoped<IProductionOrderArchive, NoProductionOrderArchive>();
            services.AddScoped<ICustomDataArchive, NoCustomDataArchive>();
        }
        else
        {
            services.AddDbContext<MesArchiveDbContext>(options => ConfigureArchiveProvider(
                options,
                dbOptions.EffectiveArchiveProvider,
                archiveConnectionString));
            services.AddScoped<IMachineHistoryArchive, MachineHistoryArchive>();
            services.AddScoped<IInventoryHistoryArchive, InventoryHistoryArchive>();
            services.AddScoped<IQualityHistoryArchive, QualityHistoryArchive>();
            services.AddScoped<IReasonCodeHistoryArchive, ReasonCodeHistoryArchive>();
            services.AddScoped<IToolUsageArchive, ToolUsageArchive>();
            services.AddScoped<IProcessHistoryArchive, ProcessHistoryArchive>();
            services.AddScoped<IIntegrationHistoryArchive, IntegrationHistoryArchive>();
            services.AddScoped<IActionExecutionArchive, ActionExecutionArchive>();
            services.AddScoped<IProductionOrderArchive, ProductionOrderArchive>();
            services.AddScoped<ICustomDataArchive, CustomDataArchive>();
        }

        services.AddMemoryCache();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddScoped<IBackgroundTenantScope, BackgroundTenantScope>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IAuditTrail, AuditTrail>();
        services.AddScoped<IMesAuthenticationService, AuthenticationService>();
        services.AddScoped<IUserAdministrationService, UserAdministrationService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IOrganizationScope, OrganizationScopeResolver>();
        services.AddScoped<IOrganizationAccessService, OrganizationAccessService>();
        services.AddScoped<IWorkingContextService, WorkingContextService>();
        services.AddScoped<UserDirectory>();
        services.AddScoped<IUserDirectory>(serviceProvider => serviceProvider.GetRequiredService<UserDirectory>());
        services.AddScoped<MES.Notification.IUserDirectoryEmails>(
            serviceProvider => serviceProvider.GetRequiredService<UserDirectory>());
        services.AddScoped<IPasswordVerifier, MES.Infrastructure.Security.PasswordVerifier>();
        services.AddSingleton<DatabaseInitializer>();
        services.AddScoped<DemoDataSeeder>();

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

    /// <summary>Provider set-up of the historical database (its migrations live in the same migration projects).</summary>
    public static void ConfigureArchiveProvider(
        DbContextOptionsBuilder options,
        DatabaseProvider provider,
        string connectionString)
    {
        switch (provider)
        {
            case DatabaseProvider.SqlServer:
                options.UseSqlServer(
                    connectionString,
                    sqlServerOptions => sqlServerOptions
                        .MigrationsAssembly("MES.Migrations.SqlServer")
                        .MigrationsHistoryTable("__EFMigrationsHistory", MesArchiveDbContext.Schema));
                break;
            case DatabaseProvider.Oracle:
                // Oracle has no schemas inside a database user, so the table names carry the schema as a prefix
                // (see OracleModelAdjustments) and the history table gets its own name.
                options.UseOracle(
                    connectionString,
                    oracleOptions => oracleOptions
                        .UseOracleSQLCompatibility(OracleSQLCompatibility.DatabaseVersion19)
                        .MigrationsAssembly("MES.Migrations.Oracle")
                        .MigrationsHistoryTable("__EFMigrationsHistory_Archive"));
                options.ReplaceService<IMigrationsSqlGenerator, OracleMigrationsSqlGeneratorWithFilteredIndexes>();
                break;
            default:
                options.UseNpgsql(
                    connectionString,
                    npgsqlOptions => npgsqlOptions
                        .MigrationsAssembly("MES.Migrations.PostgreSql")
                        .MigrationsHistoryTable("__EFMigrationsHistory", MesArchiveDbContext.Schema));
                break;
        }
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
            case DatabaseProvider.Oracle:
                options.UseOracle(
                    connectionString,
                    oracleOptions => oracleOptions
                        .UseOracleSQLCompatibility(OracleSQLCompatibility.DatabaseVersion19)
                        .MigrationsAssembly("MES.Migrations.Oracle")
                        .MigrationsHistoryTable("__EFMigrationsHistory"));
                options.ReplaceService<IMigrationsSqlGenerator, OracleMigrationsSqlGeneratorWithFilteredIndexes>();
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
