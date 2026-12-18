using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class MaterialTraceability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "traceability");

            migrationBuilder.EnsureSchema(
                name: "material");

            migrationBuilder.EnsureSchema(
                name: "warehouse");

            migrationBuilder.CreateTable(
                name: "Lots",
                schema: "material",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LotNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaterialId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Origin = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StatusReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StatusChangedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StatusChangedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    CreatedFirstAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ManufacturedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    ExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SupplierLotNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReceiptReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReceivedQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Lots_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalSchema: "masterdata",
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Lots_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalSchema: "production",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Lots_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalSchema: "masterdata",
                        principalTable: "Suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Movements",
                schema: "warehouse",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PlantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MaterialId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LotId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SerialUnitId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FromLocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ToLocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    UomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OrderComponentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OperationNumber = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PostedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PostedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Movements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SerialNumbers",
                schema: "material",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SerialNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaterialId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LotId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StorageLocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProducedByOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ConsumedByOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StatusReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LastMovedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SerialNumbers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SerialNumbers_Lots_LotId",
                        column: x => x.LotId,
                        principalSchema: "material",
                        principalTable: "Lots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SerialNumbers_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalSchema: "masterdata",
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SerialNumbers_ProductionOrders_ConsumedByOrderId",
                        column: x => x.ConsumedByOrderId,
                        principalSchema: "production",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SerialNumbers_ProductionOrders_ProducedByOrderId",
                        column: x => x.ProducedByOrderId,
                        principalSchema: "production",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SerialNumbers_StorageLocations_StorageLocationId",
                        column: x => x.StorageLocationId,
                        principalSchema: "organization",
                        principalTable: "StorageLocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockBalances",
                schema: "warehouse",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MaterialId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LotId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StorageLocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    LastMovementAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockBalances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StockBalances_Lots_LotId",
                        column: x => x.LotId,
                        principalSchema: "material",
                        principalTable: "Lots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockBalances_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalSchema: "masterdata",
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockBalances_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockBalances_StorageLocations_StorageLocationId",
                        column: x => x.StorageLocationId,
                        principalSchema: "organization",
                        principalTable: "StorageLocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockBalances_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalSchema: "organization",
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GenealogyLinks",
                schema: "traceability",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderComponentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MaterialId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LotId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SerialUnitId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    UomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstLinkedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastLinkedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GenealogyLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GenealogyLinks_Lots_LotId",
                        column: x => x.LotId,
                        principalSchema: "material",
                        principalTable: "Lots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GenealogyLinks_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalSchema: "masterdata",
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GenealogyLinks_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalSchema: "production",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GenealogyLinks_SerialNumbers_SerialUnitId",
                        column: x => x.SerialUnitId,
                        principalSchema: "material",
                        principalTable: "SerialNumbers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GenealogyLinks_LotId",
                schema: "traceability",
                table: "GenealogyLinks",
                column: "LotId");

            migrationBuilder.CreateIndex(
                name: "IX_GenealogyLinks_MaterialId",
                schema: "traceability",
                table: "GenealogyLinks",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_GenealogyLinks_ProductionOrderId",
                schema: "traceability",
                table: "GenealogyLinks",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_GenealogyLinks_SerialUnitId",
                schema: "traceability",
                table: "GenealogyLinks",
                column: "SerialUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_GenealogyLinks_TenantId_MaterialId",
                schema: "traceability",
                table: "GenealogyLinks",
                columns: new[] { "TenantId", "MaterialId" });

            migrationBuilder.CreateIndex(
                name: "IX_GenealogyLinks_TenantId_ProductionOrderId_OrderComponentId_LotId_SerialUnitId",
                schema: "traceability",
                table: "GenealogyLinks",
                columns: new[] { "TenantId", "ProductionOrderId", "OrderComponentId", "LotId", "SerialUnitId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lots_MaterialId",
                schema: "material",
                table: "Lots",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_Lots_ProductionOrderId",
                schema: "material",
                table: "Lots",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Lots_SupplierId",
                schema: "material",
                table: "Lots",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_Lots_TenantId_LotNumber",
                schema: "material",
                table: "Lots",
                columns: new[] { "TenantId", "LotNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_Lots_TenantId_MaterialId_LotNumber",
                schema: "material",
                table: "Lots",
                columns: new[] { "TenantId", "MaterialId", "LotNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Lots_TenantId_Status_ExpiresOn",
                schema: "material",
                table: "Lots",
                columns: new[] { "TenantId", "Status", "ExpiresOn" });

            migrationBuilder.CreateIndex(
                name: "IX_Movements_LotId",
                schema: "warehouse",
                table: "Movements",
                column: "LotId");

            migrationBuilder.CreateIndex(
                name: "IX_Movements_MaterialId_PostedAtUtc",
                schema: "warehouse",
                table: "Movements",
                columns: new[] { "MaterialId", "PostedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Movements_ProductionOrderId",
                schema: "warehouse",
                table: "Movements",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Movements_SerialUnitId",
                schema: "warehouse",
                table: "Movements",
                column: "SerialUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_Movements_TenantId_PostedAtUtc",
                schema: "warehouse",
                table: "Movements",
                columns: new[] { "TenantId", "PostedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SerialNumbers_ConsumedByOrderId",
                schema: "material",
                table: "SerialNumbers",
                column: "ConsumedByOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SerialNumbers_LotId",
                schema: "material",
                table: "SerialNumbers",
                column: "LotId");

            migrationBuilder.CreateIndex(
                name: "IX_SerialNumbers_MaterialId",
                schema: "material",
                table: "SerialNumbers",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_SerialNumbers_ProducedByOrderId",
                schema: "material",
                table: "SerialNumbers",
                column: "ProducedByOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SerialNumbers_StorageLocationId",
                schema: "material",
                table: "SerialNumbers",
                column: "StorageLocationId");

            migrationBuilder.CreateIndex(
                name: "IX_SerialNumbers_TenantId_MaterialId_SerialNumber",
                schema: "material",
                table: "SerialNumbers",
                columns: new[] { "TenantId", "MaterialId", "SerialNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_SerialNumbers_TenantId_SerialNumber",
                schema: "material",
                table: "SerialNumbers",
                columns: new[] { "TenantId", "SerialNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_StockBalances_LotId",
                schema: "warehouse",
                table: "StockBalances",
                column: "LotId");

            migrationBuilder.CreateIndex(
                name: "IX_StockBalances_MaterialId",
                schema: "warehouse",
                table: "StockBalances",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_StockBalances_PlantId",
                schema: "warehouse",
                table: "StockBalances",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_StockBalances_StorageLocationId",
                schema: "warehouse",
                table: "StockBalances",
                column: "StorageLocationId");

            migrationBuilder.CreateIndex(
                name: "IX_StockBalances_TenantId_MaterialId_LotId_StorageLocationId",
                schema: "warehouse",
                table: "StockBalances",
                columns: new[] { "TenantId", "MaterialId", "LotId", "StorageLocationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockBalances_TenantId_PlantId_MaterialId",
                schema: "warehouse",
                table: "StockBalances",
                columns: new[] { "TenantId", "PlantId", "MaterialId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockBalances_WarehouseId",
                schema: "warehouse",
                table: "StockBalances",
                column: "WarehouseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GenealogyLinks",
                schema: "traceability");

            migrationBuilder.DropTable(
                name: "Movements",
                schema: "warehouse");

            migrationBuilder.DropTable(
                name: "StockBalances",
                schema: "warehouse");

            migrationBuilder.DropTable(
                name: "SerialNumbers",
                schema: "material");

            migrationBuilder.DropTable(
                name: "Lots",
                schema: "material");
        }
    }
}
