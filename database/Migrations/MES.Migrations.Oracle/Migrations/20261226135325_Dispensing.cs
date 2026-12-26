using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.Oracle.Migrations
{
    /// <inheritdoc />
    public partial class Dispensing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "dispensing_DispensingRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BatchId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BatchNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    BatchIngredientId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ScaleId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ScaleCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    LotNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    TareWeight = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    GrossWeight = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    NetQuantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    WeighedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    WeighedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    VerifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    VerifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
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
                    table.PrimaryKey("PK_dispensing_DispensingRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "dispensing_WeighingScales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    UnitCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    Capacity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    Resolution = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    CalibrationIntervalDays = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    LastCalibratedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastCalibratedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Location = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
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
                    table.PrimaryKey("PK_dispensing_WeighingScales", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_dispensing_DispensingRecords_BatchId",
                table: "dispensing_DispensingRecords",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_dispensing_DispensingRecords_BatchIngredientId",
                table: "dispensing_DispensingRecords",
                column: "BatchIngredientId");

            migrationBuilder.CreateIndex(
                name: "IX_dispensing_WeighingScales_TenantId_Code",
                table: "dispensing_WeighingScales",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "dispensing_DispensingRecords");

            migrationBuilder.DropTable(
                name: "dispensing_WeighingScales");
        }
    }
}
