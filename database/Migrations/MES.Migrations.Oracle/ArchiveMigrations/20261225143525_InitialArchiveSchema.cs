using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.Oracle.ArchiveMigrations
{
    /// <inheritdoc />
    public partial class InitialArchiveSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "archive_ActionExecutions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EdgeGatewayId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ActionGroupId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    GroupCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ActionCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Trigger = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    Attempts = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    SnapshotJson = table.Column<string>(type: "NCLOB", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    Error = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Result = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archive_ActionExecutions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "archive_CustomRows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CustomTableId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TableCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    DataJson = table.Column<string>(type: "NCLOB", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archive_CustomRows", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "archive_IntegrationMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ConnectionCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Direction = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    EntityType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    EventType = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    BusinessKey = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    IdempotencyKey = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Payload = table.Column<string>(type: "NCLOB", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    AttemptCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ReceivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ResponseStatusCode = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    ResultReference = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archive_IntegrationMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "archive_InventoryMovements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SerialUnitId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    FromLocationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ToLocationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    UomId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OrderComponentId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OperationNumber = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    Reason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Reference = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    PostedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    PostedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archive_InventoryMovements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "archive_MachineAlarms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    AlarmRuleId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Message = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Severity = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    TriggerValue = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    RaisedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ClearedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    AcknowledgedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    AcknowledgedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    AndonCallId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archive_MachineAlarms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "archive_MachineEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Kind = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    Message = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archive_MachineEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "archive_ProcessSteps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProcessInstanceId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    InstanceNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProcessCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    NodeId = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    NodeName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ActivityType = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Outcome = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    OutcomeName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Message = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    Attempt = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    FinishedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    Actor = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archive_ProcessSteps", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "archive_ProductionOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    ProductCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProductName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    PlantCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    GoodQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    ScrapQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    ExternalReference = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    BatchNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Priority = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    DueDate = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ActualStart = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ActualEnd = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    FinishedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    SnapshotJson = table.Column<string>(type: "NCLOB", nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archive_ProductionOrders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "archive_QualityMeasurements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Source = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    InspectionLotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    InspectionResultId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    InspectionCharacteristicId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OrderOperationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    QualityCheckpointId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    CharacteristicName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    LowerLimit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    UpperLimit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    SampleNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Value = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    IsConforming = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    SerialNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    DefectCodeId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Comment = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    IsValid = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    RecordedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archive_QualityMeasurements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "archive_ReasonUsages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ReasonCodeId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Category = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    ParentCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Context = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    RecordedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Comment = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    Minutes = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MaterialLotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OrderOperationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MaintenanceWorkOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    NonconformanceId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SourceType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    SourceId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archive_ReasonUsages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "archive_RuleEvaluations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BusinessRuleId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RuleCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    RuleRevision = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    TriggerPoint = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Action = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    EntityType = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    EntityReference = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Message = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    FactsJson = table.Column<string>(type: "NCLOB", maxLength: 8000, nullable: true),
                    Result = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    EvaluatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    Actor = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archive_RuleEvaluations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "archive_StateHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    State = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    StartUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    EndUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archive_StateHistory", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "archive_TagHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TagId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Value = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    NumericValue = table.Column<decimal>(type: "DECIMAL(28,8)", precision: 28, scale: 8, nullable: true),
                    Quality = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    TimestampUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archive_TagHistory", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "archive_ToolUsage",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ToolId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    UsageCountAfter = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OrderNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    OrderOperationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OperationNumber = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OperatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    RecordedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archive_ToolUsage", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_archive_ActionExecutions_TenantId_ActionGroupId_CreatedAtUtc",
                table: "archive_ActionExecutions",
                columns: new[] { "TenantId", "ActionGroupId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_ActionExecutions_TenantId_CreatedAtUtc",
                table: "archive_ActionExecutions",
                columns: new[] { "TenantId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_CustomRows_TenantId_TableCode_CreatedAtUtc",
                table: "archive_CustomRows",
                columns: new[] { "TenantId", "TableCode", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_IntegrationMessages_TenantId_BusinessKey_ReceivedAtUtc",
                table: "archive_IntegrationMessages",
                columns: new[] { "TenantId", "BusinessKey", "ReceivedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_IntegrationMessages_TenantId_ConnectionId_ReceivedAtUtc",
                table: "archive_IntegrationMessages",
                columns: new[] { "TenantId", "ConnectionId", "ReceivedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_InventoryMovements_LotId",
                table: "archive_InventoryMovements",
                column: "LotId");

            migrationBuilder.CreateIndex(
                name: "IX_archive_InventoryMovements_MaterialId_PostedAtUtc",
                table: "archive_InventoryMovements",
                columns: new[] { "MaterialId", "PostedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_InventoryMovements_ProductionOrderId",
                table: "archive_InventoryMovements",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_archive_InventoryMovements_TenantId_PostedAtUtc",
                table: "archive_InventoryMovements",
                columns: new[] { "TenantId", "PostedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_MachineAlarms_MachineId_RaisedAtUtc",
                table: "archive_MachineAlarms",
                columns: new[] { "MachineId", "RaisedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_MachineEvents_MachineId_OccurredAtUtc",
                table: "archive_MachineEvents",
                columns: new[] { "MachineId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_ProcessSteps_TenantId_ProcessCode_FinishedAtUtc",
                table: "archive_ProcessSteps",
                columns: new[] { "TenantId", "ProcessCode", "FinishedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_ProcessSteps_TenantId_ProcessInstanceId_Sequence",
                table: "archive_ProcessSteps",
                columns: new[] { "TenantId", "ProcessInstanceId", "Sequence" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_ProductionOrders_TenantId_ExternalReference",
                table: "archive_ProductionOrders",
                columns: new[] { "TenantId", "ExternalReference" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_ProductionOrders_TenantId_FinishedAtUtc",
                table: "archive_ProductionOrders",
                columns: new[] { "TenantId", "FinishedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_ProductionOrders_TenantId_Number",
                table: "archive_ProductionOrders",
                columns: new[] { "TenantId", "Number" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_QualityMeasurements_InspectionCharacteristicId_RecordedAtUtc",
                table: "archive_QualityMeasurements",
                columns: new[] { "InspectionCharacteristicId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_QualityMeasurements_InspectionLotId",
                table: "archive_QualityMeasurements",
                column: "InspectionLotId");

            migrationBuilder.CreateIndex(
                name: "IX_archive_QualityMeasurements_OrderOperationId",
                table: "archive_QualityMeasurements",
                column: "OrderOperationId");

            migrationBuilder.CreateIndex(
                name: "IX_archive_QualityMeasurements_QualityCheckpointId_RecordedAtUtc",
                table: "archive_QualityMeasurements",
                columns: new[] { "QualityCheckpointId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_QualityMeasurements_TenantId_RecordedAtUtc",
                table: "archive_QualityMeasurements",
                columns: new[] { "TenantId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_ReasonUsages_Category_OccurredAtUtc",
                table: "archive_ReasonUsages",
                columns: new[] { "Category", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_ReasonUsages_MachineId",
                table: "archive_ReasonUsages",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_archive_ReasonUsages_TenantId_OccurredAtUtc",
                table: "archive_ReasonUsages",
                columns: new[] { "TenantId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_RuleEvaluations_TenantId_EvaluatedAtUtc",
                table: "archive_RuleEvaluations",
                columns: new[] { "TenantId", "EvaluatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_RuleEvaluations_TenantId_RuleCode_EvaluatedAtUtc",
                table: "archive_RuleEvaluations",
                columns: new[] { "TenantId", "RuleCode", "EvaluatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_StateHistory_MachineId_StartUtc",
                table: "archive_StateHistory",
                columns: new[] { "MachineId", "StartUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_TagHistory_TagId_TimestampUtc",
                table: "archive_TagHistory",
                columns: new[] { "TagId", "TimestampUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_TagHistory_TenantId_TimestampUtc",
                table: "archive_TagHistory",
                columns: new[] { "TenantId", "TimestampUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_archive_ToolUsage_ProductionOrderId",
                table: "archive_ToolUsage",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_archive_ToolUsage_TenantId_ToolId_RecordedAtUtc",
                table: "archive_ToolUsage",
                columns: new[] { "TenantId", "ToolId", "RecordedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "archive_ActionExecutions");

            migrationBuilder.DropTable(
                name: "archive_CustomRows");

            migrationBuilder.DropTable(
                name: "archive_IntegrationMessages");

            migrationBuilder.DropTable(
                name: "archive_InventoryMovements");

            migrationBuilder.DropTable(
                name: "archive_MachineAlarms");

            migrationBuilder.DropTable(
                name: "archive_MachineEvents");

            migrationBuilder.DropTable(
                name: "archive_ProcessSteps");

            migrationBuilder.DropTable(
                name: "archive_ProductionOrders");

            migrationBuilder.DropTable(
                name: "archive_QualityMeasurements");

            migrationBuilder.DropTable(
                name: "archive_ReasonUsages");

            migrationBuilder.DropTable(
                name: "archive_RuleEvaluations");

            migrationBuilder.DropTable(
                name: "archive_StateHistory");

            migrationBuilder.DropTable(
                name: "archive_TagHistory");

            migrationBuilder.DropTable(
                name: "archive_ToolUsage");
        }
    }
}
