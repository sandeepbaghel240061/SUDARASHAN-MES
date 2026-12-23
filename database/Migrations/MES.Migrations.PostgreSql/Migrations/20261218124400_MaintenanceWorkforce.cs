using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class MaintenanceWorkforce : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "maintenance");

            migrationBuilder.EnsureSchema(
                name: "workforce");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "AssignedAtUtc",
                schema: "masterdata",
                table: "Tools",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AssignedMachineId",
                schema: "masterdata",
                table: "Tools",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AssignedWorkCenterId",
                schema: "masterdata",
                table: "Tools",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CalibrationIntervalDays",
                schema: "masterdata",
                table: "Tools",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsTorqueTool",
                schema: "masterdata",
                table: "Tools",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "LastCalibratedOn",
                schema: "masterdata",
                table: "Tools",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LastCalibrationFailed",
                schema: "masterdata",
                table: "Tools",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastUsedAtUtc",
                schema: "masterdata",
                table: "Tools",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LifeLimit",
                schema: "masterdata",
                table: "Tools",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LifeUnit",
                schema: "masterdata",
                table: "Tools",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LifeWarningPercent",
                schema: "masterdata",
                table: "Tools",
                type: "integer",
                nullable: false,
                defaultValue: 90);

            migrationBuilder.AddColumn<int>(
                name: "RegrindCount",
                schema: "masterdata",
                table: "Tools",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "TorqueMaximumNewtonMetres",
                schema: "masterdata",
                table: "Tools",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TorqueMinimumNewtonMetres",
                schema: "masterdata",
                table: "Tools",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalUsageCount",
                schema: "masterdata",
                table: "Tools",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "UsageCount",
                schema: "masterdata",
                table: "Tools",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateOnly>(
                name: "CalibrationDueOn",
                schema: "masterdata",
                table: "Equipment",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CalibrationIntervalDays",
                schema: "masterdata",
                table: "Equipment",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "DecommissionedOn",
                schema: "masterdata",
                table: "Equipment",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "LastCalibratedOn",
                schema: "masterdata",
                table: "Equipment",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastCalibrationResult",
                schema: "masterdata",
                table: "Equipment",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MaintenancePlans",
                schema: "maintenance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ToolId = table.Column<Guid>(type: "uuid", nullable: true),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Trigger = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IntervalDays = table.Column<int>(type: "integer", nullable: true),
                    UsageInterval = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    UsageUnit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    LeadDays = table.Column<int>(type: "integer", nullable: false),
                    Priority = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EstimatedMinutes = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    LastPerformedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    MeterAtLastPerformance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrentMeterReading = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    MeterReadAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    NextDueOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenancePlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaintenancePlans_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalSchema: "masterdata",
                        principalTable: "Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaintenancePlans_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaintenancePlans_Tools_ToolId",
                        column: x => x.ToolId,
                        principalSchema: "masterdata",
                        principalTable: "Tools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Skills",
                schema: "workforce",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    RequiresCertificate = table.Column<bool>(type: "boolean", nullable: false),
                    ValidityMonths = table.Column<int>(type: "integer", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Skills", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ToolUsage",
                schema: "maintenance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToolId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    UsageCountAfter = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    OrderNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    OrderOperationId = table.Column<Guid>(type: "uuid", nullable: true),
                    OperationNumber = table.Column<int>(type: "integer", nullable: true),
                    MachineId = table.Column<Guid>(type: "uuid", nullable: true),
                    OperatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RecordedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ToolUsage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ToolUsage_Tools_ToolId",
                        column: x => x.ToolId,
                        principalSchema: "masterdata",
                        principalTable: "Tools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MaintenancePlanSpareParts",
                schema: "maintenance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MaintenancePlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenancePlanSpareParts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaintenancePlanSpareParts_MaintenancePlans_MaintenancePlanId",
                        column: x => x.MaintenancePlanId,
                        principalSchema: "maintenance",
                        principalTable: "MaintenancePlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MaintenancePlanSpareParts_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalSchema: "masterdata",
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MaintenancePlanTasks",
                schema: "maintenance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MaintenancePlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    RequiresMeasurement = table.Column<bool>(type: "boolean", nullable: false),
                    Unit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    LowerLimit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    UpperLimit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenancePlanTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaintenancePlanTasks_MaintenancePlans_MaintenancePlanId",
                        column: x => x.MaintenancePlanId,
                        principalSchema: "maintenance",
                        principalTable: "MaintenancePlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkOrders",
                schema: "maintenance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ToolId = table.Column<Guid>(type: "uuid", nullable: true),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Priority = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: true),
                    MaintenancePlanId = table.Column<Guid>(type: "uuid", nullable: true),
                    AndonCallId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ReportedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReportedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    AssignedTechnician = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    AssignedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FailureStartedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    HoldReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    RestoredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Cause = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Remedy = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CompletionNotes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    CancelReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkOrders_AndonCalls_AndonCallId",
                        column: x => x.AndonCallId,
                        principalSchema: "automation",
                        principalTable: "AndonCalls",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrders_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalSchema: "masterdata",
                        principalTable: "Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrders_MaintenancePlans_MaintenancePlanId",
                        column: x => x.MaintenancePlanId,
                        principalSchema: "maintenance",
                        principalTable: "MaintenancePlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrders_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrders_Tools_ToolId",
                        column: x => x.ToolId,
                        principalSchema: "masterdata",
                        principalTable: "Tools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperatorQualifications",
                schema: "workforce",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OperatorId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillId = table.Column<Guid>(type: "uuid", nullable: false),
                    Level = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    QualifiedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidUntil = table.Column<DateOnly>(type: "date", nullable: true),
                    CertificateNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TrainingReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    WorkCenterId = table.Column<Guid>(type: "uuid", nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    GrantedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    GrantedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RevokedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    RevokedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RevokeReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperatorQualifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OperatorQualifications_Operators_OperatorId",
                        column: x => x.OperatorId,
                        principalSchema: "masterdata",
                        principalTable: "Operators",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperatorQualifications_Skills_SkillId",
                        column: x => x.SkillId,
                        principalSchema: "workforce",
                        principalTable: "Skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperatorQualifications_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalSchema: "organization",
                        principalTable: "WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CalibrationRecords",
                schema: "maintenance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ToolId = table.Column<Guid>(type: "uuid", nullable: true),
                    CalibratedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    PerformedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ExternalLaboratory = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CertificateNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ReferenceStandard = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    MaintenanceWorkOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    Result = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NextDueOn = table.Column<DateOnly>(type: "date", nullable: true),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RecordedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CalibrationRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CalibrationRecords_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalSchema: "masterdata",
                        principalTable: "Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CalibrationRecords_Tools_ToolId",
                        column: x => x.ToolId,
                        principalSchema: "masterdata",
                        principalTable: "Tools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CalibrationRecords_WorkOrders_MaintenanceWorkOrderId",
                        column: x => x.MaintenanceWorkOrderId,
                        principalSchema: "maintenance",
                        principalTable: "WorkOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkOrderLabor",
                schema: "maintenance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MaintenanceWorkOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Technician = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Minutes = table.Column<int>(type: "integer", nullable: false),
                    WorkedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrderLabor", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkOrderLabor_WorkOrders_MaintenanceWorkOrderId",
                        column: x => x.MaintenanceWorkOrderId,
                        principalSchema: "maintenance",
                        principalTable: "WorkOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkOrderSpareParts",
                schema: "maintenance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MaintenanceWorkOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlannedQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    UsedQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LastLotId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrderSpareParts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkOrderSpareParts_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalSchema: "masterdata",
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrderSpareParts_WorkOrders_MaintenanceWorkOrderId",
                        column: x => x.MaintenanceWorkOrderId,
                        principalSchema: "maintenance",
                        principalTable: "WorkOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkOrderTasks",
                schema: "maintenance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MaintenanceWorkOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    RequiresMeasurement = table.Column<bool>(type: "boolean", nullable: false),
                    Unit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    LowerLimit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    UpperLimit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    IsDone = table.Column<bool>(type: "boolean", nullable: false),
                    MeasuredValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    IsWithinLimits = table.Column<bool>(type: "boolean", nullable: true),
                    Remark = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    DoneAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DoneBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrderTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkOrderTasks_WorkOrders_MaintenanceWorkOrderId",
                        column: x => x.MaintenanceWorkOrderId,
                        principalSchema: "maintenance",
                        principalTable: "WorkOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CalibrationPoints",
                schema: "maintenance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CalibrationRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NominalValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Tolerance = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Unit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    AsFoundValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    AsLeftValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    IsAsFoundInTolerance = table.Column<bool>(type: "boolean", nullable: false),
                    IsAsLeftInTolerance = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CalibrationPoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CalibrationPoints_CalibrationRecords_CalibrationRecordId",
                        column: x => x.CalibrationRecordId,
                        principalSchema: "maintenance",
                        principalTable: "CalibrationRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tools_AssignedMachineId",
                schema: "masterdata",
                table: "Tools",
                column: "AssignedMachineId");

            migrationBuilder.CreateIndex(
                name: "IX_Tools_AssignedWorkCenterId",
                schema: "masterdata",
                table: "Tools",
                column: "AssignedWorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_Tools_TenantId_AssignedMachineId",
                schema: "masterdata",
                table: "Tools",
                columns: new[] { "TenantId", "AssignedMachineId" });

            migrationBuilder.CreateIndex(
                name: "IX_CalibrationPoints_CalibrationRecordId_Sequence",
                schema: "maintenance",
                table: "CalibrationPoints",
                columns: new[] { "CalibrationRecordId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CalibrationRecords_EquipmentId",
                schema: "maintenance",
                table: "CalibrationRecords",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_CalibrationRecords_MaintenanceWorkOrderId",
                schema: "maintenance",
                table: "CalibrationRecords",
                column: "MaintenanceWorkOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_CalibrationRecords_TenantId_EquipmentId_CalibratedOn",
                schema: "maintenance",
                table: "CalibrationRecords",
                columns: new[] { "TenantId", "EquipmentId", "CalibratedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_CalibrationRecords_TenantId_Number",
                schema: "maintenance",
                table: "CalibrationRecords",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_CalibrationRecords_TenantId_ToolId_CalibratedOn",
                schema: "maintenance",
                table: "CalibrationRecords",
                columns: new[] { "TenantId", "ToolId", "CalibratedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_CalibrationRecords_ToolId",
                schema: "maintenance",
                table: "CalibrationRecords",
                column: "ToolId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePlans_EquipmentId",
                schema: "maintenance",
                table: "MaintenancePlans",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePlans_PlantId",
                schema: "maintenance",
                table: "MaintenancePlans",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePlans_TenantId_Code",
                schema: "maintenance",
                table: "MaintenancePlans",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePlans_TenantId_EquipmentId",
                schema: "maintenance",
                table: "MaintenancePlans",
                columns: new[] { "TenantId", "EquipmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePlans_TenantId_IsActive_NextDueOn",
                schema: "maintenance",
                table: "MaintenancePlans",
                columns: new[] { "TenantId", "IsActive", "NextDueOn" });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePlans_TenantId_ToolId",
                schema: "maintenance",
                table: "MaintenancePlans",
                columns: new[] { "TenantId", "ToolId" });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePlans_ToolId",
                schema: "maintenance",
                table: "MaintenancePlans",
                column: "ToolId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePlanSpareParts_MaintenancePlanId_MaterialId",
                schema: "maintenance",
                table: "MaintenancePlanSpareParts",
                columns: new[] { "MaintenancePlanId", "MaterialId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePlanSpareParts_MaterialId",
                schema: "maintenance",
                table: "MaintenancePlanSpareParts",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePlanTasks_MaintenancePlanId_Sequence",
                schema: "maintenance",
                table: "MaintenancePlanTasks",
                columns: new[] { "MaintenancePlanId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OperatorQualifications_OperatorId",
                schema: "workforce",
                table: "OperatorQualifications",
                column: "OperatorId");

            migrationBuilder.CreateIndex(
                name: "IX_OperatorQualifications_SkillId",
                schema: "workforce",
                table: "OperatorQualifications",
                column: "SkillId");

            migrationBuilder.CreateIndex(
                name: "IX_OperatorQualifications_TenantId_OperatorId_SkillId_WorkCent~",
                schema: "workforce",
                table: "OperatorQualifications",
                columns: new[] { "TenantId", "OperatorId", "SkillId", "WorkCenterId" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_OperatorQualifications_TenantId_SkillId_ValidUntil",
                schema: "workforce",
                table: "OperatorQualifications",
                columns: new[] { "TenantId", "SkillId", "ValidUntil" });

            migrationBuilder.CreateIndex(
                name: "IX_OperatorQualifications_WorkCenterId",
                schema: "workforce",
                table: "OperatorQualifications",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_Skills_TenantId_Code",
                schema: "workforce",
                table: "Skills",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_ToolUsage_ProductionOrderId",
                schema: "maintenance",
                table: "ToolUsage",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ToolUsage_TenantId_RecordedAtUtc",
                schema: "maintenance",
                table: "ToolUsage",
                columns: new[] { "TenantId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ToolUsage_TenantId_ToolId_RecordedAtUtc",
                schema: "maintenance",
                table: "ToolUsage",
                columns: new[] { "TenantId", "ToolId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ToolUsage_ToolId",
                schema: "maintenance",
                table: "ToolUsage",
                column: "ToolId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderLabor_MaintenanceWorkOrderId",
                schema: "maintenance",
                table: "WorkOrderLabor",
                column: "MaintenanceWorkOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderLabor_Technician_WorkedOn",
                schema: "maintenance",
                table: "WorkOrderLabor",
                columns: new[] { "Technician", "WorkedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_AndonCallId",
                schema: "maintenance",
                table: "WorkOrders",
                column: "AndonCallId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_EquipmentId",
                schema: "maintenance",
                table: "WorkOrders",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_MaintenancePlanId",
                schema: "maintenance",
                table: "WorkOrders",
                column: "MaintenancePlanId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_PlantId",
                schema: "maintenance",
                table: "WorkOrders",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_TenantId_AssignedTechnician",
                schema: "maintenance",
                table: "WorkOrders",
                columns: new[] { "TenantId", "AssignedTechnician" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_TenantId_EquipmentId_Type",
                schema: "maintenance",
                table: "WorkOrders",
                columns: new[] { "TenantId", "EquipmentId", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_TenantId_MaintenancePlanId",
                schema: "maintenance",
                table: "WorkOrders",
                columns: new[] { "TenantId", "MaintenancePlanId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_TenantId_Number",
                schema: "maintenance",
                table: "WorkOrders",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_TenantId_Status_DueOn",
                schema: "maintenance",
                table: "WorkOrders",
                columns: new[] { "TenantId", "Status", "DueOn" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_TenantId_ToolId",
                schema: "maintenance",
                table: "WorkOrders",
                columns: new[] { "TenantId", "ToolId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_ToolId",
                schema: "maintenance",
                table: "WorkOrders",
                column: "ToolId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderSpareParts_MaintenanceWorkOrderId_MaterialId",
                schema: "maintenance",
                table: "WorkOrderSpareParts",
                columns: new[] { "MaintenanceWorkOrderId", "MaterialId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderSpareParts_MaterialId",
                schema: "maintenance",
                table: "WorkOrderSpareParts",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderTasks_MaintenanceWorkOrderId_Sequence",
                schema: "maintenance",
                table: "WorkOrderTasks",
                columns: new[] { "MaintenanceWorkOrderId", "Sequence" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Tools_Machines_AssignedMachineId",
                schema: "masterdata",
                table: "Tools",
                column: "AssignedMachineId",
                principalSchema: "organization",
                principalTable: "Machines",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Tools_WorkCenters_AssignedWorkCenterId",
                schema: "masterdata",
                table: "Tools",
                column: "AssignedWorkCenterId",
                principalSchema: "organization",
                principalTable: "WorkCenters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tools_Machines_AssignedMachineId",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropForeignKey(
                name: "FK_Tools_WorkCenters_AssignedWorkCenterId",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropTable(
                name: "CalibrationPoints",
                schema: "maintenance");

            migrationBuilder.DropTable(
                name: "MaintenancePlanSpareParts",
                schema: "maintenance");

            migrationBuilder.DropTable(
                name: "MaintenancePlanTasks",
                schema: "maintenance");

            migrationBuilder.DropTable(
                name: "OperatorQualifications",
                schema: "workforce");

            migrationBuilder.DropTable(
                name: "ToolUsage",
                schema: "maintenance");

            migrationBuilder.DropTable(
                name: "WorkOrderLabor",
                schema: "maintenance");

            migrationBuilder.DropTable(
                name: "WorkOrderSpareParts",
                schema: "maintenance");

            migrationBuilder.DropTable(
                name: "WorkOrderTasks",
                schema: "maintenance");

            migrationBuilder.DropTable(
                name: "CalibrationRecords",
                schema: "maintenance");

            migrationBuilder.DropTable(
                name: "Skills",
                schema: "workforce");

            migrationBuilder.DropTable(
                name: "WorkOrders",
                schema: "maintenance");

            migrationBuilder.DropTable(
                name: "MaintenancePlans",
                schema: "maintenance");

            migrationBuilder.DropIndex(
                name: "IX_Tools_AssignedMachineId",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropIndex(
                name: "IX_Tools_AssignedWorkCenterId",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropIndex(
                name: "IX_Tools_TenantId_AssignedMachineId",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "AssignedAtUtc",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "AssignedMachineId",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "AssignedWorkCenterId",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "CalibrationIntervalDays",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "IsTorqueTool",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "LastCalibratedOn",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "LastCalibrationFailed",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "LastUsedAtUtc",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "LifeLimit",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "LifeUnit",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "LifeWarningPercent",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "RegrindCount",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "TorqueMaximumNewtonMetres",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "TorqueMinimumNewtonMetres",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "TotalUsageCount",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "UsageCount",
                schema: "masterdata",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "CalibrationDueOn",
                schema: "masterdata",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "CalibrationIntervalDays",
                schema: "masterdata",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "DecommissionedOn",
                schema: "masterdata",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "LastCalibratedOn",
                schema: "masterdata",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "LastCalibrationResult",
                schema: "masterdata",
                table: "Equipment");
        }
    }
}
