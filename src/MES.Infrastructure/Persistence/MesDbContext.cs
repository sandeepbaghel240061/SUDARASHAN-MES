using MES.Application.Organization;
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
using MES.Domain.Wms;
using MES.Domain.ShopSupport;
using MES.Domain.Dispensing;
using MES.Domain.Containment;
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
    private readonly DbContextOptions<MesDbContext> _options;
    private readonly ITenantContext? _tenant;
    private OrganizationFilterState? _organizationFilter;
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
        _options = options;
        _tenant = tenant;
        _user = user;
        _clock = clock ?? new SystemClock();
        _correlation = correlation;
    }

    /// <summary>Evaluated per query by the tenant filter. Guid.Empty matches nothing.</summary>
    public Guid CurrentTenantId => _tenant?.TenantId ?? Guid.Empty;

    /// <summary>The organization filter of the current user, worked out once per context and after organization changes.</summary>
    public OrganizationFilterState OrganizationFilter =>
        _organizationFilter ??= OrganizationFilterResolver.Resolve(_options, _tenant?.TenantId, _user?.UserId);

    /// <summary>Evaluated per query by the organization filter. False means no restriction.</summary>
    public bool OrganizationFilterActive => OrganizationFilter.Active;

    /// <summary>Evaluated per query by the organization filter: the units whose data is visible.</summary>
    public List<Guid?> OrganizationFilterUnitIds => OrganizationFilter.UnitIds;

    /// <summary>Every organization unit of the tenant, whatever the user picked in the header.</summary>
    public List<OrganizationUnitRow> AllOrganizationUnits(Guid tenantId) =>
        OrganizationFilterResolver.HierarchyFor(_options, tenantId);

    /// <summary>Forget the cached organization filter, e.g. after the user picked another company, plant or factory.</summary>
    public void ResetOrganizationFilter()
    {
        OrganizationFilterResolver.ClearCache();
        _organizationFilter = null;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<OrganizationAccessGrant> OrganizationAccessGrants => Set<OrganizationAccessGrant>();
    public DbSet<UserWorkingContext> UserWorkingContexts => Set<UserWorkingContext>();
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
    public DbSet<ActivityCode> ActivityCodes => Set<ActivityCode>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<LabelPrinter> LabelPrinters => Set<LabelPrinter>();
    public DbSet<LabelTemplate> LabelTemplates => Set<LabelTemplate>();
    public DbSet<LabelPrintJob> LabelPrintJobs => Set<LabelPrintJob>();
    public DbSet<ShopIssue> ShopIssues => Set<ShopIssue>();
    public DbSet<ContainmentCase> ContainmentCases => Set<ContainmentCase>();
    public DbSet<ContainmentAction> ContainmentActions => Set<ContainmentAction>();
    public DbSet<WeighingScale> WeighingScales => Set<WeighingScale>();
    public DbSet<DispensingRecord> DispensingRecords => Set<DispensingRecord>();
    public DbSet<IssueComment> IssueComments => Set<IssueComment>();
    public DbSet<InboundDelivery> InboundDeliveries => Set<InboundDelivery>();
    public DbSet<InboundDeliveryLine> InboundDeliveryLines => Set<InboundDeliveryLine>();
    public DbSet<WarehouseTask> WarehouseTasks => Set<WarehouseTask>();
    public DbSet<PickList> PickLists => Set<PickList>();
    public DbSet<PutawayRule> PutawayRules => Set<PutawayRule>();
    public DbSet<ReplenishmentRule> ReplenishmentRules => Set<ReplenishmentRule>();
    public DbSet<CountSession> CountSessions => Set<CountSession>();
    public DbSet<CountLine> CountLines => Set<CountLine>();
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
    public DbSet<ReportSchedule> ReportSchedules => Set<ReportSchedule>();
    public DbSet<OfflineActionRecord> OfflineActions => Set<OfflineActionRecord>();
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

        OrganizationReferences = FindOrganizationReferences(builder);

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
            if (tenantScoped || softDelete || OrganizationDataColumns(color).Count > 0 || OrganizationReferences.ContainsKey(color) || typeof(OrganizationUnit).IsAssignableFrom(color))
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
            (false, true) => entity => !EF.Property<bool>(entity, nameof(ISoftDeletable.IsDeleted)),
            _ => entity => true,
        };

        // Organization filter: with a role restriction or a header selection only the data of the allowed units shows.
        var unitFilter = BuildOrganizationFilter<T>();
        if (unitFilter is not null)
        {
            var parameter = filter.Parameters[0];
            var unitBody = new ParameterReplacer(unitFilter.Parameters[0], parameter).Visit(unitFilter.Body)!;
            var combined = Expression.AndAlso(filter.Body, unitBody);
            filter = Expression.Lambda<Func<T, bool>>(combined, parameter);
        }
        builder.Entity<T>().HasQueryFilter(filter);
    }

    /// <summary>Organization unit columns that mark a row as belonging to part of the organization.</summary>
    private static readonly string[] OrganizationColumnNames =
    [
        "PlantId", "FactoryId", "ProductionAreaId", "ProductionLineId", "WorkCenterId", "WorkstationId",
        "MachineId", "WarehouseId", "DepartmentId", "StorageLocationId",
    ];

    /// <summary>Entities whose own scope column holds an organization unit id, though its name is general.</summary>
    private static readonly Dictionary<string, string[]> ExtraOrganizationColumns = new(StringComparer.Ordinal)
    {
        ["ConfigurationParameter"] = ["ScopeId"],
    };

    /// <summary>
    /// For records that carry no organization column themselves: the columns that point at a record which is tied
    /// to the organization (an order, a work order, a lot, a serial unit...), found from the model. Such a record
    /// follows its parent: it shows and saves only when the parent does.
    /// </summary>
    internal static Dictionary<Type, IReadOnlyList<OrganizationReference>> OrganizationReferences { get; private set; } = [];

    internal sealed record OrganizationReference(string Column, Type PrincipalType, bool IsNullable);

    internal static IReadOnlyList<string> OrganizationDataColumns(Type entityType)
    {
        if (typeof(OrganizationUnit).IsAssignableFrom(entityType))
        {
            return [];
        }
        var columns = OrganizationColumnNames.ToList();
        if (ExtraOrganizationColumns.TryGetValue(entityType.Name, out var extra))
        {
            columns.AddRange(extra);
        }
        return columns
            .Where(columnName =>
            {
                var property = entityType.GetProperty(columnName, BindingFlags.Public | BindingFlags.Instance);
                return property is not null && (property.PropertyType == typeof(Guid) || property.PropertyType == typeof(Guid?));
            })
            .ToList();
    }

    private static Dictionary<Type, IReadOnlyList<OrganizationReference>> FindOrganizationReferences(ModelBuilder builder)
    {
        var entityTypes = builder.Model.GetEntityTypes()
            .Where(candidate => !candidate.IsOwned() && typeof(Entity).IsAssignableFrom(candidate.ClrType))
            .ToList();
        var typeByName = entityTypes.ToDictionary(candidate => candidate.ClrType.Name, candidate => candidate.ClrType);
        var scoped = entityTypes
            .Where(candidate => typeof(OrganizationUnit).IsAssignableFrom(candidate.ClrType)
                || OrganizationDataColumns(candidate.ClrType).Count > 0)
            .Select(candidate => candidate.ClrType)
            .ToHashSet();
        var references = new Dictionary<Type, IReadOnlyList<OrganizationReference>>();

        var changed = true;
        while (changed)
        {
            changed = false;
            foreach (var entityType in entityTypes.Where(candidate => !references.ContainsKey(candidate.ClrType)
                && !typeof(OrganizationUnit).IsAssignableFrom(candidate.ClrType)
                && OrganizationDataColumns(candidate.ClrType).Count == 0))
            {
                var found = new Dictionary<string, OrganizationReference>(StringComparer.Ordinal);
                foreach (var foreignKey in entityType.GetForeignKeys())
                {
                    var principal = foreignKey.PrincipalEntityType.ClrType;
                    if (foreignKey.Properties.Count == 1 && principal != entityType.ClrType && scoped.Contains(principal)
                        && typeof(Entity).IsAssignableFrom(principal)
                        && (foreignKey.Properties[0].ClrType == typeof(Guid) || foreignKey.Properties[0].ClrType == typeof(Guid?)))
                    {
                        var columnName = foreignKey.Properties[0].Name;
                        found[columnName] = new OrganizationReference(columnName, principal, foreignKey.Properties[0].IsNullable);
                    }
                }
                foreach (var property in entityType.ClrType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    var isGuid = property.PropertyType == typeof(Guid) || property.PropertyType == typeof(Guid?);
                    if (!isGuid || property.Name == "Id" || property.Name == "TenantId" || !property.Name.EndsWith("Id", StringComparison.Ordinal)
                        || found.ContainsKey(property.Name) || OrganizationDataColumns(entityType.ClrType).Contains(property.Name))
                    {
                        continue;
                    }
                    if (typeByName.TryGetValue(property.Name[..^2], out var principalByName)
                        && principalByName != entityType.ClrType && scoped.Contains(principalByName))
                    {
                        found[property.Name] = new OrganizationReference(
                            property.Name, principalByName, property.PropertyType == typeof(Guid?));
                    }
                }
                if (found.Count > 0)
                {
                    references[entityType.ClrType] = found.Values.ToList();
                    scoped.Add(entityType.ClrType);
                    changed = true;
                }
            }
        }
        return references;
    }

    private Expression<Func<T, bool>>? BuildOrganizationFilter<T>() where T : class
    {
        var parameter = Expression.Parameter(typeof(T), "entity");
        var body = BuildOrganizationPredicate(typeof(T), parameter, 0);
        return body is null ? null : Expression.Lambda<Func<T, bool>>(body, parameter);
    }

    /// <summary>
    /// "Allowed" test for one entity: off when no organization filter is active; otherwise every organization
    /// column is empty or an allowed unit, and every parent the record points at is itself allowed.
    /// </summary>
    private Expression? BuildOrganizationPredicate(Type entityType, Expression entity, int depth)
    {
        var contextConstant = Expression.Constant(this);
        var unitIdsProperty = Expression.Property(contextConstant, nameof(OrganizationFilterUnitIds));
        var containsMethod = typeof(List<Guid?>).GetMethod(nameof(List<Guid?>.Contains))!;

        var conditions = new List<Expression>();
        if (typeof(OrganizationUnit).IsAssignableFrom(entityType))
        {
            // An organization unit shows when it is one of the allowed units.
            var idValue = Expression.Convert(Expression.Property(entity, nameof(Entity.Id)), typeof(Guid?));
            conditions.Add(Expression.Call(unitIdsProperty, containsMethod, idValue));
        }
        else
        {
            foreach (var columnName in OrganizationDataColumns(entityType))
            {
                var columnValue = ColumnAsNullableGuid(entityType, entity, columnName);
                conditions.Add(Expression.OrElse(
                    Expression.Equal(columnValue, Expression.Constant(null, typeof(Guid?))),
                    Expression.Call(unitIdsProperty, containsMethod, columnValue)));
            }
            if (depth < 6 && OrganizationReferences.TryGetValue(entityType, out var references))
            {
                foreach (var reference in references)
                {
                    var columnValue = ColumnAsNullableGuid(entityType, entity, reference.Column);
                    var principal = Expression.Parameter(reference.PrincipalType, "parent");
                    var principalAllowed = BuildOrganizationPredicate(reference.PrincipalType, principal, depth + 1);
                    var sameId = Expression.Equal(
                        Expression.Convert(Expression.Property(principal, nameof(Entity.Id)), typeof(Guid?)),
                        columnValue);
                    var inner = principalAllowed is null ? (Expression)sameId : Expression.AndAlso(sameId, principalAllowed);
                    var lambda = Expression.Lambda(inner, principal);
                    var setCall = Expression.Call(contextConstant, SetMethod.MakeGenericMethod(reference.PrincipalType));
                    var source = Expression.Call(IgnoreQueryFiltersMethod.MakeGenericMethod(reference.PrincipalType), setCall);
                    var exists = Expression.Call(AnyMethod.MakeGenericMethod(reference.PrincipalType), source, Expression.Quote(lambda));
                    conditions.Add(Expression.OrElse(
                        Expression.Equal(columnValue, Expression.Constant(null, typeof(Guid?))),
                        exists));
                }
            }
        }
        if (conditions.Count == 0)
        {
            return null;
        }
        var allowed = conditions.Aggregate(Expression.AndAlso);
        // Only the outermost test is switched off together with the filter; nested tests are part of its subquery.
        return depth == 0
            ? Expression.OrElse(Expression.Not(Expression.Property(contextConstant, nameof(OrganizationFilterActive))), allowed)
            : allowed;
    }

    private static Expression ColumnAsNullableGuid(Type entityType, Expression entity, string columnName)
    {
        var isNullable = entityType.GetProperty(columnName)!.PropertyType == typeof(Guid?);
        var method = typeof(EF).GetMethod(nameof(EF.Property))!.MakeGenericMethod(isNullable ? typeof(Guid?) : typeof(Guid));
        Expression call = Expression.Call(method, entity, Expression.Constant(columnName));
        return isNullable ? call : Expression.Convert(call, typeof(Guid?));
    }

    private static readonly MethodInfo SetMethod = typeof(DbContext).GetMethods()
        .Single(method => method.Name == nameof(DbContext.Set) && method.IsGenericMethodDefinition && method.GetParameters().Length == 0);

    private static readonly MethodInfo IgnoreQueryFiltersMethod = typeof(EntityFrameworkQueryableExtensions)
        .GetMethods()
        .Single(method => method.Name == nameof(EntityFrameworkQueryableExtensions.IgnoreQueryFilters)
            && method.GetParameters().Length == 1);

    private static readonly MethodInfo AnyMethod = typeof(Queryable).GetMethods()
        .Single(method => method.Name == nameof(Queryable.Any) && method.GetParameters().Length == 2);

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
        var organizationChanged = ChangeTracker.Entries().Any(entry =>
            entry.State != EntityState.Unchanged && entry.State != EntityState.Detached
            && (entry.Entity is OrganizationUnit || entry.Entity is UserWorkingContext || entry.Entity is OrganizationAccessGrant));
        await EnforceOrganizationFilterAsync(cancellationToken);
        ApplyStamps(now, actor);
        WriteAudit(now, actor);
        try
        {
            var saved = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            if (organizationChanged)
            {
                ResetOrganizationFilter();
            }
            return saved;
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

    /// <summary>
    /// With a role restriction or a header selection, data may only be saved for the allowed part of the
    /// organization. New data without a plant gets the picked plant.
    /// </summary>
    private async Task EnforceOrganizationFilterAsync(CancellationToken cancellationToken)
    {
        var filter = OrganizationFilter;
        if (!filter.Active)
        {
            return;
        }
        var allowedUnitIds = filter.UnitIds.ToHashSet();
        foreach (var entry in ChangeTracker.Entries().Where(candidate =>
            candidate.State is EntityState.Added or EntityState.Modified).ToList())
        {
            foreach (var columnName in OrganizationDataColumns(entry.Entity.GetType()))
            {
                var property = entry.Property(columnName);
                if (entry.State == EntityState.Modified && !property.IsModified)
                {
                    continue;
                }
                var value = property.CurrentValue as Guid?;
                if (value is null && entry.State == EntityState.Added && columnName == "PlantId"
                    && filter.SelectedPlantId is { } selectedPlantId && property.Metadata.IsNullable)
                {
                    property.CurrentValue = selectedPlantId;
                    continue;
                }
                if (value is { } unitId && unitId != Guid.Empty && !allowedUnitIds.Contains(unitId))
                {
                    throw new ForbiddenException("organization access to the selected company, plant or factory");
                }
            }

            // A record that follows a parent (an order, a work order, a lot...) may only point at a parent that is visible.
            if (OrganizationReferences.TryGetValue(entry.Entity.GetType(), out var references))
            {
                foreach (var reference in references)
                {
                    var property = entry.Property(reference.Column);
                    if (entry.State == EntityState.Modified && !property.IsModified)
                    {
                        continue;
                    }
                    if (property.CurrentValue as Guid? is not { } parentId || parentId == Guid.Empty)
                    {
                        continue;
                    }
                    var parentIsNew = ChangeTracker.Entries().Any(candidate =>
                        candidate.State == EntityState.Added
                        && candidate.Entity.GetType() == reference.PrincipalType
                        && candidate.Property(nameof(Entity.Id)).CurrentValue as Guid? == parentId);
                    if (parentIsNew)
                    {
                        continue;
                    }
                    var visible = await (Task<bool>)VisibleParentMethod
                        .MakeGenericMethod(reference.PrincipalType)
                        .Invoke(this, [parentId, cancellationToken])!;
                    if (!visible)
                    {
                        throw new ForbiddenException("organization access to the selected company, plant or factory");
                    }
                }
            }
        }
    }

    private static readonly MethodInfo VisibleParentMethod = typeof(MesDbContext).GetMethod(
        nameof(ParentIsVisibleAsync),
        BindingFlags.NonPublic | BindingFlags.Instance)!;

    private Task<bool> ParentIsVisibleAsync<TParent>(Guid parentId, CancellationToken cancellationToken) where TParent : Entity
    {
        return Set<TParent>().AnyAsync(parent => parent.Id == parentId, cancellationToken);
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

/// <summary>Puts one lambda parameter in place of another so two filter bodies can be joined (EF cannot translate Invoke).</summary>
internal sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
{
    protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
}
