using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.Oracle.Migrations
{
    /// <inheritdoc />
    public partial class GatewayIntegratorMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IntegratorMode",
                table: "machine_EdgeGateways",
                type: "NVARCHAR2(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Server");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IntegratorMode",
                table: "machine_EdgeGateways");
        }
    }
}
