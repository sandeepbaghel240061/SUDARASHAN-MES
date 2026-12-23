using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class MachineIntegrator : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PointGroup",
                schema: "machine",
                table: "Tags",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ActionExecutions",
                schema: "machine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    EdgeGatewayId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActionGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActionCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    GroupCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Trigger = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TriggerTagId = table.Column<Guid>(type: "uuid", nullable: true),
                    QueueName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsPersistent = table.Column<bool>(type: "boolean", nullable: false),
                    MaximumAttempts = table.Column<int>(type: "integer", nullable: false),
                    SnapshotJson = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    NextAttemptAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Error = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Result = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActionExecutions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ActionGroups",
                schema: "machine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EdgeGatewayId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    ExecuteOnStartup = table.Column<bool>(type: "boolean", nullable: false),
                    ExecuteOnShutdown = table.Column<bool>(type: "boolean", nullable: false),
                    ExecuteOnRefresh = table.Column<bool>(type: "boolean", nullable: false),
                    IntervalSeconds = table.Column<int>(type: "integer", nullable: true),
                    IntervalCondition = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ExecuteOnPointChange = table.Column<bool>(type: "boolean", nullable: false),
                    ChangeCondition = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_ActionGroups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActionGroups_EdgeGateways_EdgeGatewayId",
                        column: x => x.EdgeGatewayId,
                        principalSchema: "machine",
                        principalTable: "EdgeGateways",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ActionGroupPoints",
                schema: "machine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ActionGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    TagId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsTrigger = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActionGroupPoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActionGroupPoints_ActionGroups_ActionGroupId",
                        column: x => x.ActionGroupId,
                        principalSchema: "machine",
                        principalTable: "ActionGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ActionGroupPoints_Tags_TagId",
                        column: x => x.TagId,
                        principalSchema: "machine",
                        principalTable: "Tags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ActionGroupState",
                schema: "machine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastIntervalCheckUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastTriggeredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastTrigger = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    TriggerCount = table.Column<long>(type: "bigint", nullable: false),
                    ConditionFalseCount = table.Column<long>(type: "bigint", nullable: false),
                    LastConditionError = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActionGroupState", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActionGroupState_ActionGroups_Id",
                        column: x => x.Id,
                        principalSchema: "machine",
                        principalTable: "ActionGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Actions",
                schema: "machine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ActionGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SynchronizationQueue = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsPersistent = table.Column<bool>(type: "boolean", nullable: false),
                    MaximumAttempts = table.Column<int>(type: "integer", nullable: false),
                    RetryDelaySeconds = table.Column<int>(type: "integer", nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    ParametersJson = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Actions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Actions_ActionGroups_ActionGroupId",
                        column: x => x.ActionGroupId,
                        principalSchema: "machine",
                        principalTable: "ActionGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActionExecutions_ActionGroupId_CreatedAtUtc",
                schema: "machine",
                table: "ActionExecutions",
                columns: new[] { "ActionGroupId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ActionExecutions_Status_NextAttemptAtUtc",
                schema: "machine",
                table: "ActionExecutions",
                columns: new[] { "Status", "NextAttemptAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ActionExecutions_TenantId_CreatedAtUtc",
                schema: "machine",
                table: "ActionExecutions",
                columns: new[] { "TenantId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ActionGroupPoints_ActionGroupId_TagId",
                schema: "machine",
                table: "ActionGroupPoints",
                columns: new[] { "ActionGroupId", "TagId" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_ActionGroupPoints_TagId",
                schema: "machine",
                table: "ActionGroupPoints",
                column: "TagId");

            migrationBuilder.CreateIndex(
                name: "IX_ActionGroups_EdgeGatewayId",
                schema: "machine",
                table: "ActionGroups",
                column: "EdgeGatewayId");

            migrationBuilder.CreateIndex(
                name: "IX_ActionGroups_TenantId_Code",
                schema: "machine",
                table: "ActionGroups",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Actions_ActionGroupId_Code",
                schema: "machine",
                table: "Actions",
                columns: new[] { "ActionGroupId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActionExecutions",
                schema: "machine");

            migrationBuilder.DropTable(
                name: "ActionGroupPoints",
                schema: "machine");

            migrationBuilder.DropTable(
                name: "ActionGroupState",
                schema: "machine");

            migrationBuilder.DropTable(
                name: "Actions",
                schema: "machine");

            migrationBuilder.DropTable(
                name: "ActionGroups",
                schema: "machine");

            migrationBuilder.DropColumn(
                name: "PointGroup",
                schema: "machine",
                table: "Tags");
        }
    }
}
