using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class ProductionExecution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "production");

            migrationBuilder.CreateTable(
                name: "ProductionOrders",
                schema: "production",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Mode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductVariantId = table.Column<Guid>(type: "uuid", nullable: true),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductionLineId = table.Column<Guid>(type: "uuid", nullable: true),
                    BomId = table.Column<Guid>(type: "uuid", nullable: true),
                    BomRevisionId = table.Column<Guid>(type: "uuid", nullable: true),
                    RoutingId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoutingRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    UomId = table.Column<Guid>(type: "uuid", nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    PlannedStart = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DueDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ScheduledStart = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ScheduledEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ActualStart = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ActualEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    BatchNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExternalReference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    OverDeliveryTolerancePercent = table.Column<decimal>(type: "numeric(7,3)", precision: 7, scale: 3, nullable: false),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ParentOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    MergedIntoOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReworkOfOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    GoodQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    ScrapQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    ReworkQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    ReworkOrderedQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    StatusReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_ProductionOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionOrders_BomRevisions_BomRevisionId",
                        column: x => x.BomRevisionId,
                        principalSchema: "bom",
                        principalTable: "BomRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrders_Boms_BomId",
                        column: x => x.BomId,
                        principalSchema: "bom",
                        principalTable: "Boms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrders_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "masterdata",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrders_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrders_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalSchema: "masterdata",
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrders_ProductionLines_ProductionLineId",
                        column: x => x.ProductionLineId,
                        principalSchema: "organization",
                        principalTable: "ProductionLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrders_ProductionOrders_MergedIntoOrderId",
                        column: x => x.MergedIntoOrderId,
                        principalSchema: "production",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrders_ProductionOrders_ParentOrderId",
                        column: x => x.ParentOrderId,
                        principalSchema: "production",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrders_ProductionOrders_ReworkOfOrderId",
                        column: x => x.ReworkOfOrderId,
                        principalSchema: "production",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrders_Products_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "masterdata",
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrders_RoutingRevisions_RoutingRevisionId",
                        column: x => x.RoutingRevisionId,
                        principalSchema: "routing",
                        principalTable: "RoutingRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrders_Routings_RoutingId",
                        column: x => x.RoutingId,
                        principalSchema: "routing",
                        principalTable: "Routings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrders_UnitsOfMeasure_UomId",
                        column: x => x.UomId,
                        principalSchema: "masterdata",
                        principalTable: "UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderComponents",
                schema: "production",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    BomItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    ItemNumber = table.Column<int>(type: "integer", nullable: false),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    UomId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RequiredQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    QuantityPerUnit = table.Column<decimal>(type: "numeric(24,10)", precision: 24, scale: 10, nullable: false),
                    IsFixedQuantity = table.Column<bool>(type: "boolean", nullable: false),
                    ConsumedQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    OperationNumber = table.Column<int>(type: "integer", nullable: false),
                    IsBackflushed = table.Column<bool>(type: "boolean", nullable: false),
                    IsCritical = table.Column<bool>(type: "boolean", nullable: false),
                    LastConsumedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderComponents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderComponents_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalSchema: "masterdata",
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderComponents_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalSchema: "production",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrderComponents_UnitsOfMeasure_UomId",
                        column: x => x.UomId,
                        principalSchema: "masterdata",
                        principalTable: "UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderEvents",
                schema: "production",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Actor = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    OperationNumber = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderEvents_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalSchema: "production",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrderOperations",
                schema: "production",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoutingOperationId = table.Column<Guid>(type: "uuid", nullable: true),
                    OperationNumber = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    WorkCenterId = table.Column<Guid>(type: "uuid", nullable: true),
                    MachineId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResourceId = table.Column<Guid>(type: "uuid", nullable: true),
                    SetupTimeSeconds = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    CycleTimeSeconds = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    TeardownTimeSeconds = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    BaseQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    LaborCount = table.Column<decimal>(type: "numeric(9,3)", precision: 9, scale: 3, nullable: false),
                    SkillCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsReportingPoint = table.Column<bool>(type: "boolean", nullable: false),
                    WorkInstructions = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    PredecessorNumbers = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    GoodQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    ScrapQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    ReworkQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    ScheduledStart = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ScheduledEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ActualStart = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ActualEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    AssignedMachineId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssignedOperatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    DispatchSequence = table.Column<int>(type: "integer", nullable: true),
                    DispatchedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderOperations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderOperations_Machines_AssignedMachineId",
                        column: x => x.AssignedMachineId,
                        principalSchema: "organization",
                        principalTable: "Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderOperations_Machines_MachineId",
                        column: x => x.MachineId,
                        principalSchema: "organization",
                        principalTable: "Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderOperations_Operators_AssignedOperatorId",
                        column: x => x.AssignedOperatorId,
                        principalSchema: "masterdata",
                        principalTable: "Operators",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderOperations_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalSchema: "production",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrderOperations_Resources_ResourceId",
                        column: x => x.ResourceId,
                        principalSchema: "masterdata",
                        principalTable: "Resources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderOperations_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalSchema: "organization",
                        principalTable: "WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Confirmations",
                schema: "production",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationNumber = table.Column<int>(type: "integer", nullable: false),
                    WorkCenterId = table.Column<Guid>(type: "uuid", nullable: true),
                    GoodQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    ScrapQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    ReworkQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    ScrapReason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    OperatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    MachineId = table.Column<Guid>(type: "uuid", nullable: true),
                    LaborMinutes = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: true),
                    IsFinal = table.Column<bool>(type: "boolean", nullable: false),
                    Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ConfirmedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ConfirmedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReversalOfId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsReversed = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Confirmations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Confirmations_Confirmations_ReversalOfId",
                        column: x => x.ReversalOfId,
                        principalSchema: "production",
                        principalTable: "Confirmations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Confirmations_Machines_MachineId",
                        column: x => x.MachineId,
                        principalSchema: "organization",
                        principalTable: "Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Confirmations_Operators_OperatorId",
                        column: x => x.OperatorId,
                        principalSchema: "masterdata",
                        principalTable: "Operators",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Confirmations_OrderOperations_OperationId",
                        column: x => x.OperationId,
                        principalSchema: "production",
                        principalTable: "OrderOperations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Confirmations_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalSchema: "production",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Confirmations_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalSchema: "organization",
                        principalTable: "WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Confirmations_ConfirmedAtUtc_WorkCenterId",
                schema: "production",
                table: "Confirmations",
                columns: new[] { "ConfirmedAtUtc", "WorkCenterId" });

            migrationBuilder.CreateIndex(
                name: "IX_Confirmations_MachineId",
                schema: "production",
                table: "Confirmations",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_Confirmations_OperationId",
                schema: "production",
                table: "Confirmations",
                column: "OperationId");

            migrationBuilder.CreateIndex(
                name: "IX_Confirmations_OperatorId",
                schema: "production",
                table: "Confirmations",
                column: "OperatorId");

            migrationBuilder.CreateIndex(
                name: "IX_Confirmations_ProductionOrderId",
                schema: "production",
                table: "Confirmations",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Confirmations_ReversalOfId",
                schema: "production",
                table: "Confirmations",
                column: "ReversalOfId");

            migrationBuilder.CreateIndex(
                name: "IX_Confirmations_WorkCenterId",
                schema: "production",
                table: "Confirmations",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderComponents_MaterialId",
                schema: "production",
                table: "OrderComponents",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderComponents_ProductionOrderId",
                schema: "production",
                table: "OrderComponents",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderComponents_UomId",
                schema: "production",
                table: "OrderComponents",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderEvents_OccurredAtUtc",
                schema: "production",
                table: "OrderEvents",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_OrderEvents_ProductionOrderId_OccurredAtUtc",
                schema: "production",
                table: "OrderEvents",
                columns: new[] { "ProductionOrderId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderOperations_AssignedMachineId",
                schema: "production",
                table: "OrderOperations",
                column: "AssignedMachineId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderOperations_AssignedOperatorId",
                schema: "production",
                table: "OrderOperations",
                column: "AssignedOperatorId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderOperations_MachineId",
                schema: "production",
                table: "OrderOperations",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderOperations_ProductionOrderId_OperationNumber",
                schema: "production",
                table: "OrderOperations",
                columns: new[] { "ProductionOrderId", "OperationNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderOperations_ResourceId",
                schema: "production",
                table: "OrderOperations",
                column: "ResourceId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderOperations_WorkCenterId_Status",
                schema: "production",
                table: "OrderOperations",
                columns: new[] { "WorkCenterId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_BomId",
                schema: "production",
                table: "ProductionOrders",
                column: "BomId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_BomRevisionId",
                schema: "production",
                table: "ProductionOrders",
                column: "BomRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_CustomerId",
                schema: "production",
                table: "ProductionOrders",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_MergedIntoOrderId",
                schema: "production",
                table: "ProductionOrders",
                column: "MergedIntoOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_ParentOrderId",
                schema: "production",
                table: "ProductionOrders",
                column: "ParentOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_PlantId",
                schema: "production",
                table: "ProductionOrders",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_ProductId",
                schema: "production",
                table: "ProductionOrders",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_ProductionLineId",
                schema: "production",
                table: "ProductionOrders",
                column: "ProductionLineId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_ProductVariantId",
                schema: "production",
                table: "ProductionOrders",
                column: "ProductVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_ReworkOfOrderId",
                schema: "production",
                table: "ProductionOrders",
                column: "ReworkOfOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_RoutingId",
                schema: "production",
                table: "ProductionOrders",
                column: "RoutingId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_RoutingRevisionId",
                schema: "production",
                table: "ProductionOrders",
                column: "RoutingRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_TenantId_DueDate",
                schema: "production",
                table: "ProductionOrders",
                columns: new[] { "TenantId", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_TenantId_Number",
                schema: "production",
                table: "ProductionOrders",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_TenantId_ProductId",
                schema: "production",
                table: "ProductionOrders",
                columns: new[] { "TenantId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_TenantId_Status_PlantId",
                schema: "production",
                table: "ProductionOrders",
                columns: new[] { "TenantId", "Status", "PlantId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_UomId",
                schema: "production",
                table: "ProductionOrders",
                column: "UomId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Confirmations",
                schema: "production");

            migrationBuilder.DropTable(
                name: "OrderComponents",
                schema: "production");

            migrationBuilder.DropTable(
                name: "OrderEvents",
                schema: "production");

            migrationBuilder.DropTable(
                name: "OrderOperations",
                schema: "production");

            migrationBuilder.DropTable(
                name: "ProductionOrders",
                schema: "production");
        }
    }
}
