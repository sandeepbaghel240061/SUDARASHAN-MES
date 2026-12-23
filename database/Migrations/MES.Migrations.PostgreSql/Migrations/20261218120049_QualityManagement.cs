using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class QualityManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "quality");

            migrationBuilder.CreateTable(
                name: "CorrectiveActions",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Source = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Owner = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    OpenedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OpenedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    TeamMembers = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ProblemStatement = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ContainmentSummary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    RootCauseSummary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    PreventRecurrence = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    EffectivenessEvidence = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    VerifiedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    VerifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CancelReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_CorrectiveActions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CorrectiveActions_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DefectCodes",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DefaultSeverity = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_DefectCodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InspectionPlans",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PlanVersion = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    InspectionType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: true),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    LastEditedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ReleasedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ReleasedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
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
                    table.PrimaryKey("PK_InspectionPlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InspectionPlans_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalSchema: "masterdata",
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InspectionPlans_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InspectionPlans_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalSchema: "masterdata",
                        principalTable: "Suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Measurements",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: true),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: true),
                    InspectionLotId = table.Column<Guid>(type: "uuid", nullable: true),
                    InspectionResultId = table.Column<Guid>(type: "uuid", nullable: true),
                    InspectionCharacteristicId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    OrderOperationId = table.Column<Guid>(type: "uuid", nullable: true),
                    QualityCheckpointId = table.Column<Guid>(type: "uuid", nullable: true),
                    MachineId = table.Column<Guid>(type: "uuid", nullable: true),
                    CharacteristicName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    LowerLimit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    UpperLimit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    SampleNumber = table.Column<int>(type: "integer", nullable: false),
                    Value = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    IsConforming = table.Column<bool>(type: "boolean", nullable: false),
                    SerialNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    DefectCodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    Comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsValid = table.Column<bool>(type: "boolean", nullable: false),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RecordedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Measurements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SamplingPlans",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    FixedSampleSize = table.Column<int>(type: "integer", nullable: true),
                    SamplePercent = table.Column<decimal>(type: "numeric(7,3)", precision: 7, scale: 3, nullable: true),
                    AcceptanceNumber = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_SamplingPlans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CapaActions",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CorrectiveActionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Responsible = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Result = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CompletedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CapaActions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CapaActions_CorrectiveActions_CorrectiveActionId",
                        column: x => x.CorrectiveActionId,
                        principalSchema: "quality",
                        principalTable: "CorrectiveActions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RootCauses",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CorrectiveActionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    WhyChain = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsConfirmed = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RootCauses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RootCauses_CorrectiveActions_CorrectiveActionId",
                        column: x => x.CorrectiveActionId,
                        principalSchema: "quality",
                        principalTable: "CorrectiveActions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InspectionLots",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    InspectionType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: true),
                    MaterialLotId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: true),
                    LotQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    UomId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    InspectionPlanId = table.Column<Guid>(type: "uuid", nullable: true),
                    PlanCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    PlanVersion = table.Column<int>(type: "integer", nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedByName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Verdict = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Decision = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    DecisionReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    DecidedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    DecidedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    NonconformanceId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_InspectionLots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InspectionLots_InspectionPlans_InspectionPlanId",
                        column: x => x.InspectionPlanId,
                        principalSchema: "quality",
                        principalTable: "InspectionPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InspectionLots_Lots_MaterialLotId",
                        column: x => x.MaterialLotId,
                        principalSchema: "material",
                        principalTable: "Lots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InspectionLots_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalSchema: "masterdata",
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InspectionLots_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InspectionLots_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalSchema: "production",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InspectionLots_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalSchema: "masterdata",
                        principalTable: "Suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InspectionLots_UnitsOfMeasure_UomId",
                        column: x => x.UomId,
                        principalSchema: "masterdata",
                        principalTable: "UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InspectionCharacteristics",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InspectionPlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NominalValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    LowerLimit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    UpperLimit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    UomId = table.Column<Guid>(type: "uuid", nullable: true),
                    SamplingPlanId = table.Column<Guid>(type: "uuid", nullable: true),
                    Severity = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsMandatory = table.Column<bool>(type: "boolean", nullable: false),
                    IsSpcRelevant = table.Column<bool>(type: "boolean", nullable: false),
                    InspectionMethod = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Instructions = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InspectionCharacteristics", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InspectionCharacteristics_InspectionPlans_InspectionPlanId",
                        column: x => x.InspectionPlanId,
                        principalSchema: "quality",
                        principalTable: "InspectionPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InspectionCharacteristics_SamplingPlans_SamplingPlanId",
                        column: x => x.SamplingPlanId,
                        principalSchema: "quality",
                        principalTable: "SamplingPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InspectionCharacteristics_UnitsOfMeasure_UomId",
                        column: x => x.UomId,
                        principalSchema: "masterdata",
                        principalTable: "UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SamplingPlanRows",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SamplingPlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromLotSize = table.Column<int>(type: "integer", nullable: false),
                    ToLotSize = table.Column<int>(type: "integer", nullable: true),
                    SampleSize = table.Column<int>(type: "integer", nullable: false),
                    AcceptanceNumber = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SamplingPlanRows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SamplingPlanRows_SamplingPlans_SamplingPlanId",
                        column: x => x.SamplingPlanId,
                        principalSchema: "quality",
                        principalTable: "SamplingPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InspectionResults",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InspectionLotId = table.Column<Guid>(type: "uuid", nullable: false),
                    InspectionCharacteristicId = table.Column<Guid>(type: "uuid", nullable: true),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NominalValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    LowerLimit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    UpperLimit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    UomId = table.Column<Guid>(type: "uuid", nullable: true),
                    Severity = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsMandatory = table.Column<bool>(type: "boolean", nullable: false),
                    IsSpcRelevant = table.Column<bool>(type: "boolean", nullable: false),
                    InspectionMethod = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Instructions = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    SampleSize = table.Column<int>(type: "integer", nullable: false),
                    AcceptanceNumber = table.Column<int>(type: "integer", nullable: false),
                    InspectedCount = table.Column<int>(type: "integer", nullable: false),
                    DefectiveCount = table.Column<int>(type: "integer", nullable: false),
                    MeanValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    MinimumValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    MaximumValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    Verdict = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    DefectCodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    RecordedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResetCount = table.Column<int>(type: "integer", nullable: false),
                    LastResetReason = table.Column<string>(type: "character varying(800)", maxLength: 800, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InspectionResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InspectionResults_DefectCodes_DefectCodeId",
                        column: x => x.DefectCodeId,
                        principalSchema: "quality",
                        principalTable: "DefectCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InspectionResults_InspectionLots_InspectionLotId",
                        column: x => x.InspectionLotId,
                        principalSchema: "quality",
                        principalTable: "InspectionLots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InspectionResults_UnitsOfMeasure_UomId",
                        column: x => x.UomId,
                        principalSchema: "masterdata",
                        principalTable: "UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Nonconformances",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Severity = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DefectCodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: true),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: true),
                    MaterialLotId = table.Column<Guid>(type: "uuid", nullable: true),
                    SerialUnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    OrderOperationId = table.Column<Guid>(type: "uuid", nullable: true),
                    InspectionLotId = table.Column<Guid>(type: "uuid", nullable: true),
                    QualityCheckpointId = table.Column<Guid>(type: "uuid", nullable: true),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    AffectedQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    ContainmentAction = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ReportedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReportedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Disposition = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    DispositionReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    DispositionedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    DispositionedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosingComment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ClosedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CorrectiveActionId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_Nonconformances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Nonconformances_CorrectiveActions_CorrectiveActionId",
                        column: x => x.CorrectiveActionId,
                        principalSchema: "quality",
                        principalTable: "CorrectiveActions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Nonconformances_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "masterdata",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Nonconformances_DefectCodes_DefectCodeId",
                        column: x => x.DefectCodeId,
                        principalSchema: "quality",
                        principalTable: "DefectCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Nonconformances_InspectionLots_InspectionLotId",
                        column: x => x.InspectionLotId,
                        principalSchema: "quality",
                        principalTable: "InspectionLots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Nonconformances_Lots_MaterialLotId",
                        column: x => x.MaterialLotId,
                        principalSchema: "material",
                        principalTable: "Lots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Nonconformances_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalSchema: "masterdata",
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Nonconformances_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Nonconformances_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalSchema: "production",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Nonconformances_SerialNumbers_SerialUnitId",
                        column: x => x.SerialUnitId,
                        principalSchema: "material",
                        principalTable: "SerialNumbers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Nonconformances_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalSchema: "masterdata",
                        principalTable: "Suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CapaActions_CorrectiveActionId",
                schema: "quality",
                table: "CapaActions",
                column: "CorrectiveActionId");

            migrationBuilder.CreateIndex(
                name: "IX_CorrectiveActions_PlantId",
                schema: "quality",
                table: "CorrectiveActions",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_CorrectiveActions_TenantId_Number",
                schema: "quality",
                table: "CorrectiveActions",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_CorrectiveActions_TenantId_Status_DueDate",
                schema: "quality",
                table: "CorrectiveActions",
                columns: new[] { "TenantId", "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_DefectCodes_TenantId_Code",
                schema: "quality",
                table: "DefectCodes",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionCharacteristics_InspectionPlanId_Sequence",
                schema: "quality",
                table: "InspectionCharacteristics",
                columns: new[] { "InspectionPlanId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InspectionCharacteristics_SamplingPlanId",
                schema: "quality",
                table: "InspectionCharacteristics",
                column: "SamplingPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionCharacteristics_UomId",
                schema: "quality",
                table: "InspectionCharacteristics",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionLots_InspectionPlanId",
                schema: "quality",
                table: "InspectionLots",
                column: "InspectionPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionLots_MaterialId",
                schema: "quality",
                table: "InspectionLots",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionLots_MaterialLotId",
                schema: "quality",
                table: "InspectionLots",
                column: "MaterialLotId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionLots_PlantId",
                schema: "quality",
                table: "InspectionLots",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionLots_ProductionOrderId",
                schema: "quality",
                table: "InspectionLots",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionLots_SupplierId",
                schema: "quality",
                table: "InspectionLots",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionLots_TenantId_Number",
                schema: "quality",
                table: "InspectionLots",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionLots_TenantId_Status_InspectionType",
                schema: "quality",
                table: "InspectionLots",
                columns: new[] { "TenantId", "Status", "InspectionType" });

            migrationBuilder.CreateIndex(
                name: "IX_InspectionLots_TenantId_SupplierId_CreatedOnUtc",
                schema: "quality",
                table: "InspectionLots",
                columns: new[] { "TenantId", "SupplierId", "CreatedOnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InspectionLots_UomId",
                schema: "quality",
                table: "InspectionLots",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionPlans_MaterialId",
                schema: "quality",
                table: "InspectionPlans",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionPlans_PlantId",
                schema: "quality",
                table: "InspectionPlans",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionPlans_SupplierId",
                schema: "quality",
                table: "InspectionPlans",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionPlans_TenantId_Code_PlanVersion",
                schema: "quality",
                table: "InspectionPlans",
                columns: new[] { "TenantId", "Code", "PlanVersion" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionPlans_TenantId_MaterialId_InspectionType_Status",
                schema: "quality",
                table: "InspectionPlans",
                columns: new[] { "TenantId", "MaterialId", "InspectionType", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_InspectionResults_DefectCodeId",
                schema: "quality",
                table: "InspectionResults",
                column: "DefectCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionResults_InspectionCharacteristicId",
                schema: "quality",
                table: "InspectionResults",
                column: "InspectionCharacteristicId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionResults_InspectionLotId_Sequence",
                schema: "quality",
                table: "InspectionResults",
                columns: new[] { "InspectionLotId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InspectionResults_UomId",
                schema: "quality",
                table: "InspectionResults",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_Measurements_InspectionCharacteristicId_RecordedAtUtc",
                schema: "quality",
                table: "Measurements",
                columns: new[] { "InspectionCharacteristicId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Measurements_InspectionResultId",
                schema: "quality",
                table: "Measurements",
                column: "InspectionResultId");

            migrationBuilder.CreateIndex(
                name: "IX_Measurements_OrderOperationId_QualityCheckpointId",
                schema: "quality",
                table: "Measurements",
                columns: new[] { "OrderOperationId", "QualityCheckpointId" });

            migrationBuilder.CreateIndex(
                name: "IX_Measurements_QualityCheckpointId_RecordedAtUtc",
                schema: "quality",
                table: "Measurements",
                columns: new[] { "QualityCheckpointId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Measurements_TenantId_RecordedAtUtc",
                schema: "quality",
                table: "Measurements",
                columns: new[] { "TenantId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Nonconformances_CorrectiveActionId",
                schema: "quality",
                table: "Nonconformances",
                column: "CorrectiveActionId");

            migrationBuilder.CreateIndex(
                name: "IX_Nonconformances_CustomerId",
                schema: "quality",
                table: "Nonconformances",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Nonconformances_DefectCodeId",
                schema: "quality",
                table: "Nonconformances",
                column: "DefectCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_Nonconformances_InspectionLotId",
                schema: "quality",
                table: "Nonconformances",
                column: "InspectionLotId");

            migrationBuilder.CreateIndex(
                name: "IX_Nonconformances_MaterialId",
                schema: "quality",
                table: "Nonconformances",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_Nonconformances_MaterialLotId",
                schema: "quality",
                table: "Nonconformances",
                column: "MaterialLotId");

            migrationBuilder.CreateIndex(
                name: "IX_Nonconformances_PlantId",
                schema: "quality",
                table: "Nonconformances",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_Nonconformances_ProductionOrderId",
                schema: "quality",
                table: "Nonconformances",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Nonconformances_SerialUnitId",
                schema: "quality",
                table: "Nonconformances",
                column: "SerialUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_Nonconformances_SupplierId",
                schema: "quality",
                table: "Nonconformances",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_Nonconformances_TenantId_Number",
                schema: "quality",
                table: "Nonconformances",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Nonconformances_TenantId_Status_Severity",
                schema: "quality",
                table: "Nonconformances",
                columns: new[] { "TenantId", "Status", "Severity" });

            migrationBuilder.CreateIndex(
                name: "IX_Nonconformances_TenantId_SupplierId_ReportedAtUtc",
                schema: "quality",
                table: "Nonconformances",
                columns: new[] { "TenantId", "SupplierId", "ReportedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_RootCauses_CorrectiveActionId",
                schema: "quality",
                table: "RootCauses",
                column: "CorrectiveActionId");

            migrationBuilder.CreateIndex(
                name: "IX_SamplingPlanRows_SamplingPlanId_FromLotSize",
                schema: "quality",
                table: "SamplingPlanRows",
                columns: new[] { "SamplingPlanId", "FromLotSize" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SamplingPlans_TenantId_Code",
                schema: "quality",
                table: "SamplingPlans",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CapaActions",
                schema: "quality");

            migrationBuilder.DropTable(
                name: "InspectionCharacteristics",
                schema: "quality");

            migrationBuilder.DropTable(
                name: "InspectionResults",
                schema: "quality");

            migrationBuilder.DropTable(
                name: "Measurements",
                schema: "quality");

            migrationBuilder.DropTable(
                name: "Nonconformances",
                schema: "quality");

            migrationBuilder.DropTable(
                name: "RootCauses",
                schema: "quality");

            migrationBuilder.DropTable(
                name: "SamplingPlanRows",
                schema: "quality");

            migrationBuilder.DropTable(
                name: "DefectCodes",
                schema: "quality");

            migrationBuilder.DropTable(
                name: "InspectionLots",
                schema: "quality");

            migrationBuilder.DropTable(
                name: "CorrectiveActions",
                schema: "quality");

            migrationBuilder.DropTable(
                name: "SamplingPlans",
                schema: "quality");

            migrationBuilder.DropTable(
                name: "InspectionPlans",
                schema: "quality");
        }
    }
}
