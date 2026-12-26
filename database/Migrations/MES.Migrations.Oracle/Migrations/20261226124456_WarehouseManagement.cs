using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.Oracle.Migrations
{
    /// <inheritdoc />
    public partial class WarehouseManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "wms_CountSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SessionNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    StorageLocationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsBlind = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    TolerancePercent = table.Column<decimal>(type: "DECIMAL(9,4)", precision: 9, scale: 4, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    PostedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    PostedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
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
                    table.PrimaryKey("PK_wms_CountSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_InboundDeliveries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DeliveryNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ReceivingLocationId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SupplierName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ReferenceNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ExpectedOnUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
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
                    table.PrimaryKey("PK_wms_InboundDeliveries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_PickLists",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PickListNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DestinationLocationId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OrderNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ShortQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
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
                    table.PrimaryKey("PK_wms_PickLists", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_PutawayRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    StorageLocationId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Priority = table.Column<int>(type: "NUMBER(10)", nullable: false),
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
                    table.PrimaryKey("PK_wms_PutawayRules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_ReplenishmentRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TargetLocationId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MinimumQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    MaximumQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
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
                    table.PrimaryKey("PK_wms_ReplenishmentRules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_WarehouseTasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TaskNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    FromLocationId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ToLocationId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Priority = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    SourceReference = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    PickListId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    InboundDeliveryId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    AssignedTo = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    CompletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Notes = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_wms_WarehouseTasks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "wms_CountLines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SessionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    StorageLocationId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BookQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    CountedQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    CountedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CountedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    CountAttempts = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    IsPosted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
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
                    table.PrimaryKey("PK_wms_CountLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_CountLines_wms_CountSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "wms_CountSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "wms_InboundDeliveryLines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DeliveryId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LineNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ExpectedQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    ReceivedQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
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
                    table.PrimaryKey("PK_wms_InboundDeliveryLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_wms_InboundDeliveryLines_wms_InboundDeliveries_DeliveryId",
                        column: x => x.DeliveryId,
                        principalTable: "wms_InboundDeliveries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_wms_CountLines_SessionId",
                table: "wms_CountLines",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_CountSessions_TenantId_SessionNumber",
                table: "wms_CountSessions",
                columns: new[] { "TenantId", "SessionNumber" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_wms_InboundDeliveries_Status",
                table: "wms_InboundDeliveries",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_wms_InboundDeliveries_TenantId_DeliveryNumber",
                table: "wms_InboundDeliveries",
                columns: new[] { "TenantId", "DeliveryNumber" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_wms_InboundDeliveryLines_DeliveryId",
                table: "wms_InboundDeliveryLines",
                column: "DeliveryId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_PickLists_ProductionOrderId",
                table: "wms_PickLists",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_PickLists_TenantId_PickListNumber",
                table: "wms_PickLists",
                columns: new[] { "TenantId", "PickListNumber" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_wms_PutawayRules_MaterialId_Priority",
                table: "wms_PutawayRules",
                columns: new[] { "MaterialId", "Priority" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_ReplenishmentRules_MaterialId_TargetLocationId",
                table: "wms_ReplenishmentRules",
                columns: new[] { "MaterialId", "TargetLocationId" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_WarehouseTasks_PickListId",
                table: "wms_WarehouseTasks",
                column: "PickListId");

            migrationBuilder.CreateIndex(
                name: "IX_wms_WarehouseTasks_Status_Type",
                table: "wms_WarehouseTasks",
                columns: new[] { "Status", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_wms_WarehouseTasks_TenantId_TaskNumber",
                table: "wms_WarehouseTasks",
                columns: new[] { "TenantId", "TaskNumber" },
                unique: true,
                filter: "\"IsDeleted\" = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "wms_CountLines");

            migrationBuilder.DropTable(
                name: "wms_InboundDeliveryLines");

            migrationBuilder.DropTable(
                name: "wms_PickLists");

            migrationBuilder.DropTable(
                name: "wms_PutawayRules");

            migrationBuilder.DropTable(
                name: "wms_ReplenishmentRules");

            migrationBuilder.DropTable(
                name: "wms_WarehouseTasks");

            migrationBuilder.DropTable(
                name: "wms_CountSessions");

            migrationBuilder.DropTable(
                name: "wms_InboundDeliveries");
        }
    }
}
