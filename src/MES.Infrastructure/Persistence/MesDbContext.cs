using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Configuration;
using MES.Domain.Engineering;
using MES.Domain.MasterData;
using MES.Domain.Organization;
using MES.Domain.Production;
using MES.Domain.Security;
using MES.Infrastructure.Identity;
using MES.Infrastructure.Security;
using MES.Shared.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace MES.Infrastructure.Persistence;

/// <summary>
/// The MES unit of work. Responsibilities beyond plain EF Core:
/// <list type="bullet">
/// <item>Global query filters for tenant isolation and soft delete.</item>
/// <item>Stamping created/modified/deleted metadata and rotating row versions.</item>
/// <item>Writing an immutable audit record for every change, in the same transaction.</item>
/// <item>Translating unique-key and concurrency failures into <see cref="ConflictException"/>.</item>
/// </list>
/// </summary>
public class MesDbContext : IdentityDbContext<MesUser, MesRole, Guid>, IApplicationDbContext
{
    private readonly ITenantContext? _tenant;
    private readonly ICurrentUser? _user;
    private readonly IClock _clock;
    private readonly ICorrelationIdAccessor? _correlation;

    public MesDbContext(DbContextOptions<MesDbContext> options, ITenantContext? tenant = null, ICurrentUser? user = null, IClock? clock = null, ICorrelationIdAccessor? correlation = null)
        : base(options)
    {
        _tenant = tenant;
        _user = user;
        _clock = clock ?? new SystemClock();
        _correlation = correlation;
    }

