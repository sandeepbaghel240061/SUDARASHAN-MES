using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.SqlServer.ArchiveMigrations
{
    /// <inheritdoc />
    public partial class QualityArchive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QualityMeasurements",
                schema: "archive",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaterialId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PlantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    InspectionLotId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    InspectionResultId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    InspectionCharacteristicId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OrderOperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    QualityCheckpointId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MachineId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CharacteristicName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LowerLimit = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    UpperLimit = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    SampleNumber = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    IsConforming = table.Column<bool>(type: "bit", nullable: false),
                    SerialNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DefectCodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Comment = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsValid = table.Column<bool>(type: "bit", nullable: false),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RecordedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QualityMeasurements", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QualityMeasurements_InspectionCharacteristicId_RecordedAtUtc",
                schema: "archive",
                table: "QualityMeasurements",
                columns: new[] { "InspectionCharacteristicId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_QualityMeasurements_InspectionLotId",
                schema: "archive",
                table: "QualityMeasurements",
                column: "InspectionLotId");

            migrationBuilder.CreateIndex(
                name: "IX_QualityMeasurements_OrderOperationId",
                schema: "archive",
                table: "QualityMeasurements",
                column: "OrderOperationId");

            migrationBuilder.CreateIndex(
                name: "IX_QualityMeasurements_QualityCheckpointId_RecordedAtUtc",
                schema: "archive",
                table: "QualityMeasurements",
                columns: new[] { "QualityCheckpointId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_QualityMeasurements_TenantId_RecordedAtUtc",
                schema: "archive",
                table: "QualityMeasurements",
                columns: new[] { "TenantId", "RecordedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QualityMeasurements",
                schema: "archive");
        }
    }
}
