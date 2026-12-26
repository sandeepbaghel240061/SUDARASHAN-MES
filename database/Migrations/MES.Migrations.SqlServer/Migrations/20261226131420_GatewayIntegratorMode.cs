using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class GatewayIntegratorMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IntegratorMode",
                schema: "machine",
                table: "EdgeGateways",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Server");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IntegratorMode",
                schema: "machine",
                table: "EdgeGateways");
        }
    }
}
