using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.Oracle.Migrations
{
    /// <inheritdoc />
    public partial class OrganizationAccessAndWorkingContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "security_OrganizationAccessGrants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SubjectKind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    SubjectId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Level = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    UnitId = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_OrganizationAccessGrants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "security_UserWorkingContexts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    UserId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CompanyId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    FactoryId = table.Column<Guid>(type: "RAW(16)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_UserWorkingContexts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_security_OrganizationAccessGrants_SubjectKind_SubjectId_UnitId",
                table: "security_OrganizationAccessGrants",
                columns: new[] { "SubjectKind", "SubjectId", "UnitId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_security_OrganizationAccessGrants_TenantId_SubjectKind_SubjectId",
                table: "security_OrganizationAccessGrants",
                columns: new[] { "TenantId", "SubjectKind", "SubjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_security_UserWorkingContexts_TenantId_UserId",
                table: "security_UserWorkingContexts",
                columns: new[] { "TenantId", "UserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "security_OrganizationAccessGrants");

            migrationBuilder.DropTable(
                name: "security_UserWorkingContexts");
        }
    }
}
