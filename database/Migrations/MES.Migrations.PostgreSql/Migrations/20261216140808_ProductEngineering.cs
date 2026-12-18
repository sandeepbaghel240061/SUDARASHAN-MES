using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class ProductEngineering : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_Operations",
                schema: "masterdata",
                table: "Operations");

            migrationBuilder.EnsureSchema(
                name: "bom");

            migrationBuilder.EnsureSchema(
                name: "engineering");

            migrationBuilder.EnsureSchema(
                name: "routing");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Operations1",
                schema: "masterdata",
                table: "Operations",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "Boms",
                schema: "bom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Usage = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProductVariantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Alternative = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    BaseQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    BaseUomId = table.Column<Guid>(type: "uuid", nullable: false),
                    YieldPercent = table.Column<decimal>(type: "numeric(7,3)", precision: 7, scale: 3, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    DerivedFromBomId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_Boms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Boms_Boms_DerivedFromBomId",
                        column: x => x.DerivedFromBomId,
                        principalSchema: "bom",
                        principalTable: "Boms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Boms_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Boms_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalSchema: "masterdata",
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Boms_Products_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "masterdata",
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Boms_UnitsOfMeasure_BaseUomId",
                        column: x => x.BaseUomId,
                        principalSchema: "masterdata",
                        principalTable: "UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ChangeOrders",
                schema: "engineering",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Reason = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Priority = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RequestedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    PlannedEffectiveDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ImpactAssessment = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Disposition = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SubmittedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosingComment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ImplementedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ImplementedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    NoticeNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    NoticeText = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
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
                    table.PrimaryKey("PK_ChangeOrders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Equipment",
                schema: "masterdata",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Class = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentEquipmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    WorkCenterId = table.Column<Guid>(type: "uuid", nullable: true),
                    MachineId = table.Column<Guid>(type: "uuid", nullable: true),
                    Manufacturer = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SerialNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AssetNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CommissionedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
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
                    table.PrimaryKey("PK_Equipment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Equipment_Equipment_ParentEquipmentId",
                        column: x => x.ParentEquipmentId,
                        principalSchema: "masterdata",
                        principalTable: "Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Equipment_Machines_MachineId",
                        column: x => x.MachineId,
                        principalSchema: "organization",
                        principalTable: "Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Equipment_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Equipment_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalSchema: "organization",
                        principalTable: "WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Routings",
                schema: "routing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Alternative = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProductionLineId = table.Column<Guid>(type: "uuid", nullable: true),
                    WorkCenterId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProductVariantId = table.Column<Guid>(type: "uuid", nullable: true),
                    MinLotSize = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    MaxLotSize = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_Routings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Routings_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Routings_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalSchema: "masterdata",
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Routings_ProductionLines_ProductionLineId",
                        column: x => x.ProductionLineId,
                        principalSchema: "organization",
                        principalTable: "ProductionLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Routings_Products_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "masterdata",
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Routings_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalSchema: "organization",
                        principalTable: "WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BomRevisions",
                schema: "bom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BomId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceRevisionId = table.Column<Guid>(type: "uuid", nullable: true),
                    RevisionCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ChangeDescription = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SubmittedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ApprovedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ApprovedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewComment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ChangeOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BomRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BomRevisions_Boms_BomId",
                        column: x => x.BomId,
                        principalSchema: "bom",
                        principalTable: "Boms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BomRevisions_ChangeOrders_ChangeOrderId",
                        column: x => x.ChangeOrderId,
                        principalSchema: "engineering",
                        principalTable: "ChangeOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ChangeOrderApprovals",
                schema: "engineering",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChangeOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    StepName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Decision = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DecidedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    DecidedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChangeOrderApprovals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChangeOrderApprovals_ChangeOrders_ChangeOrderId",
                        column: x => x.ChangeOrderId,
                        principalSchema: "engineering",
                        principalTable: "ChangeOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChangeOrderItems",
                schema: "engineering",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChangeOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ObjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    RevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Label = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChangeOrderItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChangeOrderItems_ChangeOrders_ChangeOrderId",
                        column: x => x.ChangeOrderId,
                        principalSchema: "engineering",
                        principalTable: "ChangeOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EquipmentProperties",
                schema: "masterdata",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Value = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Unit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EquipmentProperties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EquipmentProperties_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalSchema: "masterdata",
                        principalTable: "Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Resources",
                schema: "masterdata",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PlantId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkCenterId = table.Column<Guid>(type: "uuid", nullable: true),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Units = table.Column<int>(type: "integer", nullable: false),
                    HoursPerDay = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    EfficiencyPercent = table.Column<decimal>(type: "numeric(7,3)", precision: 7, scale: 3, nullable: false),
                    CostRatePerHour = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_Resources", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Resources_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalSchema: "masterdata",
                        principalTable: "Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Resources_Plants_PlantId",
                        column: x => x.PlantId,
                        principalSchema: "organization",
                        principalTable: "Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Resources_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalSchema: "organization",
                        principalTable: "WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RoutingRevisions",
                schema: "routing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoutingId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceRevisionId = table.Column<Guid>(type: "uuid", nullable: true),
                    RevisionCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ChangeDescription = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SubmittedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ApprovedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ApprovedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewComment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ChangeOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoutingRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RoutingRevisions_ChangeOrders_ChangeOrderId",
                        column: x => x.ChangeOrderId,
                        principalSchema: "engineering",
                        principalTable: "ChangeOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RoutingRevisions_Routings_RoutingId",
                        column: x => x.RoutingId,
                        principalSchema: "routing",
                        principalTable: "Routings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BomItems",
                schema: "bom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BomRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemNumber = table.Column<int>(type: "integer", nullable: false),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    UomId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ScrapPercent = table.Column<decimal>(type: "numeric(7,3)", precision: 7, scale: 3, nullable: false),
                    IsFixedQuantity = table.Column<bool>(type: "boolean", nullable: false),
                    OperationNumber = table.Column<int>(type: "integer", nullable: true),
                    AlternateGroup = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AlternatePriority = table.Column<int>(type: "integer", nullable: false),
                    UsageProbabilityPercent = table.Column<decimal>(type: "numeric(7,3)", precision: 7, scale: 3, nullable: false),
                    ReferenceDesignators = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    VariantCondition = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ValidFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ValidTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    IsCritical = table.Column<bool>(type: "boolean", nullable: false),
                    IsBackflushed = table.Column<bool>(type: "boolean", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BomItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BomItems_BomRevisions_BomRevisionId",
                        column: x => x.BomRevisionId,
                        principalSchema: "bom",
                        principalTable: "BomRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BomItems_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalSchema: "masterdata",
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BomItems_UnitsOfMeasure_UomId",
                        column: x => x.UomId,
                        principalSchema: "masterdata",
                        principalTable: "UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperationLinks",
                schema: "routing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoutingRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    PredecessorNumber = table.Column<int>(type: "integer", nullable: false),
                    SuccessorNumber = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperationLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OperationLinks_RoutingRevisions_RoutingRevisionId",
                        column: x => x.RoutingRevisionId,
                        principalSchema: "routing",
                        principalTable: "RoutingRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Operations",
                schema: "routing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoutingRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationNumber = table.Column<int>(type: "integer", nullable: false),
                    OperationDefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    WorkCenterId = table.Column<Guid>(type: "uuid", nullable: true),
                    MachineId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResourceId = table.Column<Guid>(type: "uuid", nullable: true),
                    SetupTimeSeconds = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    CycleTimeSeconds = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    TeardownTimeSeconds = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    BaseQuantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    TaktTimeSeconds = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: true),
                    LaborCount = table.Column<decimal>(type: "numeric(7,2)", precision: 7, scale: 2, nullable: false),
                    SkillCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsReportingPoint = table.Column<bool>(type: "boolean", nullable: false),
                    WorkInstructions = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Operations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Operations_Machines_MachineId",
                        column: x => x.MachineId,
                        principalSchema: "organization",
                        principalTable: "Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Operations_Operations_OperationDefinitionId",
                        column: x => x.OperationDefinitionId,
                        principalSchema: "masterdata",
                        principalTable: "Operations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Operations_Resources_ResourceId",
                        column: x => x.ResourceId,
                        principalSchema: "masterdata",
                        principalTable: "Resources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Operations_RoutingRevisions_RoutingRevisionId",
                        column: x => x.RoutingRevisionId,
                        principalSchema: "routing",
                        principalTable: "RoutingRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Operations_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalSchema: "organization",
                        principalTable: "WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BomItemSubstitutes",
                schema: "bom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BomItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuantityFactor = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ValidFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ValidTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BomItemSubstitutes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BomItemSubstitutes_BomItems_BomItemId",
                        column: x => x.BomItemId,
                        principalSchema: "bom",
                        principalTable: "BomItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BomItemSubstitutes_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalSchema: "masterdata",
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperationTools",
                schema: "routing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoutingOperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToolId = table.Column<Guid>(type: "uuid", nullable: true),
                    ToolType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperationTools", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OperationTools_Operations_RoutingOperationId",
                        column: x => x.RoutingOperationId,
                        principalSchema: "routing",
                        principalTable: "Operations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OperationTools_Tools_ToolId",
                        column: x => x.ToolId,
                        principalSchema: "masterdata",
                        principalTable: "Tools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QualityCheckpoints",
                schema: "routing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoutingOperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Characteristic = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NominalValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    LowerLimit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    UpperLimit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    UomId = table.Column<Guid>(type: "uuid", nullable: true),
                    SamplingRule = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsMandatory = table.Column<bool>(type: "boolean", nullable: false),
                    BlocksCompletion = table.Column<bool>(type: "boolean", nullable: false),
                    Instructions = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QualityCheckpoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QualityCheckpoints_Operations_RoutingOperationId",
                        column: x => x.RoutingOperationId,
                        principalSchema: "routing",
                        principalTable: "Operations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QualityCheckpoints_UnitsOfMeasure_UomId",
                        column: x => x.UomId,
                        principalSchema: "masterdata",
                        principalTable: "UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BomItems_BomRevisionId_ItemNumber",
                schema: "bom",
                table: "BomItems",
                columns: new[] { "BomRevisionId", "ItemNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BomItems_MaterialId",
                schema: "bom",
                table: "BomItems",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_BomItems_UomId",
                schema: "bom",
                table: "BomItems",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_BomItemSubstitutes_BomItemId_MaterialId",
                schema: "bom",
                table: "BomItemSubstitutes",
                columns: new[] { "BomItemId", "MaterialId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BomItemSubstitutes_MaterialId",
                schema: "bom",
                table: "BomItemSubstitutes",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_BomRevisions_BomId_RevisionCode",
                schema: "bom",
                table: "BomRevisions",
                columns: new[] { "BomId", "RevisionCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BomRevisions_BomId_Status",
                schema: "bom",
                table: "BomRevisions",
                columns: new[] { "BomId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_BomRevisions_ChangeOrderId",
                schema: "bom",
                table: "BomRevisions",
                column: "ChangeOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Boms_BaseUomId",
                schema: "bom",
                table: "Boms",
                column: "BaseUomId");

            migrationBuilder.CreateIndex(
                name: "IX_Boms_DerivedFromBomId",
                schema: "bom",
                table: "Boms",
                column: "DerivedFromBomId");

            migrationBuilder.CreateIndex(
                name: "IX_Boms_PlantId",
                schema: "bom",
                table: "Boms",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_Boms_ProductId",
                schema: "bom",
                table: "Boms",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_Boms_ProductVariantId",
                schema: "bom",
                table: "Boms",
                column: "ProductVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_Boms_TenantId_ProductId_Usage_PlantId_ProductVariantId_Alte~",
                schema: "bom",
                table: "Boms",
                columns: new[] { "TenantId", "ProductId", "Usage", "PlantId", "ProductVariantId", "Alternative" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_ChangeOrderApprovals_ChangeOrderId_Sequence",
                schema: "engineering",
                table: "ChangeOrderApprovals",
                columns: new[] { "ChangeOrderId", "Sequence" });

            migrationBuilder.CreateIndex(
                name: "IX_ChangeOrderItems_ChangeOrderId_RevisionId",
                schema: "engineering",
                table: "ChangeOrderItems",
                columns: new[] { "ChangeOrderId", "RevisionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChangeOrderItems_RevisionId",
                schema: "engineering",
                table: "ChangeOrderItems",
                column: "RevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_ChangeOrders_TenantId_NoticeNumber",
                schema: "engineering",
                table: "ChangeOrders",
                columns: new[] { "TenantId", "NoticeNumber" },
                unique: true,
                filter: "\"IsDeleted\" = false AND \"NoticeNumber\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ChangeOrders_TenantId_Number",
                schema: "engineering",
                table: "ChangeOrders",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_ChangeOrders_TenantId_Status",
                schema: "engineering",
                table: "ChangeOrders",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_MachineId",
                schema: "masterdata",
                table: "Equipment",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_ParentEquipmentId",
                schema: "masterdata",
                table: "Equipment",
                column: "ParentEquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_PlantId",
                schema: "masterdata",
                table: "Equipment",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_TenantId_Code",
                schema: "masterdata",
                table: "Equipment",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_WorkCenterId",
                schema: "masterdata",
                table: "Equipment",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentProperties_EquipmentId_Name",
                schema: "masterdata",
                table: "EquipmentProperties",
                columns: new[] { "EquipmentId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OperationLinks_RoutingRevisionId_PredecessorNumber_Successo~",
                schema: "routing",
                table: "OperationLinks",
                columns: new[] { "RoutingRevisionId", "PredecessorNumber", "SuccessorNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Operations_MachineId",
                schema: "routing",
                table: "Operations",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_Operations_OperationDefinitionId",
                schema: "routing",
                table: "Operations",
                column: "OperationDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_Operations_ResourceId",
                schema: "routing",
                table: "Operations",
                column: "ResourceId");

            migrationBuilder.CreateIndex(
                name: "IX_Operations_RoutingRevisionId_OperationNumber",
                schema: "routing",
                table: "Operations",
                columns: new[] { "RoutingRevisionId", "OperationNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Operations_WorkCenterId",
                schema: "routing",
                table: "Operations",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_OperationTools_RoutingOperationId",
                schema: "routing",
                table: "OperationTools",
                column: "RoutingOperationId");

            migrationBuilder.CreateIndex(
                name: "IX_OperationTools_ToolId",
                schema: "routing",
                table: "OperationTools",
                column: "ToolId");

            migrationBuilder.CreateIndex(
                name: "IX_QualityCheckpoints_RoutingOperationId_Sequence",
                schema: "routing",
                table: "QualityCheckpoints",
                columns: new[] { "RoutingOperationId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QualityCheckpoints_UomId",
                schema: "routing",
                table: "QualityCheckpoints",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_Resources_EquipmentId",
                schema: "masterdata",
                table: "Resources",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Resources_PlantId",
                schema: "masterdata",
                table: "Resources",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_Resources_TenantId_Code",
                schema: "masterdata",
                table: "Resources",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Resources_WorkCenterId",
                schema: "masterdata",
                table: "Resources",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_RoutingRevisions_ChangeOrderId",
                schema: "routing",
                table: "RoutingRevisions",
                column: "ChangeOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_RoutingRevisions_RoutingId_RevisionCode",
                schema: "routing",
                table: "RoutingRevisions",
                columns: new[] { "RoutingId", "RevisionCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Routings_PlantId",
                schema: "routing",
                table: "Routings",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_Routings_ProductId",
                schema: "routing",
                table: "Routings",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_Routings_ProductionLineId",
                schema: "routing",
                table: "Routings",
                column: "ProductionLineId");

            migrationBuilder.CreateIndex(
                name: "IX_Routings_ProductVariantId",
                schema: "routing",
                table: "Routings",
                column: "ProductVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_Routings_TenantId_Code",
                schema: "routing",
                table: "Routings",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Routings_TenantId_ProductId_Type",
                schema: "routing",
                table: "Routings",
                columns: new[] { "TenantId", "ProductId", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_Routings_WorkCenterId",
                schema: "routing",
                table: "Routings",
                column: "WorkCenterId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BomItemSubstitutes",
                schema: "bom");

            migrationBuilder.DropTable(
                name: "ChangeOrderApprovals",
                schema: "engineering");

            migrationBuilder.DropTable(
                name: "ChangeOrderItems",
                schema: "engineering");

            migrationBuilder.DropTable(
                name: "EquipmentProperties",
                schema: "masterdata");

            migrationBuilder.DropTable(
                name: "OperationLinks",
                schema: "routing");

            migrationBuilder.DropTable(
                name: "OperationTools",
                schema: "routing");

            migrationBuilder.DropTable(
                name: "QualityCheckpoints",
                schema: "routing");

            migrationBuilder.DropTable(
                name: "BomItems",
                schema: "bom");

            migrationBuilder.DropTable(
                name: "Operations",
                schema: "routing");

            migrationBuilder.DropTable(
                name: "BomRevisions",
                schema: "bom");

            migrationBuilder.DropTable(
                name: "Resources",
                schema: "masterdata");

            migrationBuilder.DropTable(
                name: "RoutingRevisions",
                schema: "routing");

            migrationBuilder.DropTable(
                name: "Boms",
                schema: "bom");

            migrationBuilder.DropTable(
                name: "Equipment",
                schema: "masterdata");

            migrationBuilder.DropTable(
                name: "ChangeOrders",
                schema: "engineering");

            migrationBuilder.DropTable(
                name: "Routings",
                schema: "routing");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Operations1",
                schema: "masterdata",
                table: "Operations");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Operations",
                schema: "masterdata",
                table: "Operations",
                column: "Id");
        }
    }
}
