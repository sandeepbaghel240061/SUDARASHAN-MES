using MES.Domain.Automotive;
using MES.Domain.Electronics;
using MES.Domain.Integration;
using MES.Domain.Reporting;
using MES.Domain.Deployment;
using MES.Domain.ElectronicRecords;
using MES.Domain.ModelDefects;
using MES.Domain.Models3D;
using MES.Domain.Pharmaceutical;
using MES.Domain.Maintenance;
using MES.Domain.Workforce;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Configuration;
using MES.Domain.Engineering;
using MES.Domain.Inventory;
using MES.Domain.Machines;
using MES.Domain.MasterData;
using MES.Domain.Notifications;
using MES.Domain.Organization;
using MES.Domain.ProcessEngine;
using MES.Domain.Production;
using MES.Domain.Quality;
using MES.Domain.Kitting;
using MES.Domain.ReasonCodes;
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
using MES.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.Abstractions;

/// <summary>
/// Unit of work over the MES database. Query filters for tenant and soft delete are applied
/// automatically. Saving stamps audit fields and writes the audit trail in the same transaction.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Tenant> Tenants { get; }
    DbSet<Company> Companies { get; }
    DbSet<OrganizationAccessGrant> OrganizationAccessGrants { get; }
    DbSet<UserWorkingContext> UserWorkingContexts { get; }
    DbSet<BusinessUnit> BusinessUnits { get; }
    DbSet<Plant> Plants { get; }
    DbSet<Factory> Factories { get; }
    DbSet<Department> Departments { get; }
    DbSet<ProductionArea> ProductionAreas { get; }
    DbSet<ProductionLine> ProductionLines { get; }
    DbSet<WorkCenter> WorkCenters { get; }
    DbSet<Workstation> Workstations { get; }
    DbSet<Machine> Machines { get; }
    DbSet<Warehouse> Warehouses { get; }
    DbSet<StorageLocation> StorageLocations { get; }

    DbSet<ConfigurationParameter> ConfigurationParameters { get; }
    DbSet<ShiftDefinition> Shifts { get; }
    DbSet<ProductionCalendar> Calendars { get; }

    DbSet<UnitOfMeasure> UnitsOfMeasure { get; }
    DbSet<UomConversion> UomConversions { get; }
    DbSet<ProductFamily> ProductFamilies { get; }
    DbSet<Material> Materials { get; }
    DbSet<Product> Products { get; }
    DbSet<Supplier> Suppliers { get; }
    DbSet<Customer> Customers { get; }
    DbSet<Operator> Operators { get; }
    DbSet<Tool> Tools { get; }
    DbSet<OperationDefinition> Operations { get; }

    DbSet<Bom> Boms { get; }
    DbSet<Routing> Routings { get; }
    DbSet<ChangeOrder> ChangeOrders { get; }
    DbSet<Equipment> Equipment { get; }
    DbSet<ManufacturingResource> Resources { get; }

    DbSet<ProductionOrder> ProductionOrders { get; }

    DbSet<MaterialLot> MaterialLots { get; }
    DbSet<SerialUnit> SerialUnits { get; }
    DbSet<StockBalance> StockBalances { get; }
    DbSet<InventoryMovement> InventoryMovements { get; }
    DbSet<GenealogyLink> GenealogyLinks { get; }

    DbSet<DefectCode> DefectCodes { get; }
    DbSet<SamplingPlan> SamplingPlans { get; }
    DbSet<InspectionPlan> InspectionPlans { get; }
    DbSet<InspectionLot> InspectionLots { get; }
    DbSet<QualityMeasurement> QualityMeasurements { get; }
    DbSet<Nonconformance> Nonconformances { get; }
    DbSet<CorrectiveAction> CorrectiveActions { get; }

    DbSet<MaintenancePlan> MaintenancePlans { get; }
    DbSet<MaintenanceWorkOrder> MaintenanceWorkOrders { get; }
    DbSet<CalibrationRecord> CalibrationRecords { get; }
    DbSet<ToolUsageRecord> ToolUsageRecords { get; }

    DbSet<Skill> Skills { get; }
    DbSet<OperatorQualification> OperatorQualifications { get; }

    DbSet<ProcessDefinition> ProcessDefinitions { get; }
    DbSet<ProcessTrigger> ProcessTriggers { get; }
    DbSet<MES.Domain.Custom.CustomDefinition> CustomDefinitions { get; }
    DbSet<MES.Domain.Custom.CustomTableRow> CustomTableRows { get; }
    DbSet<MES.Domain.Custom.CustomProjectEnablement> CustomProjectEnablements { get; }
    DbSet<ProcessInstance> ProcessInstances { get; }
    DbSet<ProcessStepRecord> ProcessStepRecords { get; }
    DbSet<ProcessTask> ProcessTasks { get; }
    DbSet<BusinessRule> BusinessRules { get; }
    DbSet<RuleEvaluationRecord> RuleEvaluationRecords { get; }

    DbSet<FmeaStudy> FmeaStudies { get; }
    DbSet<PpapSubmission> PpapSubmissions { get; }
    DbSet<ElectronicSignature> ElectronicSignatures { get; }
    DbSet<EmrSignatureDefinition> EmrSignatureDefinitions { get; }
    DbSet<EmrDefinition> EmrDefinitions { get; }
    DbSet<EmrHeader> EmrHeaders { get; }
    DbSet<ReasonCode> ReasonCodes { get; }
    DbSet<ReasonCodeTranslation> ReasonCodeTranslations { get; }
    DbSet<ReasonCodeUsage> ReasonCodeUsages { get; }
    DbSet<DeploymentEnvironment> DeploymentEnvironments { get; }
    DbSet<EnvironmentBuild> EnvironmentBuilds { get; }
    DbSet<DeployedItem> DeployedItems { get; }
    DbSet<DeploymentProject> DeploymentProjects { get; }
    DbSet<DeploymentPackage> DeploymentPackages { get; }
    DbSet<DeploymentAction> DeploymentActions { get; }
    DbSet<ManagedService> ManagedServices { get; }
    DbSet<ServiceEvent> ServiceEvents { get; }
    DbSet<Model3D> Models3D { get; }
    DbSet<Model3DContent> Model3DContents { get; }
    DbSet<Model3DLink> Model3DLinks { get; }
    DbSet<Model3DAnnotation> Model3DAnnotations { get; }
    DbSet<ModelComponentMapping> ModelComponentMappings { get; }
    DbSet<ModelDefect> ModelDefects { get; }
    DbSet<SerialNumberScheme> SerialNumberSchemes { get; }
    DbSet<DefectGranularityRule> DefectGranularityRules { get; }
    DbSet<ControlledDocument> ControlledDocuments { get; }
    DbSet<DocumentRevision> DocumentRevisions { get; }
    DbSet<DocumentAcknowledgement> DocumentAcknowledgements { get; }
    DbSet<SupplierCorrectiveAction> SupplierCorrectiveActions { get; }
    DbSet<ActivityCode> ActivityCodes { get; }
    DbSet<AttendanceRecord> AttendanceRecords { get; }
    DbSet<LabelPrinter> LabelPrinters { get; }
    DbSet<LabelTemplate> LabelTemplates { get; }
    DbSet<LabelPrintJob> LabelPrintJobs { get; }
    DbSet<ShopIssue> ShopIssues { get; }
    DbSet<ContainmentCase> ContainmentCases { get; }
    DbSet<ContainmentAction> ContainmentActions { get; }
    DbSet<WeighingScale> WeighingScales { get; }
    DbSet<DispensingRecord> DispensingRecords { get; }
    DbSet<IssueComment> IssueComments { get; }
    DbSet<InboundDelivery> InboundDeliveries { get; }
    DbSet<InboundDeliveryLine> InboundDeliveryLines { get; }
    DbSet<WarehouseTask> WarehouseTasks { get; }
    DbSet<PickList> PickLists { get; }
    DbSet<PutawayRule> PutawayRules { get; }
    DbSet<ReplenishmentRule> ReplenishmentRules { get; }
    DbSet<CountSession> CountSessions { get; }
    DbSet<CountLine> CountLines { get; }
    DbSet<EnergyMeter> EnergyMeters { get; }
    DbSet<EnergyReading> EnergyReadings { get; }
    DbSet<EmissionFactor> EmissionFactors { get; }
    DbSet<Recipe> Recipes { get; }
    DbSet<RecipePhase> RecipePhases { get; }
    DbSet<RecipeParameter> RecipeParameters { get; }
    DbSet<RecipeIngredient> RecipeIngredients { get; }
    DbSet<Batch> Batches { get; }
    DbSet<BatchPhase> BatchPhases { get; }
    DbSet<BatchValue> BatchValues { get; }
    DbSet<BatchIngredient> BatchIngredients { get; }
    DbSet<PackUnit> PackUnits { get; }
    DbSet<PackedSerial> PackedSerials { get; }
    DbSet<Shipment> Shipments { get; }
    DbSet<Kit> Kits { get; }
    DbSet<KitLine> KitLines { get; }
    DbSet<ReworkOrder> ReworkOrders { get; }
    DbSet<ReworkStep> ReworkSteps { get; }
    DbSet<ModelDefectPhoto> ModelDefectPhotos { get; }
    DbSet<BatchRecordReview> BatchRecordReviews { get; }
    DbSet<MoistureSensitiveItem> MoistureSensitiveItems { get; }
    DbSet<SolderPasteJar> SolderPasteJars { get; }

    DbSet<IntegrationConnection> IntegrationConnections { get; }
    DbSet<IntegrationFlow> IntegrationFlows { get; }
    DbSet<IntegrationMessage> IntegrationMessages { get; }
    DbSet<ReportDefinition> ReportDefinitions { get; }
    DbSet<ReportSchedule> ReportSchedules { get; }
    DbSet<OfflineActionRecord> OfflineActions { get; }

    DbSet<EdgeGateway> EdgeGateways { get; }
    DbSet<EdgeGatewayStatus> EdgeGatewayStatuses { get; }
    DbSet<MachineConnection> MachineConnections { get; }
    DbSet<ConnectionStatus> ConnectionStatuses { get; }
    DbSet<TagSnapshot> TagSnapshots { get; }
    DbSet<TagSample> TagSamples { get; }
    DbSet<MachineStatus> MachineStatuses { get; }
    DbSet<MachineStateRecord> MachineStateRecords { get; }
    DbSet<MachineAlarm> MachineAlarms { get; }
    DbSet<MachineEvent> MachineEvents { get; }
    DbSet<TagWriteCommand> TagWriteCommands { get; }
    DbSet<EdgeBatchReceipt> EdgeBatchReceipts { get; }
    DbSet<ActionGroup> ActionGroups { get; }
    DbSet<ActionExecution> ActionExecutions { get; }
    DbSet<ActionGroupState> ActionGroupStates { get; }
    DbSet<AndonCall> AndonCalls { get; }
    DbSet<AndonEscalationRule> AndonEscalationRules { get; }
    DbSet<UserNotification> Notifications { get; }

    DbSet<LoginAttempt> LoginAttempts { get; }
    DbSet<UserSession> UserSessions { get; }
    DbSet<AuditEntry> AuditEntries { get; }

    /// <summary>Applies the client's expected row version for optimistic concurrency.</summary>
    void ExpectVersion(IVersioned entity, Guid expectedVersion);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Forgets every change that has not been saved and every loaded record. Used after a failed operation, so
    /// that a half-finished change is not saved together with the record of the failure.
    /// </summary>
    void DiscardUnsavedChanges();

    /// <summary>Runs several saves in one database transaction (committed when the work completes, rolled back on error).</summary>
    Task InTransactionAsync(Func<Task> work, CancellationToken cancellationToken = default);
}
