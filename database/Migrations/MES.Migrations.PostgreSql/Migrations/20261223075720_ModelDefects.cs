using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class ModelDefects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "modeldefects");

            migrationBuilder.CreateTable(
                name: "ComponentMappings",
                schema: "modeldefects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Model3DId = table.Column<Guid>(type: "uuid", nullable: false),
                    PartName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TargetKind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TargetCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TargetName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComponentMappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ComponentMappings_Models_Model3DId",
                        column: x => x.Model3DId,
                        principalSchema: "models3d",
                        principalTable: "Models",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Defects",
                schema: "modeldefects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Model3DId = table.Column<Guid>(type: "uuid", nullable: false),
                    PartName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    MarkerPosition = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DefectCodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    DefectTypeCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ReasonCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ReasonCodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    Severity = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ReportedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ComponentKind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ComponentCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProductionOrderNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    MaterialLotId = table.Column<Guid>(type: "uuid", nullable: true),
                    LotNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SerialUnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    SerialNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    InspectionLotId = table.Column<Guid>(type: "uuid", nullable: true),
                    NonconformanceId = table.Column<Guid>(type: "uuid", nullable: true),
                    NonconformanceNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ResolutionComment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ResolvedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ResolvedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    HasPhoto = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Defects", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Defects_DefectCodes_DefectCodeId",
                        column: x => x.DefectCodeId,
                        principalSchema: "quality",
                        principalTable: "DefectCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Defects_Models_Model3DId",
                        column: x => x.Model3DId,
                        principalSchema: "models3d",
                        principalTable: "Models",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Defects_Nonconformances_NonconformanceId",
                        column: x => x.NonconformanceId,
                        principalSchema: "quality",
                        principalTable: "Nonconformances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Defects_ReasonCodes_ReasonCodeId",
                        column: x => x.ReasonCodeId,
                        principalSchema: "reasoncodes",
                        principalTable: "ReasonCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DefectPhotos",
                schema: "modeldefects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ModelDefectId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Bytes = table.Column<byte[]>(type: "bytea", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DefectPhotos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DefectPhotos_Defects_ModelDefectId",
                        column: x => x.ModelDefectId,
                        principalSchema: "modeldefects",
                        principalTable: "Defects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ComponentMappings_Model3DId",
                schema: "modeldefects",
                table: "ComponentMappings",
                column: "Model3DId");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentMappings_TargetKind_TargetCode",
                schema: "modeldefects",
                table: "ComponentMappings",
                columns: new[] { "TargetKind", "TargetCode" });

            migrationBuilder.CreateIndex(
                name: "IX_ComponentMappings_TenantId_Model3DId_PartName_TargetKind",
                schema: "modeldefects",
                table: "ComponentMappings",
                columns: new[] { "TenantId", "Model3DId", "PartName", "TargetKind" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_DefectPhotos_ModelDefectId",
                schema: "modeldefects",
                table: "DefectPhotos",
                column: "ModelDefectId");

            migrationBuilder.CreateIndex(
                name: "IX_DefectPhotos_TenantId_ModelDefectId",
                schema: "modeldefects",
                table: "DefectPhotos",
                columns: new[] { "TenantId", "ModelDefectId" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Defects_DefectCodeId",
                schema: "modeldefects",
                table: "Defects",
                column: "DefectCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_Defects_LotNumber",
                schema: "modeldefects",
                table: "Defects",
                column: "LotNumber");

            migrationBuilder.CreateIndex(
                name: "IX_Defects_Model3DId_OccurredAtUtc",
                schema: "modeldefects",
                table: "Defects",
                columns: new[] { "Model3DId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Defects_Model3DId_PartName",
                schema: "modeldefects",
                table: "Defects",
                columns: new[] { "Model3DId", "PartName" });

            migrationBuilder.CreateIndex(
                name: "IX_Defects_NonconformanceId",
                schema: "modeldefects",
                table: "Defects",
                column: "NonconformanceId");

            migrationBuilder.CreateIndex(
                name: "IX_Defects_ProductionOrderNumber",
                schema: "modeldefects",
                table: "Defects",
                column: "ProductionOrderNumber");

            migrationBuilder.CreateIndex(
                name: "IX_Defects_ReasonCodeId",
                schema: "modeldefects",
                table: "Defects",
                column: "ReasonCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_Defects_TenantId_Number",
                schema: "modeldefects",
                table: "Defects",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ComponentMappings",
                schema: "modeldefects");

            migrationBuilder.DropTable(
                name: "DefectPhotos",
                schema: "modeldefects");

            migrationBuilder.DropTable(
                name: "Defects",
                schema: "modeldefects");
        }
    }
}
