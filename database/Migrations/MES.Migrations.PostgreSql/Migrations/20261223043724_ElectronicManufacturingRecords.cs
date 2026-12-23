using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class ElectronicManufacturingRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "emr");

            migrationBuilder.CreateTable(
                name: "Definitions",
                schema: "emr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    KeyNames = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Reference = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RetentionDays = table.Column<int>(type: "integer", nullable: true),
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
                    table.PrimaryKey("PK_Definitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SignatureDefinitions",
                schema: "emr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    EnforceSequence = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_SignatureDefinitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Headers",
                schema: "emr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EmrDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    DefinitionCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DefinitionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    KeyText = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    OrderNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RetentionDays = table.Column<int>(type: "integer", nullable: true),
                    OpenedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    OpenedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RetainUntilUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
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
                    table.PrimaryKey("PK_Headers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Headers_Definitions_EmrDefinitionId",
                        column: x => x.EmrDefinitionId,
                        principalSchema: "emr",
                        principalTable: "Definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Headers_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalSchema: "production",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecordDefinitions",
                schema: "emr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmrDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    BreakdownCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ExceptionOnly = table.Column<bool>(type: "boolean", nullable: false),
                    SignatureDefinitionId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecordDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecordDefinitions_Definitions_EmrDefinitionId",
                        column: x => x.EmrDefinitionId,
                        principalSchema: "emr",
                        principalTable: "Definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RecordDefinitions_SignatureDefinitions_SignatureDefinitionId",
                        column: x => x.SignatureDefinitionId,
                        principalSchema: "emr",
                        principalTable: "SignatureDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SignatureStepDefinitions",
                schema: "emr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmrSignatureDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SignatureClass = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RoleName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SequenceNumber = table.Column<int>(type: "integer", nullable: false),
                    Timeline = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsBlocking = table.Column<bool>(type: "boolean", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SignatureStepDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SignatureStepDefinitions_SignatureDefinitions_EmrSignatureD~",
                        column: x => x.EmrSignatureDefinitionId,
                        principalSchema: "emr",
                        principalTable: "SignatureDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Annotations",
                schema: "emr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmrHeaderId = table.Column<Guid>(type: "uuid", nullable: false),
                    EmrRecordId = table.Column<Guid>(type: "uuid", nullable: true),
                    Kind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Text = table.Column<string>(type: "character varying(1500)", maxLength: 1500, nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Annotations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Annotations_Headers_EmrHeaderId",
                        column: x => x.EmrHeaderId,
                        principalSchema: "emr",
                        principalTable: "Headers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Records",
                schema: "emr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmrHeaderId = table.Column<Guid>(type: "uuid", nullable: false),
                    EmrRecordDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BreakdownCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsException = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EnforceSequence = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Records", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Records_Headers_EmrHeaderId",
                        column: x => x.EmrHeaderId,
                        principalSchema: "emr",
                        principalTable: "Headers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FieldDefinitions",
                schema: "emr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmrRecordDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    FieldType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AllowNull = table.Column<bool>(type: "boolean", nullable: false),
                    AllowEdit = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FieldDefinitions_RecordDefinitions_EmrRecordDefinitionId",
                        column: x => x.EmrRecordDefinitionId,
                        principalSchema: "emr",
                        principalTable: "RecordDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FieldValues",
                schema: "emr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmrRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    FieldName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FieldType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AllowNull = table.Column<bool>(type: "boolean", nullable: false),
                    AllowEdit = table.Column<bool>(type: "boolean", nullable: false),
                    Value = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FieldValues_Records_EmrRecordId",
                        column: x => x.EmrRecordId,
                        principalSchema: "emr",
                        principalTable: "Records",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Signatures",
                schema: "emr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmrRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    StepCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SignatureClass = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RoleName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SequenceNumber = table.Column<int>(type: "integer", nullable: false),
                    Timeline = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsBlocking = table.Column<bool>(type: "boolean", nullable: false),
                    IsRequested = table.Column<bool>(type: "boolean", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SignerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    SignerUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    SignedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    RecordDigest = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PreviousSignatureHash = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SignatureHash = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CancelledBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    CancelledAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Signatures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Signatures_Records_EmrRecordId",
                        column: x => x.EmrRecordId,
                        principalSchema: "emr",
                        principalTable: "Records",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FieldValueChanges",
                schema: "emr",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmrFieldValueId = table.Column<Guid>(type: "uuid", nullable: false),
                    OldValue = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    NewValue = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    ChangedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ChangedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldValueChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FieldValueChanges_FieldValues_EmrFieldValueId",
                        column: x => x.EmrFieldValueId,
                        principalSchema: "emr",
                        principalTable: "FieldValues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Annotations_EmrHeaderId",
                schema: "emr",
                table: "Annotations",
                column: "EmrHeaderId");

            migrationBuilder.CreateIndex(
                name: "IX_Definitions_TenantId_Code",
                schema: "emr",
                table: "Definitions",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_FieldDefinitions_EmrRecordDefinitionId_Name",
                schema: "emr",
                table: "FieldDefinitions",
                columns: new[] { "EmrRecordDefinitionId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FieldValueChanges_EmrFieldValueId",
                schema: "emr",
                table: "FieldValueChanges",
                column: "EmrFieldValueId");

            migrationBuilder.CreateIndex(
                name: "IX_FieldValues_EmrRecordId_FieldName",
                schema: "emr",
                table: "FieldValues",
                columns: new[] { "EmrRecordId", "FieldName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Headers_EmrDefinitionId",
                schema: "emr",
                table: "Headers",
                column: "EmrDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_Headers_ProductionOrderId",
                schema: "emr",
                table: "Headers",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Headers_TenantId_EmrDefinitionId_KeyText",
                schema: "emr",
                table: "Headers",
                columns: new[] { "TenantId", "EmrDefinitionId", "KeyText" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Headers_TenantId_Number",
                schema: "emr",
                table: "Headers",
                columns: new[] { "TenantId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Headers_TenantId_Status",
                schema: "emr",
                table: "Headers",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_RecordDefinitions_EmrDefinitionId_Name",
                schema: "emr",
                table: "RecordDefinitions",
                columns: new[] { "EmrDefinitionId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecordDefinitions_SignatureDefinitionId",
                schema: "emr",
                table: "RecordDefinitions",
                column: "SignatureDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_Records_EmrHeaderId",
                schema: "emr",
                table: "Records",
                column: "EmrHeaderId");

            migrationBuilder.CreateIndex(
                name: "IX_SignatureDefinitions_TenantId_Code",
                schema: "emr",
                table: "SignatureDefinitions",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Signatures_EmrRecordId",
                schema: "emr",
                table: "Signatures",
                column: "EmrRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_Signatures_RoleName_Status",
                schema: "emr",
                table: "Signatures",
                columns: new[] { "RoleName", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SignatureStepDefinitions_EmrSignatureDefinitionId_Code",
                schema: "emr",
                table: "SignatureStepDefinitions",
                columns: new[] { "EmrSignatureDefinitionId", "Code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Annotations",
                schema: "emr");

            migrationBuilder.DropTable(
                name: "FieldDefinitions",
                schema: "emr");

            migrationBuilder.DropTable(
                name: "FieldValueChanges",
                schema: "emr");

            migrationBuilder.DropTable(
                name: "Signatures",
                schema: "emr");

            migrationBuilder.DropTable(
                name: "SignatureStepDefinitions",
                schema: "emr");

            migrationBuilder.DropTable(
                name: "RecordDefinitions",
                schema: "emr");

            migrationBuilder.DropTable(
                name: "FieldValues",
                schema: "emr");

            migrationBuilder.DropTable(
                name: "SignatureDefinitions",
                schema: "emr");

            migrationBuilder.DropTable(
                name: "Records",
                schema: "emr");

            migrationBuilder.DropTable(
                name: "Headers",
                schema: "emr");

            migrationBuilder.DropTable(
                name: "Definitions",
                schema: "emr");
        }
    }
}
