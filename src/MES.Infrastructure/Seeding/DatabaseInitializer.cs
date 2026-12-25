using MES.Application.Abstractions;
using System.Text.Json;
using MES.Domain.Configuration;
using MES.Infrastructure.Archive;
using MES.Domain.Machines;
using MES.Domain.MasterData;
using MES.Domain.Organization;
using MES.Infrastructure.Identity;
using MES.Infrastructure.Persistence;
using MES.Infrastructure.Security;
using MES.Shared.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.Infrastructure.Seeding;

public sealed class SeedOptions
{
    public const string Section = "Seed";
    public string TenantCode { get; set; } = "DEFAULT";
    public string TenantName { get; set; } = "Default tenant";
    public string AdminUserName { get; set; } = "admin";
    public string AdminEmail { get; set; } = "admin@sudarashan.local";
    /// <summary>Required on first start. Never commit a real password; use user secrets or environment variables.</summary>
    public string? AdminPassword { get; set; }
    /// <summary>Creates a sample company/plant/line hierarchy. Development and test environments only.</summary>
    public bool DemoData { get; set; }
    /// <summary>
    /// With DemoData on: removes the demo records (codes starting DEMO-) before they are created again. Never touches other data.
    /// </summary>
    public bool ResetDemoData { get; set; }
}

public sealed class DatabaseOptions
{
    public const string Section = "Database";
    public DatabaseProvider Provider { get; set; } = DatabaseProvider.PostgreSql;
    /// <summary>Database product of the history database (ODS). Empty = the same product as the production database.</summary>
    public DatabaseProvider? ArchiveProvider { get; set; }
    public bool ApplyMigrationsOnStartup { get; set; } = true;

    /// <summary>The product that the history database uses.</summary>
    public DatabaseProvider EffectiveArchiveProvider => ArchiveProvider ?? Provider;
}

public enum DatabaseProvider
{
    PostgreSql,
    SqlServer,
    Oracle,
}

