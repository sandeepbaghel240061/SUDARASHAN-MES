using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class OrganizationAccessAndWorkingContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrganizationAccessGrants",
                schema: "security",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    SubjectKind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SubjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Level = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    UnitId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationAccessGrants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserWorkingContexts",
                schema: "security",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: true),
                    FactoryId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserWorkingContexts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationAccessGrants_SubjectKind_SubjectId_UnitId",
                schema: "security",
                table: "OrganizationAccessGrants",
                columns: new[] { "SubjectKind", "SubjectId", "UnitId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationAccessGrants_TenantId_SubjectKind_SubjectId",
                schema: "security",
                table: "OrganizationAccessGrants",
                columns: new[] { "TenantId", "SubjectKind", "SubjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_UserWorkingContexts_TenantId_UserId",
                schema: "security",
                table: "UserWorkingContexts",
                columns: new[] { "TenantId", "UserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrganizationAccessGrants",
                schema: "security");

            migrationBuilder.DropTable(
                name: "UserWorkingContexts",
                schema: "security");
        }
    }
}