    /// <summary>Evaluated per query by the tenant filter. Guid.Empty matches nothing.</summary>
    public Guid CurrentTenantId => _tenant?.TenantId ?? Guid.Empty;

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<BusinessUnit> BusinessUnits => Set<BusinessUnit>();
    public DbSet<Plant> Plants => Set<Plant>();
    public DbSet<Factory> Factories => Set<Factory>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<ProductionArea> ProductionAreas => Set<ProductionArea>();
    public DbSet<ProductionLine> ProductionLines => Set<ProductionLine>();
    public DbSet<WorkCenter> WorkCenters => Set<WorkCenter>();
    public DbSet<Workstation> Workstations => Set<Workstation>();
    public DbSet<Machine> Machines => Set<Machine>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<StorageLocation> StorageLocations => Set<StorageLocation>();
    public DbSet<ConfigurationParameter> ConfigurationParameters => Set<ConfigurationParameter>();
    public DbSet<ShiftDefinition> Shifts => Set<ShiftDefinition>();
    public DbSet<ProductionCalendar> Calendars => Set<ProductionCalendar>();
    public DbSet<UnitOfMeasure> UnitsOfMeasure => Set<UnitOfMeasure>();
    public DbSet<UomConversion> UomConversions => Set<UomConversion>();
    public DbSet<ProductFamily> ProductFamilies => Set<ProductFamily>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Operator> Operators => Set<Operator>();
    public DbSet<Tool> Tools => Set<Tool>();
    public DbSet<OperationDefinition> Operations => Set<OperationDefinition>();
    public DbSet<Bom> Boms => Set<Bom>();
    public DbSet<Routing> Routings => Set<Routing>();
    public DbSet<ChangeOrder> ChangeOrders => Set<ChangeOrder>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<ManufacturingResource> Resources => Set<ManufacturingResource>();
    public DbSet<ProductionOrder> ProductionOrders => Set<ProductionOrder>();
    public DbSet<LoginAttempt> LoginAttempts => Set<LoginAttempt>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public bool IsSqlServer => Database.ProviderName?.Contains("SqlServer", StringComparison.Ordinal) == true;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(MesDbContext).Assembly);
        IdentityModel.Configure(builder);

        // Unique indexes ignore soft-deleted rows; the filter SQL differs per provider.
        foreach (var index in builder.Model.GetEntityTypes().SelectMany(t => t.GetIndexes()))
        {
            var filter = index.GetFilter();
            if (filter == Schemas.NotDeletedFilterToken) index.SetFilter(NotDeletedFilter);
            else if (filter?.StartsWith(Schemas.NotDeletedFilterToken + "|", StringComparison.Ordinal) == true)
            {
                var column = filter[(Schemas.NotDeletedFilterToken.Length + 1)..];
                index.SetFilter($"{NotDeletedFilter} AND {(IsSqlServer ? $"[{column}]" : $"\"{column}\"")} IS NOT NULL");
            }
        }

        foreach (var entityType in builder.Model.GetEntityTypes().Where(t => !t.IsOwned()))
        {
            var clr = entityType.ClrType;

            // Keys are generated in the domain (Guid v7), never by the database.
            if (typeof(Entity).IsAssignableFrom(clr)) builder.Entity(clr).Property(nameof(Entity.Id)).ValueGeneratedNever();

            if (typeof(IVersioned).IsAssignableFrom(clr)) builder.Entity(clr).Property(nameof(IVersioned.Version)).IsConcurrencyToken();

            foreach (var property in entityType.GetProperties())
            {
                var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                // Enums are stored as readable strings, except [Flags] enums which stay numeric.
                if (type.IsEnum && type.GetCustomAttribute<FlagsAttribute>() is null && property.GetValueConverter() is null)
                {
                    property.SetValueConverter((ValueConverter)Activator.CreateInstance(typeof(EnumToStringConverter<>).MakeGenericType(type), [null])!);
                    property.SetMaxLength(50);
                }
                if (type == typeof(decimal) && property.GetPrecision() is null)
                {
                    property.SetPrecision(18);
                    property.SetScale(4);
                }
            }

            var tenantScoped = typeof(ITenantScoped).IsAssignableFrom(clr);
            var softDelete = typeof(ISoftDeletable).IsAssignableFrom(clr);
            if (tenantScoped || softDelete)
            {
                var method = typeof(MesDbContext).GetMethod(nameof(ApplyFilter), BindingFlags.NonPublic | BindingFlags.Instance)!
                    .MakeGenericMethod(clr);
                method.Invoke(this, [builder, tenantScoped, softDelete]);
            }
        }
    }

    private void ApplyFilter<T>(ModelBuilder builder, bool tenantScoped, bool softDelete) where T : class
    {
        Expression<Func<T, bool>> filter = (tenantScoped, softDelete) switch
        {
            (true, true) => e => !EF.Property<bool>(e, nameof(ISoftDeletable.IsDeleted)) && EF.Property<Guid>(e, nameof(ITenantScoped.TenantId)) == CurrentTenantId,
            (true, false) => e => EF.Property<Guid>(e, nameof(ITenantScoped.TenantId)) == CurrentTenantId,
            _ => e => !EF.Property<bool>(e, nameof(ISoftDeletable.IsDeleted)),
        };
        builder.Entity<T>().HasQueryFilter(filter);
    }

    /// <summary>SQL predicate for filtered unique indexes that ignore soft-deleted rows.</summary>
    public string NotDeletedFilter => IsSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false";

    public void ExpectVersion(IVersioned entity, Guid expectedVersion)
        => Entry(entity).Property(nameof(IVersioned.Version)).OriginalValue = expectedVersion;

    public async Task InTransactionAsync(Func<Task> work, CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is not null)
        {
            await work();
            return;
        }
        await using var tx = await Database.BeginTransactionAsync(cancellationToken);
        await work();
        await tx.CommitAsync(cancellationToken);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
        => SaveChangesAsync(acceptAllChangesOnSuccess).GetAwaiter().GetResult();

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ChangeTracker.DetectChanges();
        var now = _clock.UtcNow;
        var actor = _user?.UserName ?? "system";
        ApplyStamps(now, actor);
        WriteAudit(now, actor);
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("This record was changed by someone else. Reload it and try again.");
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            throw new ConflictException("A record with the same code already exists.");
        }
    }

    private void ApplyStamps(DateTimeOffset now, string actor)
    {
        foreach (var entry in ChangeTracker.Entries().ToList())
        {
            if (entry.Entity is AuditEntry && entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Audit entries are immutable.");

            if (entry.State == EntityState.Deleted && entry.Entity is ISoftDeletable soft)
            {
                entry.State = EntityState.Modified;
                soft.IsDeleted = true;
                soft.DeletedAtUtc = now;
                soft.DeletedBy = actor;
            }

            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity is ITenantScoped scoped && scoped.TenantId == Guid.Empty)
                        scoped.TenantId = _tenant?.TenantId ?? throw new InvalidOperationException($"No tenant in context while adding {entry.Entity.GetType().Name}.");
                    if (entry.Entity is IAuditable a) { a.CreatedAtUtc = now; a.CreatedBy = actor; }
                    if (entry.Entity is MesUser u && u.CreatedAtUtc == default) { u.CreatedAtUtc = now; u.CreatedBy = actor; }
                    break;
                case EntityState.Modified:
                    if (entry.Entity is IAuditable m) { m.ModifiedAtUtc = now; m.ModifiedBy = actor; }
                    if (entry.Entity is IVersioned v) v.Version = Guid.NewGuid();
                    if (entry.Entity is MesUser mu) { mu.ModifiedAtUtc = now; mu.ModifiedBy = actor; }
                    break;
            }
        }
    }

    // Columns that never go into the audit trail.
    private static readonly HashSet<string> SensitiveProperties =
    [
        nameof(MesUser.PasswordHash), nameof(MesUser.SecurityStamp), nameof(MesUser.ConcurrencyStamp),
        nameof(IdentityUserToken<Guid>.Value), nameof(UserSession.RefreshTokenHash),
    ];

    // High-volume security records have their own history tables and are not duplicated into the audit trail.
    // Order events are themselves the immutable production history.
    private static bool IsAudited(object entity) => entity is not (AuditEntry or LoginAttempt or UserSession or IdentityUserToken<Guid> or OrderEvent);

    private void WriteAudit(DateTimeOffset now, string actor)
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted && IsAudited(e.Entity))
            .ToList();
        foreach (var entry in entries)
        {
            var changes = new Dictionary<string, object?>();
            AuditAction action;
            if (entry.State == EntityState.Added)
            {
                action = AuditAction.Created;
                foreach (var p in entry.Properties.Where(p => !SensitiveProperties.Contains(p.Metadata.Name)))
                    changes[p.Metadata.Name] = new { @new = p.CurrentValue };
            }
            else if (entry.State == EntityState.Deleted || (entry.Entity is ISoftDeletable { IsDeleted: true } && entry.Property(nameof(ISoftDeletable.IsDeleted)).IsModified))
            {
                action = AuditAction.Deleted;
                foreach (var p in entry.Properties.Where(p => !SensitiveProperties.Contains(p.Metadata.Name) && !p.Metadata.IsShadowProperty()))
                    changes[p.Metadata.Name] = new { old = p.OriginalValue };
            }
            else
            {
                action = AuditAction.Updated;
                foreach (var p in entry.Properties.Where(p => p.IsModified && !Equals(p.OriginalValue, p.CurrentValue)))
                {
                    if (p.Metadata.Name is nameof(IAuditable.ModifiedAtUtc) or nameof(IAuditable.ModifiedBy) or nameof(IVersioned.Version)) continue;
                    changes[p.Metadata.Name] = SensitiveProperties.Contains(p.Metadata.Name)
                        ? new { old = (object?)"***", @new = (object?)"***" }
                        : new { old = p.OriginalValue, @new = p.CurrentValue };
                }
                if (changes.Count == 0) continue;
            }

            var tenantId = entry.Entity switch
            {
                ITenantScoped t => t.TenantId,
                MesUser u => u.TenantId,
                MesRole r => r.TenantId,
                _ => _tenant?.TenantId,
            };
            AuditEntries.Add(new AuditEntry(tenantId, _user?.UserId?.ToString(), actor, action, entry.Metadata.ClrType.Name, KeyOf(entry),
                JsonSerializer.Serialize(changes, AuditJson), null, _correlation?.CorrelationId, now));
        }
    }

    private static readonly JsonSerializerOptions AuditJson = new() { WriteIndented = false };

    private static string KeyOf(EntityEntry entry)
    {
        var key = entry.Metadata.FindPrimaryKey();
        return key is null ? "?" : string.Join("|", key.Properties.Select(p => entry.Property(p.Name).CurrentValue?.ToString()));
    }

    private static bool IsUniqueViolation(DbUpdateException ex)
    {
        for (Exception? e = ex.InnerException; e is not null; e = e.InnerException)
        {
            switch (e)
            {
                case Npgsql.PostgresException pg when pg.SqlState == "23505":
                    return true;
                case Microsoft.Data.SqlClient.SqlException sql when sql.Number is 2601 or 2627:
                    return true;
            }
        }
        return false;
    }
}

/// <summary>Correlation id of the current request, recorded on audit entries.</summary>
public interface ICorrelationIdAccessor
{
    string? CorrelationId { get; }
}
