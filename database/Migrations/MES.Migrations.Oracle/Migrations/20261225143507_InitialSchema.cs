using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MES.Migrations.Oracle.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "audit_AuditEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    UserId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    UserName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Action = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    EntityType = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    EntityId = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Changes = table.Column<string>(type: "NCLOB", nullable: true),
                    Reason = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    CorrelationId = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_AuditEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "configuration_Parameters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Key = table.Column<string>(type: "NVARCHAR2(150)", maxLength: 150, nullable: true),
                    Scope = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ScopeId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DataType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Value = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_configuration_Parameters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "custom_CustomDefinitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Kind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DraftJson = table.Column<string>(type: "NCLOB", nullable: true),
                    PublishedJson = table.Column<string>(type: "NCLOB", nullable: true),
                    DraftRevision = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    PublishedRevision = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    LastEditedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    PublishedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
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
                    table.PrimaryKey("PK_custom_CustomDefinitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "custom_CustomProjectEnablements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProjectCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    EnabledBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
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
                    table.PrimaryKey("PK_custom_CustomProjectEnablements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "documents_ControlledDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Title = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Category = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    OwnerName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    RequiresAcknowledgement = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ReviewIntervalMonths = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    IsObsolete = table.Column<bool>(type: "NUMBER(1)", nullable: false),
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
                    table.PrimaryKey("PK_documents_ControlledDocuments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "documents_DocumentAcknowledgements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DocumentId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RevisionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RevisionNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    UserName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    AcknowledgedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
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
                    table.PrimaryKey("PK_documents_DocumentAcknowledgements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "emr_Definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    KeyNames = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Reference = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    RetentionDays = table.Column<int>(type: "NUMBER(10)", nullable: true),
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
                    table.PrimaryKey("PK_emr_Definitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "emr_SignatureDefinitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    EnforceSequence = table.Column<bool>(type: "NUMBER(1)", nullable: false),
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
                    table.PrimaryKey("PK_emr_SignatureDefinitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "energy_EmissionFactors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EnergyType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    UomCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    KilogramsCo2PerUnit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    ValidFromUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    Source = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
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
                    table.PrimaryKey("PK_energy_EmissionFactors", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "energy_EnergyMeters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    EnergyType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    UomCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    EquipmentCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProductionLineCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    LastReadingValue = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    LastReadingAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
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
                    table.PrimaryKey("PK_energy_EnergyMeters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "engineering_ChangeOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Title = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: true),
                    Reason = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Priority = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    RequestedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    PlannedEffectiveDate = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ImpactAssessment = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: true),
                    Disposition = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    SubmittedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ClosedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ClosingComment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ImplementedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ImplementedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    NoticeNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    NoticeText = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: true),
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
                    table.PrimaryKey("PK_engineering_ChangeOrders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "gpm_Actions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DeploymentPackageId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProjectCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    BuildNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    EnvironmentId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EnvironmentCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    OptionsJson = table.Column<string>(type: "NCLOB", nullable: true),
                    RequestedBy = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    RequestedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ScheduledForUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DecidedBy = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    DecidedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DecisionComment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ProcessedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ErrorDescription = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    RelatedActionId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    PrimaryNotifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    PrimaryNotificationNeeded = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    RemoteReference = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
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
                    table.PrimaryKey("PK_gpm_Actions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "gpm_DeployedItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Kind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ItemCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ContentHash = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ProjectCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    BuildNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    SourceSite = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    DeployedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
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
                    table.PrimaryKey("PK_gpm_DeployedItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "gpm_EnvironmentBuilds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EnvironmentId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProjectCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    BuildNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    DeployedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    DeployedBy = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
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
                    table.PrimaryKey("PK_gpm_EnvironmentBuilds", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "gpm_Environments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Kind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    SiteName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Region = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Address = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    SecretName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    IsLocal = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsPrimary = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    RequiresApproval = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    LastNotificationAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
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
                    table.PrimaryKey("PK_gpm_Environments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "gpm_Packages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProjectCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProjectName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    BuildNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Method = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Origin = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    SourceSite = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ContentJson = table.Column<string>(type: "NCLOB", nullable: true),
                    Checksum = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    SizeBytes = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ItemCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    CaseReference = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Note = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    PackageCreatedBy = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    PackageCreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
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
                    table.PrimaryKey("PK_gpm_Packages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "gpm_Projects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    FolderPath = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    OwnerSiteCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    IsImported = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    LastBuildNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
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
                    table.PrimaryKey("PK_gpm_Projects", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "gpm_ServiceEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ServiceId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Kind = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    IsSuccess = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Message = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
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
                    table.PrimaryKey("PK_gpm_ServiceEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "gpm_Services",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Kind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    BaseAddress = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    HealthPath = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    EnvironmentId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SecretName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    AcceptsPackages = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Health = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Version = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    LastCheckedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastHealthyAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastReportAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ConsecutiveFailures = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    LastError = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    ReportedBuilds = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: true),
                    HasReportedBuilds = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    LastPushAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastPushResult = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_gpm_Services", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "integration_SystemConnections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    SystemType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    BaseUrl = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    AuthMode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    AuthHeaderName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    SecretName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    TimeoutSeconds = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    LastTestedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastTestSucceeded = table.Column<bool>(type: "NUMBER(1)", nullable: true),
                    LastTestMessage = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_integration_SystemConnections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "kitting_Kits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductionOrderNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    StagingArea = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    RequiredByUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IssuedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    CancelReason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_kitting_Kits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "machine_ActionExecutions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EdgeGatewayId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ActionGroupId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ActionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ActionCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    GroupCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Trigger = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    TriggerTagId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    QueueName = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    IsPersistent = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    MaximumAttempts = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    SnapshotJson = table.Column<string>(type: "NCLOB", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Attempts = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    NextAttemptAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    Error = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Result = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_ActionExecutions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "machine_Events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Kind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Message = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_Events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "machine_GatewayBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EdgeGatewayId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BatchId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SampleCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ReceivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_GatewayBatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "machine_TagHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TagId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Value = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    NumericValue = table.Column<decimal>(type: "DECIMAL(28,8)", precision: 28, scale: 8, nullable: true),
                    Quality = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    TimestampUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_TagHistory", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_Customers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ContactName = table.Column<string>(type: "NVARCHAR2(150)", maxLength: 150, nullable: true),
                    Email = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Phone = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    CountryCode = table.Column<string>(type: "NVARCHAR2(2)", maxLength: 2, nullable: true),
                    ErpReference = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_masterdata_Customers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_ProductFamilies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Industry = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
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
                    table.PrimaryKey("PK_masterdata_ProductFamilies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_Suppliers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ApprovalStatus = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ContactName = table.Column<string>(type: "NVARCHAR2(150)", maxLength: 150, nullable: true),
                    Email = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Phone = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    CountryCode = table.Column<string>(type: "NVARCHAR2(2)", maxLength: 2, nullable: true),
                    ErpReference = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_masterdata_Suppliers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_UnitsOfMeasure",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Category = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    DecimalPlaces = table.Column<int>(type: "NUMBER(10)", nullable: false),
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
                    table.PrimaryKey("PK_masterdata_UnitsOfMeasure", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "models3d_Models",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Revision = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    FileName = table.Column<string>(type: "NVARCHAR2(260)", maxLength: 260, nullable: true),
                    Format = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    SizeBytes = table.Column<long>(type: "NUMBER(19)", nullable: false),
                    ContentSha256 = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    PartNames = table.Column<string>(type: "NCLOB", maxLength: 8000, nullable: true),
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
                    table.PrimaryKey("PK_models3d_Models", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "notification_Notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    UserId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Title = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Message = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    Severity = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Link = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    SourceType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    SourceId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ReadAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    EmailRequested = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    EmailAttempts = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    EmailSentAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    EmailError = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_Notifications", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "organization_Tenants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_Tenants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "pharmaceutical_ElectronicSignatures",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SignerUserId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SignerUserName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Meaning = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    EntityType = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    EntityId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RecordDigest = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Comment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    SignedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    PreviousSignatureHash = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    SignatureHash = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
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
                    table.PrimaryKey("PK_pharmaceutical_ElectronicSignatures", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "processengine_RuleEvaluations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BusinessRuleId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RuleCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    RuleRevision = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    TriggerPoint = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Action = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    EntityType = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    EntityReference = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Message = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    FactsJson = table.Column<string>(type: "NCLOB", maxLength: 8000, nullable: true),
                    Result = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    EvaluatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    Actor = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_processengine_RuleEvaluations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "quality_DefectCodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Category = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    DefaultSeverity = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_quality_DefectCodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "quality_Measurements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Source = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    InspectionLotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    InspectionResultId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    InspectionCharacteristicId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OrderOperationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    QualityCheckpointId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    CharacteristicName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    LowerLimit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    UpperLimit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    SampleNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Value = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    IsConforming = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    SerialNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    DefectCodeId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Comment = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    IsValid = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    RecordedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quality_Measurements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "quality_SamplingPlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Method = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    FixedSampleSize = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    SamplePercent = table.Column<decimal>(type: "DECIMAL(7,3)", precision: 7, scale: 3, nullable: true),
                    AcceptanceNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_quality_SamplingPlans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "reasoncodes_ReasonCodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Category = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ParentId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ContextList = table.Column<string>(type: "NVARCHAR2(400)", maxLength: 400, nullable: true),
                    Severity = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    RequiresComment = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    RetiredAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    QualityAction = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    QualityDefectCodeId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    QualityMinimumQuantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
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
                    table.PrimaryKey("PK_reasoncodes_ReasonCodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "reasoncodes_Usages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ReasonCodeId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Category = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ParentCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Context = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    RecordedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Comment = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    Minutes = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MaterialLotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OrderOperationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MaintenanceWorkOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    NonconformanceId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SourceType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    SourceId = table.Column<Guid>(type: "RAW(16)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reasoncodes_Usages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "recipes_Batches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    RecipeId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RecipeCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    RecipeRevision = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProductMaterialCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    PlannedQuantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    ActualQuantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    UomCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    ProductionOrderNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProductLotNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    FinishedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeviationCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AbortReason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_recipes_Batches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "recipes_Recipes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Revision = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ProductMaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductMaterialCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    BatchSize = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    UomCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ReleasedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ReleasedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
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
                    table.PrimaryKey("PK_recipes_Recipes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "reporting_ReportDefinitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    DatasetKey = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    SpecificationJson = table.Column<string>(type: "NCLOB", maxLength: 8000, nullable: true),
                    IsShared = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Owner = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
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
                    table.PrimaryKey("PK_reporting_ReportDefinitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "rework_Orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProblemDescription = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,3)", precision: 18, scale: 3, nullable: false),
                    ReasonCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ReasonCodeId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProductionOrderNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MaterialCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    SerialUnitId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SerialNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    MaterialLotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LotNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Disposition = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    DispositionNotes = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    DecidedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    DecidedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    AttemptNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MaximumAttempts = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ReportedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ReportedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ClosingNotes = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_rework_Orders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "security_LoginAttempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    UserId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    UserName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Result = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Client = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IpAddress = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "NVARCHAR2(512)", maxLength: 512, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_LoginAttempts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "security_Roles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    IsSystemRole = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "NCLOB", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_Roles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "security_Users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DisplayName = table.Column<string>(type: "NVARCHAR2(150)", maxLength: 150, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    MustChangePassword = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    LastLoginAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    PasswordChangedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    UserName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    PasswordHash = table.Column<string>(type: "NCLOB", nullable: true),
                    SecurityStamp = table.Column<string>(type: "NCLOB", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "NCLOB", nullable: true),
                    PhoneNumber = table.Column<string>(type: "NCLOB", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "security_UserSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    UserId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Client = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IpAddress = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "NVARCHAR2(512)", maxLength: 512, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    LastSeenAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    RevokedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    RevokedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    RevocationReason = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    RefreshTokenHash = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_UserSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "serialization_DefectGranularityRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Scope = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ScopeId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Granularity = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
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
                    table.PrimaryKey("PK_serialization_DefectGranularityRules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "serialization_Schemes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Pattern = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    SequenceLength = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    StartAt = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ResetPolicy = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    NextSequence = table.Column<long>(type: "NUMBER(19)", nullable: false),
                    PeriodKey = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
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
                    table.PrimaryKey("PK_serialization_Schemes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "shipping_PackUnits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Kind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Note = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    ParentId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ShipmentId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MaterialCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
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
                    table.PrimaryKey("PK_shipping_PackUnits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "shipping_Shipments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    CustomerId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    CustomerCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Carrier = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Reference = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    TrackingNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ShippedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ShippedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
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
                    table.PrimaryKey("PK_shipping_Shipments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "supplierquality_SupplierCorrectiveActions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    SupplierId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SupplierCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    NonconformanceId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Title = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    RequestedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    RequestedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    DueAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    RootCause = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    SupplierAction = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    ResponseReceivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    WasEffective = table.Column<bool>(type: "NUMBER(1)", nullable: true),
                    ClosingComment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ClosedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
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
                    table.PrimaryKey("PK_supplierquality_SupplierCorrectiveActions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "warehouse_Movements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SerialUnitId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    FromLocationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ToLocationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    UomId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OrderComponentId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OperationNumber = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    Reason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Reference = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    PostedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    PostedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_warehouse_Movements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "workforce_Skills",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Category = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    RequiresCertificate = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ValidityMonths = table.Column<int>(type: "NUMBER(10)", nullable: true),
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
                    table.PrimaryKey("PK_workforce_Skills", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "custom_CustomTableRows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CustomTableId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DataJson = table.Column<string>(type: "NCLOB", nullable: true),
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
                    table.PrimaryKey("PK_custom_CustomTableRows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_custom_CustomTableRows_custom_CustomDefinitions_CustomTableId",
                        column: x => x.CustomTableId,
                        principalTable: "custom_CustomDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "documents_DocumentRevisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DocumentId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ContentReference = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    ChangeSummary = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Author = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ApprovedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    EffectiveFromUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    RejectionReason = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ObsoleteReason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_documents_DocumentRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_documents_DocumentRevisions_documents_ControlledDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "documents_ControlledDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "emr_RecordDefinitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EmrDefinitionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    BreakdownCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ExceptionOnly = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    SignatureDefinitionId = table.Column<Guid>(type: "RAW(16)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_emr_RecordDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_emr_RecordDefinitions_emr_Definitions_EmrDefinitionId",
                        column: x => x.EmrDefinitionId,
                        principalTable: "emr_Definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_emr_RecordDefinitions_emr_SignatureDefinitions_SignatureDefinitionId",
                        column: x => x.SignatureDefinitionId,
                        principalTable: "emr_SignatureDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "emr_SignatureStepDefinitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EmrSignatureDefinitionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    SignatureClass = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    RoleName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    SequenceNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Timeline = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IsBlocking = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_emr_SignatureStepDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_emr_SignatureStepDefinitions_emr_SignatureDefinitions_EmrSignatureDefinitionId",
                        column: x => x.EmrSignatureDefinitionId,
                        principalTable: "emr_SignatureDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "energy_EnergyReadings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MeterId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ReadingAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ReadingValue = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    Consumption = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    MeterWasReplaced = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ProductionOrderNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    RecordedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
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
                    table.PrimaryKey("PK_energy_EnergyReadings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_energy_EnergyReadings_energy_EnergyMeters_MeterId",
                        column: x => x.MeterId,
                        principalTable: "energy_EnergyMeters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "engineering_ChangeOrderApprovals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ChangeOrderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    StepName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Decision = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    DecidedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    DecidedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    Comment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_engineering_ChangeOrderApprovals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_engineering_ChangeOrderApprovals_engineering_ChangeOrders_ChangeOrderId",
                        column: x => x.ChangeOrderId,
                        principalTable: "engineering_ChangeOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "engineering_ChangeOrderItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ChangeOrderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ObjectType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ObjectId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RevisionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Label = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_engineering_ChangeOrderItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_engineering_ChangeOrderItems_engineering_ChangeOrders_ChangeOrderId",
                        column: x => x.ChangeOrderId,
                        principalTable: "engineering_ChangeOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "gpm_ItemResults",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DeploymentActionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Kind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ItemCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Outcome = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Message = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    PreviousStateJson = table.Column<string>(type: "NCLOB", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_gpm_ItemResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_gpm_ItemResults_gpm_Actions_DeploymentActionId",
                        column: x => x.DeploymentActionId,
                        principalTable: "gpm_Actions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "gpm_PackageDependencies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DeploymentPackageId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RequiredProjectCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    RequiredBuildNumber = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_gpm_PackageDependencies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_gpm_PackageDependencies_gpm_Packages_DeploymentPackageId",
                        column: x => x.DeploymentPackageId,
                        principalTable: "gpm_Packages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "gpm_ProjectItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DeploymentProjectId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Kind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ItemCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ItemName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IsAutomaticDependency = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    LastPackagedHash = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    LastPackagedBuild = table.Column<int>(type: "NUMBER(10)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_gpm_ProjectItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_gpm_ProjectItems_gpm_Projects_DeploymentProjectId",
                        column: x => x.DeploymentProjectId,
                        principalTable: "gpm_Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "gpm_ProjectRequirements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DeploymentProjectId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RequiredProjectCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_gpm_ProjectRequirements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_gpm_ProjectRequirements_gpm_Projects_DeploymentProjectId",
                        column: x => x.DeploymentProjectId,
                        principalTable: "gpm_Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "integration_Flows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Direction = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    EntityType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    RelativeUrl = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    HttpMethod = table.Column<string>(type: "NVARCHAR2(10)", maxLength: 10, nullable: true),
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
                    table.PrimaryKey("PK_integration_Flows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_integration_Flows_integration_SystemConnections_ConnectionId",
                        column: x => x.ConnectionId,
                        principalTable: "integration_SystemConnections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "integration_Messages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    FlowId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Direction = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    EntityType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    EventType = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    BusinessKey = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    IdempotencyKey = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Payload = table.Column<string>(type: "NCLOB", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    AttemptCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ReceivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    NextAttemptAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastAttemptAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ResponseStatusCode = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    ContentHash = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    ResultReference = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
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
                    table.PrimaryKey("PK_integration_Messages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_integration_Messages_integration_SystemConnections_ConnectionId",
                        column: x => x.ConnectionId,
                        principalTable: "integration_SystemConnections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "kitting_KitLines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    KitId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ComponentId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ItemNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    MaterialName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    RequiredQuantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    UomCode = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    IsLotControlled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ShortQuantityAtCreation = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    IsBackflushed = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    PickedQuantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    FromStorageLocationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LotNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kitting_KitLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_kitting_KitLines_kitting_Kits_KitId",
                        column: x => x.KitId,
                        principalTable: "kitting_Kits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_Materials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    BaseUomId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductFamilyId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsLotControlled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsSerialControlled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ShelfLifeDays = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    ErpReference = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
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
                    table.PrimaryKey("PK_masterdata_Materials", x => x.Id);
                    table.ForeignKey(
                        name: "FK_masterdata_Materials_masterdata_ProductFamilies_ProductFamilyId",
                        column: x => x.ProductFamilyId,
                        principalTable: "masterdata_ProductFamilies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_masterdata_Materials_masterdata_UnitsOfMeasure_BaseUomId",
                        column: x => x.BaseUomId,
                        principalTable: "masterdata_UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_UomConversions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    FromUomId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ToUomId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Factor = table.Column<decimal>(type: "DECIMAL(28,10)", precision: 28, scale: 10, nullable: false),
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
                    table.PrimaryKey("PK_masterdata_UomConversions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_masterdata_UomConversions_masterdata_UnitsOfMeasure_FromUomId",
                        column: x => x.FromUomId,
                        principalTable: "masterdata_UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_masterdata_UomConversions_masterdata_UnitsOfMeasure_ToUomId",
                        column: x => x.ToUomId,
                        principalTable: "masterdata_UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "modeldefects_ComponentMappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Model3DId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PartName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    TargetKind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    TargetCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    TargetName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Source = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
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
                    table.PrimaryKey("PK_modeldefects_ComponentMappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_modeldefects_ComponentMappings_models3d_Models_Model3DId",
                        column: x => x.Model3DId,
                        principalTable: "models3d_Models",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "models3d_Annotations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Model3DId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    StepNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Title = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Instruction = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    AnchorPosition = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    HighlightPart = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    CameraPosition = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    CameraTarget = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_models3d_Annotations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_models3d_Annotations_models3d_Models_Model3DId",
                        column: x => x.Model3DId,
                        principalTable: "models3d_Models",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "models3d_Contents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Model3DId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Bytes = table.Column<byte[]>(type: "RAW(2000)", nullable: false),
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
                    table.PrimaryKey("PK_models3d_Contents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_models3d_Contents_models3d_Models_Model3DId",
                        column: x => x.Model3DId,
                        principalTable: "models3d_Models",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "models3d_Links",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Model3DId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TargetKind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    TargetCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_models3d_Links", x => x.Id);
                    table.ForeignKey(
                        name: "FK_models3d_Links_models3d_Models_Model3DId",
                        column: x => x.Model3DId,
                        principalTable: "models3d_Models",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "organization_Companies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LegalName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    CountryCode = table.Column<string>(type: "NVARCHAR2(2)", maxLength: 2, nullable: true),
                    CurrencyCode = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: true),
                    TimeZoneId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    DefaultCulture = table.Column<string>(type: "NVARCHAR2(10)", maxLength: 10, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_Companies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_Companies_organization_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "organization_Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "quality_SamplingPlanRows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SamplingPlanId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    FromLotSize = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ToLotSize = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    SampleSize = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AcceptanceNumber = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quality_SamplingPlanRows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quality_SamplingPlanRows_quality_SamplingPlans_SamplingPlanId",
                        column: x => x.SamplingPlanId,
                        principalTable: "quality_SamplingPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "reasoncodes_Translations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ReasonCodeId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Culture = table.Column<string>(type: "NVARCHAR2(10)", maxLength: 10, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reasoncodes_Translations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_reasoncodes_Translations_reasoncodes_ReasonCodes_ReasonCodeId",
                        column: x => x.ReasonCodeId,
                        principalTable: "reasoncodes_ReasonCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recipes_BatchIngredients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BatchId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    PlannedQuantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    TolerancePercent = table.Column<decimal>(type: "DECIMAL(9,4)", precision: 9, scale: 4, nullable: false),
                    ActualQuantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    LotNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    DeviationNote = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recipes_BatchIngredients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_recipes_BatchIngredients_recipes_Batches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "recipes_Batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recipes_BatchPhases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BatchId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Instruction = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    StartedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    CompletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recipes_BatchPhases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_recipes_BatchPhases_recipes_Batches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "recipes_Batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recipes_RecipeIngredients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RecipeId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    QuantityPerBatch = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    TolerancePercent = table.Column<decimal>(type: "DECIMAL(9,4)", precision: 9, scale: 4, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recipes_RecipeIngredients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_recipes_RecipeIngredients_recipes_Recipes_RecipeId",
                        column: x => x.RecipeId,
                        principalTable: "recipes_Recipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recipes_RecipePhases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RecipeId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Instruction = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recipes_RecipePhases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_recipes_RecipePhases_recipes_Recipes_RecipeId",
                        column: x => x.RecipeId,
                        principalTable: "recipes_Recipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "rework_Steps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ReworkOrderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    AttemptNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Instruction = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    CompletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ResultNotes = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rework_Steps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_rework_Steps_rework_Orders_ReworkOrderId",
                        column: x => x.ReworkOrderId,
                        principalTable: "rework_Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "security_RoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    RoleId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ClaimType = table.Column<string>(type: "NCLOB", nullable: true),
                    ClaimValue = table.Column<string>(type: "NCLOB", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_RoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_security_RoleClaims_security_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "security_Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "security_UserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    UserId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ClaimType = table.Column<string>(type: "NCLOB", nullable: true),
                    ClaimValue = table.Column<string>(type: "NCLOB", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_UserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_security_UserClaims_security_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "security_Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "security_UserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "NVARCHAR2(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "NVARCHAR2(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "NCLOB", nullable: true),
                    UserId = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_UserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_security_UserLogins_security_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "security_Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "security_UserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RoleId = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_UserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_security_UserRoles_security_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "security_Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_security_UserRoles_security_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "security_Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "security_UserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LoginProvider = table.Column<string>(type: "NVARCHAR2(450)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(450)", nullable: false),
                    Value = table.Column<string>(type: "NCLOB", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_UserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_security_UserTokens_security_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "security_Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "shipping_PackedSerials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PackUnitId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SerialUnitId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SerialNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    MaterialCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_shipping_PackedSerials", x => x.Id);
                    table.ForeignKey(
                        name: "FK_shipping_PackedSerials_shipping_PackUnits_PackUnitId",
                        column: x => x.PackUnitId,
                        principalTable: "shipping_PackUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "emr_FieldDefinitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EmrRecordDefinitionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    FieldType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    AllowNull = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AllowEdit = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_emr_FieldDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_emr_FieldDefinitions_emr_RecordDefinitions_EmrRecordDefinitionId",
                        column: x => x.EmrRecordDefinitionId,
                        principalTable: "emr_RecordDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "integration_FlowFields",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    FlowId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    SourcePath = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    TargetField = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Transform = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IsRequired = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DefaultValue = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    LookupTable = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_integration_FlowFields", x => x.Id);
                    table.ForeignKey(
                        name: "FK_integration_FlowFields_integration_Flows_FlowId",
                        column: x => x.FlowId,
                        principalTable: "integration_Flows",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "electronics_MoistureItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MaterialLotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MoistureLevel = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    LabelFloorLifeHours = table.Column<decimal>(type: "DECIMAL(10,2)", precision: 10, scale: 2, nullable: true),
                    BagSealedExpiryDate = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    StorageLocation = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    AccumulatedExposureHours = table.Column<decimal>(type: "DECIMAL(12,4)", precision: 12, scale: 4, nullable: false),
                    ExposureStartedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastBakedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    BakeCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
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
                    table.PrimaryKey("PK_electronics_MoistureItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_electronics_MoistureItems_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "electronics_SolderPasteJars",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MaterialLotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SupplierLotNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ExpiryDate = table.Column<string>(type: "NVARCHAR2(10)", nullable: false),
                    MinimumThawHours = table.Column<decimal>(type: "DECIMAL(8,2)", precision: 8, scale: 2, nullable: false),
                    MaximumOutOfRefrigeratorHours = table.Column<decimal>(type: "DECIMAL(8,2)", precision: 8, scale: 2, nullable: false),
                    MaximumUseHours = table.Column<decimal>(type: "DECIMAL(8,2)", precision: 8, scale: 2, nullable: false),
                    StorageLocation = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ThawStartedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    OpenedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    OpenedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    UsedOn = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    EndReason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_electronics_SolderPasteJars", x => x.Id);
                    table.ForeignKey(
                        name: "FK_electronics_SolderPasteJars_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_Products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ProductFamilyId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    BaseUomId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Industry = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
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
                    table.PrimaryKey("PK_masterdata_Products", x => x.Id);
                    table.ForeignKey(
                        name: "FK_masterdata_Products_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_masterdata_Products_masterdata_ProductFamilies_ProductFamilyId",
                        column: x => x.ProductFamilyId,
                        principalTable: "masterdata_ProductFamilies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_masterdata_Products_masterdata_UnitsOfMeasure_BaseUomId",
                        column: x => x.BaseUomId,
                        principalTable: "masterdata_UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_BusinessUnits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CompanyId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_BusinessUnits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_BusinessUnits_organization_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "organization_Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "recipes_BatchValues",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PhaseId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Unit = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    Target = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    Minimum = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    Maximum = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    IsCritical = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ActualValue = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    InSpecification = table.Column<bool>(type: "NUMBER(1)", nullable: true),
                    DeviationNote = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    RecordedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recipes_BatchValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_recipes_BatchValues_recipes_BatchPhases_PhaseId",
                        column: x => x.PhaseId,
                        principalTable: "recipes_BatchPhases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recipes_RecipeParameters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PhaseId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Unit = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    Target = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    Minimum = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    Maximum = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    IsCritical = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recipes_RecipeParameters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_recipes_RecipeParameters_recipes_RecipePhases_PhaseId",
                        column: x => x.PhaseId,
                        principalTable: "recipes_RecipePhases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "automotive_FmeaStudies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ProductId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Revision = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Team = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ReleasedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ReleasedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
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
                    table.PrimaryKey("PK_automotive_FmeaStudies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_automotive_FmeaStudies_masterdata_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "masterdata_Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "automotive_PpapSubmissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProductId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CustomerId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    PartRevision = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Level = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Reason = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Notes = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    PreparedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    SubmittedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DecidedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    DecidedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DecisionComment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    InterimExpiresOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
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
                    table.PrimaryKey("PK_automotive_PpapSubmissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_automotive_PpapSubmissions_masterdata_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "masterdata_Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_ProductRevisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RevisionCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ChangeDescription = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    SubmittedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ApprovedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ApprovedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ReviewComment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_masterdata_ProductRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_masterdata_ProductRevisions_masterdata_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "masterdata_Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_ProductVariants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Attributes = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_masterdata_ProductVariants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_masterdata_ProductVariants_masterdata_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "masterdata_Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "organization_Plants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CompanyId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BusinessUnitId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TimeZoneId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    CurrencyCode = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: true),
                    Address = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    City = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    CountryCode = table.Column<string>(type: "NVARCHAR2(2)", maxLength: 2, nullable: true),
                    Industry = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_Plants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_Plants_organization_BusinessUnits_BusinessUnitId",
                        column: x => x.BusinessUnitId,
                        principalTable: "organization_BusinessUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_Plants_organization_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "organization_Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "automotive_FmeaLines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    FmeaStudyId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LineNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ItemOrStep = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    FunctionOrRequirement = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    FailureMode = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Effect = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Cause = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Severity = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Occurrence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Detection = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    PreventionControl = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    DetectionControl = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    SpecialCharacteristic = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    RecommendedAction = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Responsible = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    TargetDate = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    ActionTaken = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    ActionCompletedOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    NewSeverity = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    NewOccurrence = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    NewDetection = table.Column<int>(type: "NUMBER(10)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_automotive_FmeaLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_automotive_FmeaLines_automotive_FmeaStudies_FmeaStudyId",
                        column: x => x.FmeaStudyId,
                        principalTable: "automotive_FmeaStudies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "automotive_PpapElements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PpapSubmissionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IsRequired = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Reference = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Comment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    FmeaStudyId = table.Column<Guid>(type: "RAW(16)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_automotive_PpapElements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_automotive_PpapElements_automotive_PpapSubmissions_PpapSubmissionId",
                        column: x => x.PpapSubmissionId,
                        principalTable: "automotive_PpapSubmissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "automation_AndonEscalationRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Category = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Level = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AfterMinutes = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    RoleName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    NotifyByEmail = table.Column<bool>(type: "NUMBER(1)", nullable: false),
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
                    table.PrimaryKey("PK_automation_AndonEscalationRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_automation_AndonEscalationRules_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bom_Boms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Usage = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProductVariantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Alternative = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    BaseQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    BaseUomId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    YieldPercent = table.Column<decimal>(type: "DECIMAL(7,3)", precision: 7, scale: 3, nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DerivedFromBomId = table.Column<Guid>(type: "RAW(16)", nullable: true),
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
                    table.PrimaryKey("PK_bom_Boms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_bom_Boms_bom_Boms_DerivedFromBomId",
                        column: x => x.DerivedFromBomId,
                        principalTable: "bom_Boms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bom_Boms_masterdata_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalTable: "masterdata_ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bom_Boms_masterdata_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "masterdata_Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bom_Boms_masterdata_UnitsOfMeasure_BaseUomId",
                        column: x => x.BaseUomId,
                        principalTable: "masterdata_UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bom_Boms_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "configuration_Calendars",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_configuration_Calendars", x => x.Id);
                    table.ForeignKey(
                        name: "FK_configuration_Calendars_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "configuration_Shifts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    StartTime = table.Column<string>(type: "NVARCHAR2(48)", nullable: false),
                    EndTime = table.Column<string>(type: "NVARCHAR2(48)", nullable: false),
                    BreakMinutes = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    WorkDays = table.Column<int>(type: "NUMBER(10)", nullable: false),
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
                    table.PrimaryKey("PK_configuration_Shifts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_configuration_Shifts_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "machine_EdgeGateways",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsEnabled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    KeyHash = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: true),
                    KeyIssuedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ConfigurationVersion = table.Column<int>(type: "NUMBER(10)", nullable: false),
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
                    table.PrimaryKey("PK_machine_EdgeGateways", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_EdgeGateways_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_Operators",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EmployeeNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    FirstName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    LastName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    BadgeId = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    UserId = table.Column<Guid>(type: "RAW(16)", nullable: true),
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
                    table.PrimaryKey("PK_masterdata_Operators", x => x.Id);
                    table.ForeignKey(
                        name: "FK_masterdata_Operators_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_Departments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CostCenter = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_Departments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_Departments_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_Factories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_Factories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_Factories_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_Warehouses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_Warehouses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_Warehouses_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "processengine_BusinessRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    TriggerPoint = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ConditionExpression = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    Action = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Message = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    ActionTarget = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Severity = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Priority = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    RevisionNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    LastEditedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ActivatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ActivatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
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
                    table.PrimaryKey("PK_processengine_BusinessRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_processengine_BusinessRules_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "processengine_ProcessDefinitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    Category = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    IsTemplate = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ActiveVersionNumber = table.Column<int>(type: "NUMBER(10)", nullable: true),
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
                    table.PrimaryKey("PK_processengine_ProcessDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_processengine_ProcessDefinitions_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "quality_CorrectiveActions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Source = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Owner = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    DueDate = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    OpenedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    OpenedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    TeamMembers = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ProblemStatement = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: true),
                    ContainmentSummary = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    RootCauseSummary = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    PreventRecurrence = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    EffectivenessEvidence = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: true),
                    VerifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    VerifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    CancelReason = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_quality_CorrectiveActions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quality_CorrectiveActions_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "quality_InspectionPlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    PlanVersion = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    InspectionType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SupplierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    LastEditedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ReleasedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ReleasedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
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
                    table.PrimaryKey("PK_quality_InspectionPlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quality_InspectionPlans_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_InspectionPlans_masterdata_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "masterdata_Suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_InspectionPlans_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bom_BomRevisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BomId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SourceRevisionId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    RevisionCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ChangeDescription = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    SubmittedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ApprovedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ApprovedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ReviewComment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ChangeOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bom_BomRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_bom_BomRevisions_bom_Boms_BomId",
                        column: x => x.BomId,
                        principalTable: "bom_Boms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_bom_BomRevisions_engineering_ChangeOrders_ChangeOrderId",
                        column: x => x.ChangeOrderId,
                        principalTable: "engineering_ChangeOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "configuration_CalendarExceptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CalendarId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Date = table.Column<string>(type: "NVARCHAR2(10)", nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Reason = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_configuration_CalendarExceptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_configuration_CalendarExceptions_configuration_Calendars_CalendarId",
                        column: x => x.CalendarId,
                        principalTable: "configuration_Calendars",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "machine_ActionGroups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EdgeGatewayId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Comment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsEnabled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ExecuteOnStartup = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ExecuteOnShutdown = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ExecuteOnRefresh = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IntervalSeconds = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    IntervalCondition = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ExecuteOnPointChange = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ChangeCondition = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_machine_ActionGroups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_ActionGroups_machine_EdgeGateways_EdgeGatewayId",
                        column: x => x.EdgeGatewayId,
                        principalTable: "machine_EdgeGateways",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "machine_GatewayStatus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LastSeenAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    AgentVersion = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    HostName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ReportedConfigurationVersion = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    BufferedSampleCount = table.Column<long>(type: "NUMBER(19)", nullable: false),
                    DroppedSampleCount = table.Column<long>(type: "NUMBER(19)", nullable: false),
                    OldestBufferedSampleUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_GatewayStatus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_GatewayStatus_machine_EdgeGateways_Id",
                        column: x => x.Id,
                        principalTable: "machine_EdgeGateways",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "organization_ProductionAreas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    FactoryId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_ProductionAreas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_ProductionAreas_organization_Factories_FactoryId",
                        column: x => x.FactoryId,
                        principalTable: "organization_Factories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_StorageLocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ParentLocationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IsBlocked = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_StorageLocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_StorageLocations_organization_StorageLocations_ParentLocationId",
                        column: x => x.ParentLocationId,
                        principalTable: "organization_StorageLocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_StorageLocations_organization_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "organization_Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "processengine_ProcessDefinitionVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProcessDefinitionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    VersionNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    GraphJson = table.Column<string>(type: "NCLOB", nullable: true),
                    ChangeNote = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    LastEditedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ReleasedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ReleasedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ReleaseNote = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    RetiredAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_processengine_ProcessDefinitionVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_processengine_ProcessDefinitionVersions_processengine_ProcessDefinitions_ProcessDefinitionId",
                        column: x => x.ProcessDefinitionId,
                        principalTable: "processengine_ProcessDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "processengine_ProcessTriggers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProcessDefinitionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Kind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IntervalMinutes = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    DailyAtUtc = table.Column<string>(type: "NVARCHAR2(48)", nullable: true),
                    EventName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ConditionExpression = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    InputJson = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    NextRunAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastRunAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastResult = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_processengine_ProcessTriggers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_processengine_ProcessTriggers_processengine_ProcessDefinitions_ProcessDefinitionId",
                        column: x => x.ProcessDefinitionId,
                        principalTable: "processengine_ProcessDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "quality_CapaActions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CorrectiveActionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Responsible = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    DueDate = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Result = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    CompletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quality_CapaActions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quality_CapaActions_quality_CorrectiveActions_CorrectiveActionId",
                        column: x => x.CorrectiveActionId,
                        principalTable: "quality_CorrectiveActions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "quality_RootCauses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CorrectiveActionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Method = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Category = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    WhyChain = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    IsConfirmed = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quality_RootCauses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quality_RootCauses_quality_CorrectiveActions_CorrectiveActionId",
                        column: x => x.CorrectiveActionId,
                        principalTable: "quality_CorrectiveActions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "quality_InspectionCharacteristics",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    InspectionPlanId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    NominalValue = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    LowerLimit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    UpperLimit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    UomId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SamplingPlanId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Severity = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IsMandatory = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsSpcRelevant = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    InspectionMethod = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Instructions = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quality_InspectionCharacteristics", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quality_InspectionCharacteristics_masterdata_UnitsOfMeasure_UomId",
                        column: x => x.UomId,
                        principalTable: "masterdata_UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_InspectionCharacteristics_quality_InspectionPlans_InspectionPlanId",
                        column: x => x.InspectionPlanId,
                        principalTable: "quality_InspectionPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_quality_InspectionCharacteristics_quality_SamplingPlans_SamplingPlanId",
                        column: x => x.SamplingPlanId,
                        principalTable: "quality_SamplingPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bom_BomItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BomRevisionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ItemNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    UomId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Category = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ScrapPercent = table.Column<decimal>(type: "DECIMAL(7,3)", precision: 7, scale: 3, nullable: false),
                    IsFixedQuantity = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    OperationNumber = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    AlternateGroup = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    AlternatePriority = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    UsageProbabilityPercent = table.Column<decimal>(type: "DECIMAL(7,3)", precision: 7, scale: 3, nullable: false),
                    ReferenceDesignators = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    VariantCondition = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    ValidFrom = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ValidTo = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    IsCritical = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsBackflushed = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Notes = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bom_BomItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_bom_BomItems_bom_BomRevisions_BomRevisionId",
                        column: x => x.BomRevisionId,
                        principalTable: "bom_BomRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_bom_BomItems_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bom_BomItems_masterdata_UnitsOfMeasure_UomId",
                        column: x => x.UomId,
                        principalTable: "masterdata_UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "machine_ActionGroupState",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LastIntervalCheckUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastTriggeredAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastTrigger = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    TriggerCount = table.Column<long>(type: "NUMBER(19)", nullable: false),
                    ConditionFalseCount = table.Column<long>(type: "NUMBER(19)", nullable: false),
                    LastConditionError = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_ActionGroupState", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_ActionGroupState_machine_ActionGroups_Id",
                        column: x => x.Id,
                        principalTable: "machine_ActionGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "machine_Actions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ActionGroupId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Comment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    SynchronizationQueue = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    IsPersistent = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    MaximumAttempts = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    RetryDelaySeconds = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    IsEnabled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ParametersJson = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_Actions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_Actions_machine_ActionGroups_ActionGroupId",
                        column: x => x.ActionGroupId,
                        principalTable: "machine_ActionGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "organization_ProductionLines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductionAreaId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Mode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    TaktTimeSeconds = table.Column<decimal>(type: "DECIMAL(12,3)", precision: 12, scale: 3, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_ProductionLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_ProductionLines_organization_ProductionAreas_ProductionAreaId",
                        column: x => x.ProductionAreaId,
                        principalTable: "organization_ProductionAreas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "processengine_ProcessInstances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProcessDefinitionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProcessCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProcessName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ProcessDefinitionVersionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    VersionNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    BusinessKey = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ParentInstanceId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ParentTaskId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TriggerId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    VariablesJson = table.Column<string>(type: "NCLOB", nullable: true),
                    StateJson = table.Column<string>(type: "NCLOB", nullable: true),
                    StartedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    LastActivityAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    FinishedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    FailedNodeId = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    StepCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    CancelledBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CancelReason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_processengine_ProcessInstances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_processengine_ProcessInstances_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_processengine_ProcessInstances_processengine_ProcessDefinitionVersions_ProcessDefinitionVersionId",
                        column: x => x.ProcessDefinitionVersionId,
                        principalTable: "processengine_ProcessDefinitionVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_processengine_ProcessInstances_processengine_ProcessDefinitions_ProcessDefinitionId",
                        column: x => x.ProcessDefinitionId,
                        principalTable: "processengine_ProcessDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bom_BomItemSubstitutes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BomItemId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    QuantityFactor = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    Priority = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Reason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    ValidFrom = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ValidTo = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bom_BomItemSubstitutes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_bom_BomItemSubstitutes_bom_BomItems_BomItemId",
                        column: x => x.BomItemId,
                        principalTable: "bom_BomItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_bom_BomItemSubstitutes_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_WorkCenters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductionLineId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CapacityPerHour = table.Column<decimal>(type: "DECIMAL(12,3)", precision: 12, scale: 3, nullable: true),
                    CostCenter = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_WorkCenters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_WorkCenters_organization_ProductionLines_ProductionLineId",
                        column: x => x.ProductionLineId,
                        principalTable: "organization_ProductionLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "processengine_ProcessStepRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProcessInstanceId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    NodeId = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    NodeName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ActivityType = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Outcome = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    OutcomeName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Message = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    VariablesJson = table.Column<string>(type: "NCLOB", nullable: true),
                    Attempt = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    FinishedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    Actor = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_processengine_ProcessStepRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_processengine_ProcessStepRecords_processengine_ProcessInstances_ProcessInstanceId",
                        column: x => x.ProcessInstanceId,
                        principalTable: "processengine_ProcessInstances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "processengine_ProcessTasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProcessInstanceId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    InstanceNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    NodeId = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    TokenId = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Kind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Instructions = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    AssignedRole = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    InputVariable = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    InputPattern = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    DueAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    EscalateAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    EscalationRole = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    EscalatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    EventName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    CorrelationKey = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ChildInstanceId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    InstanceStartedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    StarterMayNotComplete = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Outcome = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ResultValue = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    Comment = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    CompletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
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
                    table.PrimaryKey("PK_processengine_ProcessTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_processengine_ProcessTasks_processengine_ProcessInstances_ProcessInstanceId",
                        column: x => x.ProcessInstanceId,
                        principalTable: "processengine_ProcessInstances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_Operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    SetupTimeSeconds = table.Column<decimal>(type: "DECIMAL(12,3)", precision: 12, scale: 3, nullable: false),
                    CycleTimeSeconds = table.Column<decimal>(type: "DECIMAL(12,3)", precision: 12, scale: 3, nullable: false),
                    DefaultWorkCenterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    RequiresQualityCheck = table.Column<bool>(type: "NUMBER(1)", nullable: false),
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
                    table.PrimaryKey("PK_masterdata_Operations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_masterdata_Operations_organization_WorkCenters_DefaultWorkCenterId",
                        column: x => x.DefaultWorkCenterId,
                        principalTable: "organization_WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_Workstations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    WorkCenterId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_Workstations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_Workstations_organization_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalTable: "organization_WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "routing_Routings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProductId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Alternative = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProductionLineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    WorkCenterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProductVariantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MinLotSize = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    MaxLotSize = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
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
                    table.PrimaryKey("PK_routing_Routings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_routing_Routings_masterdata_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalTable: "masterdata_ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_routing_Routings_masterdata_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "masterdata_Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_routing_Routings_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_routing_Routings_organization_ProductionLines_ProductionLineId",
                        column: x => x.ProductionLineId,
                        principalTable: "organization_ProductionLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_routing_Routings_organization_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalTable: "organization_WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "workforce_OperatorQualifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    OperatorId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SkillId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Level = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    QualifiedOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: false),
                    ValidUntil = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    CertificateNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    TrainingReference = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    WorkCenterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Notes = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    GrantedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    GrantedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    RevokedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    RevokedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    RevokeReason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_workforce_OperatorQualifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_workforce_OperatorQualifications_masterdata_Operators_OperatorId",
                        column: x => x.OperatorId,
                        principalTable: "masterdata_Operators",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_workforce_OperatorQualifications_organization_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalTable: "organization_WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_workforce_OperatorQualifications_workforce_Skills_SkillId",
                        column: x => x.SkillId,
                        principalTable: "workforce_Skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_Machines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    WorkCenterId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    WorkstationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MachineType = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Manufacturer = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Model = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    SerialNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    CommissionedOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_Machines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_Machines_organization_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalTable: "organization_WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_Machines_organization_Workstations_WorkstationId",
                        column: x => x.WorkstationId,
                        principalTable: "organization_Workstations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "routing_RoutingRevisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RoutingId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SourceRevisionId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    RevisionCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ChangeDescription = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    SubmittedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ApprovedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ApprovedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ReviewComment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ChangeOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_routing_RoutingRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_routing_RoutingRevisions_engineering_ChangeOrders_ChangeOrderId",
                        column: x => x.ChangeOrderId,
                        principalTable: "engineering_ChangeOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_routing_RoutingRevisions_routing_Routings_RoutingId",
                        column: x => x.RoutingId,
                        principalTable: "routing_Routings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "automation_AndonCalls",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductionLineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    WorkCenterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Category = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Source = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    MachineAlarmId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Message = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    RaisedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    RaisedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    EscalationLevel = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    LastEscalatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    AcknowledgedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    AcknowledgedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ResolvedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ResolvedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    Resolution = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_automation_AndonCalls", x => x.Id);
                    table.ForeignKey(
                        name: "FK_automation_AndonCalls_organization_Machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "organization_Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_automation_AndonCalls_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_automation_AndonCalls_organization_ProductionLines_ProductionLineId",
                        column: x => x.ProductionLineId,
                        principalTable: "organization_ProductionLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_automation_AndonCalls_organization_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalTable: "organization_WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "machine_Connections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EdgeGatewayId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Protocol = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Endpoint = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Port = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    OptionsJson = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: true),
                    PollingIntervalMilliseconds = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    TimeoutMilliseconds = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ReconnectMinimumSeconds = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ReconnectMaximumSeconds = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AutoReportProduction = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsEnabled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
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
                    table.PrimaryKey("PK_machine_Connections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_Connections_machine_EdgeGateways_EdgeGatewayId",
                        column: x => x.EdgeGatewayId,
                        principalTable: "machine_EdgeGateways",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_machine_Connections_organization_Machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "organization_Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "machine_MachineStatus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    State = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    StateSinceUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    IsConnected = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsRunning = table.Column<bool>(type: "NUMBER(1)", nullable: true),
                    HasFault = table.Column<bool>(type: "NUMBER(1)", nullable: true),
                    IsInSetup = table.Column<bool>(type: "NUMBER(1)", nullable: true),
                    LastCycleTimeSeconds = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    LastCycleAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_MachineStatus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_MachineStatus_organization_Machines_Id",
                        column: x => x.Id,
                        principalTable: "organization_Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "machine_StateHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    State = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    StartUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    EndUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_StateHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_StateHistory_organization_Machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "organization_Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_Equipment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Class = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ParentEquipmentId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    WorkCenterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Manufacturer = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Model = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    SerialNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    AssetNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    CommissionedOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    DecommissionedOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    CalibrationIntervalDays = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    LastCalibratedOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    LastCalibrationResult = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    CalibrationDueOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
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
                    table.PrimaryKey("PK_masterdata_Equipment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_masterdata_Equipment_masterdata_Equipment_ParentEquipmentId",
                        column: x => x.ParentEquipmentId,
                        principalTable: "masterdata_Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_masterdata_Equipment_organization_Machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "organization_Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_masterdata_Equipment_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_masterdata_Equipment_organization_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalTable: "organization_WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_Tools",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ToolType = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    SerialNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    CalibrationDueOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    LifeLimit = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    LifeUnit = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    LifeWarningPercent = table.Column<int>(type: "NUMBER(10)", nullable: false, defaultValue: 90),
                    UsageCount = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalUsageCount = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    RegrindCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    LastUsedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    IsTorqueTool = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    TorqueMinimumNewtonMetres = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    TorqueMaximumNewtonMetres = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    CalibrationIntervalDays = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    LastCalibratedOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    LastCalibrationFailed = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AssignedMachineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    AssignedWorkCenterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    AssignedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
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
                    table.PrimaryKey("PK_masterdata_Tools", x => x.Id);
                    table.ForeignKey(
                        name: "FK_masterdata_Tools_organization_Machines_AssignedMachineId",
                        column: x => x.AssignedMachineId,
                        principalTable: "organization_Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_masterdata_Tools_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_masterdata_Tools_organization_WorkCenters_AssignedWorkCenterId",
                        column: x => x.AssignedWorkCenterId,
                        principalTable: "organization_WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "production_ProductionOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Source = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false, defaultValue: "Mes"),
                    Mode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ProductId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductVariantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductionLineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    BomId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    BomRevisionId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    RoutingId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RoutingRevisionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    UomId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Priority = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    PlannedStart = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DueDate = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ScheduledStart = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ScheduledEnd = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ActualStart = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ActualEnd = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    BatchNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    CustomerId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ExternalReference = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    OverDeliveryTolerancePercent = table.Column<decimal>(type: "DECIMAL(7,3)", precision: 7, scale: 3, nullable: false),
                    Notes = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    ParentOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MergedIntoOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ReworkOfOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    GoodQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    ScrapQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    ReworkQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    ReworkOrderedQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    StatusReason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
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
                    table.PrimaryKey("PK_production_ProductionOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_production_ProductionOrders_bom_BomRevisions_BomRevisionId",
                        column: x => x.BomRevisionId,
                        principalTable: "bom_BomRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_ProductionOrders_bom_Boms_BomId",
                        column: x => x.BomId,
                        principalTable: "bom_Boms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_ProductionOrders_masterdata_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "masterdata_Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_ProductionOrders_masterdata_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalTable: "masterdata_ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_ProductionOrders_masterdata_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "masterdata_Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_ProductionOrders_masterdata_UnitsOfMeasure_UomId",
                        column: x => x.UomId,
                        principalTable: "masterdata_UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_ProductionOrders_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_ProductionOrders_organization_ProductionLines_ProductionLineId",
                        column: x => x.ProductionLineId,
                        principalTable: "organization_ProductionLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_ProductionOrders_production_ProductionOrders_MergedIntoOrderId",
                        column: x => x.MergedIntoOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_ProductionOrders_production_ProductionOrders_ParentOrderId",
                        column: x => x.ParentOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_ProductionOrders_production_ProductionOrders_ReworkOfOrderId",
                        column: x => x.ReworkOfOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_ProductionOrders_routing_RoutingRevisions_RoutingRevisionId",
                        column: x => x.RoutingRevisionId,
                        principalTable: "routing_RoutingRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_ProductionOrders_routing_Routings_RoutingId",
                        column: x => x.RoutingId,
                        principalTable: "routing_Routings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "routing_OperationLinks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RoutingRevisionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PredecessorNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    SuccessorNumber = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_routing_OperationLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_routing_OperationLinks_routing_RoutingRevisions_RoutingRevisionId",
                        column: x => x.RoutingRevisionId,
                        principalTable: "routing_RoutingRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "machine_ConnectionStatus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    State = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    StateSinceUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastConnectedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastDataAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    LastError = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ReconnectCount = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_ConnectionStatus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_ConnectionStatus_machine_Connections_Id",
                        column: x => x.Id,
                        principalTable: "machine_Connections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "machine_Tags",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Address = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    DataType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Access = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Role = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ScaleFactor = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    Offset = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    Deadband = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    EngineeringUnit = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true),
                    IsHistorized = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsEnabled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    PointGroup = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_Tags", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_Tags_machine_Connections_ConnectionId",
                        column: x => x.ConnectionId,
                        principalTable: "machine_Connections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_EquipmentProperties",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EquipmentId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Value = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Unit = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_masterdata_EquipmentProperties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_masterdata_EquipmentProperties_masterdata_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "masterdata_Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "masterdata_Resources",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    WorkCenterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    EquipmentId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Units = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    HoursPerDay = table.Column<decimal>(type: "DECIMAL(5,2)", precision: 5, scale: 2, nullable: false),
                    EfficiencyPercent = table.Column<decimal>(type: "DECIMAL(7,3)", precision: 7, scale: 3, nullable: false),
                    CostRatePerHour = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    CurrencyCode = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: true),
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
                    table.PrimaryKey("PK_masterdata_Resources", x => x.Id);
                    table.ForeignKey(
                        name: "FK_masterdata_Resources_masterdata_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "masterdata_Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_masterdata_Resources_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_masterdata_Resources_organization_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalTable: "organization_WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_MaintenancePlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    EquipmentId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ToolId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Trigger = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IntervalDays = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    UsageInterval = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: true),
                    UsageUnit = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    LeadDays = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Priority = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    EstimatedMinutes = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    LastPerformedOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    MeterAtLastPerformance = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrentMeterReading = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    MeterReadAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    NextDueOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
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
                    table.PrimaryKey("PK_maintenance_MaintenancePlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_maintenance_MaintenancePlans_masterdata_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "masterdata_Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_MaintenancePlans_masterdata_Tools_ToolId",
                        column: x => x.ToolId,
                        principalTable: "masterdata_Tools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_MaintenancePlans_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_ToolUsage",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ToolId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    UsageCountAfter = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OrderNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    OrderOperationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OperationNumber = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OperatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    RecordedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_ToolUsage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_maintenance_ToolUsage_masterdata_Tools_ToolId",
                        column: x => x.ToolId,
                        principalTable: "masterdata_Tools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "emr_Headers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    EmrDefinitionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DefinitionCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    DefinitionName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    KeyText = table.Column<string>(type: "NVARCHAR2(400)", maxLength: 400, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OrderNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    RetentionDays = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    OpenedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    OpenedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    RetainUntilUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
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
                    table.PrimaryKey("PK_emr_Headers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_emr_Headers_emr_Definitions_EmrDefinitionId",
                        column: x => x.EmrDefinitionId,
                        principalTable: "emr_Definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_emr_Headers_production_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "material_Lots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LotNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Origin = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    StatusReason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    StatusChangedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    StatusChangedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CreatedFirstAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ManufacturedOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    ExpiresOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    SupplierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SupplierLotNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ReceiptReference = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ReceivedQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    Notes = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_material_Lots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_material_Lots_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_material_Lots_masterdata_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "masterdata_Suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_material_Lots_production_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pharmaceutical_BatchReviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    OrderNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    BatchNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    OpenedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ReviewedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ReviewCompletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DecidedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    DecidedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DecisionComment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    DecisionSignatureId = table.Column<Guid>(type: "RAW(16)", nullable: true),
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
                    table.PrimaryKey("PK_pharmaceutical_BatchReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_pharmaceutical_BatchReviews_production_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "production_OrderComponents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BomItemId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ItemNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    UomId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Category = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    RequiredQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    QuantityPerUnit = table.Column<decimal>(type: "DECIMAL(24,10)", precision: 24, scale: 10, nullable: false),
                    IsFixedQuantity = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ConsumedQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    OperationNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    IsBackflushed = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsCritical = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    LastConsumedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_production_OrderComponents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_production_OrderComponents_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_OrderComponents_masterdata_UnitsOfMeasure_UomId",
                        column: x => x.UomId,
                        principalTable: "masterdata_UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_OrderComponents_production_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "production_OrderEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Kind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    Actor = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Message = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    OperationNumber = table.Column<int>(type: "NUMBER(10)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_production_OrderEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_production_OrderEvents_production_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "machine_ActionGroupPoints",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ActionGroupId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TagId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    IsTrigger = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_ActionGroupPoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_ActionGroupPoints_machine_ActionGroups_ActionGroupId",
                        column: x => x.ActionGroupId,
                        principalTable: "machine_ActionGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_machine_ActionGroupPoints_machine_Tags_TagId",
                        column: x => x.TagId,
                        principalTable: "machine_Tags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "machine_AlarmRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    TagId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Condition = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Threshold = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Severity = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Message = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    RaiseAndon = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AndonCategory = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IsEnabled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_AlarmRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_AlarmRules_machine_Connections_ConnectionId",
                        column: x => x.ConnectionId,
                        principalTable: "machine_Connections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_machine_AlarmRules_machine_Tags_TagId",
                        column: x => x.TagId,
                        principalTable: "machine_Tags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "machine_Handshakes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    TriggerTagId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TriggerValue = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Action = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    AcknowledgeTagId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SuccessValue = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    FailureValue = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    IsEnabled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ModifiedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DeletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_Handshakes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_Handshakes_machine_Connections_ConnectionId",
                        column: x => x.ConnectionId,
                        principalTable: "machine_Connections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_machine_Handshakes_machine_Tags_AcknowledgeTagId",
                        column: x => x.AcknowledgeTagId,
                        principalTable: "machine_Tags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_machine_Handshakes_machine_Tags_TriggerTagId",
                        column: x => x.TriggerTagId,
                        principalTable: "machine_Tags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "machine_TagValues",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Value = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    NumericValue = table.Column<decimal>(type: "DECIMAL(28,8)", precision: 28, scale: 8, nullable: true),
                    Quality = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    SourceTimestampUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ReceivedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_TagValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_TagValues_machine_Tags_Id",
                        column: x => x.Id,
                        principalTable: "machine_Tags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "machine_WriteCommands",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EdgeGatewayId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TagId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Value = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Reason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    RequestedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    RequestedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    SentAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    Error = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_WriteCommands", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_WriteCommands_machine_Tags_TagId",
                        column: x => x.TagId,
                        principalTable: "machine_Tags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "production_OrderOperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RoutingOperationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OperationNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    WorkCenterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ResourceId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SetupTimeSeconds = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    CycleTimeSeconds = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    TeardownTimeSeconds = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    BaseQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    LaborCount = table.Column<decimal>(type: "DECIMAL(9,3)", precision: 9, scale: 3, nullable: false),
                    SkillCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    IsReportingPoint = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    WorkInstructions = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: true),
                    PredecessorNumbers = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    GoodQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    ScrapQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    ReworkQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    ScheduledStart = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ScheduledEnd = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ActualStart = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ActualEnd = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    AssignedMachineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    AssignedOperatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DispatchSequence = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    DispatchedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_production_OrderOperations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_production_OrderOperations_masterdata_Operators_AssignedOperatorId",
                        column: x => x.AssignedOperatorId,
                        principalTable: "masterdata_Operators",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_OrderOperations_masterdata_Resources_ResourceId",
                        column: x => x.ResourceId,
                        principalTable: "masterdata_Resources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_OrderOperations_organization_Machines_AssignedMachineId",
                        column: x => x.AssignedMachineId,
                        principalTable: "organization_Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_OrderOperations_organization_Machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "organization_Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_OrderOperations_organization_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalTable: "organization_WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_OrderOperations_production_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "routing_Operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RoutingRevisionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    OperationNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    OperationDefinitionId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    WorkCenterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ResourceId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SetupTimeSeconds = table.Column<decimal>(type: "DECIMAL(12,3)", precision: 12, scale: 3, nullable: false),
                    CycleTimeSeconds = table.Column<decimal>(type: "DECIMAL(12,3)", precision: 12, scale: 3, nullable: false),
                    TeardownTimeSeconds = table.Column<decimal>(type: "DECIMAL(12,3)", precision: 12, scale: 3, nullable: false),
                    BaseQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    TaktTimeSeconds = table.Column<decimal>(type: "DECIMAL(12,3)", precision: 12, scale: 3, nullable: true),
                    LaborCount = table.Column<decimal>(type: "DECIMAL(7,2)", precision: 7, scale: 2, nullable: false),
                    SkillCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    IsReportingPoint = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    WorkInstructions = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_routing_Operations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_routing_Operations_masterdata_Operations_OperationDefinitionId",
                        column: x => x.OperationDefinitionId,
                        principalTable: "masterdata_Operations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_routing_Operations_masterdata_Resources_ResourceId",
                        column: x => x.ResourceId,
                        principalTable: "masterdata_Resources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_routing_Operations_organization_Machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "organization_Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_routing_Operations_organization_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalTable: "organization_WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_routing_Operations_routing_RoutingRevisions_RoutingRevisionId",
                        column: x => x.RoutingRevisionId,
                        principalTable: "routing_RoutingRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_MaintenancePlanSpareParts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaintenancePlanId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_MaintenancePlanSpareParts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_maintenance_MaintenancePlanSpareParts_maintenance_MaintenancePlans_MaintenancePlanId",
                        column: x => x.MaintenancePlanId,
                        principalTable: "maintenance_MaintenancePlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_maintenance_MaintenancePlanSpareParts_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_MaintenancePlanTasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaintenancePlanId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    RequiresMeasurement = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Unit = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    LowerLimit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    UpperLimit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_MaintenancePlanTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_maintenance_MaintenancePlanTasks_maintenance_MaintenancePlans_MaintenancePlanId",
                        column: x => x.MaintenancePlanId,
                        principalTable: "maintenance_MaintenancePlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_WorkOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    EquipmentId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ToolId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Priority = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    DueOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    MaintenancePlanId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    AndonCallId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ReportedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ReportedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    AssignedTechnician = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    AssignedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    FailureStartedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    HoldReason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    CompletedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    RestoredAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    FailureCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Cause = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Remedy = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    CompletionNotes = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ClosedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CancelReason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_maintenance_WorkOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_maintenance_WorkOrders_automation_AndonCalls_AndonCallId",
                        column: x => x.AndonCallId,
                        principalTable: "automation_AndonCalls",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_WorkOrders_maintenance_MaintenancePlans_MaintenancePlanId",
                        column: x => x.MaintenancePlanId,
                        principalTable: "maintenance_MaintenancePlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_WorkOrders_masterdata_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "masterdata_Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_WorkOrders_masterdata_Tools_ToolId",
                        column: x => x.ToolId,
                        principalTable: "masterdata_Tools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_WorkOrders_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "emr_Annotations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EmrHeaderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EmrRecordId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Kind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Text = table.Column<string>(type: "NVARCHAR2(1500)", maxLength: 1500, nullable: true),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_emr_Annotations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_emr_Annotations_emr_Headers_EmrHeaderId",
                        column: x => x.EmrHeaderId,
                        principalTable: "emr_Headers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "emr_Records",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EmrHeaderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EmrRecordDefinitionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    BreakdownCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    IsException = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    EnforceSequence = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_emr_Records", x => x.Id);
                    table.ForeignKey(
                        name: "FK_emr_Records_emr_Headers_EmrHeaderId",
                        column: x => x.EmrHeaderId,
                        principalTable: "emr_Headers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "material_SerialNumbers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SerialNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    StorageLocationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProducedByOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ConsumedByOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    StatusReason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    LastMovedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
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
                    table.PrimaryKey("PK_material_SerialNumbers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_material_SerialNumbers_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_material_SerialNumbers_material_Lots_LotId",
                        column: x => x.LotId,
                        principalTable: "material_Lots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_material_SerialNumbers_organization_StorageLocations_StorageLocationId",
                        column: x => x.StorageLocationId,
                        principalTable: "organization_StorageLocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_material_SerialNumbers_production_ProductionOrders_ConsumedByOrderId",
                        column: x => x.ConsumedByOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_material_SerialNumbers_production_ProductionOrders_ProducedByOrderId",
                        column: x => x.ProducedByOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "quality_InspectionLots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    InspectionType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MaterialLotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SupplierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LotQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    UomId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Reference = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    InspectionPlanId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    PlanCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    PlanVersion = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CreatedByName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Verdict = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Decision = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    DecisionReason = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    DecidedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    DecidedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    NonconformanceId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    CancelReason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_quality_InspectionLots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quality_InspectionLots_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_InspectionLots_masterdata_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "masterdata_Suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_InspectionLots_masterdata_UnitsOfMeasure_UomId",
                        column: x => x.UomId,
                        principalTable: "masterdata_UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_InspectionLots_material_Lots_MaterialLotId",
                        column: x => x.MaterialLotId,
                        principalTable: "material_Lots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_InspectionLots_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_InspectionLots_production_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_InspectionLots_quality_InspectionPlans_InspectionPlanId",
                        column: x => x.InspectionPlanId,
                        principalTable: "quality_InspectionPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "warehouse_StockBalances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Version = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    StorageLocationId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    LastMovementAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_warehouse_StockBalances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_warehouse_StockBalances_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_warehouse_StockBalances_material_Lots_LotId",
                        column: x => x.LotId,
                        principalTable: "material_Lots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_warehouse_StockBalances_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_warehouse_StockBalances_organization_StorageLocations_StorageLocationId",
                        column: x => x.StorageLocationId,
                        principalTable: "organization_StorageLocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_warehouse_StockBalances_organization_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "organization_Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pharmaceutical_BatchReviewItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BatchRecordReviewId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Kind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    ReferenceType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ReferenceId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Result = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Comment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ReviewedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pharmaceutical_BatchReviewItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_pharmaceutical_BatchReviewItems_pharmaceutical_BatchReviews_BatchRecordReviewId",
                        column: x => x.BatchRecordReviewId,
                        principalTable: "pharmaceutical_BatchReviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "machine_Alarms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    AlarmRuleId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Message = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Severity = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    TriggerValue = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    RaisedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ClearedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    AcknowledgedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    AcknowledgedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    AndonCallId = table.Column<Guid>(type: "RAW(16)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_Alarms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_machine_Alarms_machine_AlarmRules_AlarmRuleId",
                        column: x => x.AlarmRuleId,
                        principalTable: "machine_AlarmRules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_machine_Alarms_organization_Machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "organization_Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "production_Confirmations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    OperationId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    OperationNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    WorkCenterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    GoodQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    ScrapQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    ReworkQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    ScrapReason = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ScrapReasonCodeId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ReworkReasonCodeId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OperatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MachineId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LaborMinutes = table.Column<decimal>(type: "DECIMAL(12,3)", precision: 12, scale: 3, nullable: true),
                    IsFinal = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Comment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ConfirmedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ConfirmedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ReversalOfId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsReversed = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_production_Confirmations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_production_Confirmations_masterdata_Operators_OperatorId",
                        column: x => x.OperatorId,
                        principalTable: "masterdata_Operators",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_Confirmations_organization_Machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "organization_Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_Confirmations_organization_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalTable: "organization_WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_Confirmations_production_Confirmations_ReversalOfId",
                        column: x => x.ReversalOfId,
                        principalTable: "production_Confirmations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_Confirmations_production_OrderOperations_OperationId",
                        column: x => x.OperationId,
                        principalTable: "production_OrderOperations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_production_Confirmations_production_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "routing_OperationTools",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RoutingOperationId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ToolId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ToolType = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    Notes = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_routing_OperationTools", x => x.Id);
                    table.ForeignKey(
                        name: "FK_routing_OperationTools_masterdata_Tools_ToolId",
                        column: x => x.ToolId,
                        principalTable: "masterdata_Tools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_routing_OperationTools_routing_Operations_RoutingOperationId",
                        column: x => x.RoutingOperationId,
                        principalTable: "routing_Operations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "routing_QualityCheckpoints",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RoutingOperationId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Characteristic = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    NominalValue = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    LowerLimit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    UpperLimit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    UomId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SamplingRule = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    IsMandatory = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    BlocksCompletion = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Instructions = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_routing_QualityCheckpoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_routing_QualityCheckpoints_masterdata_UnitsOfMeasure_UomId",
                        column: x => x.UomId,
                        principalTable: "masterdata_UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_routing_QualityCheckpoints_routing_Operations_RoutingOperationId",
                        column: x => x.RoutingOperationId,
                        principalTable: "routing_Operations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_CalibrationRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    EquipmentId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ToolId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    CalibratedOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: false),
                    PerformedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ExternalLaboratory = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    CertificateNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ReferenceStandard = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Notes = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    MaintenanceWorkOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Result = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    NextDueOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: true),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    RecordedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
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
                    table.PrimaryKey("PK_maintenance_CalibrationRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_maintenance_CalibrationRecords_maintenance_WorkOrders_MaintenanceWorkOrderId",
                        column: x => x.MaintenanceWorkOrderId,
                        principalTable: "maintenance_WorkOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_CalibrationRecords_masterdata_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "masterdata_Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_CalibrationRecords_masterdata_Tools_ToolId",
                        column: x => x.ToolId,
                        principalTable: "masterdata_Tools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_WorkOrderLabor",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaintenanceWorkOrderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Technician = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Minutes = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    WorkedOn = table.Column<string>(type: "NVARCHAR2(10)", nullable: false),
                    Note = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_WorkOrderLabor", x => x.Id);
                    table.ForeignKey(
                        name: "FK_maintenance_WorkOrderLabor_maintenance_WorkOrders_MaintenanceWorkOrderId",
                        column: x => x.MaintenanceWorkOrderId,
                        principalTable: "maintenance_WorkOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_WorkOrderSpareParts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaintenanceWorkOrderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PlannedQuantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    UsedQuantity = table.Column<decimal>(type: "DECIMAL(18,4)", precision: 18, scale: 4, nullable: false),
                    LastLotId = table.Column<Guid>(type: "RAW(16)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_WorkOrderSpareParts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_maintenance_WorkOrderSpareParts_maintenance_WorkOrders_MaintenanceWorkOrderId",
                        column: x => x.MaintenanceWorkOrderId,
                        principalTable: "maintenance_WorkOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_maintenance_WorkOrderSpareParts_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_WorkOrderTasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaintenanceWorkOrderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    RequiresMeasurement = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Unit = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    LowerLimit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    UpperLimit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    IsDone = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    MeasuredValue = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    IsWithinLimits = table.Column<bool>(type: "NUMBER(1)", nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    DoneAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    DoneBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_WorkOrderTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_maintenance_WorkOrderTasks_maintenance_WorkOrders_MaintenanceWorkOrderId",
                        column: x => x.MaintenanceWorkOrderId,
                        principalTable: "maintenance_WorkOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "emr_FieldValues",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EmrRecordId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    FieldName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    FieldType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    AllowNull = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AllowEdit = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Value = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_emr_FieldValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_emr_FieldValues_emr_Records_EmrRecordId",
                        column: x => x.EmrRecordId,
                        principalTable: "emr_Records",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "emr_Signatures",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EmrRecordId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    StepCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    SignatureClass = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    RoleName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    SequenceNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Timeline = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IsBlocking = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsRequested = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Reason = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    SignerUserId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SignerUserName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    SignedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    Comment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    RecordDigest = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    PreviousSignatureHash = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    SignatureHash = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    CancelledBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    CancelledAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_emr_Signatures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_emr_Signatures_emr_Records_EmrRecordId",
                        column: x => x.EmrRecordId,
                        principalTable: "emr_Records",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "traceability_GenealogyLinks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    OrderComponentId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SerialUnitId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    UomId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    FirstLinkedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    LastLinkedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_traceability_GenealogyLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_traceability_GenealogyLinks_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_traceability_GenealogyLinks_material_Lots_LotId",
                        column: x => x.LotId,
                        principalTable: "material_Lots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_traceability_GenealogyLinks_material_SerialNumbers_SerialUnitId",
                        column: x => x.SerialUnitId,
                        principalTable: "material_SerialNumbers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_traceability_GenealogyLinks_production_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "quality_InspectionResults",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    InspectionLotId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    InspectionCharacteristicId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Type = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    NominalValue = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    LowerLimit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    UpperLimit = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    UomId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Severity = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    IsMandatory = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsSpcRelevant = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    InspectionMethod = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Instructions = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    SampleSize = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AcceptanceNumber = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    InspectedCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    DefectiveCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MeanValue = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    MinimumValue = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    MaximumValue = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    Verdict = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    DefectCodeId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Comment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    RecordedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ResetCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    LastResetReason = table.Column<string>(type: "NVARCHAR2(800)", maxLength: 800, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quality_InspectionResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quality_InspectionResults_masterdata_UnitsOfMeasure_UomId",
                        column: x => x.UomId,
                        principalTable: "masterdata_UnitsOfMeasure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_InspectionResults_quality_DefectCodes_DefectCodeId",
                        column: x => x.DefectCodeId,
                        principalTable: "quality_DefectCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_InspectionResults_quality_InspectionLots_InspectionLotId",
                        column: x => x.InspectionLotId,
                        principalTable: "quality_InspectionLots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "quality_Nonconformances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Title = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: true),
                    Source = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Severity = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    DefectCodeId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    PlantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MaterialId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    MaterialLotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SerialUnitId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OrderOperationId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    InspectionLotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    QualityCheckpointId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SupplierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    CustomerId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    AffectedQuantity = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    ReasonCodeId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ContainmentAction = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ReportedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    ReportedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Disposition = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    DispositionReason = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    DispositionedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    DispositionedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ClosingComment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ClosedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    CorrectiveActionId = table.Column<Guid>(type: "RAW(16)", nullable: true),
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
                    table.PrimaryKey("PK_quality_Nonconformances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quality_Nonconformances_masterdata_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "masterdata_Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_Nonconformances_masterdata_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "masterdata_Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_Nonconformances_masterdata_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "masterdata_Suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_Nonconformances_material_Lots_MaterialLotId",
                        column: x => x.MaterialLotId,
                        principalTable: "material_Lots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_Nonconformances_material_SerialNumbers_SerialUnitId",
                        column: x => x.SerialUnitId,
                        principalTable: "material_SerialNumbers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_Nonconformances_organization_Plants_PlantId",
                        column: x => x.PlantId,
                        principalTable: "organization_Plants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_Nonconformances_production_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalTable: "production_ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_Nonconformances_quality_CorrectiveActions_CorrectiveActionId",
                        column: x => x.CorrectiveActionId,
                        principalTable: "quality_CorrectiveActions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_Nonconformances_quality_DefectCodes_DefectCodeId",
                        column: x => x.DefectCodeId,
                        principalTable: "quality_DefectCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quality_Nonconformances_quality_InspectionLots_InspectionLotId",
                        column: x => x.InspectionLotId,
                        principalTable: "quality_InspectionLots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_CalibrationPoints",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CalibrationRecordId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Sequence = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    NominalValue = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    Tolerance = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    Unit = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    AsFoundValue = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: false),
                    AsLeftValue = table.Column<decimal>(type: "DECIMAL(18,6)", precision: 18, scale: 6, nullable: true),
                    IsAsFoundInTolerance = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsAsLeftInTolerance = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_CalibrationPoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_maintenance_CalibrationPoints_maintenance_CalibrationRecords_CalibrationRecordId",
                        column: x => x.CalibrationRecordId,
                        principalTable: "maintenance_CalibrationRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "emr_FieldValueChanges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    EmrFieldValueId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    OldValue = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    NewValue = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    Reason = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ChangedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ChangedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_emr_FieldValueChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_emr_FieldValueChanges_emr_FieldValues_EmrFieldValueId",
                        column: x => x.EmrFieldValueId,
                        principalTable: "emr_FieldValues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "modeldefects_Defects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Number = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Model3DId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PartName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    MarkerPosition = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    DefectCodeId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DefectTypeCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ReasonCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ReasonCodeId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Severity = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,3)", precision: 18, scale: 3, nullable: false),
                    Notes = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ReportedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ComponentKind = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ComponentCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ProductionOrderNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    MaterialLotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LotNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    SerialUnitId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    SerialNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    InspectionLotId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    NonconformanceId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    NonconformanceNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    ResolutionComment = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ResolvedBy = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ResolvedAtUtc = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    HasPhoto = table.Column<bool>(type: "NUMBER(1)", nullable: false),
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
                    table.PrimaryKey("PK_modeldefects_Defects", x => x.Id);
                    table.ForeignKey(
                        name: "FK_modeldefects_Defects_models3d_Models_Model3DId",
                        column: x => x.Model3DId,
                        principalTable: "models3d_Models",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_modeldefects_Defects_quality_DefectCodes_DefectCodeId",
                        column: x => x.DefectCodeId,
                        principalTable: "quality_DefectCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_modeldefects_Defects_quality_Nonconformances_NonconformanceId",
                        column: x => x.NonconformanceId,
                        principalTable: "quality_Nonconformances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_modeldefects_Defects_reasoncodes_ReasonCodes_ReasonCodeId",
                        column: x => x.ReasonCodeId,
                        principalTable: "reasoncodes_ReasonCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "modeldefects_DefectPhotos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ModelDefectId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ContentType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Bytes = table.Column<byte[]>(type: "RAW(2000)", nullable: false),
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
                    table.PrimaryKey("PK_modeldefects_DefectPhotos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_modeldefects_DefectPhotos_modeldefects_Defects_ModelDefectId",
                        column: x => x.ModelDefectId,
                        principalTable: "modeldefects_Defects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_audit_AuditEntries_EntityType_EntityId",
                table: "audit_AuditEntries",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_audit_AuditEntries_TenantId_OccurredAtUtc",
                table: "audit_AuditEntries",
                columns: new[] { "TenantId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_automation_AndonCalls_MachineId",
                table: "automation_AndonCalls",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_automation_AndonCalls_PlantId_RaisedAtUtc",
                table: "automation_AndonCalls",
                columns: new[] { "PlantId", "RaisedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_automation_AndonCalls_ProductionLineId",
                table: "automation_AndonCalls",
                column: "ProductionLineId");

            migrationBuilder.CreateIndex(
                name: "IX_automation_AndonCalls_TenantId_Number",
                table: "automation_AndonCalls",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_automation_AndonCalls_TenantId_Status",
                table: "automation_AndonCalls",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_automation_AndonCalls_WorkCenterId",
                table: "automation_AndonCalls",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_automation_AndonEscalationRules_PlantId",
                table: "automation_AndonEscalationRules",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_automation_AndonEscalationRules_TenantId_Category_Level",
                table: "automation_AndonEscalationRules",
                columns: new[] { "TenantId", "Category", "Level" });

            migrationBuilder.CreateIndex(
                name: "IX_automotive_FmeaLines_FmeaStudyId_LineNumber",
                table: "automotive_FmeaLines",
                columns: new[] { "FmeaStudyId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_automotive_FmeaStudies_ProductId",
                table: "automotive_FmeaStudies",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_automotive_FmeaStudies_TenantId_Code",
                table: "automotive_FmeaStudies",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_automotive_PpapElements_PpapSubmissionId_Type",
                table: "automotive_PpapElements",
                columns: new[] { "PpapSubmissionId", "Type" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_automotive_PpapSubmissions_ProductId",
                table: "automotive_PpapSubmissions",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_automotive_PpapSubmissions_TenantId_Number",
                table: "automotive_PpapSubmissions",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"Number\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_automotive_PpapSubmissions_TenantId_ProductId",
                table: "automotive_PpapSubmissions",
                columns: new[] { "TenantId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_bom_BomItems_BomRevisionId_ItemNumber",
                table: "bom_BomItems",
                columns: new[] { "BomRevisionId", "ItemNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bom_BomItems_MaterialId",
                table: "bom_BomItems",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_bom_BomItems_UomId",
                table: "bom_BomItems",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_bom_BomItemSubstitutes_BomItemId_MaterialId",
                table: "bom_BomItemSubstitutes",
                columns: new[] { "BomItemId", "MaterialId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bom_BomItemSubstitutes_MaterialId",
                table: "bom_BomItemSubstitutes",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_bom_BomRevisions_BomId_RevisionCode",
                table: "bom_BomRevisions",
                columns: new[] { "BomId", "RevisionCode" },
                unique: true,
                filter: "\"RevisionCode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_bom_BomRevisions_BomId_Status",
                table: "bom_BomRevisions",
                columns: new[] { "BomId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_bom_BomRevisions_ChangeOrderId",
                table: "bom_BomRevisions",
                column: "ChangeOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_bom_Boms_BaseUomId",
                table: "bom_Boms",
                column: "BaseUomId");

            migrationBuilder.CreateIndex(
                name: "IX_bom_Boms_DerivedFromBomId",
                table: "bom_Boms",
                column: "DerivedFromBomId");

            migrationBuilder.CreateIndex(
                name: "IX_bom_Boms_PlantId",
                table: "bom_Boms",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_bom_Boms_ProductId",
                table: "bom_Boms",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_bom_Boms_ProductVariantId",
                table: "bom_Boms",
                column: "ProductVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_bom_Boms_TenantId_ProductId_Usage_PlantId_ProductVariantId_Alternative",
                table: "bom_Boms",
                columns: new[] { "TenantId", "ProductId", "Usage", "PlantId", "ProductVariantId", "Alternative" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_configuration_CalendarExceptions_CalendarId_Date",
                table: "configuration_CalendarExceptions",
                columns: new[] { "CalendarId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_configuration_Calendars_PlantId_Code",
                table: "configuration_Calendars",
                columns: new[] { "PlantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_configuration_Parameters_TenantId_Key_Scope_ScopeId",
                table: "configuration_Parameters",
                columns: new[] { "TenantId", "Key", "Scope", "ScopeId" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_configuration_Shifts_PlantId_Code",
                table: "configuration_Shifts",
                columns: new[] { "PlantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_custom_CustomDefinitions_TenantId_Kind_Code",
                table: "custom_CustomDefinitions",
                columns: new[] { "TenantId", "Kind", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_custom_CustomProjectEnablements_TenantId_ProjectCode_PlantId",
                table: "custom_CustomProjectEnablements",
                columns: new[] { "TenantId", "ProjectCode", "PlantId" });

            migrationBuilder.CreateIndex(
                name: "IX_custom_CustomTableRows_CustomTableId",
                table: "custom_CustomTableRows",
                column: "CustomTableId");

            migrationBuilder.CreateIndex(
                name: "IX_custom_CustomTableRows_TenantId_CustomTableId_CreatedAtUtc",
                table: "custom_CustomTableRows",
                columns: new[] { "TenantId", "CustomTableId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_documents_ControlledDocuments_TenantId_Code",
                table: "documents_ControlledDocuments",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_documents_DocumentAcknowledgements_DocumentId",
                table: "documents_DocumentAcknowledgements",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_documents_DocumentAcknowledgements_RevisionId_UserName",
                table: "documents_DocumentAcknowledgements",
                columns: new[] { "RevisionId", "UserName" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_documents_DocumentRevisions_DocumentId_Number",
                table: "documents_DocumentRevisions",
                columns: new[] { "DocumentId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_electronics_MoistureItems_MaterialId",
                table: "electronics_MoistureItems",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_electronics_MoistureItems_TenantId_Code",
                table: "electronics_MoistureItems",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_electronics_MoistureItems_TenantId_Status",
                table: "electronics_MoistureItems",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_electronics_SolderPasteJars_MaterialId",
                table: "electronics_SolderPasteJars",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_electronics_SolderPasteJars_TenantId_Code",
                table: "electronics_SolderPasteJars",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_electronics_SolderPasteJars_TenantId_Status",
                table: "electronics_SolderPasteJars",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_emr_Annotations_EmrHeaderId",
                table: "emr_Annotations",
                column: "EmrHeaderId");

            migrationBuilder.CreateIndex(
                name: "IX_emr_Definitions_TenantId_Code",
                table: "emr_Definitions",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_emr_FieldDefinitions_EmrRecordDefinitionId_Name",
                table: "emr_FieldDefinitions",
                columns: new[] { "EmrRecordDefinitionId", "Name" },
                unique: true,
                filter: "\"Name\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_emr_FieldValueChanges_EmrFieldValueId",
                table: "emr_FieldValueChanges",
                column: "EmrFieldValueId");

            migrationBuilder.CreateIndex(
                name: "IX_emr_FieldValues_EmrRecordId_FieldName",
                table: "emr_FieldValues",
                columns: new[] { "EmrRecordId", "FieldName" },
                unique: true,
                filter: "\"FieldName\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_emr_Headers_EmrDefinitionId",
                table: "emr_Headers",
                column: "EmrDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_emr_Headers_ProductionOrderId",
                table: "emr_Headers",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_emr_Headers_TenantId_EmrDefinitionId_KeyText",
                table: "emr_Headers",
                columns: new[] { "TenantId", "EmrDefinitionId", "KeyText" },
                unique: true,
                filter: "\"KeyText\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_emr_Headers_TenantId_Number",
                table: "emr_Headers",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"Number\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_emr_Headers_TenantId_Status",
                table: "emr_Headers",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_emr_RecordDefinitions_EmrDefinitionId_Name",
                table: "emr_RecordDefinitions",
                columns: new[] { "EmrDefinitionId", "Name" },
                unique: true,
                filter: "\"Name\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_emr_RecordDefinitions_SignatureDefinitionId",
                table: "emr_RecordDefinitions",
                column: "SignatureDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_emr_Records_EmrHeaderId",
                table: "emr_Records",
                column: "EmrHeaderId");

            migrationBuilder.CreateIndex(
                name: "IX_emr_SignatureDefinitions_TenantId_Code",
                table: "emr_SignatureDefinitions",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_emr_Signatures_EmrRecordId",
                table: "emr_Signatures",
                column: "EmrRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_emr_Signatures_RoleName_Status",
                table: "emr_Signatures",
                columns: new[] { "RoleName", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_emr_SignatureStepDefinitions_EmrSignatureDefinitionId_Code",
                table: "emr_SignatureStepDefinitions",
                columns: new[] { "EmrSignatureDefinitionId", "Code" },
                unique: true,
                filter: "\"Code\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_energy_EmissionFactors_EnergyType_UomCode_ValidFromUtc",
                table: "energy_EmissionFactors",
                columns: new[] { "EnergyType", "UomCode", "ValidFromUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_energy_EnergyMeters_TenantId_Code",
                table: "energy_EnergyMeters",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_energy_EnergyReadings_MeterId_ReadingAtUtc",
                table: "energy_EnergyReadings",
                columns: new[] { "MeterId", "ReadingAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_energy_EnergyReadings_ProductionOrderNumber",
                table: "energy_EnergyReadings",
                column: "ProductionOrderNumber");

            migrationBuilder.CreateIndex(
                name: "IX_engineering_ChangeOrderApprovals_ChangeOrderId_Sequence",
                table: "engineering_ChangeOrderApprovals",
                columns: new[] { "ChangeOrderId", "Sequence" });

            migrationBuilder.CreateIndex(
                name: "IX_engineering_ChangeOrderItems_ChangeOrderId_RevisionId",
                table: "engineering_ChangeOrderItems",
                columns: new[] { "ChangeOrderId", "RevisionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_engineering_ChangeOrderItems_RevisionId",
                table: "engineering_ChangeOrderItems",
                column: "RevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_engineering_ChangeOrders_TenantId_NoticeNumber",
                table: "engineering_ChangeOrders",
                columns: new[] { "TenantId", "NoticeNumber" },
                unique: true,
                filter: "\"IsDeleted\" = 0 AND \"NoticeNumber\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_engineering_ChangeOrders_TenantId_Number",
                table: "engineering_ChangeOrders",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_engineering_ChangeOrders_TenantId_Status",
                table: "engineering_ChangeOrders",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_gpm_Actions_DeploymentPackageId",
                table: "gpm_Actions",
                column: "DeploymentPackageId");

            migrationBuilder.CreateIndex(
                name: "IX_gpm_Actions_TenantId_EnvironmentId_ProjectCode_RequestedAtUtc",
                table: "gpm_Actions",
                columns: new[] { "TenantId", "EnvironmentId", "ProjectCode", "RequestedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_gpm_Actions_TenantId_Status_ScheduledForUtc",
                table: "gpm_Actions",
                columns: new[] { "TenantId", "Status", "ScheduledForUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_gpm_DeployedItems_TenantId_Kind_ItemCode",
                table: "gpm_DeployedItems",
                columns: new[] { "TenantId", "Kind", "ItemCode" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_gpm_EnvironmentBuilds_TenantId_EnvironmentId_ProjectCode",
                table: "gpm_EnvironmentBuilds",
                columns: new[] { "TenantId", "EnvironmentId", "ProjectCode" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_gpm_Environments_TenantId_Code",
                table: "gpm_Environments",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_gpm_ItemResults_DeploymentActionId",
                table: "gpm_ItemResults",
                column: "DeploymentActionId");

            migrationBuilder.CreateIndex(
                name: "IX_gpm_PackageDependencies_DeploymentPackageId_RequiredProjectCode_RequiredBuildNumber",
                table: "gpm_PackageDependencies",
                columns: new[] { "DeploymentPackageId", "RequiredProjectCode", "RequiredBuildNumber" },
                unique: true,
                filter: "\"RequiredProjectCode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_gpm_Packages_TenantId_ProjectCode_BuildNumber_SourceSite",
                table: "gpm_Packages",
                columns: new[] { "TenantId", "ProjectCode", "BuildNumber", "SourceSite" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_gpm_ProjectItems_DeploymentProjectId_Kind_ItemCode",
                table: "gpm_ProjectItems",
                columns: new[] { "DeploymentProjectId", "Kind", "ItemCode" },
                unique: true,
                filter: "\"ItemCode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_gpm_ProjectRequirements_DeploymentProjectId_RequiredProjectCode",
                table: "gpm_ProjectRequirements",
                columns: new[] { "DeploymentProjectId", "RequiredProjectCode" },
                unique: true,
                filter: "\"RequiredProjectCode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_gpm_Projects_TenantId_Code",
                table: "gpm_Projects",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_gpm_ServiceEvents_TenantId_ServiceId_OccurredAtUtc",
                table: "gpm_ServiceEvents",
                columns: new[] { "TenantId", "ServiceId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_gpm_Services_TenantId_Code",
                table: "gpm_Services",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_integration_FlowFields_FlowId_Sequence",
                table: "integration_FlowFields",
                columns: new[] { "FlowId", "Sequence" });

            migrationBuilder.CreateIndex(
                name: "IX_integration_Flows_ConnectionId",
                table: "integration_Flows",
                column: "ConnectionId");

            migrationBuilder.CreateIndex(
                name: "IX_integration_Flows_TenantId_ConnectionId_Direction_EntityType",
                table: "integration_Flows",
                columns: new[] { "TenantId", "ConnectionId", "Direction", "EntityType" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_integration_Messages_ConnectionId",
                table: "integration_Messages",
                column: "ConnectionId");

            migrationBuilder.CreateIndex(
                name: "IX_integration_Messages_TenantId_BusinessKey",
                table: "integration_Messages",
                columns: new[] { "TenantId", "BusinessKey" });

            migrationBuilder.CreateIndex(
                name: "IX_integration_Messages_TenantId_ConnectionId_Direction_IdempotencyKey",
                table: "integration_Messages",
                columns: new[] { "TenantId", "ConnectionId", "Direction", "IdempotencyKey" },
                unique: true,
                filter: "\"IsDeleted\" = 0 AND \"IdempotencyKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_integration_Messages_TenantId_ConnectionId_ReceivedAtUtc",
                table: "integration_Messages",
                columns: new[] { "TenantId", "ConnectionId", "ReceivedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_integration_Messages_TenantId_Status_NextAttemptAtUtc",
                table: "integration_Messages",
                columns: new[] { "TenantId", "Status", "NextAttemptAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_integration_SystemConnections_TenantId_Code",
                table: "integration_SystemConnections",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_kitting_KitLines_KitId_ComponentId",
                table: "kitting_KitLines",
                columns: new[] { "KitId", "ComponentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_kitting_Kits_ProductionOrderId",
                table: "kitting_Kits",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_kitting_Kits_Status",
                table: "kitting_Kits",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_kitting_Kits_TenantId_Number",
                table: "kitting_Kits",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_machine_ActionExecutions_ActionGroupId_CreatedAtUtc",
                table: "machine_ActionExecutions",
                columns: new[] { "ActionGroupId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_machine_ActionExecutions_Status_NextAttemptAtUtc",
                table: "machine_ActionExecutions",
                columns: new[] { "Status", "NextAttemptAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_machine_ActionExecutions_TenantId_CreatedAtUtc",
                table: "machine_ActionExecutions",
                columns: new[] { "TenantId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_machine_ActionGroupPoints_ActionGroupId_TagId",
                table: "machine_ActionGroupPoints",
                columns: new[] { "ActionGroupId", "TagId" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_machine_ActionGroupPoints_TagId",
                table: "machine_ActionGroupPoints",
                column: "TagId");

            migrationBuilder.CreateIndex(
                name: "IX_machine_ActionGroups_EdgeGatewayId",
                table: "machine_ActionGroups",
                column: "EdgeGatewayId");

            migrationBuilder.CreateIndex(
                name: "IX_machine_ActionGroups_TenantId_Code",
                table: "machine_ActionGroups",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_machine_Actions_ActionGroupId_Code",
                table: "machine_Actions",
                columns: new[] { "ActionGroupId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_machine_AlarmRules_ConnectionId_Code",
                table: "machine_AlarmRules",
                columns: new[] { "ConnectionId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_machine_AlarmRules_TagId",
                table: "machine_AlarmRules",
                column: "TagId");

            migrationBuilder.CreateIndex(
                name: "IX_machine_Alarms_AlarmRuleId_ClearedAtUtc",
                table: "machine_Alarms",
                columns: new[] { "AlarmRuleId", "ClearedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_machine_Alarms_MachineId_RaisedAtUtc",
                table: "machine_Alarms",
                columns: new[] { "MachineId", "RaisedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_machine_Connections_EdgeGatewayId",
                table: "machine_Connections",
                column: "EdgeGatewayId");

            migrationBuilder.CreateIndex(
                name: "IX_machine_Connections_MachineId",
                table: "machine_Connections",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_machine_Connections_TenantId_Code",
                table: "machine_Connections",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_machine_ConnectionStatus_MachineId",
                table: "machine_ConnectionStatus",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_machine_EdgeGateways_PlantId",
                table: "machine_EdgeGateways",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_machine_EdgeGateways_TenantId_Code",
                table: "machine_EdgeGateways",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_machine_Events_MachineId_OccurredAtUtc",
                table: "machine_Events",
                columns: new[] { "MachineId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_machine_Events_TenantId_OccurredAtUtc",
                table: "machine_Events",
                columns: new[] { "TenantId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_machine_GatewayBatches_EdgeGatewayId_BatchId",
                table: "machine_GatewayBatches",
                columns: new[] { "EdgeGatewayId", "BatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_machine_GatewayBatches_ReceivedAtUtc",
                table: "machine_GatewayBatches",
                column: "ReceivedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_machine_Handshakes_AcknowledgeTagId",
                table: "machine_Handshakes",
                column: "AcknowledgeTagId");

            migrationBuilder.CreateIndex(
                name: "IX_machine_Handshakes_ConnectionId_Code",
                table: "machine_Handshakes",
                columns: new[] { "ConnectionId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_machine_Handshakes_TriggerTagId",
                table: "machine_Handshakes",
                column: "TriggerTagId");

            migrationBuilder.CreateIndex(
                name: "IX_machine_StateHistory_MachineId_StartUtc",
                table: "machine_StateHistory",
                columns: new[] { "MachineId", "StartUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_machine_TagHistory_TagId_TimestampUtc",
                table: "machine_TagHistory",
                columns: new[] { "TagId", "TimestampUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_machine_TagHistory_TenantId_TimestampUtc",
                table: "machine_TagHistory",
                columns: new[] { "TenantId", "TimestampUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_machine_Tags_ConnectionId_Code",
                table: "machine_Tags",
                columns: new[] { "ConnectionId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_machine_TagValues_ConnectionId",
                table: "machine_TagValues",
                column: "ConnectionId");

            migrationBuilder.CreateIndex(
                name: "IX_machine_TagValues_MachineId",
                table: "machine_TagValues",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_machine_WriteCommands_EdgeGatewayId_Status",
                table: "machine_WriteCommands",
                columns: new[] { "EdgeGatewayId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_machine_WriteCommands_MachineId_RequestedAtUtc",
                table: "machine_WriteCommands",
                columns: new[] { "MachineId", "RequestedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_machine_WriteCommands_TagId",
                table: "machine_WriteCommands",
                column: "TagId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_CalibrationPoints_CalibrationRecordId_Sequence",
                table: "maintenance_CalibrationPoints",
                columns: new[] { "CalibrationRecordId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_CalibrationRecords_EquipmentId",
                table: "maintenance_CalibrationRecords",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_CalibrationRecords_MaintenanceWorkOrderId",
                table: "maintenance_CalibrationRecords",
                column: "MaintenanceWorkOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_CalibrationRecords_TenantId_EquipmentId_CalibratedOn",
                table: "maintenance_CalibrationRecords",
                columns: new[] { "TenantId", "EquipmentId", "CalibratedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_CalibrationRecords_TenantId_Number",
                table: "maintenance_CalibrationRecords",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_CalibrationRecords_TenantId_ToolId_CalibratedOn",
                table: "maintenance_CalibrationRecords",
                columns: new[] { "TenantId", "ToolId", "CalibratedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_CalibrationRecords_ToolId",
                table: "maintenance_CalibrationRecords",
                column: "ToolId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_MaintenancePlans_EquipmentId",
                table: "maintenance_MaintenancePlans",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_MaintenancePlans_PlantId",
                table: "maintenance_MaintenancePlans",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_MaintenancePlans_TenantId_Code",
                table: "maintenance_MaintenancePlans",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_MaintenancePlans_TenantId_EquipmentId",
                table: "maintenance_MaintenancePlans",
                columns: new[] { "TenantId", "EquipmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_MaintenancePlans_TenantId_IsActive_NextDueOn",
                table: "maintenance_MaintenancePlans",
                columns: new[] { "TenantId", "IsActive", "NextDueOn" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_MaintenancePlans_TenantId_ToolId",
                table: "maintenance_MaintenancePlans",
                columns: new[] { "TenantId", "ToolId" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_MaintenancePlans_ToolId",
                table: "maintenance_MaintenancePlans",
                column: "ToolId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_MaintenancePlanSpareParts_MaintenancePlanId_MaterialId",
                table: "maintenance_MaintenancePlanSpareParts",
                columns: new[] { "MaintenancePlanId", "MaterialId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_MaintenancePlanSpareParts_MaterialId",
                table: "maintenance_MaintenancePlanSpareParts",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_MaintenancePlanTasks_MaintenancePlanId_Sequence",
                table: "maintenance_MaintenancePlanTasks",
                columns: new[] { "MaintenancePlanId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_ToolUsage_ProductionOrderId",
                table: "maintenance_ToolUsage",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_ToolUsage_TenantId_RecordedAtUtc",
                table: "maintenance_ToolUsage",
                columns: new[] { "TenantId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_ToolUsage_TenantId_ToolId_RecordedAtUtc",
                table: "maintenance_ToolUsage",
                columns: new[] { "TenantId", "ToolId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_ToolUsage_ToolId",
                table: "maintenance_ToolUsage",
                column: "ToolId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrderLabor_MaintenanceWorkOrderId",
                table: "maintenance_WorkOrderLabor",
                column: "MaintenanceWorkOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrderLabor_Technician_WorkedOn",
                table: "maintenance_WorkOrderLabor",
                columns: new[] { "Technician", "WorkedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrders_AndonCallId",
                table: "maintenance_WorkOrders",
                column: "AndonCallId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrders_EquipmentId",
                table: "maintenance_WorkOrders",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrders_MaintenancePlanId",
                table: "maintenance_WorkOrders",
                column: "MaintenancePlanId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrders_PlantId",
                table: "maintenance_WorkOrders",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrders_TenantId_AssignedTechnician",
                table: "maintenance_WorkOrders",
                columns: new[] { "TenantId", "AssignedTechnician" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrders_TenantId_EquipmentId_Type",
                table: "maintenance_WorkOrders",
                columns: new[] { "TenantId", "EquipmentId", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrders_TenantId_MaintenancePlanId",
                table: "maintenance_WorkOrders",
                columns: new[] { "TenantId", "MaintenancePlanId" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrders_TenantId_Number",
                table: "maintenance_WorkOrders",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrders_TenantId_Status_DueOn",
                table: "maintenance_WorkOrders",
                columns: new[] { "TenantId", "Status", "DueOn" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrders_TenantId_ToolId",
                table: "maintenance_WorkOrders",
                columns: new[] { "TenantId", "ToolId" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrders_ToolId",
                table: "maintenance_WorkOrders",
                column: "ToolId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrderSpareParts_MaintenanceWorkOrderId_MaterialId",
                table: "maintenance_WorkOrderSpareParts",
                columns: new[] { "MaintenanceWorkOrderId", "MaterialId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrderSpareParts_MaterialId",
                table: "maintenance_WorkOrderSpareParts",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_WorkOrderTasks_MaintenanceWorkOrderId_Sequence",
                table: "maintenance_WorkOrderTasks",
                columns: new[] { "MaintenanceWorkOrderId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Customers_TenantId_Code",
                table: "masterdata_Customers",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Equipment_MachineId",
                table: "masterdata_Equipment",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Equipment_ParentEquipmentId",
                table: "masterdata_Equipment",
                column: "ParentEquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Equipment_PlantId",
                table: "masterdata_Equipment",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Equipment_TenantId_Code",
                table: "masterdata_Equipment",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Equipment_WorkCenterId",
                table: "masterdata_Equipment",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_EquipmentProperties_EquipmentId_Name",
                table: "masterdata_EquipmentProperties",
                columns: new[] { "EquipmentId", "Name" },
                unique: true,
                filter: "\"Name\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Materials_BaseUomId",
                table: "masterdata_Materials",
                column: "BaseUomId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Materials_ProductFamilyId",
                table: "masterdata_Materials",
                column: "ProductFamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Materials_TenantId_Code",
                table: "masterdata_Materials",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Materials_TenantId_Type_Status",
                table: "masterdata_Materials",
                columns: new[] { "TenantId", "Type", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Operations_DefaultWorkCenterId",
                table: "masterdata_Operations",
                column: "DefaultWorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Operations_TenantId_Code",
                table: "masterdata_Operations",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Operators_PlantId",
                table: "masterdata_Operators",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Operators_TenantId_BadgeId",
                table: "masterdata_Operators",
                columns: new[] { "TenantId", "BadgeId" });

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Operators_TenantId_EmployeeNumber",
                table: "masterdata_Operators",
                columns: new[] { "TenantId", "EmployeeNumber" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_ProductFamilies_TenantId_Code",
                table: "masterdata_ProductFamilies",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_ProductRevisions_ProductId_RevisionCode",
                table: "masterdata_ProductRevisions",
                columns: new[] { "ProductId", "RevisionCode" },
                unique: true,
                filter: "\"RevisionCode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Products_BaseUomId",
                table: "masterdata_Products",
                column: "BaseUomId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Products_MaterialId",
                table: "masterdata_Products",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Products_ProductFamilyId",
                table: "masterdata_Products",
                column: "ProductFamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Products_TenantId_Code",
                table: "masterdata_Products",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_ProductVariants_ProductId_Code",
                table: "masterdata_ProductVariants",
                columns: new[] { "ProductId", "Code" },
                unique: true,
                filter: "\"Code\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Resources_EquipmentId",
                table: "masterdata_Resources",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Resources_PlantId",
                table: "masterdata_Resources",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Resources_TenantId_Code",
                table: "masterdata_Resources",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Resources_WorkCenterId",
                table: "masterdata_Resources",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Suppliers_TenantId_Code",
                table: "masterdata_Suppliers",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Tools_AssignedMachineId",
                table: "masterdata_Tools",
                column: "AssignedMachineId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Tools_AssignedWorkCenterId",
                table: "masterdata_Tools",
                column: "AssignedWorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Tools_PlantId",
                table: "masterdata_Tools",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Tools_TenantId_AssignedMachineId",
                table: "masterdata_Tools",
                columns: new[] { "TenantId", "AssignedMachineId" });

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_Tools_TenantId_Code",
                table: "masterdata_Tools",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_UnitsOfMeasure_TenantId_Code",
                table: "masterdata_UnitsOfMeasure",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_UomConversions_FromUomId_ToUomId",
                table: "masterdata_UomConversions",
                columns: new[] { "FromUomId", "ToUomId" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_masterdata_UomConversions_ToUomId",
                table: "masterdata_UomConversions",
                column: "ToUomId");

            migrationBuilder.CreateIndex(
                name: "IX_material_Lots_MaterialId",
                table: "material_Lots",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_material_Lots_ProductionOrderId",
                table: "material_Lots",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_material_Lots_SupplierId",
                table: "material_Lots",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_material_Lots_TenantId_LotNumber",
                table: "material_Lots",
                columns: new[] { "TenantId", "LotNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_material_Lots_TenantId_MaterialId_LotNumber",
                table: "material_Lots",
                columns: new[] { "TenantId", "MaterialId", "LotNumber" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_material_Lots_TenantId_Status_ExpiresOn",
                table: "material_Lots",
                columns: new[] { "TenantId", "Status", "ExpiresOn" });

            migrationBuilder.CreateIndex(
                name: "IX_material_SerialNumbers_ConsumedByOrderId",
                table: "material_SerialNumbers",
                column: "ConsumedByOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_material_SerialNumbers_LotId",
                table: "material_SerialNumbers",
                column: "LotId");

            migrationBuilder.CreateIndex(
                name: "IX_material_SerialNumbers_MaterialId",
                table: "material_SerialNumbers",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_material_SerialNumbers_ProducedByOrderId",
                table: "material_SerialNumbers",
                column: "ProducedByOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_material_SerialNumbers_StorageLocationId",
                table: "material_SerialNumbers",
                column: "StorageLocationId");

            migrationBuilder.CreateIndex(
                name: "IX_material_SerialNumbers_TenantId_MaterialId_SerialNumber",
                table: "material_SerialNumbers",
                columns: new[] { "TenantId", "MaterialId", "SerialNumber" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_material_SerialNumbers_TenantId_SerialNumber",
                table: "material_SerialNumbers",
                columns: new[] { "TenantId", "SerialNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_modeldefects_ComponentMappings_Model3DId",
                table: "modeldefects_ComponentMappings",
                column: "Model3DId");

            migrationBuilder.CreateIndex(
                name: "IX_modeldefects_ComponentMappings_TargetKind_TargetCode",
                table: "modeldefects_ComponentMappings",
                columns: new[] { "TargetKind", "TargetCode" });

            migrationBuilder.CreateIndex(
                name: "IX_modeldefects_ComponentMappings_TenantId_Model3DId_PartName_TargetKind",
                table: "modeldefects_ComponentMappings",
                columns: new[] { "TenantId", "Model3DId", "PartName", "TargetKind" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_modeldefects_DefectPhotos_ModelDefectId",
                table: "modeldefects_DefectPhotos",
                column: "ModelDefectId");

            migrationBuilder.CreateIndex(
                name: "IX_modeldefects_DefectPhotos_TenantId_ModelDefectId",
                table: "modeldefects_DefectPhotos",
                columns: new[] { "TenantId", "ModelDefectId" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_modeldefects_Defects_DefectCodeId",
                table: "modeldefects_Defects",
                column: "DefectCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_modeldefects_Defects_LotNumber",
                table: "modeldefects_Defects",
                column: "LotNumber");

            migrationBuilder.CreateIndex(
                name: "IX_modeldefects_Defects_Model3DId_OccurredAtUtc",
                table: "modeldefects_Defects",
                columns: new[] { "Model3DId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_modeldefects_Defects_Model3DId_PartName",
                table: "modeldefects_Defects",
                columns: new[] { "Model3DId", "PartName" });

            migrationBuilder.CreateIndex(
                name: "IX_modeldefects_Defects_NonconformanceId",
                table: "modeldefects_Defects",
                column: "NonconformanceId");

            migrationBuilder.CreateIndex(
                name: "IX_modeldefects_Defects_ProductionOrderNumber",
                table: "modeldefects_Defects",
                column: "ProductionOrderNumber");

            migrationBuilder.CreateIndex(
                name: "IX_modeldefects_Defects_ReasonCodeId",
                table: "modeldefects_Defects",
                column: "ReasonCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_modeldefects_Defects_TenantId_Number",
                table: "modeldefects_Defects",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_models3d_Annotations_Model3DId_StepNumber",
                table: "models3d_Annotations",
                columns: new[] { "Model3DId", "StepNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_models3d_Contents_Model3DId",
                table: "models3d_Contents",
                column: "Model3DId");

            migrationBuilder.CreateIndex(
                name: "IX_models3d_Contents_TenantId_Model3DId",
                table: "models3d_Contents",
                columns: new[] { "TenantId", "Model3DId" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_models3d_Links_Model3DId_TargetKind_TargetCode",
                table: "models3d_Links",
                columns: new[] { "Model3DId", "TargetKind", "TargetCode" },
                unique: true,
                filter: "\"TargetCode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_models3d_Links_TargetKind_TargetCode",
                table: "models3d_Links",
                columns: new[] { "TargetKind", "TargetCode" });

            migrationBuilder.CreateIndex(
                name: "IX_models3d_Models_TenantId_Code",
                table: "models3d_Models",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_notification_Notifications_EmailRequested_EmailSentAtUtc",
                table: "notification_Notifications",
                columns: new[] { "EmailRequested", "EmailSentAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_notification_Notifications_UserId_ReadAtUtc_CreatedAtUtc",
                table: "notification_Notifications",
                columns: new[] { "UserId", "ReadAtUtc", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_BusinessUnits_CompanyId_Code",
                table: "organization_BusinessUnits",
                columns: new[] { "CompanyId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_organization_BusinessUnits_TenantId",
                table: "organization_BusinessUnits",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Companies_TenantId",
                table: "organization_Companies",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Companies_TenantId_Code",
                table: "organization_Companies",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Departments_PlantId_Code",
                table: "organization_Departments",
                columns: new[] { "PlantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Departments_TenantId",
                table: "organization_Departments",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Factories_PlantId_Code",
                table: "organization_Factories",
                columns: new[] { "PlantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Factories_TenantId",
                table: "organization_Factories",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Machines_TenantId",
                table: "organization_Machines",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Machines_TenantId_Code",
                table: "organization_Machines",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Machines_WorkCenterId",
                table: "organization_Machines",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Machines_WorkstationId",
                table: "organization_Machines",
                column: "WorkstationId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Plants_BusinessUnitId",
                table: "organization_Plants",
                column: "BusinessUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Plants_CompanyId_Code",
                table: "organization_Plants",
                columns: new[] { "CompanyId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Plants_TenantId",
                table: "organization_Plants",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_ProductionAreas_FactoryId_Code",
                table: "organization_ProductionAreas",
                columns: new[] { "FactoryId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_organization_ProductionAreas_TenantId",
                table: "organization_ProductionAreas",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_ProductionLines_ProductionAreaId_Code",
                table: "organization_ProductionLines",
                columns: new[] { "ProductionAreaId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_organization_ProductionLines_TenantId",
                table: "organization_ProductionLines",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_StorageLocations_ParentLocationId",
                table: "organization_StorageLocations",
                column: "ParentLocationId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_StorageLocations_TenantId",
                table: "organization_StorageLocations",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_StorageLocations_WarehouseId_Code",
                table: "organization_StorageLocations",
                columns: new[] { "WarehouseId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Tenants_Code",
                table: "organization_Tenants",
                column: "Code",
                unique: true,
                filter: "\"Code\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Warehouses_PlantId_Code",
                table: "organization_Warehouses",
                columns: new[] { "PlantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Warehouses_TenantId",
                table: "organization_Warehouses",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_WorkCenters_ProductionLineId_Code",
                table: "organization_WorkCenters",
                columns: new[] { "ProductionLineId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_organization_WorkCenters_TenantId",
                table: "organization_WorkCenters",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Workstations_TenantId",
                table: "organization_Workstations",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_organization_Workstations_WorkCenterId_Code",
                table: "organization_Workstations",
                columns: new[] { "WorkCenterId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_pharmaceutical_BatchReviewItems_BatchRecordReviewId",
                table: "pharmaceutical_BatchReviewItems",
                column: "BatchRecordReviewId");

            migrationBuilder.CreateIndex(
                name: "IX_pharmaceutical_BatchReviews_ProductionOrderId",
                table: "pharmaceutical_BatchReviews",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_pharmaceutical_BatchReviews_TenantId_Number",
                table: "pharmaceutical_BatchReviews",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"Number\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_pharmaceutical_BatchReviews_TenantId_ProductionOrderId",
                table: "pharmaceutical_BatchReviews",
                columns: new[] { "TenantId", "ProductionOrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_pharmaceutical_ElectronicSignatures_TenantId_EntityType_EntityId_SignedAtUtc",
                table: "pharmaceutical_ElectronicSignatures",
                columns: new[] { "TenantId", "EntityType", "EntityId", "SignedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_processengine_BusinessRules_PlantId",
                table: "processengine_BusinessRules",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_processengine_BusinessRules_TenantId_Code",
                table: "processengine_BusinessRules",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_processengine_BusinessRules_TenantId_TriggerPoint_Status_Priority",
                table: "processengine_BusinessRules",
                columns: new[] { "TenantId", "TriggerPoint", "Status", "Priority" });

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessDefinitions_PlantId",
                table: "processengine_ProcessDefinitions",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessDefinitions_TenantId_Code",
                table: "processengine_ProcessDefinitions",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessDefinitions_TenantId_IsTemplate",
                table: "processengine_ProcessDefinitions",
                columns: new[] { "TenantId", "IsTemplate" });

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessDefinitionVersions_ProcessDefinitionId_VersionNumber",
                table: "processengine_ProcessDefinitionVersions",
                columns: new[] { "ProcessDefinitionId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessInstances_ParentInstanceId",
                table: "processengine_ProcessInstances",
                column: "ParentInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessInstances_PlantId",
                table: "processengine_ProcessInstances",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessInstances_ProcessDefinitionId",
                table: "processengine_ProcessInstances",
                column: "ProcessDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessInstances_ProcessDefinitionVersionId",
                table: "processengine_ProcessInstances",
                column: "ProcessDefinitionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessInstances_TenantId_BusinessKey",
                table: "processengine_ProcessInstances",
                columns: new[] { "TenantId", "BusinessKey" });

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessInstances_TenantId_Number",
                table: "processengine_ProcessInstances",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"Number\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessInstances_TenantId_ProcessDefinitionId_StartedAtUtc",
                table: "processengine_ProcessInstances",
                columns: new[] { "TenantId", "ProcessDefinitionId", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessInstances_TenantId_Status_StartedAtUtc",
                table: "processengine_ProcessInstances",
                columns: new[] { "TenantId", "Status", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessStepRecords_ProcessInstanceId_Sequence",
                table: "processengine_ProcessStepRecords",
                columns: new[] { "ProcessInstanceId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessStepRecords_TenantId_FinishedAtUtc",
                table: "processengine_ProcessStepRecords",
                columns: new[] { "TenantId", "FinishedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessTasks_ChildInstanceId",
                table: "processengine_ProcessTasks",
                column: "ChildInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessTasks_ProcessInstanceId",
                table: "processengine_ProcessTasks",
                column: "ProcessInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessTasks_TenantId_Status_AssignedRole",
                table: "processengine_ProcessTasks",
                columns: new[] { "TenantId", "Status", "AssignedRole" });

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessTasks_TenantId_Status_EventName_CorrelationKey",
                table: "processengine_ProcessTasks",
                columns: new[] { "TenantId", "Status", "EventName", "CorrelationKey" });

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessTasks_TenantId_Status_Kind_DueAtUtc",
                table: "processengine_ProcessTasks",
                columns: new[] { "TenantId", "Status", "Kind", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessTriggers_ProcessDefinitionId",
                table: "processengine_ProcessTriggers",
                column: "ProcessDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessTriggers_TenantId_EventName",
                table: "processengine_ProcessTriggers",
                columns: new[] { "TenantId", "EventName" });

            migrationBuilder.CreateIndex(
                name: "IX_processengine_ProcessTriggers_TenantId_Kind_IsActive_NextRunAtUtc",
                table: "processengine_ProcessTriggers",
                columns: new[] { "TenantId", "Kind", "IsActive", "NextRunAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_processengine_RuleEvaluations_TenantId_EvaluatedAtUtc",
                table: "processengine_RuleEvaluations",
                columns: new[] { "TenantId", "EvaluatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_processengine_RuleEvaluations_TenantId_RuleCode_EvaluatedAtUtc",
                table: "processengine_RuleEvaluations",
                columns: new[] { "TenantId", "RuleCode", "EvaluatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_production_Confirmations_ConfirmedAtUtc_WorkCenterId",
                table: "production_Confirmations",
                columns: new[] { "ConfirmedAtUtc", "WorkCenterId" });

            migrationBuilder.CreateIndex(
                name: "IX_production_Confirmations_MachineId",
                table: "production_Confirmations",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_production_Confirmations_OperationId",
                table: "production_Confirmations",
                column: "OperationId");

            migrationBuilder.CreateIndex(
                name: "IX_production_Confirmations_OperatorId",
                table: "production_Confirmations",
                column: "OperatorId");

            migrationBuilder.CreateIndex(
                name: "IX_production_Confirmations_ProductionOrderId",
                table: "production_Confirmations",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_production_Confirmations_ReversalOfId",
                table: "production_Confirmations",
                column: "ReversalOfId");

            migrationBuilder.CreateIndex(
                name: "IX_production_Confirmations_ScrapReasonCodeId",
                table: "production_Confirmations",
                column: "ScrapReasonCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_production_Confirmations_WorkCenterId",
                table: "production_Confirmations",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_production_OrderComponents_MaterialId",
                table: "production_OrderComponents",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_production_OrderComponents_ProductionOrderId",
                table: "production_OrderComponents",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_production_OrderComponents_UomId",
                table: "production_OrderComponents",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_production_OrderEvents_OccurredAtUtc",
                table: "production_OrderEvents",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_production_OrderEvents_ProductionOrderId_OccurredAtUtc",
                table: "production_OrderEvents",
                columns: new[] { "ProductionOrderId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_production_OrderOperations_AssignedMachineId",
                table: "production_OrderOperations",
                column: "AssignedMachineId");

            migrationBuilder.CreateIndex(
                name: "IX_production_OrderOperations_AssignedOperatorId",
                table: "production_OrderOperations",
                column: "AssignedOperatorId");

            migrationBuilder.CreateIndex(
                name: "IX_production_OrderOperations_MachineId",
                table: "production_OrderOperations",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_production_OrderOperations_ProductionOrderId_OperationNumber",
                table: "production_OrderOperations",
                columns: new[] { "ProductionOrderId", "OperationNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_production_OrderOperations_ResourceId",
                table: "production_OrderOperations",
                column: "ResourceId");

            migrationBuilder.CreateIndex(
                name: "IX_production_OrderOperations_WorkCenterId_Status",
                table: "production_OrderOperations",
                columns: new[] { "WorkCenterId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_BomId",
                table: "production_ProductionOrders",
                column: "BomId");

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_BomRevisionId",
                table: "production_ProductionOrders",
                column: "BomRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_CustomerId",
                table: "production_ProductionOrders",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_MergedIntoOrderId",
                table: "production_ProductionOrders",
                column: "MergedIntoOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_ParentOrderId",
                table: "production_ProductionOrders",
                column: "ParentOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_PlantId",
                table: "production_ProductionOrders",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_ProductId",
                table: "production_ProductionOrders",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_ProductionLineId",
                table: "production_ProductionOrders",
                column: "ProductionLineId");

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_ProductVariantId",
                table: "production_ProductionOrders",
                column: "ProductVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_ReworkOfOrderId",
                table: "production_ProductionOrders",
                column: "ReworkOfOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_RoutingId",
                table: "production_ProductionOrders",
                column: "RoutingId");

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_RoutingRevisionId",
                table: "production_ProductionOrders",
                column: "RoutingRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_TenantId_DueDate",
                table: "production_ProductionOrders",
                columns: new[] { "TenantId", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_TenantId_Number",
                table: "production_ProductionOrders",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_TenantId_ProductId",
                table: "production_ProductionOrders",
                columns: new[] { "TenantId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_TenantId_Status_PlantId",
                table: "production_ProductionOrders",
                columns: new[] { "TenantId", "Status", "PlantId" });

            migrationBuilder.CreateIndex(
                name: "IX_production_ProductionOrders_UomId",
                table: "production_ProductionOrders",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_CapaActions_CorrectiveActionId",
                table: "quality_CapaActions",
                column: "CorrectiveActionId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_CorrectiveActions_PlantId",
                table: "quality_CorrectiveActions",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_CorrectiveActions_TenantId_Number",
                table: "quality_CorrectiveActions",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_quality_CorrectiveActions_TenantId_Status_DueDate",
                table: "quality_CorrectiveActions",
                columns: new[] { "TenantId", "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_quality_DefectCodes_TenantId_Code",
                table: "quality_DefectCodes",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionCharacteristics_InspectionPlanId_Sequence",
                table: "quality_InspectionCharacteristics",
                columns: new[] { "InspectionPlanId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionCharacteristics_SamplingPlanId",
                table: "quality_InspectionCharacteristics",
                column: "SamplingPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionCharacteristics_UomId",
                table: "quality_InspectionCharacteristics",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionLots_InspectionPlanId",
                table: "quality_InspectionLots",
                column: "InspectionPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionLots_MaterialId",
                table: "quality_InspectionLots",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionLots_MaterialLotId",
                table: "quality_InspectionLots",
                column: "MaterialLotId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionLots_PlantId",
                table: "quality_InspectionLots",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionLots_ProductionOrderId",
                table: "quality_InspectionLots",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionLots_SupplierId",
                table: "quality_InspectionLots",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionLots_TenantId_Number",
                table: "quality_InspectionLots",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionLots_TenantId_Status_InspectionType",
                table: "quality_InspectionLots",
                columns: new[] { "TenantId", "Status", "InspectionType" });

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionLots_TenantId_SupplierId_CreatedOnUtc",
                table: "quality_InspectionLots",
                columns: new[] { "TenantId", "SupplierId", "CreatedOnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionLots_UomId",
                table: "quality_InspectionLots",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionPlans_MaterialId",
                table: "quality_InspectionPlans",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionPlans_PlantId",
                table: "quality_InspectionPlans",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionPlans_SupplierId",
                table: "quality_InspectionPlans",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionPlans_TenantId_Code_PlanVersion",
                table: "quality_InspectionPlans",
                columns: new[] { "TenantId", "Code", "PlanVersion" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionPlans_TenantId_MaterialId_InspectionType_Status",
                table: "quality_InspectionPlans",
                columns: new[] { "TenantId", "MaterialId", "InspectionType", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionResults_DefectCodeId",
                table: "quality_InspectionResults",
                column: "DefectCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionResults_InspectionCharacteristicId",
                table: "quality_InspectionResults",
                column: "InspectionCharacteristicId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionResults_InspectionLotId_Sequence",
                table: "quality_InspectionResults",
                columns: new[] { "InspectionLotId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_quality_InspectionResults_UomId",
                table: "quality_InspectionResults",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_Measurements_InspectionCharacteristicId_RecordedAtUtc",
                table: "quality_Measurements",
                columns: new[] { "InspectionCharacteristicId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_quality_Measurements_InspectionResultId",
                table: "quality_Measurements",
                column: "InspectionResultId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_Measurements_OrderOperationId_QualityCheckpointId",
                table: "quality_Measurements",
                columns: new[] { "OrderOperationId", "QualityCheckpointId" });

            migrationBuilder.CreateIndex(
                name: "IX_quality_Measurements_QualityCheckpointId_RecordedAtUtc",
                table: "quality_Measurements",
                columns: new[] { "QualityCheckpointId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_quality_Measurements_TenantId_RecordedAtUtc",
                table: "quality_Measurements",
                columns: new[] { "TenantId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_quality_Nonconformances_CorrectiveActionId",
                table: "quality_Nonconformances",
                column: "CorrectiveActionId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_Nonconformances_CustomerId",
                table: "quality_Nonconformances",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_Nonconformances_DefectCodeId",
                table: "quality_Nonconformances",
                column: "DefectCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_Nonconformances_InspectionLotId",
                table: "quality_Nonconformances",
                column: "InspectionLotId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_Nonconformances_MaterialId",
                table: "quality_Nonconformances",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_Nonconformances_MaterialLotId",
                table: "quality_Nonconformances",
                column: "MaterialLotId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_Nonconformances_PlantId",
                table: "quality_Nonconformances",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_Nonconformances_ProductionOrderId",
                table: "quality_Nonconformances",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_Nonconformances_ReasonCodeId",
                table: "quality_Nonconformances",
                column: "ReasonCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_Nonconformances_SerialUnitId",
                table: "quality_Nonconformances",
                column: "SerialUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_Nonconformances_SupplierId",
                table: "quality_Nonconformances",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_Nonconformances_TenantId_Number",
                table: "quality_Nonconformances",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_quality_Nonconformances_TenantId_Status_Severity",
                table: "quality_Nonconformances",
                columns: new[] { "TenantId", "Status", "Severity" });

            migrationBuilder.CreateIndex(
                name: "IX_quality_Nonconformances_TenantId_SupplierId_ReportedAtUtc",
                table: "quality_Nonconformances",
                columns: new[] { "TenantId", "SupplierId", "ReportedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_quality_RootCauses_CorrectiveActionId",
                table: "quality_RootCauses",
                column: "CorrectiveActionId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_SamplingPlanRows_SamplingPlanId_FromLotSize",
                table: "quality_SamplingPlanRows",
                columns: new[] { "SamplingPlanId", "FromLotSize" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_quality_SamplingPlans_TenantId_Code",
                table: "quality_SamplingPlans",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_reasoncodes_ReasonCodes_Category_IsActive",
                table: "reasoncodes_ReasonCodes",
                columns: new[] { "Category", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_reasoncodes_ReasonCodes_ParentId",
                table: "reasoncodes_ReasonCodes",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_reasoncodes_ReasonCodes_TenantId_Code",
                table: "reasoncodes_ReasonCodes",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_reasoncodes_Translations_ReasonCodeId_Culture",
                table: "reasoncodes_Translations",
                columns: new[] { "ReasonCodeId", "Culture" },
                unique: true,
                filter: "\"Culture\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_reasoncodes_Usages_Category_OccurredAtUtc",
                table: "reasoncodes_Usages",
                columns: new[] { "Category", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_reasoncodes_Usages_MachineId",
                table: "reasoncodes_Usages",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_reasoncodes_Usages_NonconformanceId",
                table: "reasoncodes_Usages",
                column: "NonconformanceId");

            migrationBuilder.CreateIndex(
                name: "IX_reasoncodes_Usages_ReasonCodeId_OccurredAtUtc",
                table: "reasoncodes_Usages",
                columns: new[] { "ReasonCodeId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_reasoncodes_Usages_SourceType_SourceId",
                table: "reasoncodes_Usages",
                columns: new[] { "SourceType", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_reasoncodes_Usages_TenantId_OccurredAtUtc",
                table: "reasoncodes_Usages",
                columns: new[] { "TenantId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_recipes_Batches_Status",
                table: "recipes_Batches",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_recipes_Batches_TenantId_Number",
                table: "recipes_Batches",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_recipes_BatchIngredients_BatchId",
                table: "recipes_BatchIngredients",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_recipes_BatchPhases_BatchId_Sequence",
                table: "recipes_BatchPhases",
                columns: new[] { "BatchId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_recipes_BatchValues_PhaseId",
                table: "recipes_BatchValues",
                column: "PhaseId");

            migrationBuilder.CreateIndex(
                name: "IX_recipes_RecipeIngredients_RecipeId",
                table: "recipes_RecipeIngredients",
                column: "RecipeId");

            migrationBuilder.CreateIndex(
                name: "IX_recipes_RecipeParameters_PhaseId",
                table: "recipes_RecipeParameters",
                column: "PhaseId");

            migrationBuilder.CreateIndex(
                name: "IX_recipes_RecipePhases_RecipeId_Sequence",
                table: "recipes_RecipePhases",
                columns: new[] { "RecipeId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_recipes_Recipes_TenantId_Code_Revision",
                table: "recipes_Recipes",
                columns: new[] { "TenantId", "Code", "Revision" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_reporting_ReportDefinitions_TenantId_Code",
                table: "reporting_ReportDefinitions",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_rework_Orders_ProductionOrderId",
                table: "rework_Orders",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_rework_Orders_SerialUnitId",
                table: "rework_Orders",
                column: "SerialUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_rework_Orders_Status",
                table: "rework_Orders",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_rework_Orders_TenantId_Number",
                table: "rework_Orders",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_rework_Steps_ReworkOrderId_AttemptNumber_Sequence",
                table: "rework_Steps",
                columns: new[] { "ReworkOrderId", "AttemptNumber", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_routing_OperationLinks_RoutingRevisionId_PredecessorNumber_SuccessorNumber",
                table: "routing_OperationLinks",
                columns: new[] { "RoutingRevisionId", "PredecessorNumber", "SuccessorNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_routing_Operations_MachineId",
                table: "routing_Operations",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_routing_Operations_OperationDefinitionId",
                table: "routing_Operations",
                column: "OperationDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_routing_Operations_ResourceId",
                table: "routing_Operations",
                column: "ResourceId");

            migrationBuilder.CreateIndex(
                name: "IX_routing_Operations_RoutingRevisionId_OperationNumber",
                table: "routing_Operations",
                columns: new[] { "RoutingRevisionId", "OperationNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_routing_Operations_WorkCenterId",
                table: "routing_Operations",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_routing_OperationTools_RoutingOperationId",
                table: "routing_OperationTools",
                column: "RoutingOperationId");

            migrationBuilder.CreateIndex(
                name: "IX_routing_OperationTools_ToolId",
                table: "routing_OperationTools",
                column: "ToolId");

            migrationBuilder.CreateIndex(
                name: "IX_routing_QualityCheckpoints_RoutingOperationId_Sequence",
                table: "routing_QualityCheckpoints",
                columns: new[] { "RoutingOperationId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_routing_QualityCheckpoints_UomId",
                table: "routing_QualityCheckpoints",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_routing_RoutingRevisions_ChangeOrderId",
                table: "routing_RoutingRevisions",
                column: "ChangeOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_routing_RoutingRevisions_RoutingId_RevisionCode",
                table: "routing_RoutingRevisions",
                columns: new[] { "RoutingId", "RevisionCode" },
                unique: true,
                filter: "\"RevisionCode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_routing_Routings_PlantId",
                table: "routing_Routings",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_routing_Routings_ProductId",
                table: "routing_Routings",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_routing_Routings_ProductionLineId",
                table: "routing_Routings",
                column: "ProductionLineId");

            migrationBuilder.CreateIndex(
                name: "IX_routing_Routings_ProductVariantId",
                table: "routing_Routings",
                column: "ProductVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_routing_Routings_TenantId_Code",
                table: "routing_Routings",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_routing_Routings_TenantId_ProductId_Type",
                table: "routing_Routings",
                columns: new[] { "TenantId", "ProductId", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_routing_Routings_WorkCenterId",
                table: "routing_Routings",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_security_LoginAttempts_TenantId_OccurredAtUtc",
                table: "security_LoginAttempts",
                columns: new[] { "TenantId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_security_LoginAttempts_UserId",
                table: "security_LoginAttempts",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_security_RoleClaims_RoleId",
                table: "security_RoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_security_Roles_TenantId_NormalizedName",
                table: "security_Roles",
                columns: new[] { "TenantId", "NormalizedName" },
                unique: true,
                filter: "\"NormalizedName\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "security_Roles",
                column: "NormalizedName");

            migrationBuilder.CreateIndex(
                name: "IX_security_UserClaims_UserId",
                table: "security_UserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_security_UserLogins_UserId",
                table: "security_UserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_security_UserRoles_RoleId",
                table: "security_UserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "security_Users",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_security_Users_TenantId",
                table: "security_Users",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "security_Users",
                column: "NormalizedUserName",
                unique: true,
                filter: "\"NormalizedUserName\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_security_UserSessions_RefreshTokenHash",
                table: "security_UserSessions",
                column: "RefreshTokenHash");

            migrationBuilder.CreateIndex(
                name: "IX_security_UserSessions_TenantId_ExpiresAtUtc",
                table: "security_UserSessions",
                columns: new[] { "TenantId", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_security_UserSessions_UserId",
                table: "security_UserSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_serialization_DefectGranularityRules_TenantId_Scope_ScopeId",
                table: "serialization_DefectGranularityRules",
                columns: new[] { "TenantId", "Scope", "ScopeId" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_serialization_Schemes_TenantId_MaterialId",
                table: "serialization_Schemes",
                columns: new[] { "TenantId", "MaterialId" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_shipping_PackedSerials_PackUnitId_SerialUnitId",
                table: "shipping_PackedSerials",
                columns: new[] { "PackUnitId", "SerialUnitId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_shipping_PackedSerials_SerialUnitId",
                table: "shipping_PackedSerials",
                column: "SerialUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_shipping_PackUnits_ParentId",
                table: "shipping_PackUnits",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_shipping_PackUnits_ShipmentId",
                table: "shipping_PackUnits",
                column: "ShipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_shipping_PackUnits_TenantId_Number",
                table: "shipping_PackUnits",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_shipping_Shipments_Status",
                table: "shipping_Shipments",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_shipping_Shipments_TenantId_Number",
                table: "shipping_Shipments",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_supplierquality_SupplierCorrectiveActions_SupplierId_Status",
                table: "supplierquality_SupplierCorrectiveActions",
                columns: new[] { "SupplierId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_supplierquality_SupplierCorrectiveActions_TenantId_Number",
                table: "supplierquality_SupplierCorrectiveActions",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_traceability_GenealogyLinks_LotId",
                table: "traceability_GenealogyLinks",
                column: "LotId");

            migrationBuilder.CreateIndex(
                name: "IX_traceability_GenealogyLinks_MaterialId",
                table: "traceability_GenealogyLinks",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_traceability_GenealogyLinks_ProductionOrderId",
                table: "traceability_GenealogyLinks",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_traceability_GenealogyLinks_SerialUnitId",
                table: "traceability_GenealogyLinks",
                column: "SerialUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_traceability_GenealogyLinks_TenantId_MaterialId",
                table: "traceability_GenealogyLinks",
                columns: new[] { "TenantId", "MaterialId" });

            migrationBuilder.CreateIndex(
                name: "IX_traceability_GenealogyLinks_TenantId_ProductionOrderId_OrderComponentId_LotId_SerialUnitId",
                table: "traceability_GenealogyLinks",
                columns: new[] { "TenantId", "ProductionOrderId", "OrderComponentId", "LotId", "SerialUnitId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_Movements_LotId",
                table: "warehouse_Movements",
                column: "LotId");

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_Movements_MaterialId_PostedAtUtc",
                table: "warehouse_Movements",
                columns: new[] { "MaterialId", "PostedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_Movements_ProductionOrderId",
                table: "warehouse_Movements",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_Movements_SerialUnitId",
                table: "warehouse_Movements",
                column: "SerialUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_Movements_TenantId_PostedAtUtc",
                table: "warehouse_Movements",
                columns: new[] { "TenantId", "PostedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_StockBalances_LotId",
                table: "warehouse_StockBalances",
                column: "LotId");

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_StockBalances_MaterialId",
                table: "warehouse_StockBalances",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_StockBalances_PlantId",
                table: "warehouse_StockBalances",
                column: "PlantId");

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_StockBalances_StorageLocationId",
                table: "warehouse_StockBalances",
                column: "StorageLocationId");

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_StockBalances_TenantId_MaterialId_LotId_StorageLocationId",
                table: "warehouse_StockBalances",
                columns: new[] { "TenantId", "MaterialId", "LotId", "StorageLocationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_StockBalances_TenantId_PlantId_MaterialId",
                table: "warehouse_StockBalances",
                columns: new[] { "TenantId", "PlantId", "MaterialId" });

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_StockBalances_WarehouseId",
                table: "warehouse_StockBalances",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_workforce_OperatorQualifications_OperatorId",
                table: "workforce_OperatorQualifications",
                column: "OperatorId");

            migrationBuilder.CreateIndex(
                name: "IX_workforce_OperatorQualifications_SkillId",
                table: "workforce_OperatorQualifications",
                column: "SkillId");

            migrationBuilder.CreateIndex(
                name: "IX_workforce_OperatorQualifications_TenantId_OperatorId_SkillId_WorkCenterId",
                table: "workforce_OperatorQualifications",
                columns: new[] { "TenantId", "OperatorId", "SkillId", "WorkCenterId" },
                unique: true,
                filter: "\"IsDeleted\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_workforce_OperatorQualifications_TenantId_SkillId_ValidUntil",
                table: "workforce_OperatorQualifications",
                columns: new[] { "TenantId", "SkillId", "ValidUntil" });

            migrationBuilder.CreateIndex(
                name: "IX_workforce_OperatorQualifications_WorkCenterId",
                table: "workforce_OperatorQualifications",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_workforce_Skills_TenantId_Code",
                table: "workforce_Skills",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_AuditEntries");

            migrationBuilder.DropTable(
                name: "automation_AndonEscalationRules");

            migrationBuilder.DropTable(
                name: "automotive_FmeaLines");

            migrationBuilder.DropTable(
                name: "automotive_PpapElements");

            migrationBuilder.DropTable(
                name: "bom_BomItemSubstitutes");

            migrationBuilder.DropTable(
                name: "configuration_CalendarExceptions");

            migrationBuilder.DropTable(
                name: "configuration_Parameters");

            migrationBuilder.DropTable(
                name: "configuration_Shifts");

            migrationBuilder.DropTable(
                name: "custom_CustomProjectEnablements");

            migrationBuilder.DropTable(
                name: "custom_CustomTableRows");

            migrationBuilder.DropTable(
                name: "documents_DocumentAcknowledgements");

            migrationBuilder.DropTable(
                name: "documents_DocumentRevisions");

            migrationBuilder.DropTable(
                name: "electronics_MoistureItems");

            migrationBuilder.DropTable(
                name: "electronics_SolderPasteJars");

            migrationBuilder.DropTable(
                name: "emr_Annotations");

            migrationBuilder.DropTable(
                name: "emr_FieldDefinitions");

            migrationBuilder.DropTable(
                name: "emr_FieldValueChanges");

            migrationBuilder.DropTable(
                name: "emr_Signatures");

            migrationBuilder.DropTable(
                name: "emr_SignatureStepDefinitions");

            migrationBuilder.DropTable(
                name: "energy_EmissionFactors");

            migrationBuilder.DropTable(
                name: "energy_EnergyReadings");

            migrationBuilder.DropTable(
                name: "engineering_ChangeOrderApprovals");

            migrationBuilder.DropTable(
                name: "engineering_ChangeOrderItems");

            migrationBuilder.DropTable(
                name: "gpm_DeployedItems");

            migrationBuilder.DropTable(
                name: "gpm_EnvironmentBuilds");

            migrationBuilder.DropTable(
                name: "gpm_Environments");

            migrationBuilder.DropTable(
                name: "gpm_ItemResults");

            migrationBuilder.DropTable(
                name: "gpm_PackageDependencies");

            migrationBuilder.DropTable(
                name: "gpm_ProjectItems");

            migrationBuilder.DropTable(
                name: "gpm_ProjectRequirements");

            migrationBuilder.DropTable(
                name: "gpm_ServiceEvents");

            migrationBuilder.DropTable(
                name: "gpm_Services");

            migrationBuilder.DropTable(
                name: "integration_FlowFields");

            migrationBuilder.DropTable(
                name: "integration_Messages");

            migrationBuilder.DropTable(
                name: "kitting_KitLines");

            migrationBuilder.DropTable(
                name: "machine_ActionExecutions");

            migrationBuilder.DropTable(
                name: "machine_ActionGroupPoints");

            migrationBuilder.DropTable(
                name: "machine_ActionGroupState");

            migrationBuilder.DropTable(
                name: "machine_Actions");

            migrationBuilder.DropTable(
                name: "machine_Alarms");

            migrationBuilder.DropTable(
                name: "machine_ConnectionStatus");

            migrationBuilder.DropTable(
                name: "machine_Events");

            migrationBuilder.DropTable(
                name: "machine_GatewayBatches");

            migrationBuilder.DropTable(
                name: "machine_GatewayStatus");

            migrationBuilder.DropTable(
                name: "machine_Handshakes");

            migrationBuilder.DropTable(
                name: "machine_MachineStatus");

            migrationBuilder.DropTable(
                name: "machine_StateHistory");

            migrationBuilder.DropTable(
                name: "machine_TagHistory");

            migrationBuilder.DropTable(
                name: "machine_TagValues");

            migrationBuilder.DropTable(
                name: "machine_WriteCommands");

            migrationBuilder.DropTable(
                name: "maintenance_CalibrationPoints");

            migrationBuilder.DropTable(
                name: "maintenance_MaintenancePlanSpareParts");

            migrationBuilder.DropTable(
                name: "maintenance_MaintenancePlanTasks");

            migrationBuilder.DropTable(
                name: "maintenance_ToolUsage");

            migrationBuilder.DropTable(
                name: "maintenance_WorkOrderLabor");

            migrationBuilder.DropTable(
                name: "maintenance_WorkOrderSpareParts");

            migrationBuilder.DropTable(
                name: "maintenance_WorkOrderTasks");

            migrationBuilder.DropTable(
                name: "masterdata_EquipmentProperties");

            migrationBuilder.DropTable(
                name: "masterdata_ProductRevisions");

            migrationBuilder.DropTable(
                name: "masterdata_UomConversions");

            migrationBuilder.DropTable(
                name: "modeldefects_ComponentMappings");

            migrationBuilder.DropTable(
                name: "modeldefects_DefectPhotos");

            migrationBuilder.DropTable(
                name: "models3d_Annotations");

            migrationBuilder.DropTable(
                name: "models3d_Contents");

            migrationBuilder.DropTable(
                name: "models3d_Links");

            migrationBuilder.DropTable(
                name: "notification_Notifications");

            migrationBuilder.DropTable(
                name: "organization_Departments");

            migrationBuilder.DropTable(
                name: "pharmaceutical_BatchReviewItems");

            migrationBuilder.DropTable(
                name: "pharmaceutical_ElectronicSignatures");

            migrationBuilder.DropTable(
                name: "processengine_BusinessRules");

            migrationBuilder.DropTable(
                name: "processengine_ProcessStepRecords");

            migrationBuilder.DropTable(
                name: "processengine_ProcessTasks");

            migrationBuilder.DropTable(
                name: "processengine_ProcessTriggers");

            migrationBuilder.DropTable(
                name: "processengine_RuleEvaluations");

            migrationBuilder.DropTable(
                name: "production_Confirmations");

            migrationBuilder.DropTable(
                name: "production_OrderComponents");

            migrationBuilder.DropTable(
                name: "production_OrderEvents");

            migrationBuilder.DropTable(
                name: "quality_CapaActions");

            migrationBuilder.DropTable(
                name: "quality_InspectionCharacteristics");

            migrationBuilder.DropTable(
                name: "quality_InspectionResults");

            migrationBuilder.DropTable(
                name: "quality_Measurements");

            migrationBuilder.DropTable(
                name: "quality_RootCauses");

            migrationBuilder.DropTable(
                name: "quality_SamplingPlanRows");

            migrationBuilder.DropTable(
                name: "reasoncodes_Translations");

            migrationBuilder.DropTable(
                name: "reasoncodes_Usages");

            migrationBuilder.DropTable(
                name: "recipes_BatchIngredients");

            migrationBuilder.DropTable(
                name: "recipes_BatchValues");

            migrationBuilder.DropTable(
                name: "recipes_RecipeIngredients");

            migrationBuilder.DropTable(
                name: "recipes_RecipeParameters");

            migrationBuilder.DropTable(
                name: "reporting_ReportDefinitions");

            migrationBuilder.DropTable(
                name: "rework_Steps");

            migrationBuilder.DropTable(
                name: "routing_OperationLinks");

            migrationBuilder.DropTable(
                name: "routing_OperationTools");

            migrationBuilder.DropTable(
                name: "routing_QualityCheckpoints");

            migrationBuilder.DropTable(
                name: "security_LoginAttempts");

            migrationBuilder.DropTable(
                name: "security_RoleClaims");

            migrationBuilder.DropTable(
                name: "security_UserClaims");

            migrationBuilder.DropTable(
                name: "security_UserLogins");

            migrationBuilder.DropTable(
                name: "security_UserRoles");

            migrationBuilder.DropTable(
                name: "security_UserSessions");

            migrationBuilder.DropTable(
                name: "security_UserTokens");

            migrationBuilder.DropTable(
                name: "serialization_DefectGranularityRules");

            migrationBuilder.DropTable(
                name: "serialization_Schemes");

            migrationBuilder.DropTable(
                name: "shipping_PackedSerials");

            migrationBuilder.DropTable(
                name: "shipping_Shipments");

            migrationBuilder.DropTable(
                name: "supplierquality_SupplierCorrectiveActions");

            migrationBuilder.DropTable(
                name: "traceability_GenealogyLinks");

            migrationBuilder.DropTable(
                name: "warehouse_Movements");

            migrationBuilder.DropTable(
                name: "warehouse_StockBalances");

            migrationBuilder.DropTable(
                name: "workforce_OperatorQualifications");

            migrationBuilder.DropTable(
                name: "automotive_FmeaStudies");

            migrationBuilder.DropTable(
                name: "automotive_PpapSubmissions");

            migrationBuilder.DropTable(
                name: "bom_BomItems");

            migrationBuilder.DropTable(
                name: "configuration_Calendars");

            migrationBuilder.DropTable(
                name: "custom_CustomDefinitions");

            migrationBuilder.DropTable(
                name: "documents_ControlledDocuments");

            migrationBuilder.DropTable(
                name: "emr_RecordDefinitions");

            migrationBuilder.DropTable(
                name: "emr_FieldValues");

            migrationBuilder.DropTable(
                name: "energy_EnergyMeters");

            migrationBuilder.DropTable(
                name: "gpm_Actions");

            migrationBuilder.DropTable(
                name: "gpm_Packages");

            migrationBuilder.DropTable(
                name: "gpm_Projects");

            migrationBuilder.DropTable(
                name: "integration_Flows");

            migrationBuilder.DropTable(
                name: "kitting_Kits");

            migrationBuilder.DropTable(
                name: "machine_ActionGroups");

            migrationBuilder.DropTable(
                name: "machine_AlarmRules");

            migrationBuilder.DropTable(
                name: "maintenance_CalibrationRecords");

            migrationBuilder.DropTable(
                name: "modeldefects_Defects");

            migrationBuilder.DropTable(
                name: "pharmaceutical_BatchReviews");

            migrationBuilder.DropTable(
                name: "processengine_ProcessInstances");

            migrationBuilder.DropTable(
                name: "production_OrderOperations");

            migrationBuilder.DropTable(
                name: "quality_SamplingPlans");

            migrationBuilder.DropTable(
                name: "recipes_BatchPhases");

            migrationBuilder.DropTable(
                name: "recipes_RecipePhases");

            migrationBuilder.DropTable(
                name: "rework_Orders");

            migrationBuilder.DropTable(
                name: "routing_Operations");

            migrationBuilder.DropTable(
                name: "security_Roles");

            migrationBuilder.DropTable(
                name: "security_Users");

            migrationBuilder.DropTable(
                name: "shipping_PackUnits");

            migrationBuilder.DropTable(
                name: "workforce_Skills");

            migrationBuilder.DropTable(
                name: "emr_SignatureDefinitions");

            migrationBuilder.DropTable(
                name: "emr_Records");

            migrationBuilder.DropTable(
                name: "integration_SystemConnections");

            migrationBuilder.DropTable(
                name: "machine_Tags");

            migrationBuilder.DropTable(
                name: "maintenance_WorkOrders");

            migrationBuilder.DropTable(
                name: "models3d_Models");

            migrationBuilder.DropTable(
                name: "quality_Nonconformances");

            migrationBuilder.DropTable(
                name: "reasoncodes_ReasonCodes");

            migrationBuilder.DropTable(
                name: "processengine_ProcessDefinitionVersions");

            migrationBuilder.DropTable(
                name: "masterdata_Operators");

            migrationBuilder.DropTable(
                name: "recipes_Batches");

            migrationBuilder.DropTable(
                name: "recipes_Recipes");

            migrationBuilder.DropTable(
                name: "masterdata_Operations");

            migrationBuilder.DropTable(
                name: "masterdata_Resources");

            migrationBuilder.DropTable(
                name: "emr_Headers");

            migrationBuilder.DropTable(
                name: "machine_Connections");

            migrationBuilder.DropTable(
                name: "automation_AndonCalls");

            migrationBuilder.DropTable(
                name: "maintenance_MaintenancePlans");

            migrationBuilder.DropTable(
                name: "material_SerialNumbers");

            migrationBuilder.DropTable(
                name: "quality_CorrectiveActions");

            migrationBuilder.DropTable(
                name: "quality_DefectCodes");

            migrationBuilder.DropTable(
                name: "quality_InspectionLots");

            migrationBuilder.DropTable(
                name: "processengine_ProcessDefinitions");

            migrationBuilder.DropTable(
                name: "emr_Definitions");

            migrationBuilder.DropTable(
                name: "machine_EdgeGateways");

            migrationBuilder.DropTable(
                name: "masterdata_Equipment");

            migrationBuilder.DropTable(
                name: "masterdata_Tools");

            migrationBuilder.DropTable(
                name: "organization_StorageLocations");

            migrationBuilder.DropTable(
                name: "material_Lots");

            migrationBuilder.DropTable(
                name: "quality_InspectionPlans");

            migrationBuilder.DropTable(
                name: "organization_Machines");

            migrationBuilder.DropTable(
                name: "organization_Warehouses");

            migrationBuilder.DropTable(
                name: "production_ProductionOrders");

            migrationBuilder.DropTable(
                name: "masterdata_Suppliers");

            migrationBuilder.DropTable(
                name: "organization_Workstations");

            migrationBuilder.DropTable(
                name: "bom_BomRevisions");

            migrationBuilder.DropTable(
                name: "masterdata_Customers");

            migrationBuilder.DropTable(
                name: "routing_RoutingRevisions");

            migrationBuilder.DropTable(
                name: "bom_Boms");

            migrationBuilder.DropTable(
                name: "engineering_ChangeOrders");

            migrationBuilder.DropTable(
                name: "routing_Routings");

            migrationBuilder.DropTable(
                name: "masterdata_ProductVariants");

            migrationBuilder.DropTable(
                name: "organization_WorkCenters");

            migrationBuilder.DropTable(
                name: "masterdata_Products");

            migrationBuilder.DropTable(
                name: "organization_ProductionLines");

            migrationBuilder.DropTable(
                name: "masterdata_Materials");

            migrationBuilder.DropTable(
                name: "organization_ProductionAreas");

            migrationBuilder.DropTable(
                name: "masterdata_ProductFamilies");

            migrationBuilder.DropTable(
                name: "masterdata_UnitsOfMeasure");

            migrationBuilder.DropTable(
                name: "organization_Factories");

            migrationBuilder.DropTable(
                name: "organization_Plants");

            migrationBuilder.DropTable(
                name: "organization_BusinessUnits");

            migrationBuilder.DropTable(
                name: "organization_Companies");

            migrationBuilder.DropTable(
                name: "organization_Tenants");
        }
    }
}
