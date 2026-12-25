using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.PostgreSql.ArchiveMigrations
{
    /// <inheritdoc />
    public partial class CustomItemsArchive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CustomRows",
                schema: "archive",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomTableId = table.Column<Guid>(type: "uuid", nullable: false),
                    TableCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DataJson = table.Column<string>(type: "text", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomRows", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomRows_TenantId_TableCode_CreatedAtUtc",
                schema: "archive",
                table: "CustomRows",
                columns: new[] { "TenantId", "TableCode", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomRows",
                schema: "archive");
        }
    }
}
