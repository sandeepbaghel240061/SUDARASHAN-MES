using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.Oracle.Migrations
{
    /// <inheritdoc />
    public partial class ShopFloorCompletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DocumentCode",
                table: "routing_Operations",
                type: "NVARCHAR2(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DocumentCode",
                table: "production_OrderOperations",
                type: "NVARCHAR2(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BaudRate",
                table: "dispensing_WeighingScales",
                type: "NUMBER(10)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConnectionAddress",
                table: "dispensing_WeighingScales",
                type: "NVARCHAR2(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ConnectionPort",
                table: "dispensing_WeighingScales",
                type: "NUMBER(10)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConnectionType",
                table: "dispensing_WeighingScales",
                type: "NVARCHAR2(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Manual");

            migrationBuilder.AddColumn<string>(
                name: "Protocol",
                table: "dispensing_WeighingScales",
                type: "NVARCHAR2(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Sics");

            migrationBuilder.CreateTable(
                name: "production_OfflineActions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ClientActionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Kind = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    OperationId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Actor = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ProcessedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    Applied = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Message = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_production_OfflineActions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "reporting_ReportSchedules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ReportDefinitionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Frequency = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    HourUtc = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    DayOfWeek = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    DayOfMonth = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    Recipients = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Owner = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    NextRunAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    LastRunAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastRunSucceeded = table.Column<bool>(type: "NUMBER(1)", nullable: true),
                    LastError = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_reporting_ReportSchedules", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_production_OfflineActions_TenantId_ClientActionId",
                table: "production_OfflineActions",
                columns: new[] { "TenantId", "ClientActionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_reporting_ReportSchedules_NextRunAtUtc",
                table: "reporting_ReportSchedules",
                column: "NextRunAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_reporting_ReportSchedules_ReportDefinitionId",
                table: "reporting_ReportSchedules",
                column: "ReportDefinitionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "production_OfflineActions");

            migrationBuilder.DropTable(
                name: "reporting_ReportSchedules");

            migrationBuilder.DropColumn(
                name: "DocumentCode",
                table: "routing_Operations");

            migrationBuilder.DropColumn(
                name: "DocumentCode",
                table: "production_OrderOperations");

            migrationBuilder.DropColumn(
                name: "BaudRate",
                table: "dispensing_WeighingScales");

            migrationBuilder.DropColumn(
                name: "ConnectionAddress",
                table: "dispensing_WeighingScales");

            migrationBuilder.DropColumn(
                name: "ConnectionPort",
                table: "dispensing_WeighingScales");

            migrationBuilder.DropColumn(
                name: "ConnectionType",
                table: "dispensing_WeighingScales");

            migrationBuilder.DropColumn(
                name: "Protocol",
                table: "dispensing_WeighingScales");
        }
    }
}