/// <summary>
/// Applies migrations and seeds reference data idempotently: tenant, system roles with permissions,
/// the first administrator, units of measure and (development only) demo organization data.
/// </summary>
public sealed class DatabaseInitializer(IServiceProvider services, ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var serviceProvider = scope.ServiceProvider;
        var dbContext = serviceProvider.GetRequiredService<MesDbContext>();
        var dbOptions = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        var seed = serviceProvider.GetRequiredService<IOptions<SeedOptions>>().Value;
        var tenantContext = serviceProvider.GetRequiredService<ITenantContext>();

        if (dbOptions.ApplyMigrationsOnStartup)
        {
            logger.LogInformation("Applying {Provider} migrations", dbOptions.Provider);
            await dbContext.Database.MigrateAsync(cancellationToken);

            var archiveDbContext = serviceProvider.GetService<MesArchiveDbContext>();
            if (archiveDbContext is not null)
            {
                logger.LogInformation("Applying {Provider} migrations to the historical database", dbOptions.EffectiveArchiveProvider);
                await archiveDbContext.Database.MigrateAsync(cancellationToken);
            }
        }

        var tenant = await dbContext.Tenants.FirstOrDefaultAsync(
            existingTenant => existingTenant.Code == seed.TenantCode.ToUpperInvariant(),
            cancellationToken);
        if (tenant is null)
        {
            tenant = new Tenant(seed.TenantCode, seed.TenantName);
            dbContext.Tenants.Add(tenant);
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Created tenant {Tenant}", tenant.Code);
        }

        using var _ = tenantContext.Use(tenant.Id);
        await SeedRolesAsync(dbContext, tenant.Id, cancellationToken);
        await SeedAdministratorAsync(serviceProvider, dbContext, tenant.Id, seed, cancellationToken);
        await SeedUnitsAsync(dbContext, cancellationToken);
        await SeedAndonEscalationRulesAsync(dbContext, cancellationToken);
        if (seed.DemoData)
        {
            var hostEnvironment = serviceProvider.GetService<Microsoft.Extensions.Hosting.IHostEnvironment>();
            if (hostEnvironment is not null && string.Equals(hostEnvironment.EnvironmentName, "Production", StringComparison.OrdinalIgnoreCase))
            {
                logger.LogWarning("Seed:DemoData is on but the environment is Production; demo data is not created.");
            }
            else
            {
                await SeedDemoAsync(dbContext, cancellationToken);
                var demoDataSeeder = serviceProvider.GetRequiredService<DemoDataSeeder>();
                if (seed.ResetDemoData)
                {
                    await demoDataSeeder.ResetAsync(dbContext, cancellationToken);
                }
                await demoDataSeeder.SeedAsync(dbContext, cancellationToken);
                // Modules that bring their own sample records (for example the sample project of the Process Builder).
                var contributors = serviceProvider.GetServices<IDemoDataContributor>().ToList();
                if (seed.ResetDemoData)
                {
                    foreach (var contributor in contributors)
                    {
                        await contributor.ResetAsync(dbContext, cancellationToken);
                    }
                }
                foreach (var contributor in contributors)
                {
                    await contributor.SeedAsync(dbContext, cancellationToken);
                }
            }
        }
    }

    /// <summary>Permission name prefixes added after Phase 1, granted once to existing system roles.</summary>
    private static readonly string[] LaterPermissionGroups =
    [
        "production.",
        "machines.",
        "andon.",
        "inventory.",
        "traceability.",
        "quality.",
        "maintenance.",
        "workforce.",
        "process.",
        "rules.",
        "integration.",
        "reporting.",
        "analytics.",
        "automotive.",
        "pharma.",
        "emr.",
        "electronics.",
    ];

    private static async Task SeedRolesAsync(MesDbContext dbContext, Guid tenantId, CancellationToken cancellationToken)
    {
        foreach (var (name, (description, permissions)) in SystemRoles.Defaults)
        {
            var role = await dbContext.Roles.FirstOrDefaultAsync(
                mesRole => mesRole.TenantId == tenantId && mesRole.NormalizedName == name.ToUpperInvariant(),
                cancellationToken);
            if (role is null)
            {
                role = new MesRole(name)
                {
                    TenantId = tenantId,
                    NormalizedName = name.ToUpperInvariant(),
                    Description = description,
                    IsSystemRole = true,
                    ConcurrencyStamp = Guid.NewGuid().ToString()
                };
                dbContext.Roles.Add(role);
                foreach (var permission in permissions)
                {
                    dbContext.RoleClaims.Add(new IdentityRoleClaim<Guid>
                    {
                        RoleId = role.Id,
                        ClaimType = Permissions.ClaimType,
                        ClaimValue = permission
                    });
                }
            }
            else if (name == SystemRoles.Administrator)
            {
                // New permissions introduced by later releases are granted to administrators automatically.
                var have = await dbContext.RoleClaims
                    .Where(roleClaim => roleClaim.RoleId == role.Id && roleClaim.ClaimType == Permissions.ClaimType)
                    .Select(roleClaim => roleClaim.ClaimValue)
                    .ToListAsync(cancellationToken);
                foreach (var permission in permissions.Except(have!))
                {
                    dbContext.RoleClaims.Add(new IdentityRoleClaim<Guid>
                    {
                        RoleId = role.Id,
                        ClaimType = Permissions.ClaimType,
                        ClaimValue = permission
                    });
                }
            }
            else
            {
                // Permission groups introduced by a later release (production in Phase 4, machines and Andon in
                // Phase 5, inventory and traceability in Phase 6, quality in Phase 7, maintenance and workforce in Phase 7b). A system role created by an earlier release gets its default permissions of such a
                // group once: only while it holds none of that group, so an administrator's later removal of some
                // of them is respected.
                var have = await dbContext.RoleClaims
                    .Where(roleClaim => roleClaim.RoleId == role.Id && roleClaim.ClaimType == Permissions.ClaimType)
                    .Select(roleClaim => roleClaim.ClaimValue)
                    .ToListAsync(cancellationToken);
                foreach (var groupPrefix in LaterPermissionGroups)
                {
                    var roleHoldsGroup = have.Any(claimValue => claimValue != null
                        && claimValue.StartsWith(groupPrefix, StringComparison.Ordinal));
                    if (roleHoldsGroup)
                    {
                        continue;
                    }
                    var defaultsOfGroup = permissions.Where(permission => permission.StartsWith(
                        groupPrefix,
                        StringComparison.Ordinal));
                    foreach (var permission in defaultsOfGroup)
                    {
                        dbContext.RoleClaims.Add(new IdentityRoleClaim<Guid>
                        {
                            RoleId = role.Id,
                            ClaimType = Permissions.ClaimType,
                            ClaimValue = permission
                        });
                    }
                }
            }
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedAdministratorAsync(
        IServiceProvider serviceProvider,
        MesDbContext dbContext,
        Guid tenantId,
        SeedOptions seed,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Users.AnyAsync(mesUser => mesUser.TenantId == tenantId, cancellationToken))
        {
            return;
        }
        if (string.IsNullOrWhiteSpace(seed.AdminPassword))
        {
            logger.LogWarning("No users exist and Seed:AdminPassword is not configured; no administrator was created.");
            return;
        }
        var users = serviceProvider.GetRequiredService<UserManager<MesUser>>();
        var admin = new MesUser
        {
            TenantId = tenantId, UserName = seed.AdminUserName, Email = seed.AdminEmail, EmailConfirmed = true,
            DisplayName = "System Administrator", MustChangePassword = true, LockoutEnabled = true,
        };
        var result = await users.CreateAsync(admin, seed.AdminPassword);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Could not create the administrator: " + string.Join(
                "; ",
                result.Errors.Select(identityError => identityError.Description)));
        }
        var roleId = await dbContext.Roles
            .Where(mesRole => mesRole.TenantId == tenantId
                && mesRole.NormalizedName == SystemRoles.Administrator.ToUpperInvariant())
            .Select(mesRole => mesRole.Id)
            .FirstAsync(cancellationToken);
        dbContext.UserRoles.Add(new IdentityUserRole<Guid> { UserId = admin.Id, RoleId = roleId });
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Created administrator {User}; the password must be changed at first sign-in.",
            admin.UserName);
    }

    /// <summary>
    /// Default Andon escalation when a tenant has no rules yet: the first responder for the category at once, the
    /// production supervisor after 5 minutes and the plant manager after 15 minutes without acknowledgement.
    /// Administrators change the rules under Andon, Escalation rules.
    /// </summary>
    private static async Task SeedAndonEscalationRulesAsync(MesDbContext dbContext, CancellationToken cancellationToken)
    {
        var tenantHasRules = await dbContext.AndonEscalationRules.AnyAsync(cancellationToken);
        if (tenantHasRules)
        {
            return;
        }
        foreach (var category in Enum.GetValues<AndonCategory>())
        {
            string firstResponderRole;
            switch (category)
            {
                case AndonCategory.Maintenance:
                    firstResponderRole = SystemRoles.MaintenanceTechnician;
                    break;
                case AndonCategory.Quality:
                    firstResponderRole = SystemRoles.QualityManager;
                    break;
                default:
                    firstResponderRole = SystemRoles.TeamLeader;
                    break;
            }
            dbContext.AndonEscalationRules.Add(
                new AndonEscalationRule(null, category, 1, 0, firstResponderRole, false));
            dbContext.AndonEscalationRules.Add(
                new AndonEscalationRule(null, category, 2, 5, SystemRoles.ProductionSupervisor, false));
            dbContext.AndonEscalationRules.Add(
                new AndonEscalationRule(null, category, 3, 15, SystemRoles.PlantManager, true));
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private sealed record SeedFile(List<SeedUnit> Units, List<SeedConversion> Conversions);
    private sealed record SeedUnit(string Code, string Name, UomCategory Category, int Decimals);
    private sealed record SeedConversion(string From, string To, decimal Factor);

    private static async Task SeedUnitsAsync(MesDbContext dbContext, CancellationToken cancellationToken)
    {
        await using var stream = typeof(DatabaseInitializer).Assembly.GetManifestResourceStream("SeedData.units-of-measure.json")
            ?? throw new InvalidOperationException("Seed file units-of-measure.json is not embedded.");
        var file = await JsonSerializer.DeserializeAsync<SeedFile>(stream, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
        }, cancellationToken) ?? throw new InvalidOperationException("Seed file is empty.");

        var existing = await dbContext.UnitsOfMeasure.ToDictionaryAsync(
            unitOfMeasure => unitOfMeasure.Code,
            cancellationToken);
        foreach (var seedUnit in file.Units.Where(seedUnit => !existing.ContainsKey(seedUnit.Code)))
        {
            var unit = new UnitOfMeasure(seedUnit.Code, seedUnit.Name, seedUnit.Category, seedUnit.Decimals);
            dbContext.UnitsOfMeasure.Add(unit);
            existing[unit.Code] = unit;
        }
        var conversions = await dbContext.UomConversions
            .Select(uomConversion => new { uomConversion.FromUomId, uomConversion.ToUomId })
            .ToListAsync(cancellationToken);
        foreach (var seedConversion in file.Conversions)
        {
            var from = existing[seedConversion.From];
            var to = existing[seedConversion.To];
            if (conversions.Any(conversion => (conversion.FromUomId == from.Id && conversion.ToUomId == to.Id)
                || (conversion.FromUomId == to.Id && conversion.ToUomId == from.Id)))
            {
                continue;
            }
            dbContext.UomConversions.Add(new UomConversion(from.Id, to.Id, seedConversion.Factor));
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Sample data for development and automated tests. Clearly labelled; never enabled in production config.</summary>
    private static async Task SeedDemoAsync(MesDbContext dbContext, CancellationToken cancellationToken)
    {
        if (await dbContext.Companies.AnyAsync(cancellationToken))
        {
            return;
        }
        var company = new Company(
            "DEMO",
            "Demo Manufacturing (sample data)",
            "Development sample data",
            "Demo Manufacturing Pvt Ltd",
            "IN",
            "INR",
            "Asia/Kolkata",
            "en-IN");
        dbContext.Companies.Add(company);
        var plant = new Plant(
            company.Id,
            null,
            "PUN1",
            "Pune Plant",
            "Sample plant",
            "Asia/Kolkata",
            null,
            "MIDC Industrial Area",
            "Pune",
            "IN",
            IndustryType.Automotive);
        dbContext.Plants.Add(plant);
        var factory = new Factory(plant.Id, "F1", "Assembly Building 1", null);
        dbContext.Factories.Add(factory);
        var area = new ProductionArea(factory.Id, "FA", "Final Assembly", null);
        dbContext.ProductionAreas.Add(area);
        var line = new ProductionLine(area.Id, "L1", "Assembly Line 1", null, ManufacturingMode.Repetitive, 90);
        dbContext.ProductionLines.Add(line);
        var workCenter = new WorkCenter(line.Id, "WC10", "Station 10 - Torque", null, 40, "CC-1001");
        dbContext.WorkCenters.Add(workCenter);
        var workstation = new Workstation(workCenter.Id, "WS10A", "Station 10A", null);
        dbContext.Workstations.Add(workstation);
        dbContext.Machines.Add(new Machine(
            workCenter.Id,
            workstation.Id,
            "TRQ-0001",
            "Torque controller 1",
            "Simulated device for development",
            "Torque controller",
            "Generic",
            "TC-100",
            "SIM-0001",
            null));
        dbContext.Warehouses.Add(new Warehouse(
            plant.Id,
            "RM01",
            "Raw material store",
            null,
            WarehouseType.RawMaterial));
        dbContext.Departments.Add(new Department(plant.Id, "PROD", "Production", null, "CC-1000"));
        dbContext.Shifts.Add(new ShiftDefinition(
            plant.Id,
            "A",
            "Morning",
            new TimeOnly(6, 0),
            new TimeOnly(14, 0),
            30,
            WorkDays.Weekdays | WorkDays.Saturday));
        dbContext.Shifts.Add(new ShiftDefinition(
            plant.Id,
            "B",
            "Afternoon",
            new TimeOnly(14, 0),
            new TimeOnly(22, 0),
            30,
            WorkDays.Weekdays | WorkDays.Saturday));
        dbContext.Shifts.Add(new ShiftDefinition(
            plant.Id,
            "C",
            "Night",
            new TimeOnly(22, 0),
            new TimeOnly(6, 0),
            30,
            WorkDays.Weekdays));
        dbContext.ConfigurationParameters.Add(new ConfigurationParameter(
            "production.oee.target",
            ConfigurationScope.Global,
            null,
            ParameterDataType.Decimal,
            "0.85",
            "Default OEE target"));
        dbContext.ConfigurationParameters.Add(new ConfigurationParameter(
            "production.oee.target",
            ConfigurationScope.ProductionLine,
            line.Id,
            ParameterDataType.Decimal,
            "0.80",
            "Line 1 OEE target"));
        dbContext.ProductFamilies.Add(new ProductFamily("ENG", "Engines", "Sample family", IndustryType.Automotive));
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
