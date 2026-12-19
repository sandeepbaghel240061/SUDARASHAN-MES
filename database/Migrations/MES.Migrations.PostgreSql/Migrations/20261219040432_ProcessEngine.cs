using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class ProcessEngine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "processengine");

            migrationBuilder.CreateTable(
                name: "BusinessRules",
                schema: "processengine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    TriggerPoint = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ConditionExpression = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ActionTarget = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Severity = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RevisionNumber = table.Column<int>(type: "integer", nullable: false),
                    LastEditedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ActivatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ActivatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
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
                    table.PrimaryKey("PK_BusinessRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BusinessRules_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProcessDefinitions",
                schema: "processengine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    IsTemplate = table.Column<bool>(type: "boolean", nullable: false),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActiveVersionNumber = table.Column<int>(type: "integer", nullable: true),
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
                    table.PrimaryKey("PK_ProcessDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProcessDefinitions_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RuleEvaluations",
                schema: "processengine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    BusinessRuleId = table.Column<Guid>(type: "uuid", nullable: false),
                    RuleCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RuleRevision = table.Column<int>(type: "integer", nullable: false),
                    TriggerPoint = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EntityType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    EntityReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    FactsJson = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Result = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    EvaluatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Actor = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleEvaluations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProcessDefinitionVersions",
                schema: "processengine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProcessDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    GraphJson = table.Column<string>(type: "text", nullable: false),
                    ChangeNote = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    LastEditedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ReleasedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ReleasedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReleaseNote = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    RetiredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessDefinitionVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProcessDefinitionVersions_ProcessDefinitions_ProcessDefinit~",
                        column: x => x.ProcessDefinitionId,
                        principalSchema: "processengine",
                        principalTable: "ProcessDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProcessTriggers",
                schema: "processengine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProcessDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IntervalMinutes = table.Column<int>(type: "integer", nullable: true),
                    DailyAtUtc = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    EventName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ConditionExpression = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    InputJson = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    NextRunAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastRunAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastResult = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_ProcessTriggers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProcessTriggers_ProcessDefinitions_ProcessDefinitionId",
                        column: x => x.ProcessDefinitionId,
                        principalSchema: "processengine",
                        principalTable: "ProcessDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProcessInstances",
                schema: "processengine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProcessDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProcessCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProcessName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ProcessDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    BusinessKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ParentInstanceId = table.Column<Guid>(type: "uuid", nullable: true),
                    ParentTaskId = table.Column<Guid>(type: "uuid", nullable: true),
                    TriggerId = table.Column<Guid>(type: "uuid", nullable: true),
                    VariablesJson = table.Column<string>(type: "text", nullable: false),
                    StateJson = table.Column<string>(type: "text", nullable: false),
                    StartedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastActivityAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FinishedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ErrorMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    FailedNodeId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    StepCount = table.Column<int>(type: "integer", nullable: false),
                    CancelledBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    CancelReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessInstances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProcessInstances_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcessInstances_ProcessDefinitionVersions_ProcessDefinitio~",
                        column: x => x.ProcessDefinitionVersionId,
                        principalSchema: "processengine",
                        principalTable: "ProcessDefinitionVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcessInstances_ProcessDefinitions_ProcessDefinitionId",
                        column: x => x.ProcessDefinitionId,
                        principalSchema: "processengine",
                        principalTable: "ProcessDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProcessStepRecords",
                schema: "processengine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProcessInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    NodeId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NodeName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ActivityType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Outcome = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    OutcomeName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    VariablesJson = table.Column<string>(type: "text", nullable: true),
                    Attempt = table.Column<int>(type: "integer", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FinishedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Actor = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessStepRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProcessStepRecords_ProcessInstances_ProcessInstanceId",
                        column: x => x.ProcessInstanceId,
                        principalSchema: "processengine",
                        principalTable: "ProcessInstances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProcessTasks",
                schema: "processengine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProcessInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    InstanceNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NodeId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TokenId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Kind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Instructions = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    AssignedRole = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    InputVariable = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    InputPattern = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DueAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EscalateAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EscalationRole = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    EscalatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EventName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CorrelationKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ChildInstanceId = table.Column<Guid>(type: "uuid", nullable: true),
                    InstanceStartedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    StarterMayNotComplete = table.Column<bool>(type: "boolean", nullable: false),
                    Outcome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ResultValue = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Comment = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CompletedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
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
                    table.PrimaryKey("PK_ProcessTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProcessTasks_ProcessInstances_ProcessInstanceId",
                        column: x => x.ProcessInstanceId,
                        principalSchema: "processengine",
                        principalTable: "ProcessInstances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BusinessRules_PlantId",
                schema: "processengine",
                table: "BusinessRules",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessRules_TenantId_Code",
                schema: "processengine",
                table: "BusinessRules",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessRules_TenantId_TriggerPoint_Status_Priority",
                schema: "processengine",
                table: "BusinessRules",
                columns: new[] { "TenantId", "TriggerPoint", "Status", "Priority" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessDefinitions_PlantId",
                schema: "processengine",
                table: "ProcessDefinitions",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessDefinitions_TenantId_Code",
                schema: "processengine",
                table: "ProcessDefinitions",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessDefinitions_TenantId_IsTemplate",
                schema: "processengine",
                table: "ProcessDefinitions",
                columns: new[] { "TenantId", "IsTemplate" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessDefinitionVersions_ProcessDefinitionId_VersionNumber",
                schema: "processengine",
                table: "ProcessDefinitionVersions",
                columns: new[] { "ProcessDefinitionId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcessInstances_ParentInstanceId",
                schema: "processengine",
                table: "ProcessInstances",
                column: "ParentInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessInstances_PlantId",
                schema: "processengine",
                table: "ProcessInstances",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessInstances_ProcessDefinitionId",
                schema: "processengine",
                table: "ProcessInstances",
                column: "ProcessDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessInstances_ProcessDefinitionVersionId",
                schema: "processengine",
                table: "ProcessInstances",
                column: "ProcessDefinitionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessInstances_TenantId_BusinessKey",
                schema: "processengine",
                table: "ProcessInstances",
                columns: new[] { "TenantId", "BusinessKey" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessInstances_TenantId_Number",
                schema: "processengine",
                table: "ProcessInstances",
                columns: new[] { "TenantId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcessInstances_TenantId_ProcessDefinitionId_StartedAtUtc",
                schema: "processengine",
                table: "ProcessInstances",
                columns: new[] { "TenantId", "ProcessDefinitionId", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessInstances_TenantId_Status_StartedAtUtc",
                schema: "processengine",
                table: "ProcessInstances",
                columns: new[] { "TenantId", "Status", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessStepRecords_ProcessInstanceId_Sequence",
                schema: "processengine",
                table: "ProcessStepRecords",
                columns: new[] { "ProcessInstanceId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcessStepRecords_TenantId_FinishedAtUtc",
                schema: "processengine",
                table: "ProcessStepRecords",
                columns: new[] { "TenantId", "FinishedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessTasks_ChildInstanceId",
                schema: "processengine",
                table: "ProcessTasks",
                column: "ChildInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessTasks_ProcessInstanceId",
                schema: "processengine",
                table: "ProcessTasks",
                column: "ProcessInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessTasks_TenantId_Status_AssignedRole",
                schema: "processengine",
                table: "ProcessTasks",
                columns: new[] { "TenantId", "Status", "AssignedRole" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessTasks_TenantId_Status_EventName_CorrelationKey",
                schema: "processengine",
                table: "ProcessTasks",
                columns: new[] { "TenantId", "Status", "EventName", "CorrelationKey" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessTasks_TenantId_Status_Kind_DueAtUtc",
                schema: "processengine",
                table: "ProcessTasks",
                columns: new[] { "TenantId", "Status", "Kind", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessTriggers_ProcessDefinitionId",
                schema: "processengine",
                table: "ProcessTriggers",
                column: "ProcessDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessTriggers_TenantId_EventName",
                schema: "processengine",
                table: "ProcessTriggers",
                columns: new[] { "TenantId", "EventName" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessTriggers_TenantId_Kind_IsActive_NextRunAtUtc",
                schema: "processengine",
                table: "ProcessTriggers",
                columns: new[] { "TenantId", "Kind", "IsActive", "NextRunAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_RuleEvaluations_TenantId_EvaluatedAtUtc",
                schema: "processengine",
                table: "RuleEvaluations",
                columns: new[] { "TenantId", "EvaluatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_RuleEvaluations_TenantId_RuleCode_EvaluatedAtUtc",
                schema: "processengine",
                table: "RuleEvaluations",
                columns: new[] { "TenantId", "RuleCode", "EvaluatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BusinessRules",
                schema: "processengine");

            migrationBuilder.DropTable(
                name: "ProcessStepRecords",
                schema: "processengine");

            migrationBuilder.DropTable(
                name: "ProcessTasks",
                schema: "processengine");

            migrationBuilder.DropTable(
                name: "ProcessTriggers",
                schema: "processengine");

            migrationBuilder.DropTable(
                name: "RuleEvaluations",
                schema: "processengine");

            migrationBuilder.DropTable(
                name: "ProcessInstances",
                schema: "processengine");

            migrationBuilder.DropTable(
                name: "ProcessDefinitionVersions",
                schema: "processengine");

            migrationBuilder.DropTable(
                name: "ProcessDefinitions",
                schema: "processengine");
        }
    }
}
