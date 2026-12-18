using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class ReserveModuleSchemas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Reserve the logical schemas of later phases (spec section 30) so DBAs can grant
            // permissions and plan storage up front. Tables arrive with each phase's migrations.
            foreach (var schema in ReservedSchemas)
                migrationBuilder.EnsureSchema(schema);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var schema in ReservedSchemas)
                migrationBuilder.DropSchema(schema);
        }

        private static readonly string[] ReservedSchemas =
        [
            "engineering", "bom", "routing", "processengine", "production", "machine", "automation",
            "automotive", "pharmaceutical", "electronics", "quality", "maintenance", "warehouse", "material",
            "workforce", "traceability", "integration", "reporting", "notification",
        ];
    }
}
