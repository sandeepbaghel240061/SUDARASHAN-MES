using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Configuration;
using MES.Domain.Engineering;
using MES.Domain.Inventory;
using MES.Domain.Machines;
using MES.Domain.MasterData;
using MES.Domain.Notifications;
using MES.Domain.Organization;
using MES.Domain.Production;
using MES.Domain.ProcessEngine;
using MES.Domain.Automotive;
using MES.Domain.Electronics;
using MES.Domain.Integration;
using MES.Domain.Reporting;
using MES.Domain.Deployment;
using MES.Domain.ElectronicRecords;
using MES.Domain.ModelDefects;
using MES.Domain.Kitting;
using MES.Domain.Energy;
using MES.Domain.Recipes;
using MES.Domain.Rework;
using MES.Domain.Serialization;
using MES.Domain.DocumentControl;
using MES.Domain.Shipping;
using MES.Domain.SupplierQuality;
using MES.Domain.Models3D;
using MES.Domain.Pharmaceutical;
using MES.Domain.Maintenance;
using MES.Domain.Quality;
using MES.Domain.ReasonCodes;
using MES.Domain.Workforce;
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

    public MesDbContext(
        DbContextOptions<MesDbContext> options,
        ITenantContext? tenant = null,
        ICurrentUser? user = null,
        IClock? clock = null,
        ICorrelationIdAccessor? correlation = null)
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
    public DbSet<MaterialLot> MaterialLots => Set<MaterialLot>();
    public DbSet<SerialUnit> SerialUnits => Set<SerialUnit>();
    public DbSet<StockBalance> StockBalances => Set<StockBalance>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<GenealogyLink> GenealogyLinks => Set<GenealogyLink>();
    public DbSet<DefectCode> DefectCodes => Set<DefectCode>();
    public DbSet<SamplingPlan> SamplingPlans => Set<SamplingPlan>();
    public DbSet<InspectionPlan> InspectionPlans => Set<InspectionPlan>();
    public DbSet<InspectionLot> InspectionLots => Set<InspectionLot>();
    public DbSet<QualityMeasurement> QualityMeasurements => Set<QualityMeasurement>();
    public DbSet<MaintenancePlan> MaintenancePlans => Set<MaintenancePlan>();
    public DbSet<MaintenanceWorkOrder> MaintenanceWorkOrders => Set<MaintenanceWorkOrder>();
    public DbSet<CalibrationRecord> CalibrationRecords => Set<CalibrationRecord>();
    public DbSet<ToolUsageRecord> ToolUsageRecords => Set<ToolUsageRecord>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<OperatorQualification> OperatorQualifications => Set<OperatorQualification>();

    public DbSet<ProcessDefinition> ProcessDefinitions => Set<ProcessDefinition>();
    public DbSet<ProcessTrigger> ProcessTriggers => Set<ProcessTrigger>();
    public DbSet<MES.Domain.Custom.CustomDefinition> CustomDefinitions => Set<MES.Domain.Custom.CustomDefinition>();
    public DbSet<MES.Domain.Custom.CustomTableRow> CustomTableRows => Set<MES.Domain.Custom.CustomTableRow>();
    public DbSet<MES.Domain.Custom.CustomProjectEnablement> CustomProjectEnablements => Set<MES.Domain.Custom.CustomProjectEnablement>();
    public DbSet<ProcessInstance> ProcessInstances => Set<ProcessInstance>();
    public DbSet<ProcessStepRecord> ProcessStepRecords => Set<ProcessStepRecord>();
    public DbSet<ProcessTask> ProcessTasks => Set<ProcessTask>();
    public DbSet<BusinessRule> BusinessRules => Set<BusinessRule>();
    public DbSet<RuleEvaluationRecord> RuleEvaluationRecords => Set<RuleEvaluationRecord>();
    public DbSet<FmeaStudy> FmeaStudies => Set<FmeaStudy>();
    public DbSet<PpapSubmission> PpapSubmissions => Set<PpapSubmission>();
    public DbSet<ElectronicSignature> ElectronicSignatures => Set<ElectronicSignature>();
    public DbSet<EmrSignatureDefinition> EmrSignatureDefinitions => Set<EmrSignatureDefinition>();
    public DbSet<EmrDefinition> EmrDefinitions => Set<EmrDefinition>();
    public DbSet<EmrHeader> EmrHeaders => Set<EmrHeader>();
    public DbSet<ReasonCode> ReasonCodes => Set<ReasonCode>();
    public DbSet<ReasonCodeTranslation> ReasonCodeTranslations => Set<ReasonCodeTranslation>();
    public DbSet<ReasonCodeUsage> ReasonCodeUsages => Set<ReasonCodeUsage>();
    public DbSet<DeploymentEnvironment> DeploymentEnvironments => Set<DeploymentEnvironment>();
    public DbSet<EnvironmentBuild> EnvironmentBuilds => Set<EnvironmentBuild>();
    public DbSet<DeployedItem> DeployedItems => Set<DeployedItem>();
    public DbSet<DeploymentProject> DeploymentProjects => Set<DeploymentProject>();
    public DbSet<DeploymentPackage> DeploymentPackages => Set<DeploymentPackage>();
    public DbSet<DeploymentAction> DeploymentActions => Set<DeploymentAction>();
    public DbSet<ManagedService> ManagedServices => Set<ManagedService>();
    public DbSet<ServiceEvent> ServiceEvents => Set<ServiceEvent>();
    public DbSet<Model3D> Models3D => Set<Model3D>();
    public DbSet<Model3DContent> Model3DContents => Set<Model3DContent>();
    public DbSet<Model3DLink> Model3DLinks => Set<Model3DLink>();
    public DbSet<Model3DAnnotation> Model3DAnnotations => Set<Model3DAnnotation>();
    public DbSet<ModelComponentMapping> ModelComponentMappings => Set<ModelComponentMapping>();
    public DbSet<ModelDefect> ModelDefects => Set<ModelDefect>();
    public DbSet<SerialNumberScheme> SerialNumberSchemes => Set<SerialNumberScheme>();
    public DbSet<DefectGranularityRule> DefectGranularityRules => Set<DefectGranularityRule>();
    public DbSet<ControlledDocument> ControlledDocuments => Set<ControlledDocument>();
    public DbSet<DocumentRevision> DocumentRevisions => Set<DocumentRevision>();
    public DbSet<DocumentAcknowledgement> DocumentAcknowledgements => Set<DocumentAcknowledgement>();
    public DbSet<SupplierCorrectiveAction> SupplierCorrectiveActions => Set<SupplierCorrectiveAction>();
    public DbSet<EnergyMeter> EnergyMeters => Set<EnergyMeter>();
    public DbSet<EnergyReading> EnergyReadings => Set<EnergyReading>();
    public DbSet<EmissionFactor> EmissionFactors => Set<EmissionFactor>();
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<RecipePhase> RecipePhases => Set<RecipePhase>();
    public DbSet<RecipeParameter> RecipeParameters => Set<RecipeParameter>();
    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();
    public DbSet<Batch> Batches => Set<Batch>();
    public DbSet<BatchPhase> BatchPhases => Set<BatchPhase>();
    public DbSet<BatchValue> BatchValues => Set<BatchValue>();
    public DbSet<BatchIngredient> BatchIngredients => Set<BatchIngredient>();
    public DbSet<PackUnit> PackUnits => Set<PackUnit>();
    public DbSet<PackedSerial> PackedSerials => Set<PackedSerial>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<Kit> Kits => Set<Kit>();
    public DbSet<KitLine> KitLines => Set<KitLine>();
    public DbSet<ReworkOrder> ReworkOrders => Set<ReworkOrder>();
    public DbSet<ReworkStep> ReworkSteps => Set<ReworkStep>();
    public DbSet<ModelDefectPhoto> ModelDefectPhotos => Set<ModelDefectPhoto>();
    public DbSet<BatchRecordReview> BatchRecordReviews => Set<BatchRecordReview>();
    public DbSet<MoistureSensitiveItem> MoistureSensitiveItems => Set<MoistureSensitiveItem>();
    public DbSet<SolderPasteJar> SolderPasteJars => Set<SolderPasteJar>();
    public DbSet<IntegrationConnection> IntegrationConnections => Set<IntegrationConnection>();
    public DbSet<IntegrationFlow> IntegrationFlows => Set<IntegrationFlow>();
    public DbSet<IntegrationMessage> IntegrationMessages => Set<IntegrationMessage>();
    public DbSet<ReportDefinition> ReportDefinitions => Set<ReportDefinition>();
    public DbSet<Nonconformance> Nonconformances => Set<Nonconformance>();
    public DbSet<CorrectiveAction> CorrectiveActions => Set<CorrectiveAction>();
    public DbSet<EdgeGateway> EdgeGateways => Set<EdgeGateway>();
    public DbSet<EdgeGatewayStatus> EdgeGatewayStatuses => Set<EdgeGatewayStatus>();
    public DbSet<MachineConnection> MachineConnections => Set<MachineConnection>();
    public DbSet<ConnectionStatus> ConnectionStatuses => Set<ConnectionStatus>();
    public DbSet<TagSnapshot> TagSnapshots => Set<TagSnapshot>();
    public DbSet<TagSample> TagSamples => Set<TagSample>();
    public DbSet<MachineStatus> MachineStatuses => Set<MachineStatus>();
    public DbSet<MachineStateRecord> MachineStateRecords => Set<MachineStateRecord>();
    public DbSet<MachineAlarm> MachineAlarms => Set<MachineAlarm>();
    public DbSet<MachineEvent> MachineEvents => Set<MachineEvent>();
    public DbSet<TagWriteCommand> TagWriteCommands => Set<TagWriteCommand>();
    public DbSet<EdgeBatchReceipt> EdgeBatchReceipts => Set<EdgeBatchReceipt>();
    public DbSet<ActionGroup> ActionGroups => Set<ActionGroup>();
    public DbSet<ActionExecution> ActionExecutions => Set<ActionExecution>();
    public DbSet<ActionGroupState> ActionGroupStates => Set<ActionGroupState>();
    public DbSet<AndonCall> AndonCalls => Set<AndonCall>();
    public DbSet<AndonEscalationRule> AndonEscalationRules => Set<AndonEscalationRule>();
    public DbSet<UserNotification> Notifications => Set<UserNotification>();

    public DbSet<LoginAttempt> LoginAttempts => Set<LoginAttempt>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public bool IsOracle => Database.ProviderName?.Contains("Oracle", StringComparison.Ordinal) == true;

    public bool IsSqlServer => Database.ProviderName?.Contains("SqlServer", StringComparison.Ordinal) == true;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(MesDbContext).Assembly);
        IdentityModel.Configure(builder);

        // Unique indexes ignore soft-deleted rows; the filter SQL differs per provider.
        foreach (var index in builder.Model
            .GetEntityTypes()
            .SelectMany(mutableEntityType => mutableEntityType.GetIndexes()))
        {
            var filter = index.GetFilter();
            if (filter == Schemas.NotDeletedFilterToken)
            {
                index.SetFilter(NotDeletedFilter);
            }
            else if (filter?.StartsWith(Schemas.NotDeletedFilterToken + "|", StringComparison.Ordinal) == true)
            {
                var column = filter[(Schemas.NotDeletedFilterToken.Length + 1)..];
                index.SetFilter(
                    $"{NotDeletedFilter} AND {(IsSqlServer ? $"[{column}]" : $"\"{column}\"")} IS NOT NULL");
            }
        }

        foreach (var entityType in builder.Model
            .GetEntityTypes()
            .Where(mutableEntityType => !mutableEntityType.IsOwned()))
        {
            var color = entityType.ClrType;

            // Keys are generated in the domain (Guid v7), never by the database.
            if (typeof(Entity).IsAssignableFrom(color))
            {
                builder.Entity(color).Property(nameof(Entity.Id)).ValueGeneratedNever();
            }

            if (typeof(IVersioned).IsAssignableFrom(color))
            {
                builder.Entity(color).Property(nameof(IVersioned.Version)).IsConcurrencyToken();
            }

            foreach (var property in entityType.GetProperties())
            {
                var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                // Enums are stored as readable strings, except [Flags] enums which stay numeric.
                if (type.IsEnum
                    && type.GetCustomAttribute<FlagsAttribute>() is null
                    && property.GetValueConverter() is null)
                {
                    property.SetValueConverter((ValueConverter)Activator.CreateInstance(
                        typeof(EnumToStringConverter<>).MakeGenericType(type),
                        [null])!);
                    property.SetMaxLength(50);
                }
                if (type == typeof(decimal) && property.GetPrecision() is null)
                {
                    property.SetPrecision(18);
                    property.SetScale(4);
                }
            }

            var tenantScoped = typeof(ITenantScoped).IsAssignableFrom(color);
            var softDelete = typeof(ISoftDeletable).IsAssignableFrom(color);
            if (tenantScoped || softDelete)
            {
                var method = typeof(MesDbContext).GetMethod(
                    nameof(ApplyFilter),
                    BindingFlags.NonPublic | BindingFlags.Instance)!
                    .MakeGenericMethod(color);
                method.Invoke(this, [builder, tenantScoped, softDelete]);
            }
        }

        if (IsOracle)
        {
            OracleModelAdjustments.Apply(builder);
        }
    }

    private void ApplyFilter<T>(ModelBuilder builder, bool tenantScoped, bool softDelete) where T : class
    {
        Expression<Func<T, bool>> filter = (tenantScoped, softDelete) switch
        {
            (true, true) => entity => !EF.Property<bool>(entity, nameof(ISoftDeletable.IsDeleted))
                && EF.Property<Guid>(entity, nameof(ITenantScoped.TenantId)) == CurrentTenantId,
            (true, false) => entity => EF.Property<Guid>(entity, nameof(ITenantScoped.TenantId)) == CurrentTenantId,
            _ => entity => !EF.Property<bool>(entity, nameof(ISoftDeletable.IsDeleted)),
        };
        builder.Entity<T>().HasQueryFilter(filter);
    }

    /// <summary>SQL predicate for filtered unique indexes that ignore soft-deleted rows.</summary>
    public string NotDeletedFilter => IsSqlServer ? "[IsDeleted] = 0" : IsOracle ? "\"IsDeleted\" = 0" : "\"IsDeleted\" = false";

    public void ExpectVersion(IVersioned entity, Guid expectedVersion)
    {
        Entry(entity).Property(nameof(IVersioned.Version)).OriginalValue = expectedVersion;
    }

    public void DiscardUnsavedChanges()
    {
        ChangeTracker.Clear();
    }

    public async Task InTransactionAsync(Func<Task> work, CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is not null)
        {
            await work();
            return;
        }
        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await work();
        await transaction.CommitAsync(cancellationToken);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        return SaveChangesAsync(acceptAllChangesOnSuccess).GetAwaiter().GetResult();
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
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
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            throw new ConflictException("A record with the same code already exists.");
        }
    }

    private void ApplyStamps(DateTimeOffset now, string actor)
    {
        foreach (var entry in ChangeTracker.Entries().ToList())
        {
            if (entry.Entity is AuditEntry && entry.State is EntityState.Modified or EntityState.Deleted)
            {
                throw new InvalidOperationException("Audit entries are immutable.");
            }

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
                    {
                        scoped.TenantId = _tenant?.TenantId
                            ?? throw new InvalidOperationException(
                                $"No tenant in context while adding {entry.Entity.GetType().Name}.");
                    }
                    if (entry.Entity is IAuditable auditable)
                    {
                        auditable.CreatedAtUtc = now;
                        auditable.CreatedBy = actor;
                    }
                    if (entry.Entity is MesUser mesUser && mesUser.CreatedAtUtc == default)
                    {
                        mesUser.CreatedAtUtc = now;
                        mesUser.CreatedBy = actor;
                    }
                    break;
                case EntityState.Modified:
                    if (entry.Entity is IAuditable otherAuditable)
                    {
                        otherAuditable.ModifiedAtUtc = now;
                        otherAuditable.ModifiedBy = actor;
                    }
                    if (entry.Entity is IVersioned versioned)
                    {
                        versioned.Version = Guid.NewGuid();
                    }
                    if (entry.Entity is MesUser otherMesUser)
                    {
                        otherMesUser.ModifiedAtUtc = now;
                        otherMesUser.ModifiedBy = actor;
                    }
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
    private static bool IsAudited(object entity)
    {
        // Machine runtime rows (live values, samples, statuses) and notifications are high volume; business actions
        // on them (alarm acknowledgement, tag writes) are recorded in the audit trail explicitly.
        // Inventory movements are themselves the immutable stock ledger; stock balances and genealogy links only
        // change through movements, so they are not copied into the audit trail either.
        // Quality measurements are written once (high volume); the recording of a result is audited on its
        // inspection lot or as a business event. Tool usage records are high volume too; the tool keeps the counters.
        // Process instances change on every step; their step records are the immutable execution history, and
        // starting, cancelling and completing tasks are audited as business events. Rule evaluations are their own log.
        // Integration messages are their own log (status, attempts and errors); changes to connections and flows are audited.
        return entity is not (AuditEntry or LoginAttempt or UserSession or IdentityUserToken<Guid> or OrderEvent
            or IRuntimeRecord or UserNotification or InventoryMovement or StockBalance or GenealogyLink
            or QualityMeasurement or ToolUsageRecord or ProcessInstance or ProcessStepRecord or RuleEvaluationRecord
            or IntegrationMessage);
    }

    private void WriteAudit(DateTimeOffset now, string actor)
    {
        var entries = ChangeTracker.Entries()
            .Where(entityEntry => entityEntry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                && IsAudited(entityEntry.Entity))
            .ToList();
        foreach (var entry in entries)
        {
            var changes = new Dictionary<string, object?>();
            AuditAction action;
            if (entry.State == EntityState.Added)
            {
                action = AuditAction.Created;
                foreach (var propertyEntry in entry.Properties.Where(
                    propertyEntry => !SensitiveProperties.Contains(propertyEntry.Metadata.Name)))
                {
                    changes[propertyEntry.Metadata.Name] = new { @new = propertyEntry.CurrentValue };
                }
            }
            else if (entry.State == EntityState.Deleted
                || (entry.Entity is ISoftDeletable { IsDeleted: true }
                    && entry.Property(nameof(ISoftDeletable.IsDeleted)).IsModified))
            {
                action = AuditAction.Deleted;
                foreach (var propertyEntry in entry.Properties.Where(
                    propertyEntry => !SensitiveProperties.Contains(propertyEntry.Metadata.Name)
                    && !propertyEntry.Metadata.IsShadowProperty()))
                {
                    changes[propertyEntry.Metadata.Name] = new { old = propertyEntry.OriginalValue };
                }
            }
            else
            {
                action = AuditAction.Updated;
                foreach (var propertyEntry in entry.Properties.Where(propertyEntry => propertyEntry.IsModified
                    && !Equals(propertyEntry.OriginalValue, propertyEntry.CurrentValue)))
                {
                    if (propertyEntry.Metadata.Name is nameof(IAuditable.ModifiedAtUtc) or nameof(IAuditable.ModifiedBy) or nameof(IVersioned.Version))
                    {
                        continue;
                    }
                    changes[propertyEntry.Metadata.Name] = SensitiveProperties.Contains(propertyEntry.Metadata.Name)
                        ? new { old = (object?)"***", @new = (object?)"***" }
                        : new { old = propertyEntry.OriginalValue, @new = propertyEntry.CurrentValue };
                }
                if (changes.Count == 0)
                {
                    continue;
                }
            }

            var tenantId = entry.Entity switch
            {
                ITenantScoped tenantScoped => tenantScoped.TenantId,
                MesUser mesUser => mesUser.TenantId,
                MesRole mesRole => mesRole.TenantId,
                _ => _tenant?.TenantId,
            };
            AuditEntries.Add(new AuditEntry(
                tenantId,
                _user?.UserId?.ToString(),
                actor,
                action,
                entry.Metadata.ClrType.Name,
                KeyOf(entry),
                JsonSerializer.Serialize(changes, AuditJson),
                null,
                _correlation?.CorrelationId,
                now));
        }
    }

    private static readonly JsonSerializerOptions AuditJson = new() { WriteIndented = false };

    private static string KeyOf(EntityEntry entry)
    {
        var key = entry.Metadata.FindPrimaryKey();
        return key is null
            ? "?"
            : string.Join(
                "|",
                key.Properties.Select(property => entry.Property(property.Name).CurrentValue?.ToString()));
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        for (Exception? otherException = exception.InnerException; otherException is not null; otherException = otherException.InnerException)
        {
            switch (otherException)
            {
                case Npgsql.PostgresException pageResult when pageResult.SqlState == "23505":
                    return true;
                case Microsoft.Data.SqlClient.SqlException sql when sql.Number is 2601 or 2627:
                    return true;
                case Oracle.ManagedDataAccess.Client.OracleException oracleException when oracleException.Number == 1:
                    // ORA-00001: unique constraint violated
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
