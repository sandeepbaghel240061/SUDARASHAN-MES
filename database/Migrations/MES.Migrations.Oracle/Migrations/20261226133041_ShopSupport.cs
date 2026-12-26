using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.Oracle.Migrations
{
    /// <inheritdoc />
    public partial class ShopSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "shop_ActivityCodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    IsProductive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_shop_ActivityCodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "shop_AttendanceRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    UserName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ActivityCodeId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProductionOrderNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ClockInUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ClockOutUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ApprovedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CorrectionReason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_shop_AttendanceRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "shop_LabelPrinters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Language = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Host = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Port = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_shop_LabelPrinters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "shop_LabelPrintJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TemplateId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PrinterId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SubjectKey = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Content = table.Column<string>(type: "NCLOB", maxLength: 8000, nullable: true),
                    Copies = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    RequestedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Error = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_shop_LabelPrintJobs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "shop_LabelTemplates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Subject = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Language = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Body = table.Column<string>(type: "NCLOB", maxLength: 8000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_shop_LabelTemplates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "shop_ShopIssues",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Title = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    Category = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Severity = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ReportedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    AssignedTo = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProductionOrderNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    EquipmentCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ReportedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    DueUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ResolvedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    Resolution = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    EscalationLevel = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_shop_ShopIssues", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "shop_IssueComments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    IssueId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Author = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Text = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    AtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_shop_IssueComments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_shop_IssueComments_shop_ShopIssues_IssueId",
                        column: x => x.IssueId,
                        principalTable: "shop_ShopIssues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_shop_ActivityCodes_TenantId_Code",
                table: "shop_ActivityCodes",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_shop_AttendanceRecords_ClockInUtc",
                table: "shop_AttendanceRecords",
                column: "ClockInUtc");

            migrationBuilder.CreateIndex(
                name: "IX_shop_AttendanceRecords_UserName_Status",
                table: "shop_AttendanceRecords",
                columns: new[] { "UserName", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_shop_IssueComments_IssueId",
                table: "shop_IssueComments",
                column: "IssueId");

            migrationBuilder.CreateIndex(
                name: "IX_shop_LabelPrinters_TenantId_Code",
                table: "shop_LabelPrinters",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_shop_LabelPrintJobs_CreatedAtUtc",
                table: "shop_LabelPrintJobs",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_shop_LabelTemplates_TenantId_Code",
                table: "shop_LabelTemplates",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_shop_ShopIssues_Status_Severity",
                table: "shop_ShopIssues",
                columns: new[] { "Status", "Severity" });

            migrationBuilder.CreateIndex(
                name: "IX_shop_ShopIssues_TenantId_Number",
                table: "shop_ShopIssues",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "shop_ActivityCodes");

            migrationBuilder.DropTable(
                name: "shop_AttendanceRecords");

            migrationBuilder.DropTable(
                name: "shop_IssueComments");

            migrationBuilder.DropTable(
                name: "shop_LabelPrinters");

            migrationBuilder.DropTable(
                name: "shop_LabelPrintJobs");

            migrationBuilder.DropTable(
                name: "shop_LabelTemplates");

            migrationBuilder.DropTable(
                name: "shop_ShopIssues");
        }
    }
}
