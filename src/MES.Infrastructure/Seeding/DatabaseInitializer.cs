using System.Text.Json;
using MES.Domain.Configuration;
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
}

public sealed class DatabaseOptions
{
    public const string Section = "Database";
    public DatabaseProvider Provider { get; set; } = DatabaseProvider.PostgreSql;
    public bool ApplyMigrationsOnStartup { get; set; } = true;
}

public enum DatabaseProvider
{
    PostgreSql,
    SqlServer,
}

/// <summary>
/// Applies migrations and seeds reference data idempotently: tenant, system roles with permissions,
/// the first administrator, units of measure and (development only) demo organization data.
/// </summary>
public sealed class DatabaseInitializer(IServiceProvider services, ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<MesDbContext>();
        var dbOptions = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        var seed = sp.GetRequiredService<IOptions<SeedOptions>>().Value;
        var tenantContext = sp.GetRequiredService<ITenantContext>();

        if (dbOptions.ApplyMigrationsOnStartup)
        {
            logger.LogInformation("Applying {Provider} migrations", dbOptions.Provider);
            await db.Database.MigrateAsync(ct);
        }

        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Code == seed.TenantCode.ToUpperInvariant(), ct);
        if (tenant is null)
        {
            tenant = new Tenant(seed.TenantCode, seed.TenantName);
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Created tenant {Tenant}", tenant.Code);
        }

        using var _ = tenantContext.Use(tenant.Id);
        await SeedRolesAsync(db, tenant.Id, ct);
        await SeedAdministratorAsync(sp, db, tenant.Id, seed, ct);
        await SeedUnitsAsync(db, ct);
        if (seed.DemoData) await SeedDemoAsync(db, ct);
    }

    private static async Task SeedRolesAsync(MesDbContext db, Guid tenantId, CancellationToken ct)
    {
        foreach (var (name, (description, permissions)) in SystemRoles.Defaults)
        {
            var role = await db.Roles.FirstOrDefaultAsync(r => r.TenantId == tenantId && r.NormalizedName == name.ToUpperInvariant(), ct);
            if (role is null)
            {
                role = new MesRole(name) { TenantId = tenantId, NormalizedName = name.ToUpperInvariant(), Description = description, IsSystemRole = true, ConcurrencyStamp = Guid.NewGuid().ToString() };
                db.Roles.Add(role);
                foreach (var p in permissions)
                    db.RoleClaims.Add(new IdentityRoleClaim<Guid> { RoleId = role.Id, ClaimType = Permissions.ClaimType, ClaimValue = p });
            }
            else if (name == SystemRoles.Administrator)
            {
                // New permissions introduced by later releases are granted to administrators automatically.
                var have = await db.RoleClaims.Where(c => c.RoleId == role.Id && c.ClaimType == Permissions.ClaimType).Select(c => c.ClaimValue).ToListAsync(ct);
                foreach (var p in permissions.Except(have!))
                    db.RoleClaims.Add(new IdentityRoleClaim<Guid> { RoleId = role.Id, ClaimType = Permissions.ClaimType, ClaimValue = p });
            }
            else
            {
                // Production permissions arrived with Phase 4. Other system roles created by an earlier release get
                // their default production permissions once: only while the role holds none of them, so an
                // administrator's later removal of some of them is respected.
                var have = await db.RoleClaims.Where(c => c.RoleId == role.Id && c.ClaimType == Permissions.ClaimType).Select(c => c.ClaimValue).ToListAsync(ct);
                if (!have.Any(c => c != null && c.StartsWith("production.", StringComparison.Ordinal)))
                    foreach (var p in permissions.Where(p => p.StartsWith("production.", StringComparison.Ordinal)))
                        db.RoleClaims.Add(new IdentityRoleClaim<Guid> { RoleId = role.Id, ClaimType = Permissions.ClaimType, ClaimValue = p });
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task SeedAdministratorAsync(IServiceProvider sp, MesDbContext db, Guid tenantId, SeedOptions seed, CancellationToken ct)
    {
        if (await db.Users.AnyAsync(u => u.TenantId == tenantId, ct)) return;
        if (string.IsNullOrWhiteSpace(seed.AdminPassword))
        {
            logger.LogWarning("No users exist and Seed:AdminPassword is not configured; no administrator was created.");
            return;
        }
        var users = sp.GetRequiredService<UserManager<MesUser>>();
        var admin = new MesUser
        {
            TenantId = tenantId, UserName = seed.AdminUserName, Email = seed.AdminEmail, EmailConfirmed = true,
            DisplayName = "System Administrator", MustChangePassword = true, LockoutEnabled = true,
        };
        var result = await users.CreateAsync(admin, seed.AdminPassword);
        if (!result.Succeeded) throw new InvalidOperationException("Could not create the administrator: " + string.Join("; ", result.Errors.Select(e => e.Description)));
        var roleId = await db.Roles.Where(r => r.TenantId == tenantId && r.NormalizedName == SystemRoles.Administrator.ToUpperInvariant()).Select(r => r.Id).FirstAsync(ct);
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = admin.Id, RoleId = roleId });
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Created administrator {User}; the password must be changed at first sign-in.", admin.UserName);
    }

    private sealed record SeedFile(List<SeedUnit> Units, List<SeedConversion> Conversions);
    private sealed record SeedUnit(string Code, string Name, UomCategory Category, int Decimals);
    private sealed record SeedConversion(string From, string To, decimal Factor);

    private static async Task SeedUnitsAsync(MesDbContext db, CancellationToken ct)
    {
        await using var stream = typeof(DatabaseInitializer).Assembly.GetManifestResourceStream("SeedData.units-of-measure.json")
            ?? throw new InvalidOperationException("Seed file units-of-measure.json is not embedded.");
        var file = await JsonSerializer.DeserializeAsync<SeedFile>(stream, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
        }, ct) ?? throw new InvalidOperationException("Seed file is empty.");

        var existing = await db.UnitsOfMeasure.ToDictionaryAsync(u => u.Code, ct);
        foreach (var u in file.Units.Where(u => !existing.ContainsKey(u.Code)))
        {
            var unit = new UnitOfMeasure(u.Code, u.Name, u.Category, u.Decimals);
            db.UnitsOfMeasure.Add(unit);
            existing[unit.Code] = unit;
        }
        var conversions = await db.UomConversions.Select(c => new { c.FromUomId, c.ToUomId }).ToListAsync(ct);
        foreach (var c in file.Conversions)
        {
            var from = existing[c.From];
            var to = existing[c.To];
            if (conversions.Any(x => (x.FromUomId == from.Id && x.ToUomId == to.Id) || (x.FromUomId == to.Id && x.ToUomId == from.Id))) continue;
            db.UomConversions.Add(new UomConversion(from.Id, to.Id, c.Factor));
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Sample data for development and automated tests. Clearly labelled; never enabled in production config.</summary>
    private static async Task SeedDemoAsync(MesDbContext db, CancellationToken ct)
    {
        if (await db.Companies.AnyAsync(ct)) return;
        var company = new Company("DEMO", "Demo Manufacturing (sample data)", "Development sample data", "Demo Manufacturing Pvt Ltd", "IN", "INR", "Asia/Kolkata", "en-IN");
        db.Companies.Add(company);
        var plant = new Plant(company.Id, null, "PUN1", "Pune Plant", "Sample plant", "Asia/Kolkata", null, "MIDC Industrial Area", "Pune", "IN", IndustryType.Automotive);
        db.Plants.Add(plant);
        var factory = new Factory(plant.Id, "F1", "Assembly Building 1", null);
        db.Factories.Add(factory);
        var area = new ProductionArea(factory.Id, "FA", "Final Assembly", null);
        db.ProductionAreas.Add(area);
        var line = new ProductionLine(area.Id, "L1", "Assembly Line 1", null, ManufacturingMode.Repetitive, 90);
        db.ProductionLines.Add(line);
        var wc = new WorkCenter(line.Id, "WC10", "Station 10 - Torque", null, 40, "CC-1001");
        db.WorkCenters.Add(wc);
        var ws = new Workstation(wc.Id, "WS10A", "Station 10A", null);
        db.Workstations.Add(ws);
        db.Machines.Add(new Machine(wc.Id, ws.Id, "TRQ-0001", "Torque controller 1", "Simulated device for development", "Torque controller", "Generic", "TC-100", "SIM-0001", null));
        db.Warehouses.Add(new Warehouse(plant.Id, "RM01", "Raw material store", null, WarehouseType.RawMaterial));
        db.Departments.Add(new Department(plant.Id, "PROD", "Production", null, "CC-1000"));
        db.Shifts.Add(new ShiftDefinition(plant.Id, "A", "Morning", new TimeOnly(6, 0), new TimeOnly(14, 0), 30, WorkDays.Weekdays | WorkDays.Saturday));
        db.Shifts.Add(new ShiftDefinition(plant.Id, "B", "Afternoon", new TimeOnly(14, 0), new TimeOnly(22, 0), 30, WorkDays.Weekdays | WorkDays.Saturday));
        db.Shifts.Add(new ShiftDefinition(plant.Id, "C", "Night", new TimeOnly(22, 0), new TimeOnly(6, 0), 30, WorkDays.Weekdays));
        db.ConfigurationParameters.Add(new ConfigurationParameter("production.oee.target", ConfigurationScope.Global, null, ParameterDataType.Decimal, "0.85", "Default OEE target"));
        db.ConfigurationParameters.Add(new ConfigurationParameter("production.oee.target", ConfigurationScope.ProductionLine, line.Id, ParameterDataType.Decimal, "0.80", "Line 1 OEE target"));
        db.ProductFamilies.Add(new ProductFamily("ENG", "Engines", "Sample family", IndustryType.Automotive));
        await db.SaveChangesAsync(ct);
    }
}
