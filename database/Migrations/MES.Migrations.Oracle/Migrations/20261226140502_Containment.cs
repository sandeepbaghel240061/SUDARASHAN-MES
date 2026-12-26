using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.Oracle.Migrations
{
    /// <inheritdoc />
    public partial class Containment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ops_ContainmentActions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CaseId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Kind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    AssignedTo = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    DueAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    CompletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ResultNote = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_ops_ContainmentActions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ops_ContainmentCases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Title = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Reason = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    MaterialCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    LotNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProductionOrderNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    OpenedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    OpenedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ClosedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ClosingNote = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_ops_ContainmentCases", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ops_ContainmentActions_CaseId",
                table: "ops_ContainmentActions",
                column: "CaseId");

            migrationBuilder.CreateIndex(
                name: "IX_ops_ContainmentCases_Status",
                table: "ops_ContainmentCases",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ops_ContainmentCases_TenantId_Number",
                table: "ops_ContainmentCases",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ops_ContainmentActions");

            migrationBuilder.DropTable(
                name: "ops_ContainmentCases");
        }
    }
}
