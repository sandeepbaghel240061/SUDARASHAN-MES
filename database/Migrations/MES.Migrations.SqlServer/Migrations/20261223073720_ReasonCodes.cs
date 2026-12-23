using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class ReasonCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "reasoncodes");

            migrationBuilder.AddColumn<Guid>(
                name: "ReasonCodeId",
                schema: "quality",
                table: "Nonconformances",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReworkReasonCodeId",
                schema: "production",
                table: "Confirmations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ScrapReasonCodeId",
                schema: "production",
                table: "Confirmations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ReasonCodes",
                schema: "reasoncodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ParentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ContextList = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RequiresComment = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RetiredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    QualityAction = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    QualityDefectCodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    QualityMinimumQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReasonCodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Usages",
                schema: "reasoncodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReasonCodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ParentCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Context = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RecordedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Minutes = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    PlantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MaterialId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MaterialLotId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OrderOperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MachineId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MaintenanceWorkOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    NonconformanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SourceType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Translations",
                schema: "reasoncodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReasonCodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Culture = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Translations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Translations_ReasonCodes_ReasonCodeId",
                        column: x => x.ReasonCodeId,
                        principalSchema: "reasoncodes",
                        principalTable: "ReasonCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Nonconformances_ReasonCodeId",
                schema: "quality",
                table: "Nonconformances",
                column: "ReasonCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_Confirmations_ScrapReasonCodeId",
                schema: "production",
                table: "Confirmations",
                column: "ScrapReasonCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_ReasonCodes_Category_IsActive",
                schema: "reasoncodes",
                table: "ReasonCodes",
                columns: new[] { "Category", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_ReasonCodes_ParentId",
                schema: "reasoncodes",
                table: "ReasonCodes",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_ReasonCodes_TenantId_Code",
                schema: "reasoncodes",
                table: "ReasonCodes",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Translations_ReasonCodeId_Culture",
                schema: "reasoncodes",
                table: "Translations",
                columns: new[] { "ReasonCodeId", "Culture" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usages_Category_OccurredAtUtc",
                schema: "reasoncodes",
                table: "Usages",
                columns: new[] { "Category", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Usages_MachineId",
                schema: "reasoncodes",
                table: "Usages",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_Usages_NonconformanceId",
                schema: "reasoncodes",
                table: "Usages",
                column: "NonconformanceId");

            migrationBuilder.CreateIndex(
                name: "IX_Usages_ReasonCodeId_OccurredAtUtc",
                schema: "reasoncodes",
                table: "Usages",
                columns: new[] { "ReasonCodeId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Usages_SourceType_SourceId",
                schema: "reasoncodes",
                table: "Usages",
                columns: new[] { "SourceType", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_Usages_TenantId_OccurredAtUtc",
                schema: "reasoncodes",
                table: "Usages",
                columns: new[] { "TenantId", "OccurredAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Translations",
                schema: "reasoncodes");

            migrationBuilder.DropTable(
                name: "Usages",
                schema: "reasoncodes");

            migrationBuilder.DropTable(
                name: "ReasonCodes",
                schema: "reasoncodes");

            migrationBuilder.DropIndex(
                name: "IX_Nonconformances_ReasonCodeId",
                schema: "quality",
                table: "Nonconformances");

            migrationBuilder.DropIndex(
                name: "IX_Confirmations_ScrapReasonCodeId",
                schema: "production",
                table: "Confirmations");

            migrationBuilder.DropColumn(
                name: "ReasonCodeId",
                schema: "quality",
                table: "Nonconformances");

            migrationBuilder.DropColumn(
                name: "ReworkReasonCodeId",
                schema: "production",
                table: "Confirmations");

            migrationBuilder.DropColumn(
                name: "ScrapReasonCodeId",
                schema: "production",
                table: "Confirmations");
        }
    }
}
