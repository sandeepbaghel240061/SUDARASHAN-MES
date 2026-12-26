DECLARE
V_COUNT INTEGER;
BEGIN
SELECT COUNT(TABLE_NAME) INTO V_COUNT from USER_TABLES where TABLE_NAME = '__EFMigrationsHistory';
IF V_COUNT = 0 THEN
Begin
BEGIN 
EXECUTE IMMEDIATE 'CREATE TABLE 
"__EFMigrationsHistory" (
    "MigrationId" NVARCHAR2(150) NOT NULL,
    "ProductVersion" NVARCHAR2(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
)';
END;

End;

END IF;
EXCEPTION
WHEN OTHERS THEN
    IF(SQLCODE != -942)THEN
        RAISE;
    END IF;
END;
/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "audit_AuditEntries" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16),
        "UserId" NVARCHAR2(64),
        "UserName" NVARCHAR2(256),
        "Action" NVARCHAR2(50) NOT NULL,
        "EntityType" NVARCHAR2(100),
        "EntityId" NVARCHAR2(200),
        "Changes" NCLOB,
        "Reason" NVARCHAR2(1000),
        "CorrelationId" NVARCHAR2(100),
        "OccurredAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_audit_AuditEntries" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "configuration_Parameters" (
        "Id" RAW(16) NOT NULL,
        "Key" NVARCHAR2(150),
        "Scope" NVARCHAR2(50) NOT NULL,
        "ScopeId" RAW(16),
        "DataType" NVARCHAR2(50) NOT NULL,
        "Value" NCLOB,
        "Description" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_configuration_Parameters" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "custom_CustomDefinitions" (
        "Id" RAW(16) NOT NULL,
        "Kind" NVARCHAR2(50) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(2000),
        "Status" NVARCHAR2(50) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "DraftJson" NCLOB,
        "PublishedJson" NCLOB,
        "DraftRevision" NUMBER(10) NOT NULL,
        "PublishedRevision" NUMBER(10) NOT NULL,
        "LastEditedBy" NVARCHAR2(256),
        "PublishedBy" NVARCHAR2(256),
        "PublishedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_custom_CustomDefinitions" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "custom_CustomProjectEnablements" (
        "Id" RAW(16) NOT NULL,
        "ProjectCode" NVARCHAR2(50),
        "PlantId" RAW(16),
        "EnabledBy" NVARCHAR2(256),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_custom_CustomProjectEnablements" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "documents_ControlledDocuments" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Title" NVARCHAR2(200),
        "Category" NVARCHAR2(50) NOT NULL,
        "OwnerName" NVARCHAR2(256),
        "RequiresAcknowledgement" NUMBER(1) NOT NULL,
        "ReviewIntervalMonths" NUMBER(10),
        "IsObsolete" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_documents_ControlledDocuments" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "documents_DocumentAcknowledgements" (
        "Id" RAW(16) NOT NULL,
        "DocumentId" RAW(16) NOT NULL,
        "RevisionId" RAW(16) NOT NULL,
        "RevisionNumber" NUMBER(10) NOT NULL,
        "UserName" NVARCHAR2(256),
        "AcknowledgedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_documents_DocumentAcknowledgements" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "emr_Definitions" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "KeyNames" NVARCHAR2(500),
        "Reference" NVARCHAR2(500),
        "RetentionDays" NUMBER(10),
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_emr_Definitions" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "emr_SignatureDefinitions" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Description" NVARCHAR2(500),
        "EnforceSequence" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_emr_SignatureDefinitions" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "energy_EmissionFactors" (
        "Id" RAW(16) NOT NULL,
        "EnergyType" NVARCHAR2(50) NOT NULL,
        "UomCode" NVARCHAR2(20),
        "KilogramsCo2PerUnit" DECIMAL(18,6) NOT NULL,
        "ValidFromUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "Source" NVARCHAR2(200),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_energy_EmissionFactors" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "energy_EnergyMeters" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "EnergyType" NVARCHAR2(50) NOT NULL,
        "UomCode" NVARCHAR2(20),
        "EquipmentCode" NVARCHAR2(50),
        "ProductionLineCode" NVARCHAR2(50),
        "IsActive" NUMBER(1) NOT NULL,
        "LastReadingValue" DECIMAL(18,4),
        "LastReadingAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_energy_EnergyMeters" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "engineering_ChangeOrders" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "Title" NVARCHAR2(200),
        "Description" NCLOB,
        "Reason" NVARCHAR2(50) NOT NULL,
        "Priority" NVARCHAR2(50) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "RequestedBy" NVARCHAR2(256),
        "PlannedEffectiveDate" TIMESTAMP(7) WITH TIME ZONE,
        "ImpactAssessment" NCLOB,
        "Disposition" NVARCHAR2(50) NOT NULL,
        "SubmittedBy" NVARCHAR2(256),
        "SubmittedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ClosedBy" NVARCHAR2(256),
        "ClosedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ClosingComment" NVARCHAR2(1000),
        "ImplementedBy" NVARCHAR2(256),
        "ImplementedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "EffectiveFrom" TIMESTAMP(7) WITH TIME ZONE,
        "NoticeNumber" NVARCHAR2(50),
        "NoticeText" NCLOB,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_engineering_ChangeOrders" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "gpm_Actions" (
        "Id" RAW(16) NOT NULL,
        "DeploymentPackageId" RAW(16) NOT NULL,
        "ProjectCode" NVARCHAR2(50),
        "BuildNumber" NUMBER(10) NOT NULL,
        "EnvironmentId" RAW(16) NOT NULL,
        "EnvironmentCode" NVARCHAR2(50),
        "Type" NVARCHAR2(50) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "OptionsJson" NCLOB,
        "RequestedBy" NVARCHAR2(200),
        "RequestedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ScheduledForUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DecidedBy" NVARCHAR2(200),
        "DecidedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DecisionComment" NVARCHAR2(1000),
        "ProcessedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ErrorDescription" NVARCHAR2(1000),
        "RelatedActionId" RAW(16),
        "PrimaryNotifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "PrimaryNotificationNeeded" NUMBER(1) NOT NULL,
        "RemoteReference" NVARCHAR2(200),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_gpm_Actions" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "gpm_DeployedItems" (
        "Id" RAW(16) NOT NULL,
        "Kind" NVARCHAR2(50) NOT NULL,
        "ItemCode" NVARCHAR2(50),
        "ContentHash" NVARCHAR2(100),
        "ProjectCode" NVARCHAR2(50),
        "BuildNumber" NUMBER(10) NOT NULL,
        "SourceSite" NVARCHAR2(50),
        "DeployedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_gpm_DeployedItems" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "gpm_EnvironmentBuilds" (
        "Id" RAW(16) NOT NULL,
        "EnvironmentId" RAW(16) NOT NULL,
        "ProjectCode" NVARCHAR2(50),
        "BuildNumber" NUMBER(10) NOT NULL,
        "DeployedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "DeployedBy" NVARCHAR2(200),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_gpm_EnvironmentBuilds" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "gpm_Environments" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Kind" NVARCHAR2(50) NOT NULL,
        "SiteName" NVARCHAR2(100),
        "Region" NVARCHAR2(100),
        "Address" NVARCHAR2(500),
        "SecretName" NVARCHAR2(100),
        "IsLocal" NUMBER(1) NOT NULL,
        "IsPrimary" NUMBER(1) NOT NULL,
        "RequiresApproval" NUMBER(1) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "LastNotificationAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_gpm_Environments" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "gpm_Packages" (
        "Id" RAW(16) NOT NULL,
        "ProjectCode" NVARCHAR2(50),
        "ProjectName" NVARCHAR2(200),
        "BuildNumber" NUMBER(10) NOT NULL,
        "Method" NVARCHAR2(50) NOT NULL,
        "Origin" NVARCHAR2(50) NOT NULL,
        "SourceSite" NVARCHAR2(50),
        "ContentJson" NCLOB,
        "Checksum" NVARCHAR2(100),
        "SizeBytes" NUMBER(10) NOT NULL,
        "ItemCount" NUMBER(10) NOT NULL,
        "CaseReference" NVARCHAR2(100),
        "Note" NVARCHAR2(1000),
        "PackageCreatedBy" NVARCHAR2(200),
        "PackageCreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_gpm_Packages" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "gpm_Projects" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "FolderPath" NVARCHAR2(300),
        "OwnerSiteCode" NVARCHAR2(50),
        "IsImported" NUMBER(1) NOT NULL,
        "LastBuildNumber" NUMBER(10) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_gpm_Projects" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "gpm_ServiceEvents" (
        "Id" RAW(16) NOT NULL,
        "ServiceId" RAW(16) NOT NULL,
        "Kind" NVARCHAR2(30),
        "IsSuccess" NUMBER(1) NOT NULL,
        "Message" NVARCHAR2(500),
        "OccurredAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_gpm_ServiceEvents" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "gpm_Services" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Kind" NVARCHAR2(50) NOT NULL,
        "BaseAddress" NVARCHAR2(500),
        "HealthPath" NVARCHAR2(200),
        "EnvironmentId" RAW(16),
        "SecretName" NVARCHAR2(100),
        "AcceptsPackages" NUMBER(1) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "Health" NVARCHAR2(50) NOT NULL,
        "Version" NVARCHAR2(100),
        "LastCheckedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastHealthyAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastReportAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ConsecutiveFailures" NUMBER(10) NOT NULL,
        "LastError" NVARCHAR2(500),
        "ReportedBuilds" NCLOB,
        "HasReportedBuilds" NUMBER(1) NOT NULL,
        "LastPushAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastPushResult" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_gpm_Services" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "integration_SystemConnections" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "SystemType" NVARCHAR2(50) NOT NULL,
        "Description" NVARCHAR2(1000),
        "BaseUrl" NVARCHAR2(500),
        "AuthMode" NVARCHAR2(50) NOT NULL,
        "AuthHeaderName" NVARCHAR2(100),
        "SecretName" NVARCHAR2(100),
        "TimeoutSeconds" NUMBER(10) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "LastTestedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastTestSucceeded" NUMBER(1),
        "LastTestMessage" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_integration_SystemConnections" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "kitting_Kits" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "ProductionOrderId" RAW(16) NOT NULL,
        "ProductionOrderNumber" NVARCHAR2(50),
        "StagingArea" NVARCHAR2(100),
        "RequiredByUtc" TIMESTAMP(7) WITH TIME ZONE,
        "Status" NVARCHAR2(50) NOT NULL,
        "IssuedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CancelReason" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_kitting_Kits" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_ActionExecutions" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "EdgeGatewayId" RAW(16) NOT NULL,
        "ActionGroupId" RAW(16) NOT NULL,
        "ActionId" RAW(16) NOT NULL,
        "ActionCode" NVARCHAR2(50),
        "GroupCode" NVARCHAR2(50),
        "Sequence" NUMBER(10) NOT NULL,
        "Trigger" NVARCHAR2(50) NOT NULL,
        "TriggerTagId" RAW(16),
        "QueueName" NVARCHAR2(50),
        "IsPersistent" NUMBER(1) NOT NULL,
        "MaximumAttempts" NUMBER(10) NOT NULL,
        "SnapshotJson" NCLOB,
        "Status" NVARCHAR2(50) NOT NULL,
        "Attempts" NUMBER(10) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "NextAttemptAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "StartedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CompletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "Error" NVARCHAR2(1000),
        "Result" NVARCHAR2(500),
        CONSTRAINT "PK_machine_ActionExecutions" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_Events" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "MachineId" RAW(16) NOT NULL,
        "ConnectionId" RAW(16),
        "Kind" NVARCHAR2(50) NOT NULL,
        "Message" NVARCHAR2(1000),
        "OccurredAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_machine_Events" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_GatewayBatches" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "EdgeGatewayId" RAW(16) NOT NULL,
        "BatchId" RAW(16) NOT NULL,
        "SampleCount" NUMBER(10) NOT NULL,
        "ReceivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_machine_GatewayBatches" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_TagHistory" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "TagId" RAW(16) NOT NULL,
        "MachineId" RAW(16) NOT NULL,
        "Value" NVARCHAR2(1000),
        "NumericValue" DECIMAL(28,8),
        "Quality" NVARCHAR2(50) NOT NULL,
        "TimestampUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_machine_TagHistory" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_Customers" (
        "Id" RAW(16) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "ContactName" NVARCHAR2(150),
        "Email" NVARCHAR2(256),
        "Phone" NVARCHAR2(50),
        "CountryCode" NVARCHAR2(2),
        "ErpReference" NVARCHAR2(50),
        "IsActive" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_masterdata_Customers" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_ProductFamilies" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "Industry" NVARCHAR2(50) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_masterdata_ProductFamilies" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_Suppliers" (
        "Id" RAW(16) NOT NULL,
        "ApprovalStatus" NVARCHAR2(50) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "ContactName" NVARCHAR2(150),
        "Email" NVARCHAR2(256),
        "Phone" NVARCHAR2(50),
        "CountryCode" NVARCHAR2(2),
        "ErpReference" NVARCHAR2(50),
        "IsActive" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_masterdata_Suppliers" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_UnitsOfMeasure" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(100),
        "Category" NVARCHAR2(50) NOT NULL,
        "DecimalPlaces" NUMBER(10) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_masterdata_UnitsOfMeasure" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "models3d_Models" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "Revision" NVARCHAR2(20),
        "FileName" NVARCHAR2(260),
        "Format" NVARCHAR2(50) NOT NULL,
        "SizeBytes" NUMBER(19) NOT NULL,
        "ContentSha256" NVARCHAR2(64),
        "PartNames" NCLOB,
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_models3d_Models" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "notification_Notifications" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "UserId" RAW(16) NOT NULL,
        "Title" NVARCHAR2(200),
        "Message" NVARCHAR2(2000),
        "Severity" NVARCHAR2(50) NOT NULL,
        "Link" NVARCHAR2(500),
        "SourceType" NVARCHAR2(50),
        "SourceId" RAW(16),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ReadAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "EmailRequested" NUMBER(1) NOT NULL,
        "EmailAttempts" NUMBER(10) NOT NULL,
        "EmailSentAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "EmailError" NVARCHAR2(500),
        CONSTRAINT "PK_notification_Notifications" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "organization_Tenants" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_organization_Tenants" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "pharmaceutical_ElectronicSignatures" (
        "Id" RAW(16) NOT NULL,
        "SignerUserId" RAW(16) NOT NULL,
        "SignerUserName" NVARCHAR2(256),
        "Meaning" NVARCHAR2(50) NOT NULL,
        "EntityType" NVARCHAR2(100),
        "EntityId" RAW(16) NOT NULL,
        "RecordDigest" NVARCHAR2(100),
        "Comment" NVARCHAR2(1000),
        "SignedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "PreviousSignatureHash" NVARCHAR2(100),
        "SignatureHash" NVARCHAR2(100),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_pharmaceutical_ElectronicSignatures" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "processengine_RuleEvaluations" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "BusinessRuleId" RAW(16) NOT NULL,
        "RuleCode" NVARCHAR2(50),
        "RuleRevision" NUMBER(10) NOT NULL,
        "TriggerPoint" NVARCHAR2(100),
        "Action" NVARCHAR2(50) NOT NULL,
        "EntityType" NVARCHAR2(100),
        "EntityReference" NVARCHAR2(200),
        "Message" NVARCHAR2(1000),
        "FactsJson" NCLOB,
        "Result" NVARCHAR2(500),
        "EvaluatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "Actor" NVARCHAR2(256),
        CONSTRAINT "PK_processengine_RuleEvaluations" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "quality_DefectCodes" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Category" NVARCHAR2(100),
        "DefaultSeverity" NVARCHAR2(50) NOT NULL,
        "Description" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_quality_DefectCodes" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "quality_Measurements" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Source" NVARCHAR2(50) NOT NULL,
        "MaterialId" RAW(16),
        "PlantId" RAW(16),
        "InspectionLotId" RAW(16),
        "InspectionResultId" RAW(16),
        "InspectionCharacteristicId" RAW(16),
        "ProductionOrderId" RAW(16),
        "OrderOperationId" RAW(16),
        "QualityCheckpointId" RAW(16),
        "MachineId" RAW(16),
        "CharacteristicName" NVARCHAR2(200),
        "LowerLimit" DECIMAL(18,6),
        "UpperLimit" DECIMAL(18,6),
        "SampleNumber" NUMBER(10) NOT NULL,
        "Value" DECIMAL(18,6),
        "IsConforming" NUMBER(1) NOT NULL,
        "SerialNumber" NVARCHAR2(50),
        "DefectCodeId" RAW(16),
        "Comment" NVARCHAR2(500),
        "IsValid" NUMBER(1) NOT NULL,
        "RecordedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "RecordedBy" NVARCHAR2(256),
        CONSTRAINT "PK_quality_Measurements" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "quality_SamplingPlans" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Method" NVARCHAR2(50) NOT NULL,
        "FixedSampleSize" NUMBER(10),
        "SamplePercent" DECIMAL(7,3),
        "AcceptanceNumber" NUMBER(10) NOT NULL,
        "Description" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_quality_SamplingPlans" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "reasoncodes_ReasonCodes" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "Category" NVARCHAR2(50) NOT NULL,
        "ParentId" RAW(16),
        "ContextList" NVARCHAR2(400),
        "Severity" NVARCHAR2(50) NOT NULL,
        "RequiresComment" NUMBER(1) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "RetiredAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "QualityAction" NVARCHAR2(50) NOT NULL,
        "QualityDefectCodeId" RAW(16),
        "QualityMinimumQuantity" DECIMAL(18,4) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_reasoncodes_ReasonCodes" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "reasoncodes_Usages" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "ReasonCodeId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Category" NVARCHAR2(50) NOT NULL,
        "ParentCode" NVARCHAR2(50),
        "Context" NVARCHAR2(50) NOT NULL,
        "OccurredAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "RecordedBy" NVARCHAR2(256),
        "Comment" NVARCHAR2(500),
        "Quantity" DECIMAL(18,4),
        "Minutes" DECIMAL(18,2),
        "PlantId" RAW(16),
        "MaterialId" RAW(16),
        "MaterialLotId" RAW(16),
        "ProductionOrderId" RAW(16),
        "OrderOperationId" RAW(16),
        "MachineId" RAW(16),
        "MaintenanceWorkOrderId" RAW(16),
        "NonconformanceId" RAW(16),
        "SourceType" NVARCHAR2(50),
        "SourceId" RAW(16),
        CONSTRAINT "PK_reasoncodes_Usages" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "recipes_Batches" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "RecipeId" RAW(16) NOT NULL,
        "RecipeCode" NVARCHAR2(50),
        "RecipeRevision" NVARCHAR2(50),
        "ProductMaterialCode" NVARCHAR2(50),
        "PlannedQuantity" DECIMAL(18,4) NOT NULL,
        "ActualQuantity" DECIMAL(18,4),
        "UomCode" NVARCHAR2(20),
        "ProductionOrderNumber" NVARCHAR2(50),
        "ProductLotNumber" NVARCHAR2(50),
        "Status" NVARCHAR2(50) NOT NULL,
        "StartedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "FinishedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeviationCount" NUMBER(10) NOT NULL,
        "AbortReason" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_recipes_Batches" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "recipes_Recipes" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Revision" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "ProductMaterialId" RAW(16) NOT NULL,
        "ProductMaterialCode" NVARCHAR2(50),
        "BatchSize" DECIMAL(18,4) NOT NULL,
        "UomCode" NVARCHAR2(20),
        "Status" NVARCHAR2(50) NOT NULL,
        "ReleasedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ReleasedBy" NVARCHAR2(256),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_recipes_Recipes" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "reporting_ReportDefinitions" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "DatasetKey" NVARCHAR2(50),
        "SpecificationJson" NCLOB,
        "IsShared" NUMBER(1) NOT NULL,
        "Owner" NVARCHAR2(256),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_reporting_ReportDefinitions" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "rework_Orders" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "ProblemDescription" NVARCHAR2(1000),
        "Quantity" DECIMAL(18,3) NOT NULL,
        "ReasonCode" NVARCHAR2(50),
        "ReasonCodeId" RAW(16),
        "ProductionOrderId" RAW(16),
        "ProductionOrderNumber" NVARCHAR2(50),
        "MaterialId" RAW(16),
        "MaterialCode" NVARCHAR2(50),
        "SerialUnitId" RAW(16),
        "SerialNumber" NVARCHAR2(100),
        "MaterialLotId" RAW(16),
        "LotNumber" NVARCHAR2(100),
        "Status" NVARCHAR2(50) NOT NULL,
        "Disposition" NVARCHAR2(50),
        "DispositionNotes" NVARCHAR2(1000),
        "DecidedBy" NVARCHAR2(256),
        "DecidedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "AttemptNumber" NUMBER(10) NOT NULL,
        "MaximumAttempts" NUMBER(10) NOT NULL,
        "ReportedBy" NVARCHAR2(256),
        "ReportedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ClosedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ClosingNotes" NVARCHAR2(1000),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_rework_Orders" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "security_LoginAttempts" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16),
        "UserId" RAW(16),
        "UserName" NVARCHAR2(256),
        "Result" NVARCHAR2(50) NOT NULL,
        "Client" NVARCHAR2(50) NOT NULL,
        "IpAddress" NVARCHAR2(64),
        "UserAgent" NVARCHAR2(512),
        "OccurredAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_security_LoginAttempts" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "security_Roles" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Description" NVARCHAR2(500),
        "IsSystemRole" NUMBER(1) NOT NULL,
        "Name" NVARCHAR2(256),
        "NormalizedName" NVARCHAR2(256),
        "ConcurrencyStamp" NCLOB,
        CONSTRAINT "PK_security_Roles" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "security_Users" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "DisplayName" NVARCHAR2(150),
        "IsActive" NUMBER(1) NOT NULL,
        "MustChangePassword" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "LastLoginAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "PasswordChangedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "UserName" NVARCHAR2(256),
        "NormalizedUserName" NVARCHAR2(256),
        "Email" NVARCHAR2(256),
        "NormalizedEmail" NVARCHAR2(256),
        "EmailConfirmed" NUMBER(1) NOT NULL,
        "PasswordHash" NCLOB,
        "SecurityStamp" NCLOB,
        "ConcurrencyStamp" NCLOB,
        "PhoneNumber" NCLOB,
        "PhoneNumberConfirmed" NUMBER(1) NOT NULL,
        "TwoFactorEnabled" NUMBER(1) NOT NULL,
        "LockoutEnd" TIMESTAMP(7) WITH TIME ZONE,
        "LockoutEnabled" NUMBER(1) NOT NULL,
        "AccessFailedCount" NUMBER(10) NOT NULL,
        CONSTRAINT "PK_security_Users" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "security_UserSessions" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "UserId" RAW(16) NOT NULL,
        "Client" NVARCHAR2(50) NOT NULL,
        "IpAddress" NVARCHAR2(64),
        "UserAgent" NVARCHAR2(512),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "LastSeenAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ExpiresAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "RevokedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "RevokedBy" NVARCHAR2(256),
        "RevocationReason" NVARCHAR2(200),
        "RefreshTokenHash" NVARCHAR2(128),
        CONSTRAINT "PK_security_UserSessions" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "serialization_DefectGranularityRules" (
        "Id" RAW(16) NOT NULL,
        "Scope" NVARCHAR2(50) NOT NULL,
        "ScopeId" RAW(16) NOT NULL,
        "Granularity" NVARCHAR2(50) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_serialization_DefectGranularityRules" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "serialization_Schemes" (
        "Id" RAW(16) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "Pattern" NVARCHAR2(100),
        "SequenceLength" NUMBER(10) NOT NULL,
        "StartAt" NUMBER(10) NOT NULL,
        "ResetPolicy" NVARCHAR2(50) NOT NULL,
        "NextSequence" NUMBER(19) NOT NULL,
        "PeriodKey" NVARCHAR2(20),
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_serialization_Schemes" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "shipping_PackUnits" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "Kind" NVARCHAR2(50) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "Note" NVARCHAR2(500),
        "ParentId" RAW(16),
        "ShipmentId" RAW(16),
        "MaterialId" RAW(16),
        "MaterialCode" NVARCHAR2(50),
        "Quantity" DECIMAL(18,4) NOT NULL,
        "ClosedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_shipping_PackUnits" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "shipping_Shipments" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "Status" NVARCHAR2(50) NOT NULL,
        "CustomerId" RAW(16),
        "CustomerCode" NVARCHAR2(50),
        "Carrier" NVARCHAR2(100),
        "Reference" NVARCHAR2(100),
        "TrackingNumber" NVARCHAR2(100),
        "ShippedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ShippedBy" NVARCHAR2(256),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_shipping_Shipments" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "supplierquality_SupplierCorrectiveActions" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "SupplierId" RAW(16) NOT NULL,
        "SupplierCode" NVARCHAR2(50),
        "NonconformanceId" RAW(16),
        "Title" NVARCHAR2(200),
        "Description" NVARCHAR2(2000),
        "Status" NVARCHAR2(50) NOT NULL,
        "RequestedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "RequestedBy" NVARCHAR2(256),
        "DueAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "RootCause" NVARCHAR2(2000),
        "SupplierAction" NVARCHAR2(2000),
        "ResponseReceivedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "WasEffective" NUMBER(1),
        "ClosingComment" NVARCHAR2(1000),
        "ClosedBy" NVARCHAR2(256),
        "ClosedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_supplierquality_SupplierCorrectiveActions" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "warehouse_Movements" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Type" NVARCHAR2(50) NOT NULL,
        "PlantId" RAW(16) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "LotId" RAW(16),
        "SerialUnitId" RAW(16),
        "FromLocationId" RAW(16),
        "ToLocationId" RAW(16),
        "Quantity" DECIMAL(18,6) NOT NULL,
        "UomId" RAW(16) NOT NULL,
        "ProductionOrderId" RAW(16),
        "OrderComponentId" RAW(16),
        "OperationNumber" NUMBER(10),
        "Reason" NVARCHAR2(500),
        "Reference" NVARCHAR2(100),
        "PostedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "PostedBy" NVARCHAR2(256),
        CONSTRAINT "PK_warehouse_Movements" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "workforce_Skills" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Category" NVARCHAR2(100),
        "Description" NVARCHAR2(1000),
        "RequiresCertificate" NUMBER(1) NOT NULL,
        "ValidityMonths" NUMBER(10),
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_workforce_Skills" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "custom_CustomTableRows" (
        "Id" RAW(16) NOT NULL,
        "CustomTableId" RAW(16) NOT NULL,
        "DataJson" NCLOB,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_custom_CustomTableRows" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_custom_CustomTableRows_custom_CustomDefinitions_CustomTableId" FOREIGN KEY ("CustomTableId") REFERENCES "custom_CustomDefinitions" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "documents_DocumentRevisions" (
        "Id" RAW(16) NOT NULL,
        "DocumentId" RAW(16) NOT NULL,
        "Number" NUMBER(10) NOT NULL,
        "ContentReference" NVARCHAR2(500),
        "ChangeSummary" NVARCHAR2(1000),
        "Author" NVARCHAR2(256),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "ApprovedBy" NVARCHAR2(256),
        "EffectiveFromUtc" TIMESTAMP(7) WITH TIME ZONE,
        "RejectionReason" NVARCHAR2(1000),
        "ObsoleteReason" NVARCHAR2(500),
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_documents_DocumentRevisions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_documents_DocumentRevisions_documents_ControlledDocuments_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "documents_ControlledDocuments" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "emr_RecordDefinitions" (
        "Id" RAW(16) NOT NULL,
        "EmrDefinitionId" RAW(16) NOT NULL,
        "Name" NVARCHAR2(100),
        "Description" NVARCHAR2(500),
        "BreakdownCode" NVARCHAR2(50),
        "ExceptionOnly" NUMBER(1) NOT NULL,
        "SignatureDefinitionId" RAW(16),
        CONSTRAINT "PK_emr_RecordDefinitions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_emr_RecordDefinitions_emr_Definitions_EmrDefinitionId" FOREIGN KEY ("EmrDefinitionId") REFERENCES "emr_Definitions" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_emr_RecordDefinitions_emr_SignatureDefinitions_SignatureDefinitionId" FOREIGN KEY ("SignatureDefinitionId") REFERENCES "emr_SignatureDefinitions" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "emr_SignatureStepDefinitions" (
        "Id" RAW(16) NOT NULL,
        "EmrSignatureDefinitionId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "SignatureClass" NVARCHAR2(50),
        "RoleName" NVARCHAR2(100),
        "SequenceNumber" NUMBER(10) NOT NULL,
        "Timeline" NVARCHAR2(50) NOT NULL,
        "IsBlocking" NUMBER(1) NOT NULL,
        "Description" NVARCHAR2(500),
        CONSTRAINT "PK_emr_SignatureStepDefinitions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_emr_SignatureStepDefinitions_emr_SignatureDefinitions_EmrSignatureDefinitionId" FOREIGN KEY ("EmrSignatureDefinitionId") REFERENCES "emr_SignatureDefinitions" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "energy_EnergyReadings" (
        "Id" RAW(16) NOT NULL,
        "MeterId" RAW(16) NOT NULL,
        "ReadingAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ReadingValue" DECIMAL(18,4) NOT NULL,
        "Consumption" DECIMAL(18,4) NOT NULL,
        "MeterWasReplaced" NUMBER(1) NOT NULL,
        "ProductionOrderNumber" NVARCHAR2(50),
        "RecordedBy" NVARCHAR2(256),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_energy_EnergyReadings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_energy_EnergyReadings_energy_EnergyMeters_MeterId" FOREIGN KEY ("MeterId") REFERENCES "energy_EnergyMeters" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "engineering_ChangeOrderApprovals" (
        "Id" RAW(16) NOT NULL,
        "ChangeOrderId" RAW(16) NOT NULL,
        "Sequence" NUMBER(10) NOT NULL,
        "StepName" NVARCHAR2(100),
        "Decision" NVARCHAR2(50) NOT NULL,
        "DecidedBy" NVARCHAR2(256),
        "DecidedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "Comment" NVARCHAR2(1000),
        CONSTRAINT "PK_engineering_ChangeOrderApprovals" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_engineering_ChangeOrderApprovals_engineering_ChangeOrders_ChangeOrderId" FOREIGN KEY ("ChangeOrderId") REFERENCES "engineering_ChangeOrders" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "engineering_ChangeOrderItems" (
        "Id" RAW(16) NOT NULL,
        "ChangeOrderId" RAW(16) NOT NULL,
        "ObjectType" NVARCHAR2(50) NOT NULL,
        "ObjectId" RAW(16) NOT NULL,
        "RevisionId" RAW(16) NOT NULL,
        "Label" NVARCHAR2(300),
        "Description" NVARCHAR2(1000),
        CONSTRAINT "PK_engineering_ChangeOrderItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_engineering_ChangeOrderItems_engineering_ChangeOrders_ChangeOrderId" FOREIGN KEY ("ChangeOrderId") REFERENCES "engineering_ChangeOrders" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "gpm_ItemResults" (
        "Id" RAW(16) NOT NULL,
        "DeploymentActionId" RAW(16) NOT NULL,
        "Kind" NVARCHAR2(50) NOT NULL,
        "ItemCode" NVARCHAR2(50),
        "Outcome" NVARCHAR2(50) NOT NULL,
        "Message" NVARCHAR2(500),
        "PreviousStateJson" NCLOB,
        CONSTRAINT "PK_gpm_ItemResults" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_gpm_ItemResults_gpm_Actions_DeploymentActionId" FOREIGN KEY ("DeploymentActionId") REFERENCES "gpm_Actions" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "gpm_PackageDependencies" (
        "Id" RAW(16) NOT NULL,
        "DeploymentPackageId" RAW(16) NOT NULL,
        "RequiredProjectCode" NVARCHAR2(50),
        "RequiredBuildNumber" NUMBER(10) NOT NULL,
        CONSTRAINT "PK_gpm_PackageDependencies" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_gpm_PackageDependencies_gpm_Packages_DeploymentPackageId" FOREIGN KEY ("DeploymentPackageId") REFERENCES "gpm_Packages" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "gpm_ProjectItems" (
        "Id" RAW(16) NOT NULL,
        "DeploymentProjectId" RAW(16) NOT NULL,
        "Kind" NVARCHAR2(50) NOT NULL,
        "ItemCode" NVARCHAR2(50),
        "ItemName" NVARCHAR2(200),
        "Status" NVARCHAR2(50) NOT NULL,
        "IsAutomaticDependency" NUMBER(1) NOT NULL,
        "LastPackagedHash" NVARCHAR2(100),
        "LastPackagedBuild" NUMBER(10),
        CONSTRAINT "PK_gpm_ProjectItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_gpm_ProjectItems_gpm_Projects_DeploymentProjectId" FOREIGN KEY ("DeploymentProjectId") REFERENCES "gpm_Projects" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "gpm_ProjectRequirements" (
        "Id" RAW(16) NOT NULL,
        "DeploymentProjectId" RAW(16) NOT NULL,
        "RequiredProjectCode" NVARCHAR2(50),
        CONSTRAINT "PK_gpm_ProjectRequirements" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_gpm_ProjectRequirements_gpm_Projects_DeploymentProjectId" FOREIGN KEY ("DeploymentProjectId") REFERENCES "gpm_Projects" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "integration_Flows" (
        "Id" RAW(16) NOT NULL,
        "ConnectionId" RAW(16) NOT NULL,
        "Name" NVARCHAR2(200),
        "Direction" NVARCHAR2(50) NOT NULL,
        "EntityType" NVARCHAR2(50) NOT NULL,
        "RelativeUrl" NVARCHAR2(300),
        "HttpMethod" NVARCHAR2(10),
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_integration_Flows" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_integration_Flows_integration_SystemConnections_ConnectionId" FOREIGN KEY ("ConnectionId") REFERENCES "integration_SystemConnections" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "integration_Messages" (
        "Id" RAW(16) NOT NULL,
        "ConnectionId" RAW(16) NOT NULL,
        "FlowId" RAW(16),
        "Direction" NVARCHAR2(50) NOT NULL,
        "EntityType" NVARCHAR2(50) NOT NULL,
        "EventType" NVARCHAR2(100),
        "BusinessKey" NVARCHAR2(100),
        "IdempotencyKey" NVARCHAR2(200),
        "Payload" NCLOB,
        "Status" NVARCHAR2(50) NOT NULL,
        "AttemptCount" NUMBER(10) NOT NULL,
        "ReceivedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "NextAttemptAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastAttemptAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CompletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ResponseStatusCode" NUMBER(10),
        "ErrorMessage" NVARCHAR2(2000),
        "ContentHash" NVARCHAR2(64),
        "ResultReference" NVARCHAR2(200),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_integration_Messages" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_integration_Messages_integration_SystemConnections_ConnectionId" FOREIGN KEY ("ConnectionId") REFERENCES "integration_SystemConnections" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "kitting_KitLines" (
        "Id" RAW(16) NOT NULL,
        "KitId" RAW(16) NOT NULL,
        "ComponentId" RAW(16) NOT NULL,
        "ItemNumber" NUMBER(10) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "MaterialCode" NVARCHAR2(50),
        "MaterialName" NVARCHAR2(200),
        "RequiredQuantity" DECIMAL(18,4) NOT NULL,
        "UomCode" NVARCHAR2(20),
        "IsLotControlled" NUMBER(1) NOT NULL,
        "ShortQuantityAtCreation" DECIMAL(18,4) NOT NULL,
        "IsBackflushed" NUMBER(1) NOT NULL,
        "PickedQuantity" DECIMAL(18,4) NOT NULL,
        "FromStorageLocationId" RAW(16),
        "LotId" RAW(16),
        "LotNumber" NVARCHAR2(100),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_kitting_KitLines" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_kitting_KitLines_kitting_Kits_KitId" FOREIGN KEY ("KitId") REFERENCES "kitting_Kits" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_Materials" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "Type" NVARCHAR2(50) NOT NULL,
        "BaseUomId" RAW(16) NOT NULL,
        "ProductFamilyId" RAW(16),
        "IsLotControlled" NUMBER(1) NOT NULL,
        "IsSerialControlled" NUMBER(1) NOT NULL,
        "ShelfLifeDays" NUMBER(10),
        "ErpReference" NVARCHAR2(50),
        "Status" NVARCHAR2(50) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_masterdata_Materials" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_masterdata_Materials_masterdata_ProductFamilies_ProductFamilyId" FOREIGN KEY ("ProductFamilyId") REFERENCES "masterdata_ProductFamilies" ("Id"),
        CONSTRAINT "FK_masterdata_Materials_masterdata_UnitsOfMeasure_BaseUomId" FOREIGN KEY ("BaseUomId") REFERENCES "masterdata_UnitsOfMeasure" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_UomConversions" (
        "Id" RAW(16) NOT NULL,
        "FromUomId" RAW(16) NOT NULL,
        "ToUomId" RAW(16) NOT NULL,
        "Factor" DECIMAL(28,10) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_masterdata_UomConversions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_masterdata_UomConversions_masterdata_UnitsOfMeasure_FromUomId" FOREIGN KEY ("FromUomId") REFERENCES "masterdata_UnitsOfMeasure" ("Id"),
        CONSTRAINT "FK_masterdata_UomConversions_masterdata_UnitsOfMeasure_ToUomId" FOREIGN KEY ("ToUomId") REFERENCES "masterdata_UnitsOfMeasure" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "modeldefects_ComponentMappings" (
        "Id" RAW(16) NOT NULL,
        "Model3DId" RAW(16) NOT NULL,
        "PartName" NVARCHAR2(200),
        "TargetKind" NVARCHAR2(50) NOT NULL,
        "TargetCode" NVARCHAR2(50),
        "TargetName" NVARCHAR2(200),
        "Source" NVARCHAR2(50) NOT NULL,
        "Notes" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_modeldefects_ComponentMappings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_modeldefects_ComponentMappings_models3d_Models_Model3DId" FOREIGN KEY ("Model3DId") REFERENCES "models3d_Models" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "models3d_Annotations" (
        "Id" RAW(16) NOT NULL,
        "Model3DId" RAW(16) NOT NULL,
        "StepNumber" NUMBER(10) NOT NULL,
        "Title" NVARCHAR2(200),
        "Instruction" NVARCHAR2(2000),
        "AnchorPosition" NVARCHAR2(100),
        "HighlightPart" NVARCHAR2(200),
        "CameraPosition" NVARCHAR2(100),
        "CameraTarget" NVARCHAR2(100),
        CONSTRAINT "PK_models3d_Annotations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_models3d_Annotations_models3d_Models_Model3DId" FOREIGN KEY ("Model3DId") REFERENCES "models3d_Models" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "models3d_Contents" (
        "Id" RAW(16) NOT NULL,
        "Model3DId" RAW(16) NOT NULL,
        "Bytes" RAW(2000) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_models3d_Contents" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_models3d_Contents_models3d_Models_Model3DId" FOREIGN KEY ("Model3DId") REFERENCES "models3d_Models" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "models3d_Links" (
        "Id" RAW(16) NOT NULL,
        "Model3DId" RAW(16) NOT NULL,
        "TargetKind" NVARCHAR2(50) NOT NULL,
        "TargetCode" NVARCHAR2(50),
        CONSTRAINT "PK_models3d_Links" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_models3d_Links_models3d_Models_Model3DId" FOREIGN KEY ("Model3DId") REFERENCES "models3d_Models" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "organization_Companies" (
        "Id" RAW(16) NOT NULL,
        "LegalName" NVARCHAR2(200),
        "CountryCode" NVARCHAR2(2),
        "CurrencyCode" NVARCHAR2(3),
        "TimeZoneId" NVARCHAR2(64),
        "DefaultCulture" NVARCHAR2(10),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_organization_Companies" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_organization_Companies_organization_Tenants_TenantId" FOREIGN KEY ("TenantId") REFERENCES "organization_Tenants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "quality_SamplingPlanRows" (
        "Id" RAW(16) NOT NULL,
        "SamplingPlanId" RAW(16) NOT NULL,
        "FromLotSize" NUMBER(10) NOT NULL,
        "ToLotSize" NUMBER(10),
        "SampleSize" NUMBER(10) NOT NULL,
        "AcceptanceNumber" NUMBER(10) NOT NULL,
        CONSTRAINT "PK_quality_SamplingPlanRows" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_quality_SamplingPlanRows_quality_SamplingPlans_SamplingPlanId" FOREIGN KEY ("SamplingPlanId") REFERENCES "quality_SamplingPlans" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "reasoncodes_Translations" (
        "Id" RAW(16) NOT NULL,
        "ReasonCodeId" RAW(16) NOT NULL,
        "Culture" NVARCHAR2(10),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        CONSTRAINT "PK_reasoncodes_Translations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_reasoncodes_Translations_reasoncodes_ReasonCodes_ReasonCodeId" FOREIGN KEY ("ReasonCodeId") REFERENCES "reasoncodes_ReasonCodes" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "recipes_BatchIngredients" (
        "Id" RAW(16) NOT NULL,
        "BatchId" RAW(16) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "MaterialCode" NVARCHAR2(50),
        "PlannedQuantity" DECIMAL(18,4) NOT NULL,
        "TolerancePercent" DECIMAL(9,4) NOT NULL,
        "ActualQuantity" DECIMAL(18,4),
        "LotNumber" NVARCHAR2(50),
        "DeviationNote" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_recipes_BatchIngredients" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_recipes_BatchIngredients_recipes_Batches_BatchId" FOREIGN KEY ("BatchId") REFERENCES "recipes_Batches" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "recipes_BatchPhases" (
        "Id" RAW(16) NOT NULL,
        "BatchId" RAW(16) NOT NULL,
        "Sequence" NUMBER(10) NOT NULL,
        "Name" NVARCHAR2(200),
        "Instruction" NVARCHAR2(1000),
        "Status" NVARCHAR2(50) NOT NULL,
        "StartedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "StartedBy" NVARCHAR2(256),
        "CompletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CompletedBy" NVARCHAR2(256),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_recipes_BatchPhases" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_recipes_BatchPhases_recipes_Batches_BatchId" FOREIGN KEY ("BatchId") REFERENCES "recipes_Batches" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "recipes_RecipeIngredients" (
        "Id" RAW(16) NOT NULL,
        "RecipeId" RAW(16) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "MaterialCode" NVARCHAR2(50),
        "QuantityPerBatch" DECIMAL(18,4) NOT NULL,
        "TolerancePercent" DECIMAL(9,4) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_recipes_RecipeIngredients" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_recipes_RecipeIngredients_recipes_Recipes_RecipeId" FOREIGN KEY ("RecipeId") REFERENCES "recipes_Recipes" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "recipes_RecipePhases" (
        "Id" RAW(16) NOT NULL,
        "RecipeId" RAW(16) NOT NULL,
        "Sequence" NUMBER(10) NOT NULL,
        "Name" NVARCHAR2(200),
        "Instruction" NVARCHAR2(1000),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_recipes_RecipePhases" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_recipes_RecipePhases_recipes_Recipes_RecipeId" FOREIGN KEY ("RecipeId") REFERENCES "recipes_Recipes" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "rework_Steps" (
        "Id" RAW(16) NOT NULL,
        "ReworkOrderId" RAW(16) NOT NULL,
        "AttemptNumber" NUMBER(10) NOT NULL,
        "Sequence" NUMBER(10) NOT NULL,
        "Instruction" NVARCHAR2(500),
        "CompletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CompletedBy" NVARCHAR2(256),
        "ResultNotes" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_rework_Steps" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_rework_Steps_rework_Orders_ReworkOrderId" FOREIGN KEY ("ReworkOrderId") REFERENCES "rework_Orders" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "security_RoleClaims" (
        "Id" NUMBER(10) GENERATED BY DEFAULT ON NULL AS IDENTITY NOT NULL,
        "RoleId" RAW(16) NOT NULL,
        "ClaimType" NCLOB,
        "ClaimValue" NCLOB,
        CONSTRAINT "PK_security_RoleClaims" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_security_RoleClaims_security_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "security_Roles" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "security_UserClaims" (
        "Id" NUMBER(10) GENERATED BY DEFAULT ON NULL AS IDENTITY NOT NULL,
        "UserId" RAW(16) NOT NULL,
        "ClaimType" NCLOB,
        "ClaimValue" NCLOB,
        CONSTRAINT "PK_security_UserClaims" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_security_UserClaims_security_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "security_Users" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "security_UserLogins" (
        "LoginProvider" NVARCHAR2(450) NOT NULL,
        "ProviderKey" NVARCHAR2(450) NOT NULL,
        "ProviderDisplayName" NCLOB,
        "UserId" RAW(16) NOT NULL,
        CONSTRAINT "PK_security_UserLogins" PRIMARY KEY ("LoginProvider", "ProviderKey"),
        CONSTRAINT "FK_security_UserLogins_security_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "security_Users" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "security_UserRoles" (
        "UserId" RAW(16) NOT NULL,
        "RoleId" RAW(16) NOT NULL,
        CONSTRAINT "PK_security_UserRoles" PRIMARY KEY ("UserId", "RoleId"),
        CONSTRAINT "FK_security_UserRoles_security_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "security_Roles" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_security_UserRoles_security_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "security_Users" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "security_UserTokens" (
        "UserId" RAW(16) NOT NULL,
        "LoginProvider" NVARCHAR2(450) NOT NULL,
        "Name" NVARCHAR2(450) NOT NULL,
        "Value" NCLOB,
        CONSTRAINT "PK_security_UserTokens" PRIMARY KEY ("UserId", "LoginProvider", "Name"),
        CONSTRAINT "FK_security_UserTokens_security_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "security_Users" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "shipping_PackedSerials" (
        "Id" RAW(16) NOT NULL,
        "PackUnitId" RAW(16) NOT NULL,
        "SerialUnitId" RAW(16) NOT NULL,
        "SerialNumber" NVARCHAR2(50),
        "MaterialCode" NVARCHAR2(50),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_shipping_PackedSerials" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_shipping_PackedSerials_shipping_PackUnits_PackUnitId" FOREIGN KEY ("PackUnitId") REFERENCES "shipping_PackUnits" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "emr_FieldDefinitions" (
        "Id" RAW(16) NOT NULL,
        "EmrRecordDefinitionId" RAW(16) NOT NULL,
        "Name" NVARCHAR2(100),
        "Description" NVARCHAR2(500),
        "FieldType" NVARCHAR2(50) NOT NULL,
        "AllowNull" NUMBER(1) NOT NULL,
        "AllowEdit" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_emr_FieldDefinitions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_emr_FieldDefinitions_emr_RecordDefinitions_EmrRecordDefinitionId" FOREIGN KEY ("EmrRecordDefinitionId") REFERENCES "emr_RecordDefinitions" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "integration_FlowFields" (
        "Id" RAW(16) NOT NULL,
        "FlowId" RAW(16) NOT NULL,
        "Sequence" NUMBER(10) NOT NULL,
        "SourcePath" NVARCHAR2(200),
        "TargetField" NVARCHAR2(200),
        "Transform" NVARCHAR2(50) NOT NULL,
        "IsRequired" NUMBER(1) NOT NULL,
        "DefaultValue" NVARCHAR2(500),
        "LookupTable" NVARCHAR2(2000),
        CONSTRAINT "PK_integration_FlowFields" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_integration_FlowFields_integration_Flows_FlowId" FOREIGN KEY ("FlowId") REFERENCES "integration_Flows" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "electronics_MoistureItems" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "MaterialId" RAW(16),
        "MaterialLotId" RAW(16),
        "MoistureLevel" NVARCHAR2(50) NOT NULL,
        "LabelFloorLifeHours" DECIMAL(10,2),
        "BagSealedExpiryDate" NVARCHAR2(10),
        "StorageLocation" NVARCHAR2(100),
        "Status" NVARCHAR2(50) NOT NULL,
        "AccumulatedExposureHours" DECIMAL(12,4) NOT NULL,
        "ExposureStartedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastBakedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "BakeCount" NUMBER(10) NOT NULL,
        "Notes" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_electronics_MoistureItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_electronics_MoistureItems_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "electronics_SolderPasteJars" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "MaterialId" RAW(16),
        "MaterialLotId" RAW(16),
        "SupplierLotNumber" NVARCHAR2(100),
        "ExpiryDate" NVARCHAR2(10) NOT NULL,
        "MinimumThawHours" DECIMAL(8,2) NOT NULL,
        "MaximumOutOfRefrigeratorHours" DECIMAL(8,2) NOT NULL,
        "MaximumUseHours" DECIMAL(8,2) NOT NULL,
        "StorageLocation" NVARCHAR2(100),
        "Status" NVARCHAR2(50) NOT NULL,
        "ThawStartedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "OpenedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "OpenedBy" NVARCHAR2(256),
        "UsedOn" NVARCHAR2(200),
        "EndReason" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_electronics_SolderPasteJars" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_electronics_SolderPasteJars_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_Products" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "ProductFamilyId" RAW(16),
        "BaseUomId" RAW(16) NOT NULL,
        "MaterialId" RAW(16),
        "Industry" NVARCHAR2(50) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_masterdata_Products" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_masterdata_Products_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id"),
        CONSTRAINT "FK_masterdata_Products_masterdata_ProductFamilies_ProductFamilyId" FOREIGN KEY ("ProductFamilyId") REFERENCES "masterdata_ProductFamilies" ("Id"),
        CONSTRAINT "FK_masterdata_Products_masterdata_UnitsOfMeasure_BaseUomId" FOREIGN KEY ("BaseUomId") REFERENCES "masterdata_UnitsOfMeasure" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "organization_BusinessUnits" (
        "Id" RAW(16) NOT NULL,
        "CompanyId" RAW(16) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_organization_BusinessUnits" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_organization_BusinessUnits_organization_Companies_CompanyId" FOREIGN KEY ("CompanyId") REFERENCES "organization_Companies" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "recipes_BatchValues" (
        "Id" RAW(16) NOT NULL,
        "PhaseId" RAW(16) NOT NULL,
        "Name" NVARCHAR2(100),
        "Unit" NVARCHAR2(20),
        "Target" DECIMAL(18,4),
        "Minimum" DECIMAL(18,4),
        "Maximum" DECIMAL(18,4),
        "IsCritical" NUMBER(1) NOT NULL,
        "ActualValue" DECIMAL(18,4),
        "InSpecification" NUMBER(1),
        "DeviationNote" NVARCHAR2(500),
        "RecordedBy" NVARCHAR2(256),
        "RecordedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_recipes_BatchValues" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_recipes_BatchValues_recipes_BatchPhases_PhaseId" FOREIGN KEY ("PhaseId") REFERENCES "recipes_BatchPhases" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "recipes_RecipeParameters" (
        "Id" RAW(16) NOT NULL,
        "PhaseId" RAW(16) NOT NULL,
        "Name" NVARCHAR2(100),
        "Unit" NVARCHAR2(20),
        "Target" DECIMAL(18,4),
        "Minimum" DECIMAL(18,4),
        "Maximum" DECIMAL(18,4),
        "IsCritical" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_recipes_RecipeParameters" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_recipes_RecipeParameters_recipes_RecipePhases_PhaseId" FOREIGN KEY ("PhaseId") REFERENCES "recipes_RecipePhases" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "automotive_FmeaStudies" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Type" NVARCHAR2(50) NOT NULL,
        "ProductId" RAW(16),
        "Revision" NUMBER(10) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "Team" NVARCHAR2(500),
        "Description" NVARCHAR2(1000),
        "ReleasedBy" NVARCHAR2(256),
        "ReleasedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_automotive_FmeaStudies" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_automotive_FmeaStudies_masterdata_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "masterdata_Products" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "automotive_PpapSubmissions" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "ProductId" RAW(16) NOT NULL,
        "CustomerId" RAW(16),
        "PartRevision" NVARCHAR2(50),
        "Level" NVARCHAR2(50) NOT NULL,
        "Reason" NVARCHAR2(50) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "Notes" NVARCHAR2(1000),
        "PreparedBy" NVARCHAR2(256),
        "SubmittedBy" NVARCHAR2(256),
        "SubmittedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DecidedBy" NVARCHAR2(256),
        "DecidedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DecisionComment" NVARCHAR2(1000),
        "InterimExpiresOn" NVARCHAR2(10),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_automotive_PpapSubmissions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_automotive_PpapSubmissions_masterdata_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "masterdata_Products" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_ProductRevisions" (
        "Id" RAW(16) NOT NULL,
        "ProductId" RAW(16) NOT NULL,
        "RevisionCode" NVARCHAR2(50),
        "ChangeDescription" NVARCHAR2(1000),
        "Status" NVARCHAR2(50) NOT NULL,
        "EffectiveFrom" TIMESTAMP(7) WITH TIME ZONE,
        "EffectiveTo" TIMESTAMP(7) WITH TIME ZONE,
        "SubmittedBy" NVARCHAR2(256),
        "SubmittedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ApprovedBy" NVARCHAR2(256),
        "ApprovedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ReviewComment" NVARCHAR2(1000),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_masterdata_ProductRevisions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_masterdata_ProductRevisions_masterdata_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "masterdata_Products" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_ProductVariants" (
        "Id" RAW(16) NOT NULL,
        "ProductId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "Attributes" NVARCHAR2(1000),
        CONSTRAINT "PK_masterdata_ProductVariants" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_masterdata_ProductVariants_masterdata_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "masterdata_Products" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "organization_Plants" (
        "Id" RAW(16) NOT NULL,
        "CompanyId" RAW(16) NOT NULL,
        "BusinessUnitId" RAW(16),
        "TimeZoneId" NVARCHAR2(64),
        "CurrencyCode" NVARCHAR2(3),
        "Address" NVARCHAR2(300),
        "City" NVARCHAR2(100),
        "CountryCode" NVARCHAR2(2),
        "Industry" NVARCHAR2(50) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_organization_Plants" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_organization_Plants_organization_BusinessUnits_BusinessUnitId" FOREIGN KEY ("BusinessUnitId") REFERENCES "organization_BusinessUnits" ("Id"),
        CONSTRAINT "FK_organization_Plants_organization_Companies_CompanyId" FOREIGN KEY ("CompanyId") REFERENCES "organization_Companies" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "automotive_FmeaLines" (
        "Id" RAW(16) NOT NULL,
        "FmeaStudyId" RAW(16) NOT NULL,
        "LineNumber" NUMBER(10) NOT NULL,
        "ItemOrStep" NVARCHAR2(200),
        "FunctionOrRequirement" NVARCHAR2(500),
        "FailureMode" NVARCHAR2(500),
        "Effect" NVARCHAR2(500),
        "Cause" NVARCHAR2(500),
        "Severity" NUMBER(10) NOT NULL,
        "Occurrence" NUMBER(10) NOT NULL,
        "Detection" NUMBER(10) NOT NULL,
        "PreventionControl" NVARCHAR2(500),
        "DetectionControl" NVARCHAR2(500),
        "SpecialCharacteristic" NVARCHAR2(20),
        "RecommendedAction" NVARCHAR2(500),
        "Responsible" NVARCHAR2(200),
        "TargetDate" NVARCHAR2(10),
        "ActionTaken" NVARCHAR2(500),
        "ActionCompletedOn" NVARCHAR2(10),
        "NewSeverity" NUMBER(10),
        "NewOccurrence" NUMBER(10),
        "NewDetection" NUMBER(10),
        CONSTRAINT "PK_automotive_FmeaLines" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_automotive_FmeaLines_automotive_FmeaStudies_FmeaStudyId" FOREIGN KEY ("FmeaStudyId") REFERENCES "automotive_FmeaStudies" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "automotive_PpapElements" (
        "Id" RAW(16) NOT NULL,
        "PpapSubmissionId" RAW(16) NOT NULL,
        "Type" NVARCHAR2(50) NOT NULL,
        "IsRequired" NUMBER(1) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "Reference" NVARCHAR2(500),
        "Comment" NVARCHAR2(1000),
        "FmeaStudyId" RAW(16),
        CONSTRAINT "PK_automotive_PpapElements" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_automotive_PpapElements_automotive_PpapSubmissions_PpapSubmissionId" FOREIGN KEY ("PpapSubmissionId") REFERENCES "automotive_PpapSubmissions" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "automation_AndonEscalationRules" (
        "Id" RAW(16) NOT NULL,
        "PlantId" RAW(16),
        "Category" NVARCHAR2(50) NOT NULL,
        "Level" NUMBER(10) NOT NULL,
        "AfterMinutes" NUMBER(10) NOT NULL,
        "RoleName" NVARCHAR2(256),
        "NotifyByEmail" NUMBER(1) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_automation_AndonEscalationRules" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_automation_AndonEscalationRules_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "bom_Boms" (
        "Id" RAW(16) NOT NULL,
        "ProductId" RAW(16) NOT NULL,
        "Usage" NVARCHAR2(50) NOT NULL,
        "PlantId" RAW(16),
        "ProductVariantId" RAW(16),
        "Alternative" NUMBER(10) NOT NULL,
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "BaseQuantity" DECIMAL(18,6) NOT NULL,
        "BaseUomId" RAW(16) NOT NULL,
        "YieldPercent" DECIMAL(7,3) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "DerivedFromBomId" RAW(16),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_bom_Boms" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_bom_Boms_bom_Boms_DerivedFromBomId" FOREIGN KEY ("DerivedFromBomId") REFERENCES "bom_Boms" ("Id"),
        CONSTRAINT "FK_bom_Boms_masterdata_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "masterdata_ProductVariants" ("Id"),
        CONSTRAINT "FK_bom_Boms_masterdata_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "masterdata_Products" ("Id"),
        CONSTRAINT "FK_bom_Boms_masterdata_UnitsOfMeasure_BaseUomId" FOREIGN KEY ("BaseUomId") REFERENCES "masterdata_UnitsOfMeasure" ("Id"),
        CONSTRAINT "FK_bom_Boms_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "configuration_Calendars" (
        "Id" RAW(16) NOT NULL,
        "PlantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(100),
        "Description" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_configuration_Calendars" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_configuration_Calendars_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "configuration_Shifts" (
        "Id" RAW(16) NOT NULL,
        "PlantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(100),
        "StartTime" NVARCHAR2(48) NOT NULL,
        "EndTime" NVARCHAR2(48) NOT NULL,
        "BreakMinutes" NUMBER(10) NOT NULL,
        "WorkDays" NUMBER(10) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_configuration_Shifts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_configuration_Shifts_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_EdgeGateways" (
        "Id" RAW(16) NOT NULL,
        "PlantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "IsEnabled" NUMBER(1) NOT NULL,
        "KeyHash" NVARCHAR2(128),
        "KeyIssuedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ConfigurationVersion" NUMBER(10) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_machine_EdgeGateways" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_EdgeGateways_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_Operators" (
        "Id" RAW(16) NOT NULL,
        "EmployeeNumber" NVARCHAR2(50),
        "FirstName" NVARCHAR2(100),
        "LastName" NVARCHAR2(100),
        "PlantId" RAW(16),
        "BadgeId" NVARCHAR2(50),
        "UserId" RAW(16),
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_masterdata_Operators" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_masterdata_Operators_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "organization_Departments" (
        "Id" RAW(16) NOT NULL,
        "PlantId" RAW(16) NOT NULL,
        "CostCenter" NVARCHAR2(50),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_organization_Departments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_organization_Departments_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "organization_Factories" (
        "Id" RAW(16) NOT NULL,
        "PlantId" RAW(16) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_organization_Factories" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_organization_Factories_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "organization_Warehouses" (
        "Id" RAW(16) NOT NULL,
        "PlantId" RAW(16) NOT NULL,
        "Type" NVARCHAR2(50) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_organization_Warehouses" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_organization_Warehouses_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "processengine_BusinessRules" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(2000),
        "TriggerPoint" NVARCHAR2(100),
        "ConditionExpression" NVARCHAR2(2000),
        "Action" NVARCHAR2(50) NOT NULL,
        "Message" NVARCHAR2(500),
        "ActionTarget" NVARCHAR2(100),
        "Severity" NVARCHAR2(50),
        "Priority" NUMBER(10) NOT NULL,
        "PlantId" RAW(16),
        "Status" NVARCHAR2(50) NOT NULL,
        "RevisionNumber" NUMBER(10) NOT NULL,
        "LastEditedBy" NVARCHAR2(256),
        "ActivatedBy" NVARCHAR2(256),
        "ActivatedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_processengine_BusinessRules" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_processengine_BusinessRules_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "processengine_ProcessDefinitions" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(2000),
        "Category" NVARCHAR2(100),
        "IsTemplate" NUMBER(1) NOT NULL,
        "PlantId" RAW(16),
        "ActiveVersionNumber" NUMBER(10),
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_processengine_ProcessDefinitions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_processengine_ProcessDefinitions_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "quality_CorrectiveActions" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "Type" NVARCHAR2(50) NOT NULL,
        "Title" NVARCHAR2(200),
        "Source" NVARCHAR2(500),
        "PlantId" RAW(16),
        "Owner" NVARCHAR2(256),
        "DueDate" NVARCHAR2(10),
        "Status" NVARCHAR2(50) NOT NULL,
        "OpenedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "OpenedBy" NVARCHAR2(256),
        "TeamMembers" NVARCHAR2(1000),
        "ProblemStatement" NCLOB,
        "ContainmentSummary" NVARCHAR2(2000),
        "RootCauseSummary" NVARCHAR2(2000),
        "PreventRecurrence" NVARCHAR2(2000),
        "EffectivenessEvidence" NCLOB,
        "VerifiedBy" NVARCHAR2(256),
        "VerifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ClosedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CancelReason" NVARCHAR2(1000),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_quality_CorrectiveActions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_quality_CorrectiveActions_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "quality_InspectionPlans" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "PlanVersion" NUMBER(10) NOT NULL,
        "Name" NVARCHAR2(200),
        "InspectionType" NVARCHAR2(50) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "SupplierId" RAW(16),
        "PlantId" RAW(16),
        "Description" NVARCHAR2(2000),
        "Status" NVARCHAR2(50) NOT NULL,
        "LastEditedBy" NVARCHAR2(256),
        "ReleasedBy" NVARCHAR2(256),
        "ReleasedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_quality_InspectionPlans" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_quality_InspectionPlans_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id"),
        CONSTRAINT "FK_quality_InspectionPlans_masterdata_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "masterdata_Suppliers" ("Id"),
        CONSTRAINT "FK_quality_InspectionPlans_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "bom_BomRevisions" (
        "Id" RAW(16) NOT NULL,
        "BomId" RAW(16) NOT NULL,
        "SourceRevisionId" RAW(16),
        "RevisionCode" NVARCHAR2(50),
        "ChangeDescription" NVARCHAR2(1000),
        "Status" NVARCHAR2(50) NOT NULL,
        "EffectiveFrom" TIMESTAMP(7) WITH TIME ZONE,
        "EffectiveTo" TIMESTAMP(7) WITH TIME ZONE,
        "SubmittedBy" NVARCHAR2(256),
        "SubmittedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ApprovedBy" NVARCHAR2(256),
        "ApprovedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ReviewComment" NVARCHAR2(1000),
        "ChangeOrderId" RAW(16),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_bom_BomRevisions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_bom_BomRevisions_bom_Boms_BomId" FOREIGN KEY ("BomId") REFERENCES "bom_Boms" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_bom_BomRevisions_engineering_ChangeOrders_ChangeOrderId" FOREIGN KEY ("ChangeOrderId") REFERENCES "engineering_ChangeOrders" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "configuration_CalendarExceptions" (
        "Id" RAW(16) NOT NULL,
        "CalendarId" RAW(16) NOT NULL,
        "Date" NVARCHAR2(10) NOT NULL,
        "Type" NVARCHAR2(50) NOT NULL,
        "Reason" NVARCHAR2(200),
        CONSTRAINT "PK_configuration_CalendarExceptions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_configuration_CalendarExceptions_configuration_Calendars_CalendarId" FOREIGN KEY ("CalendarId") REFERENCES "configuration_Calendars" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_ActionGroups" (
        "Id" RAW(16) NOT NULL,
        "EdgeGatewayId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Comment" NVARCHAR2(1000),
        "IsEnabled" NUMBER(1) NOT NULL,
        "ExecuteOnStartup" NUMBER(1) NOT NULL,
        "ExecuteOnShutdown" NUMBER(1) NOT NULL,
        "ExecuteOnRefresh" NUMBER(1) NOT NULL,
        "IntervalSeconds" NUMBER(10),
        "IntervalCondition" NVARCHAR2(1000),
        "ExecuteOnPointChange" NUMBER(1) NOT NULL,
        "ChangeCondition" NVARCHAR2(1000),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_machine_ActionGroups" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_ActionGroups_machine_EdgeGateways_EdgeGatewayId" FOREIGN KEY ("EdgeGatewayId") REFERENCES "machine_EdgeGateways" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_GatewayStatus" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "LastSeenAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "AgentVersion" NVARCHAR2(50),
        "HostName" NVARCHAR2(200),
        "ReportedConfigurationVersion" NUMBER(10) NOT NULL,
        "BufferedSampleCount" NUMBER(19) NOT NULL,
        "DroppedSampleCount" NUMBER(19) NOT NULL,
        "OldestBufferedSampleUtc" TIMESTAMP(7) WITH TIME ZONE,
        CONSTRAINT "PK_machine_GatewayStatus" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_GatewayStatus_machine_EdgeGateways_Id" FOREIGN KEY ("Id") REFERENCES "machine_EdgeGateways" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "organization_ProductionAreas" (
        "Id" RAW(16) NOT NULL,
        "FactoryId" RAW(16) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_organization_ProductionAreas" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_organization_ProductionAreas_organization_Factories_FactoryId" FOREIGN KEY ("FactoryId") REFERENCES "organization_Factories" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "organization_StorageLocations" (
        "Id" RAW(16) NOT NULL,
        "WarehouseId" RAW(16) NOT NULL,
        "ParentLocationId" RAW(16),
        "Type" NVARCHAR2(50) NOT NULL,
        "IsBlocked" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_organization_StorageLocations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_organization_StorageLocations_organization_StorageLocations_ParentLocationId" FOREIGN KEY ("ParentLocationId") REFERENCES "organization_StorageLocations" ("Id"),
        CONSTRAINT "FK_organization_StorageLocations_organization_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "organization_Warehouses" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "processengine_ProcessDefinitionVersions" (
        "Id" RAW(16) NOT NULL,
        "ProcessDefinitionId" RAW(16) NOT NULL,
        "VersionNumber" NUMBER(10) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "GraphJson" NCLOB,
        "ChangeNote" NVARCHAR2(1000),
        "LastEditedBy" NVARCHAR2(256),
        "ReleasedBy" NVARCHAR2(256),
        "ReleasedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ReleaseNote" NVARCHAR2(1000),
        "RetiredAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        CONSTRAINT "PK_processengine_ProcessDefinitionVersions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_processengine_ProcessDefinitionVersions_processengine_ProcessDefinitions_ProcessDefinitionId" FOREIGN KEY ("ProcessDefinitionId") REFERENCES "processengine_ProcessDefinitions" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "processengine_ProcessTriggers" (
        "Id" RAW(16) NOT NULL,
        "ProcessDefinitionId" RAW(16) NOT NULL,
        "Kind" NVARCHAR2(50) NOT NULL,
        "IntervalMinutes" NUMBER(10),
        "DailyAtUtc" NVARCHAR2(48),
        "EventName" NVARCHAR2(100),
        "ConditionExpression" NVARCHAR2(2000),
        "InputJson" NCLOB,
        "IsActive" NUMBER(1) NOT NULL,
        "NextRunAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastRunAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastResult" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_processengine_ProcessTriggers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_processengine_ProcessTriggers_processengine_ProcessDefinitions_ProcessDefinitionId" FOREIGN KEY ("ProcessDefinitionId") REFERENCES "processengine_ProcessDefinitions" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "quality_CapaActions" (
        "Id" RAW(16) NOT NULL,
        "CorrectiveActionId" RAW(16) NOT NULL,
        "Type" NVARCHAR2(50) NOT NULL,
        "Description" NVARCHAR2(1000),
        "Responsible" NVARCHAR2(256),
        "DueDate" NVARCHAR2(10),
        "Status" NVARCHAR2(50) NOT NULL,
        "Result" NVARCHAR2(1000),
        "CompletedBy" NVARCHAR2(256),
        "CompletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        CONSTRAINT "PK_quality_CapaActions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_quality_CapaActions_quality_CorrectiveActions_CorrectiveActionId" FOREIGN KEY ("CorrectiveActionId") REFERENCES "quality_CorrectiveActions" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "quality_RootCauses" (
        "Id" RAW(16) NOT NULL,
        "CorrectiveActionId" RAW(16) NOT NULL,
        "Method" NVARCHAR2(50) NOT NULL,
        "Category" NVARCHAR2(50),
        "Description" NVARCHAR2(1000),
        "WhyChain" NVARCHAR2(2000),
        "IsConfirmed" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_quality_RootCauses" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_quality_RootCauses_quality_CorrectiveActions_CorrectiveActionId" FOREIGN KEY ("CorrectiveActionId") REFERENCES "quality_CorrectiveActions" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "quality_InspectionCharacteristics" (
        "Id" RAW(16) NOT NULL,
        "InspectionPlanId" RAW(16) NOT NULL,
        "Sequence" NUMBER(10) NOT NULL,
        "Name" NVARCHAR2(200),
        "Type" NVARCHAR2(50) NOT NULL,
        "NominalValue" DECIMAL(18,6),
        "LowerLimit" DECIMAL(18,6),
        "UpperLimit" DECIMAL(18,6),
        "UomId" RAW(16),
        "SamplingPlanId" RAW(16),
        "Severity" NVARCHAR2(50) NOT NULL,
        "IsMandatory" NUMBER(1) NOT NULL,
        "IsSpcRelevant" NUMBER(1) NOT NULL,
        "InspectionMethod" NVARCHAR2(200),
        "Instructions" NVARCHAR2(2000),
        CONSTRAINT "PK_quality_InspectionCharacteristics" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_quality_InspectionCharacteristics_masterdata_UnitsOfMeasure_UomId" FOREIGN KEY ("UomId") REFERENCES "masterdata_UnitsOfMeasure" ("Id"),
        CONSTRAINT "FK_quality_InspectionCharacteristics_quality_InspectionPlans_InspectionPlanId" FOREIGN KEY ("InspectionPlanId") REFERENCES "quality_InspectionPlans" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_quality_InspectionCharacteristics_quality_SamplingPlans_SamplingPlanId" FOREIGN KEY ("SamplingPlanId") REFERENCES "quality_SamplingPlans" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "bom_BomItems" (
        "Id" RAW(16) NOT NULL,
        "BomRevisionId" RAW(16) NOT NULL,
        "ItemNumber" NUMBER(10) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "Quantity" DECIMAL(18,6) NOT NULL,
        "UomId" RAW(16) NOT NULL,
        "Category" NVARCHAR2(50) NOT NULL,
        "ScrapPercent" DECIMAL(7,3) NOT NULL,
        "IsFixedQuantity" NUMBER(1) NOT NULL,
        "OperationNumber" NUMBER(10),
        "AlternateGroup" NVARCHAR2(50),
        "AlternatePriority" NUMBER(10) NOT NULL,
        "UsageProbabilityPercent" DECIMAL(7,3) NOT NULL,
        "ReferenceDesignators" NVARCHAR2(2000),
        "VariantCondition" NVARCHAR2(500),
        "ValidFrom" TIMESTAMP(7) WITH TIME ZONE,
        "ValidTo" TIMESTAMP(7) WITH TIME ZONE,
        "IsCritical" NUMBER(1) NOT NULL,
        "IsBackflushed" NUMBER(1) NOT NULL,
        "Notes" NVARCHAR2(1000),
        CONSTRAINT "PK_bom_BomItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_bom_BomItems_bom_BomRevisions_BomRevisionId" FOREIGN KEY ("BomRevisionId") REFERENCES "bom_BomRevisions" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_bom_BomItems_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id"),
        CONSTRAINT "FK_bom_BomItems_masterdata_UnitsOfMeasure_UomId" FOREIGN KEY ("UomId") REFERENCES "masterdata_UnitsOfMeasure" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_ActionGroupState" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "LastIntervalCheckUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastTriggeredAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastTrigger" NVARCHAR2(50),
        "TriggerCount" NUMBER(19) NOT NULL,
        "ConditionFalseCount" NUMBER(19) NOT NULL,
        "LastConditionError" NVARCHAR2(500),
        CONSTRAINT "PK_machine_ActionGroupState" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_ActionGroupState_machine_ActionGroups_Id" FOREIGN KEY ("Id") REFERENCES "machine_ActionGroups" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_Actions" (
        "Id" RAW(16) NOT NULL,
        "ActionGroupId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Comment" NVARCHAR2(1000),
        "Sequence" NUMBER(10) NOT NULL,
        "Type" NVARCHAR2(50) NOT NULL,
        "SynchronizationQueue" NVARCHAR2(50),
        "IsPersistent" NUMBER(1) NOT NULL,
        "MaximumAttempts" NUMBER(10) NOT NULL,
        "RetryDelaySeconds" NUMBER(10) NOT NULL,
        "IsEnabled" NUMBER(1) NOT NULL,
        "ParametersJson" NCLOB,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_machine_Actions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_Actions_machine_ActionGroups_ActionGroupId" FOREIGN KEY ("ActionGroupId") REFERENCES "machine_ActionGroups" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "organization_ProductionLines" (
        "Id" RAW(16) NOT NULL,
        "ProductionAreaId" RAW(16) NOT NULL,
        "Mode" NVARCHAR2(50) NOT NULL,
        "TaktTimeSeconds" DECIMAL(12,3),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_organization_ProductionLines" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_organization_ProductionLines_organization_ProductionAreas_ProductionAreaId" FOREIGN KEY ("ProductionAreaId") REFERENCES "organization_ProductionAreas" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "processengine_ProcessInstances" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Version" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "ProcessDefinitionId" RAW(16) NOT NULL,
        "ProcessCode" NVARCHAR2(50),
        "ProcessName" NVARCHAR2(200),
        "ProcessDefinitionVersionId" RAW(16) NOT NULL,
        "VersionNumber" NUMBER(10) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "BusinessKey" NVARCHAR2(200),
        "PlantId" RAW(16),
        "ParentInstanceId" RAW(16),
        "ParentTaskId" RAW(16),
        "TriggerId" RAW(16),
        "VariablesJson" NCLOB,
        "StateJson" NCLOB,
        "StartedBy" NVARCHAR2(256),
        "StartedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "LastActivityAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "FinishedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ErrorMessage" NVARCHAR2(2000),
        "FailedNodeId" NVARCHAR2(50),
        "StepCount" NUMBER(10) NOT NULL,
        "CancelledBy" NVARCHAR2(256),
        "CancelReason" NVARCHAR2(500),
        CONSTRAINT "PK_processengine_ProcessInstances" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_processengine_ProcessInstances_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id"),
        CONSTRAINT "FK_processengine_ProcessInstances_processengine_ProcessDefinitionVersions_ProcessDefinitionVersionId" FOREIGN KEY ("ProcessDefinitionVersionId") REFERENCES "processengine_ProcessDefinitionVersions" ("Id"),
        CONSTRAINT "FK_processengine_ProcessInstances_processengine_ProcessDefinitions_ProcessDefinitionId" FOREIGN KEY ("ProcessDefinitionId") REFERENCES "processengine_ProcessDefinitions" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "bom_BomItemSubstitutes" (
        "Id" RAW(16) NOT NULL,
        "BomItemId" RAW(16) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "QuantityFactor" DECIMAL(18,6) NOT NULL,
        "Priority" NUMBER(10) NOT NULL,
        "Reason" NVARCHAR2(500),
        "ValidFrom" TIMESTAMP(7) WITH TIME ZONE,
        "ValidTo" TIMESTAMP(7) WITH TIME ZONE,
        CONSTRAINT "PK_bom_BomItemSubstitutes" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_bom_BomItemSubstitutes_bom_BomItems_BomItemId" FOREIGN KEY ("BomItemId") REFERENCES "bom_BomItems" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_bom_BomItemSubstitutes_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "organization_WorkCenters" (
        "Id" RAW(16) NOT NULL,
        "ProductionLineId" RAW(16) NOT NULL,
        "CapacityPerHour" DECIMAL(12,3),
        "CostCenter" NVARCHAR2(50),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_organization_WorkCenters" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_organization_WorkCenters_organization_ProductionLines_ProductionLineId" FOREIGN KEY ("ProductionLineId") REFERENCES "organization_ProductionLines" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "processengine_ProcessStepRecords" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "ProcessInstanceId" RAW(16) NOT NULL,
        "Sequence" NUMBER(10) NOT NULL,
        "NodeId" NVARCHAR2(50),
        "NodeName" NVARCHAR2(200),
        "ActivityType" NVARCHAR2(100),
        "Outcome" NVARCHAR2(50) NOT NULL,
        "OutcomeName" NVARCHAR2(100),
        "Message" NVARCHAR2(2000),
        "VariablesJson" NCLOB,
        "Attempt" NUMBER(10) NOT NULL,
        "StartedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "FinishedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "Actor" NVARCHAR2(256),
        CONSTRAINT "PK_processengine_ProcessStepRecords" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_processengine_ProcessStepRecords_processengine_ProcessInstances_ProcessInstanceId" FOREIGN KEY ("ProcessInstanceId") REFERENCES "processengine_ProcessInstances" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "processengine_ProcessTasks" (
        "Id" RAW(16) NOT NULL,
        "ProcessInstanceId" RAW(16) NOT NULL,
        "InstanceNumber" NVARCHAR2(50),
        "NodeId" NVARCHAR2(50),
        "TokenId" NVARCHAR2(50),
        "Kind" NVARCHAR2(50) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "Title" NVARCHAR2(200),
        "Instructions" NVARCHAR2(2000),
        "AssignedRole" NVARCHAR2(100),
        "InputVariable" NVARCHAR2(100),
        "InputPattern" NVARCHAR2(500),
        "DueAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "EscalateAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "EscalationRole" NVARCHAR2(100),
        "EscalatedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "EventName" NVARCHAR2(100),
        "CorrelationKey" NVARCHAR2(200),
        "ChildInstanceId" RAW(16),
        "InstanceStartedBy" NVARCHAR2(256),
        "StarterMayNotComplete" NUMBER(1) NOT NULL,
        "Outcome" NVARCHAR2(100),
        "ResultValue" NVARCHAR2(2000),
        "Comment" NVARCHAR2(2000),
        "CompletedBy" NVARCHAR2(256),
        "CompletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_processengine_ProcessTasks" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_processengine_ProcessTasks_processengine_ProcessInstances_ProcessInstanceId" FOREIGN KEY ("ProcessInstanceId") REFERENCES "processengine_ProcessInstances" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_Operations" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "Type" NVARCHAR2(50) NOT NULL,
        "SetupTimeSeconds" DECIMAL(12,3) NOT NULL,
        "CycleTimeSeconds" DECIMAL(12,3) NOT NULL,
        "DefaultWorkCenterId" RAW(16),
        "RequiresQualityCheck" NUMBER(1) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_masterdata_Operations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_masterdata_Operations_organization_WorkCenters_DefaultWorkCenterId" FOREIGN KEY ("DefaultWorkCenterId") REFERENCES "organization_WorkCenters" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "organization_Workstations" (
        "Id" RAW(16) NOT NULL,
        "WorkCenterId" RAW(16) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_organization_Workstations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_organization_Workstations_organization_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES "organization_WorkCenters" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "routing_Routings" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "ProductId" RAW(16) NOT NULL,
        "Type" NVARCHAR2(50) NOT NULL,
        "Alternative" NUMBER(10) NOT NULL,
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "PlantId" RAW(16),
        "ProductionLineId" RAW(16),
        "WorkCenterId" RAW(16),
        "ProductVariantId" RAW(16),
        "MinLotSize" DECIMAL(18,6),
        "MaxLotSize" DECIMAL(18,6),
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_routing_Routings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_routing_Routings_masterdata_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "masterdata_ProductVariants" ("Id"),
        CONSTRAINT "FK_routing_Routings_masterdata_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "masterdata_Products" ("Id"),
        CONSTRAINT "FK_routing_Routings_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id"),
        CONSTRAINT "FK_routing_Routings_organization_ProductionLines_ProductionLineId" FOREIGN KEY ("ProductionLineId") REFERENCES "organization_ProductionLines" ("Id"),
        CONSTRAINT "FK_routing_Routings_organization_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES "organization_WorkCenters" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "workforce_OperatorQualifications" (
        "Id" RAW(16) NOT NULL,
        "OperatorId" RAW(16) NOT NULL,
        "SkillId" RAW(16) NOT NULL,
        "Level" NVARCHAR2(50) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "QualifiedOn" NVARCHAR2(10) NOT NULL,
        "ValidUntil" NVARCHAR2(10),
        "CertificateNumber" NVARCHAR2(100),
        "TrainingReference" NVARCHAR2(200),
        "WorkCenterId" RAW(16),
        "Notes" NVARCHAR2(1000),
        "GrantedBy" NVARCHAR2(256),
        "GrantedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "RevokedBy" NVARCHAR2(256),
        "RevokedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "RevokeReason" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_workforce_OperatorQualifications" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_workforce_OperatorQualifications_masterdata_Operators_OperatorId" FOREIGN KEY ("OperatorId") REFERENCES "masterdata_Operators" ("Id"),
        CONSTRAINT "FK_workforce_OperatorQualifications_organization_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES "organization_WorkCenters" ("Id"),
        CONSTRAINT "FK_workforce_OperatorQualifications_workforce_Skills_SkillId" FOREIGN KEY ("SkillId") REFERENCES "workforce_Skills" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "organization_Machines" (
        "Id" RAW(16) NOT NULL,
        "WorkCenterId" RAW(16) NOT NULL,
        "WorkstationId" RAW(16),
        "MachineType" NVARCHAR2(100),
        "Manufacturer" NVARCHAR2(100),
        "Model" NVARCHAR2(100),
        "SerialNumber" NVARCHAR2(100),
        "CommissionedOn" NVARCHAR2(10),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_organization_Machines" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_organization_Machines_organization_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES "organization_WorkCenters" ("Id"),
        CONSTRAINT "FK_organization_Machines_organization_Workstations_WorkstationId" FOREIGN KEY ("WorkstationId") REFERENCES "organization_Workstations" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "routing_RoutingRevisions" (
        "Id" RAW(16) NOT NULL,
        "RoutingId" RAW(16) NOT NULL,
        "SourceRevisionId" RAW(16),
        "RevisionCode" NVARCHAR2(50),
        "ChangeDescription" NVARCHAR2(1000),
        "Status" NVARCHAR2(50) NOT NULL,
        "EffectiveFrom" TIMESTAMP(7) WITH TIME ZONE,
        "EffectiveTo" TIMESTAMP(7) WITH TIME ZONE,
        "SubmittedBy" NVARCHAR2(256),
        "SubmittedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ApprovedBy" NVARCHAR2(256),
        "ApprovedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ReviewComment" NVARCHAR2(1000),
        "ChangeOrderId" RAW(16),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_routing_RoutingRevisions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_routing_RoutingRevisions_engineering_ChangeOrders_ChangeOrderId" FOREIGN KEY ("ChangeOrderId") REFERENCES "engineering_ChangeOrders" ("Id"),
        CONSTRAINT "FK_routing_RoutingRevisions_routing_Routings_RoutingId" FOREIGN KEY ("RoutingId") REFERENCES "routing_Routings" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "automation_AndonCalls" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(30),
        "PlantId" RAW(16) NOT NULL,
        "ProductionLineId" RAW(16),
        "WorkCenterId" RAW(16),
        "MachineId" RAW(16),
        "Category" NVARCHAR2(50) NOT NULL,
        "Source" NVARCHAR2(50) NOT NULL,
        "MachineAlarmId" RAW(16),
        "Message" NVARCHAR2(500),
        "Status" NVARCHAR2(50) NOT NULL,
        "RaisedBy" NVARCHAR2(256),
        "RaisedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "EscalationLevel" NUMBER(10) NOT NULL,
        "LastEscalatedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "AcknowledgedBy" NVARCHAR2(256),
        "AcknowledgedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ResolvedBy" NVARCHAR2(256),
        "ResolvedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "Resolution" NVARCHAR2(1000),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_automation_AndonCalls" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_automation_AndonCalls_organization_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES "organization_Machines" ("Id"),
        CONSTRAINT "FK_automation_AndonCalls_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id"),
        CONSTRAINT "FK_automation_AndonCalls_organization_ProductionLines_ProductionLineId" FOREIGN KEY ("ProductionLineId") REFERENCES "organization_ProductionLines" ("Id"),
        CONSTRAINT "FK_automation_AndonCalls_organization_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES "organization_WorkCenters" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_Connections" (
        "Id" RAW(16) NOT NULL,
        "MachineId" RAW(16) NOT NULL,
        "EdgeGatewayId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Protocol" NVARCHAR2(50) NOT NULL,
        "Endpoint" NVARCHAR2(300),
        "Port" NUMBER(10),
        "OptionsJson" NCLOB,
        "PollingIntervalMilliseconds" NUMBER(10) NOT NULL,
        "TimeoutMilliseconds" NUMBER(10) NOT NULL,
        "ReconnectMinimumSeconds" NUMBER(10) NOT NULL,
        "ReconnectMaximumSeconds" NUMBER(10) NOT NULL,
        "AutoReportProduction" NUMBER(1) NOT NULL,
        "IsEnabled" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_machine_Connections" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_Connections_machine_EdgeGateways_EdgeGatewayId" FOREIGN KEY ("EdgeGatewayId") REFERENCES "machine_EdgeGateways" ("Id"),
        CONSTRAINT "FK_machine_Connections_organization_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES "organization_Machines" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_MachineStatus" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "State" NVARCHAR2(50) NOT NULL,
        "StateSinceUtc" TIMESTAMP(7) WITH TIME ZONE,
        "IsConnected" NUMBER(1) NOT NULL,
        "IsRunning" NUMBER(1),
        "HasFault" NUMBER(1),
        "IsInSetup" NUMBER(1),
        "LastCycleTimeSeconds" DECIMAL(18,4),
        "LastCycleAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        CONSTRAINT "PK_machine_MachineStatus" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_MachineStatus_organization_Machines_Id" FOREIGN KEY ("Id") REFERENCES "organization_Machines" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_StateHistory" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "MachineId" RAW(16) NOT NULL,
        "State" NVARCHAR2(50) NOT NULL,
        "StartUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "EndUtc" TIMESTAMP(7) WITH TIME ZONE,
        CONSTRAINT "PK_machine_StateHistory" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_StateHistory_organization_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES "organization_Machines" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_Equipment" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "Class" NVARCHAR2(50) NOT NULL,
        "PlantId" RAW(16) NOT NULL,
        "ParentEquipmentId" RAW(16),
        "WorkCenterId" RAW(16),
        "MachineId" RAW(16),
        "Manufacturer" NVARCHAR2(100),
        "Model" NVARCHAR2(100),
        "SerialNumber" NVARCHAR2(100),
        "AssetNumber" NVARCHAR2(50),
        "CommissionedOn" NVARCHAR2(10),
        "Status" NVARCHAR2(50) NOT NULL,
        "DecommissionedOn" NVARCHAR2(10),
        "CalibrationIntervalDays" NUMBER(10),
        "LastCalibratedOn" NVARCHAR2(10),
        "LastCalibrationResult" NVARCHAR2(50),
        "CalibrationDueOn" NVARCHAR2(10),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_masterdata_Equipment" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_masterdata_Equipment_masterdata_Equipment_ParentEquipmentId" FOREIGN KEY ("ParentEquipmentId") REFERENCES "masterdata_Equipment" ("Id"),
        CONSTRAINT "FK_masterdata_Equipment_organization_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES "organization_Machines" ("Id"),
        CONSTRAINT "FK_masterdata_Equipment_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id"),
        CONSTRAINT "FK_masterdata_Equipment_organization_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES "organization_WorkCenters" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_Tools" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "ToolType" NVARCHAR2(100),
        "SerialNumber" NVARCHAR2(100),
        "PlantId" RAW(16),
        "CalibrationDueOn" NVARCHAR2(10),
        "Status" NVARCHAR2(50) NOT NULL,
        "LifeLimit" DECIMAL(18,4),
        "LifeUnit" NVARCHAR2(30),
        "LifeWarningPercent" NUMBER(10) DEFAULT 90 NOT NULL,
        "UsageCount" DECIMAL(18,4) NOT NULL,
        "TotalUsageCount" DECIMAL(18,4) NOT NULL,
        "RegrindCount" NUMBER(10) NOT NULL,
        "LastUsedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "IsTorqueTool" NUMBER(1) NOT NULL,
        "TorqueMinimumNewtonMetres" DECIMAL(18,4),
        "TorqueMaximumNewtonMetres" DECIMAL(18,4),
        "CalibrationIntervalDays" NUMBER(10),
        "LastCalibratedOn" NVARCHAR2(10),
        "LastCalibrationFailed" NUMBER(1) NOT NULL,
        "AssignedMachineId" RAW(16),
        "AssignedWorkCenterId" RAW(16),
        "AssignedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_masterdata_Tools" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_masterdata_Tools_organization_Machines_AssignedMachineId" FOREIGN KEY ("AssignedMachineId") REFERENCES "organization_Machines" ("Id"),
        CONSTRAINT "FK_masterdata_Tools_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id"),
        CONSTRAINT "FK_masterdata_Tools_organization_WorkCenters_AssignedWorkCenterId" FOREIGN KEY ("AssignedWorkCenterId") REFERENCES "organization_WorkCenters" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "production_ProductionOrders" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "Type" NVARCHAR2(50) NOT NULL,
        "Source" NVARCHAR2(50) DEFAULT N''Mes'' NOT NULL,
        "Mode" NVARCHAR2(50) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "ProductId" RAW(16) NOT NULL,
        "ProductVariantId" RAW(16),
        "PlantId" RAW(16) NOT NULL,
        "ProductionLineId" RAW(16),
        "BomId" RAW(16),
        "BomRevisionId" RAW(16),
        "RoutingId" RAW(16) NOT NULL,
        "RoutingRevisionId" RAW(16) NOT NULL,
        "Quantity" DECIMAL(18,6) NOT NULL,
        "UomId" RAW(16) NOT NULL,
        "Priority" NUMBER(10) NOT NULL,
        "PlannedStart" TIMESTAMP(7) WITH TIME ZONE,
        "DueDate" TIMESTAMP(7) WITH TIME ZONE,
        "ScheduledStart" TIMESTAMP(7) WITH TIME ZONE,
        "ScheduledEnd" TIMESTAMP(7) WITH TIME ZONE,
        "ActualStart" TIMESTAMP(7) WITH TIME ZONE,
        "ActualEnd" TIMESTAMP(7) WITH TIME ZONE,
        "BatchNumber" NVARCHAR2(50),
        "CustomerId" RAW(16),
        "ExternalReference" NVARCHAR2(100),
        "OverDeliveryTolerancePercent" DECIMAL(7,3) NOT NULL,
        "Notes" NVARCHAR2(2000),
        "ParentOrderId" RAW(16),
        "MergedIntoOrderId" RAW(16),
        "ReworkOfOrderId" RAW(16),
        "GoodQuantity" DECIMAL(18,6) NOT NULL,
        "ScrapQuantity" DECIMAL(18,6) NOT NULL,
        "ReworkQuantity" DECIMAL(18,6) NOT NULL,
        "ReworkOrderedQuantity" DECIMAL(18,6) NOT NULL,
        "StatusReason" NVARCHAR2(500),
        "ArchivedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_production_ProductionOrders" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_production_ProductionOrders_bom_BomRevisions_BomRevisionId" FOREIGN KEY ("BomRevisionId") REFERENCES "bom_BomRevisions" ("Id"),
        CONSTRAINT "FK_production_ProductionOrders_bom_Boms_BomId" FOREIGN KEY ("BomId") REFERENCES "bom_Boms" ("Id"),
        CONSTRAINT "FK_production_ProductionOrders_masterdata_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "masterdata_Customers" ("Id"),
        CONSTRAINT "FK_production_ProductionOrders_masterdata_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "masterdata_ProductVariants" ("Id"),
        CONSTRAINT "FK_production_ProductionOrders_masterdata_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "masterdata_Products" ("Id"),
        CONSTRAINT "FK_production_ProductionOrders_masterdata_UnitsOfMeasure_UomId" FOREIGN KEY ("UomId") REFERENCES "masterdata_UnitsOfMeasure" ("Id"),
        CONSTRAINT "FK_production_ProductionOrders_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id"),
        CONSTRAINT "FK_production_ProductionOrders_organization_ProductionLines_ProductionLineId" FOREIGN KEY ("ProductionLineId") REFERENCES "organization_ProductionLines" ("Id"),
        CONSTRAINT "FK_production_ProductionOrders_production_ProductionOrders_MergedIntoOrderId" FOREIGN KEY ("MergedIntoOrderId") REFERENCES "production_ProductionOrders" ("Id"),
        CONSTRAINT "FK_production_ProductionOrders_production_ProductionOrders_ParentOrderId" FOREIGN KEY ("ParentOrderId") REFERENCES "production_ProductionOrders" ("Id"),
        CONSTRAINT "FK_production_ProductionOrders_production_ProductionOrders_ReworkOfOrderId" FOREIGN KEY ("ReworkOfOrderId") REFERENCES "production_ProductionOrders" ("Id"),
        CONSTRAINT "FK_production_ProductionOrders_routing_RoutingRevisions_RoutingRevisionId" FOREIGN KEY ("RoutingRevisionId") REFERENCES "routing_RoutingRevisions" ("Id"),
        CONSTRAINT "FK_production_ProductionOrders_routing_Routings_RoutingId" FOREIGN KEY ("RoutingId") REFERENCES "routing_Routings" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "routing_OperationLinks" (
        "Id" RAW(16) NOT NULL,
        "RoutingRevisionId" RAW(16) NOT NULL,
        "PredecessorNumber" NUMBER(10) NOT NULL,
        "SuccessorNumber" NUMBER(10) NOT NULL,
        CONSTRAINT "PK_routing_OperationLinks" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_routing_OperationLinks_routing_RoutingRevisions_RoutingRevisionId" FOREIGN KEY ("RoutingRevisionId") REFERENCES "routing_RoutingRevisions" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_ConnectionStatus" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "MachineId" RAW(16) NOT NULL,
        "State" NVARCHAR2(50) NOT NULL,
        "StateSinceUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastConnectedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastDataAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastError" NVARCHAR2(1000),
        "ReconnectCount" NUMBER(10) NOT NULL,
        CONSTRAINT "PK_machine_ConnectionStatus" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_ConnectionStatus_machine_Connections_Id" FOREIGN KEY ("Id") REFERENCES "machine_Connections" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_Tags" (
        "Id" RAW(16) NOT NULL,
        "ConnectionId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Address" NVARCHAR2(300),
        "DataType" NVARCHAR2(50) NOT NULL,
        "Access" NVARCHAR2(50) NOT NULL,
        "Role" NVARCHAR2(50) NOT NULL,
        "ScaleFactor" DECIMAL(18,6) NOT NULL,
        "Offset" DECIMAL(18,6) NOT NULL,
        "Deadband" DECIMAL(18,6) NOT NULL,
        "EngineeringUnit" NVARCHAR2(20),
        "IsHistorized" NUMBER(1) NOT NULL,
        "IsEnabled" NUMBER(1) NOT NULL,
        "PointGroup" NVARCHAR2(50),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_machine_Tags" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_Tags_machine_Connections_ConnectionId" FOREIGN KEY ("ConnectionId") REFERENCES "machine_Connections" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_EquipmentProperties" (
        "Id" RAW(16) NOT NULL,
        "EquipmentId" RAW(16) NOT NULL,
        "Name" NVARCHAR2(100),
        "Value" NVARCHAR2(500),
        "Unit" NVARCHAR2(20),
        CONSTRAINT "PK_masterdata_EquipmentProperties" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_masterdata_EquipmentProperties_masterdata_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES "masterdata_Equipment" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "masterdata_Resources" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(1000),
        "Type" NVARCHAR2(50) NOT NULL,
        "PlantId" RAW(16) NOT NULL,
        "WorkCenterId" RAW(16),
        "EquipmentId" RAW(16),
        "Units" NUMBER(10) NOT NULL,
        "HoursPerDay" DECIMAL(5,2) NOT NULL,
        "EfficiencyPercent" DECIMAL(7,3) NOT NULL,
        "CostRatePerHour" DECIMAL(18,4),
        "CurrencyCode" NVARCHAR2(3),
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_masterdata_Resources" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_masterdata_Resources_masterdata_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES "masterdata_Equipment" ("Id"),
        CONSTRAINT "FK_masterdata_Resources_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id"),
        CONSTRAINT "FK_masterdata_Resources_organization_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES "organization_WorkCenters" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "maintenance_MaintenancePlans" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(2000),
        "EquipmentId" RAW(16),
        "ToolId" RAW(16),
        "PlantId" RAW(16),
        "Type" NVARCHAR2(50) NOT NULL,
        "Trigger" NVARCHAR2(50) NOT NULL,
        "IntervalDays" NUMBER(10),
        "UsageInterval" DECIMAL(18,4),
        "UsageUnit" NVARCHAR2(30),
        "LeadDays" NUMBER(10) NOT NULL,
        "Priority" NVARCHAR2(50) NOT NULL,
        "EstimatedMinutes" NUMBER(10) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "LastPerformedOn" NVARCHAR2(10),
        "MeterAtLastPerformance" DECIMAL(18,4) NOT NULL,
        "CurrentMeterReading" DECIMAL(18,4) NOT NULL,
        "MeterReadAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "NextDueOn" NVARCHAR2(10),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_maintenance_MaintenancePlans" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_maintenance_MaintenancePlans_masterdata_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES "masterdata_Equipment" ("Id"),
        CONSTRAINT "FK_maintenance_MaintenancePlans_masterdata_Tools_ToolId" FOREIGN KEY ("ToolId") REFERENCES "masterdata_Tools" ("Id"),
        CONSTRAINT "FK_maintenance_MaintenancePlans_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "maintenance_ToolUsage" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "ToolId" RAW(16) NOT NULL,
        "Quantity" DECIMAL(18,4) NOT NULL,
        "UsageCountAfter" DECIMAL(18,4) NOT NULL,
        "ProductionOrderId" RAW(16),
        "OrderNumber" NVARCHAR2(50),
        "OrderOperationId" RAW(16),
        "OperationNumber" NUMBER(10),
        "MachineId" RAW(16),
        "OperatorId" RAW(16),
        "RecordedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "RecordedBy" NVARCHAR2(256),
        CONSTRAINT "PK_maintenance_ToolUsage" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_maintenance_ToolUsage_masterdata_Tools_ToolId" FOREIGN KEY ("ToolId") REFERENCES "masterdata_Tools" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "emr_Headers" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "EmrDefinitionId" RAW(16) NOT NULL,
        "DefinitionCode" NVARCHAR2(50),
        "DefinitionName" NVARCHAR2(200),
        "KeyText" NVARCHAR2(400),
        "Description" NVARCHAR2(500),
        "ProductionOrderId" RAW(16),
        "OrderNumber" NVARCHAR2(50),
        "Status" NVARCHAR2(50) NOT NULL,
        "RetentionDays" NUMBER(10),
        "OpenedBy" NVARCHAR2(256),
        "OpenedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ClosedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "RetainUntilUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_emr_Headers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_emr_Headers_emr_Definitions_EmrDefinitionId" FOREIGN KEY ("EmrDefinitionId") REFERENCES "emr_Definitions" ("Id"),
        CONSTRAINT "FK_emr_Headers_production_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES "production_ProductionOrders" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "material_Lots" (
        "Id" RAW(16) NOT NULL,
        "LotNumber" NVARCHAR2(50),
        "MaterialId" RAW(16) NOT NULL,
        "Origin" NVARCHAR2(50) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "StatusReason" NVARCHAR2(500),
        "StatusChangedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "StatusChangedBy" NVARCHAR2(256),
        "CreatedFirstAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ManufacturedOn" NVARCHAR2(10),
        "ExpiresOn" NVARCHAR2(10),
        "SupplierId" RAW(16),
        "SupplierLotNumber" NVARCHAR2(100),
        "ReceiptReference" NVARCHAR2(100),
        "ProductionOrderId" RAW(16),
        "ReceivedQuantity" DECIMAL(18,6) NOT NULL,
        "Notes" NVARCHAR2(1000),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_material_Lots" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_material_Lots_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id"),
        CONSTRAINT "FK_material_Lots_masterdata_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "masterdata_Suppliers" ("Id"),
        CONSTRAINT "FK_material_Lots_production_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES "production_ProductionOrders" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "pharmaceutical_BatchReviews" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "ProductionOrderId" RAW(16) NOT NULL,
        "OrderNumber" NVARCHAR2(50),
        "BatchNumber" NVARCHAR2(100),
        "Status" NVARCHAR2(50) NOT NULL,
        "OpenedBy" NVARCHAR2(256),
        "ReviewedBy" NVARCHAR2(256),
        "ReviewCompletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DecidedBy" NVARCHAR2(256),
        "DecidedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DecisionComment" NVARCHAR2(1000),
        "DecisionSignatureId" RAW(16),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_pharmaceutical_BatchReviews" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_pharmaceutical_BatchReviews_production_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES "production_ProductionOrders" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "production_OrderComponents" (
        "Id" RAW(16) NOT NULL,
        "ProductionOrderId" RAW(16) NOT NULL,
        "BomItemId" RAW(16),
        "ItemNumber" NUMBER(10) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "UomId" RAW(16) NOT NULL,
        "Category" NVARCHAR2(50) NOT NULL,
        "RequiredQuantity" DECIMAL(18,6) NOT NULL,
        "QuantityPerUnit" DECIMAL(24,10) NOT NULL,
        "IsFixedQuantity" NUMBER(1) NOT NULL,
        "ConsumedQuantity" DECIMAL(18,6) NOT NULL,
        "OperationNumber" NUMBER(10) NOT NULL,
        "IsBackflushed" NUMBER(1) NOT NULL,
        "IsCritical" NUMBER(1) NOT NULL,
        "LastConsumedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        CONSTRAINT "PK_production_OrderComponents" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_production_OrderComponents_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id"),
        CONSTRAINT "FK_production_OrderComponents_masterdata_UnitsOfMeasure_UomId" FOREIGN KEY ("UomId") REFERENCES "masterdata_UnitsOfMeasure" ("Id"),
        CONSTRAINT "FK_production_OrderComponents_production_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES "production_ProductionOrders" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "production_OrderEvents" (
        "Id" RAW(16) NOT NULL,
        "ProductionOrderId" RAW(16) NOT NULL,
        "Kind" NVARCHAR2(50) NOT NULL,
        "OccurredAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "Actor" NVARCHAR2(256),
        "Message" NVARCHAR2(1000),
        "OperationNumber" NUMBER(10),
        CONSTRAINT "PK_production_OrderEvents" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_production_OrderEvents_production_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES "production_ProductionOrders" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_ActionGroupPoints" (
        "Id" RAW(16) NOT NULL,
        "ActionGroupId" RAW(16) NOT NULL,
        "TagId" RAW(16) NOT NULL,
        "IsTrigger" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_machine_ActionGroupPoints" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_ActionGroupPoints_machine_ActionGroups_ActionGroupId" FOREIGN KEY ("ActionGroupId") REFERENCES "machine_ActionGroups" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_machine_ActionGroupPoints_machine_Tags_TagId" FOREIGN KEY ("TagId") REFERENCES "machine_Tags" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_AlarmRules" (
        "Id" RAW(16) NOT NULL,
        "ConnectionId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "TagId" RAW(16) NOT NULL,
        "Condition" NVARCHAR2(50) NOT NULL,
        "Threshold" NVARCHAR2(100),
        "Severity" NVARCHAR2(50) NOT NULL,
        "Message" NVARCHAR2(500),
        "RaiseAndon" NUMBER(1) NOT NULL,
        "AndonCategory" NVARCHAR2(50) NOT NULL,
        "IsEnabled" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_machine_AlarmRules" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_AlarmRules_machine_Connections_ConnectionId" FOREIGN KEY ("ConnectionId") REFERENCES "machine_Connections" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_machine_AlarmRules_machine_Tags_TagId" FOREIGN KEY ("TagId") REFERENCES "machine_Tags" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_Handshakes" (
        "Id" RAW(16) NOT NULL,
        "ConnectionId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "TriggerTagId" RAW(16) NOT NULL,
        "TriggerValue" NVARCHAR2(100),
        "Action" NVARCHAR2(50) NOT NULL,
        "AcknowledgeTagId" RAW(16) NOT NULL,
        "SuccessValue" NVARCHAR2(100),
        "FailureValue" NVARCHAR2(100),
        "IsEnabled" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        CONSTRAINT "PK_machine_Handshakes" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_Handshakes_machine_Connections_ConnectionId" FOREIGN KEY ("ConnectionId") REFERENCES "machine_Connections" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_machine_Handshakes_machine_Tags_AcknowledgeTagId" FOREIGN KEY ("AcknowledgeTagId") REFERENCES "machine_Tags" ("Id"),
        CONSTRAINT "FK_machine_Handshakes_machine_Tags_TriggerTagId" FOREIGN KEY ("TriggerTagId") REFERENCES "machine_Tags" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_TagValues" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "ConnectionId" RAW(16) NOT NULL,
        "MachineId" RAW(16) NOT NULL,
        "Value" NVARCHAR2(1000),
        "NumericValue" DECIMAL(28,8),
        "Quality" NVARCHAR2(50) NOT NULL,
        "SourceTimestampUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ReceivedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        CONSTRAINT "PK_machine_TagValues" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_TagValues_machine_Tags_Id" FOREIGN KEY ("Id") REFERENCES "machine_Tags" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_WriteCommands" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "EdgeGatewayId" RAW(16) NOT NULL,
        "ConnectionId" RAW(16) NOT NULL,
        "MachineId" RAW(16) NOT NULL,
        "TagId" RAW(16) NOT NULL,
        "Value" NVARCHAR2(1000),
        "Reason" NVARCHAR2(500),
        "RequestedBy" NVARCHAR2(256),
        "RequestedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ExpiresAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "SentAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CompletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "Error" NVARCHAR2(1000),
        CONSTRAINT "PK_machine_WriteCommands" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_WriteCommands_machine_Tags_TagId" FOREIGN KEY ("TagId") REFERENCES "machine_Tags" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "production_OrderOperations" (
        "Id" RAW(16) NOT NULL,
        "ProductionOrderId" RAW(16) NOT NULL,
        "RoutingOperationId" RAW(16),
        "OperationNumber" NUMBER(10) NOT NULL,
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(2000),
        "Type" NVARCHAR2(50) NOT NULL,
        "WorkCenterId" RAW(16),
        "MachineId" RAW(16),
        "ResourceId" RAW(16),
        "SetupTimeSeconds" DECIMAL(18,6) NOT NULL,
        "CycleTimeSeconds" DECIMAL(18,6) NOT NULL,
        "TeardownTimeSeconds" DECIMAL(18,6) NOT NULL,
        "BaseQuantity" DECIMAL(18,6) NOT NULL,
        "LaborCount" DECIMAL(9,3) NOT NULL,
        "SkillCode" NVARCHAR2(50),
        "IsReportingPoint" NUMBER(1) NOT NULL,
        "WorkInstructions" NCLOB,
        "PredecessorNumbers" NVARCHAR2(500),
        "Status" NVARCHAR2(50) NOT NULL,
        "GoodQuantity" DECIMAL(18,6) NOT NULL,
        "ScrapQuantity" DECIMAL(18,6) NOT NULL,
        "ReworkQuantity" DECIMAL(18,6) NOT NULL,
        "ScheduledStart" TIMESTAMP(7) WITH TIME ZONE,
        "ScheduledEnd" TIMESTAMP(7) WITH TIME ZONE,
        "ActualStart" TIMESTAMP(7) WITH TIME ZONE,
        "ActualEnd" TIMESTAMP(7) WITH TIME ZONE,
        "AssignedMachineId" RAW(16),
        "AssignedOperatorId" RAW(16),
        "DispatchSequence" NUMBER(10),
        "DispatchedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        CONSTRAINT "PK_production_OrderOperations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_production_OrderOperations_masterdata_Operators_AssignedOperatorId" FOREIGN KEY ("AssignedOperatorId") REFERENCES "masterdata_Operators" ("Id"),
        CONSTRAINT "FK_production_OrderOperations_masterdata_Resources_ResourceId" FOREIGN KEY ("ResourceId") REFERENCES "masterdata_Resources" ("Id"),
        CONSTRAINT "FK_production_OrderOperations_organization_Machines_AssignedMachineId" FOREIGN KEY ("AssignedMachineId") REFERENCES "organization_Machines" ("Id"),
        CONSTRAINT "FK_production_OrderOperations_organization_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES "organization_Machines" ("Id"),
        CONSTRAINT "FK_production_OrderOperations_organization_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES "organization_WorkCenters" ("Id"),
        CONSTRAINT "FK_production_OrderOperations_production_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES "production_ProductionOrders" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "routing_Operations" (
        "Id" RAW(16) NOT NULL,
        "RoutingRevisionId" RAW(16) NOT NULL,
        "OperationNumber" NUMBER(10) NOT NULL,
        "OperationDefinitionId" RAW(16),
        "Name" NVARCHAR2(200),
        "Description" NVARCHAR2(2000),
        "Type" NVARCHAR2(50) NOT NULL,
        "WorkCenterId" RAW(16),
        "MachineId" RAW(16),
        "ResourceId" RAW(16),
        "SetupTimeSeconds" DECIMAL(12,3) NOT NULL,
        "CycleTimeSeconds" DECIMAL(12,3) NOT NULL,
        "TeardownTimeSeconds" DECIMAL(12,3) NOT NULL,
        "BaseQuantity" DECIMAL(18,6) NOT NULL,
        "TaktTimeSeconds" DECIMAL(12,3),
        "LaborCount" DECIMAL(7,2) NOT NULL,
        "SkillCode" NVARCHAR2(50),
        "IsReportingPoint" NUMBER(1) NOT NULL,
        "WorkInstructions" NCLOB,
        CONSTRAINT "PK_routing_Operations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_routing_Operations_masterdata_Operations_OperationDefinitionId" FOREIGN KEY ("OperationDefinitionId") REFERENCES "masterdata_Operations" ("Id"),
        CONSTRAINT "FK_routing_Operations_masterdata_Resources_ResourceId" FOREIGN KEY ("ResourceId") REFERENCES "masterdata_Resources" ("Id"),
        CONSTRAINT "FK_routing_Operations_organization_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES "organization_Machines" ("Id"),
        CONSTRAINT "FK_routing_Operations_organization_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES "organization_WorkCenters" ("Id"),
        CONSTRAINT "FK_routing_Operations_routing_RoutingRevisions_RoutingRevisionId" FOREIGN KEY ("RoutingRevisionId") REFERENCES "routing_RoutingRevisions" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "maintenance_MaintenancePlanSpareParts" (
        "Id" RAW(16) NOT NULL,
        "MaintenancePlanId" RAW(16) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "Quantity" DECIMAL(18,4) NOT NULL,
        CONSTRAINT "PK_maintenance_MaintenancePlanSpareParts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_maintenance_MaintenancePlanSpareParts_maintenance_MaintenancePlans_MaintenancePlanId" FOREIGN KEY ("MaintenancePlanId") REFERENCES "maintenance_MaintenancePlans" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_maintenance_MaintenancePlanSpareParts_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "maintenance_MaintenancePlanTasks" (
        "Id" RAW(16) NOT NULL,
        "MaintenancePlanId" RAW(16) NOT NULL,
        "Sequence" NUMBER(10) NOT NULL,
        "Description" NVARCHAR2(500),
        "RequiresMeasurement" NUMBER(1) NOT NULL,
        "Unit" NVARCHAR2(30),
        "LowerLimit" DECIMAL(18,6),
        "UpperLimit" DECIMAL(18,6),
        CONSTRAINT "PK_maintenance_MaintenancePlanTasks" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_maintenance_MaintenancePlanTasks_maintenance_MaintenancePlans_MaintenancePlanId" FOREIGN KEY ("MaintenancePlanId") REFERENCES "maintenance_MaintenancePlans" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "maintenance_WorkOrders" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(30),
        "EquipmentId" RAW(16),
        "ToolId" RAW(16),
        "PlantId" RAW(16),
        "Type" NVARCHAR2(50) NOT NULL,
        "Priority" NVARCHAR2(50) NOT NULL,
        "Title" NVARCHAR2(200),
        "Description" NVARCHAR2(2000),
        "DueOn" NVARCHAR2(10),
        "MaintenancePlanId" RAW(16),
        "AndonCallId" RAW(16),
        "Status" NVARCHAR2(50) NOT NULL,
        "ReportedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ReportedBy" NVARCHAR2(256),
        "AssignedTechnician" NVARCHAR2(256),
        "AssignedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "FailureStartedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "StartedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "HoldReason" NVARCHAR2(500),
        "CompletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CompletedBy" NVARCHAR2(256),
        "RestoredAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "FailureCode" NVARCHAR2(50),
        "Cause" NVARCHAR2(1000),
        "Remedy" NVARCHAR2(1000),
        "CompletionNotes" NVARCHAR2(2000),
        "ClosedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ClosedBy" NVARCHAR2(256),
        "CancelReason" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_maintenance_WorkOrders" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_maintenance_WorkOrders_automation_AndonCalls_AndonCallId" FOREIGN KEY ("AndonCallId") REFERENCES "automation_AndonCalls" ("Id"),
        CONSTRAINT "FK_maintenance_WorkOrders_maintenance_MaintenancePlans_MaintenancePlanId" FOREIGN KEY ("MaintenancePlanId") REFERENCES "maintenance_MaintenancePlans" ("Id"),
        CONSTRAINT "FK_maintenance_WorkOrders_masterdata_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES "masterdata_Equipment" ("Id"),
        CONSTRAINT "FK_maintenance_WorkOrders_masterdata_Tools_ToolId" FOREIGN KEY ("ToolId") REFERENCES "masterdata_Tools" ("Id"),
        CONSTRAINT "FK_maintenance_WorkOrders_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "emr_Annotations" (
        "Id" RAW(16) NOT NULL,
        "EmrHeaderId" RAW(16) NOT NULL,
        "EmrRecordId" RAW(16),
        "Kind" NVARCHAR2(50) NOT NULL,
        "Text" NVARCHAR2(1500),
        "CreatedBy" NVARCHAR2(256),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_emr_Annotations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_emr_Annotations_emr_Headers_EmrHeaderId" FOREIGN KEY ("EmrHeaderId") REFERENCES "emr_Headers" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "emr_Records" (
        "Id" RAW(16) NOT NULL,
        "EmrHeaderId" RAW(16) NOT NULL,
        "EmrRecordDefinitionId" RAW(16) NOT NULL,
        "Name" NVARCHAR2(100),
        "BreakdownCode" NVARCHAR2(50),
        "IsException" NUMBER(1) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "EnforceSequence" NUMBER(1) NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_emr_Records" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_emr_Records_emr_Headers_EmrHeaderId" FOREIGN KEY ("EmrHeaderId") REFERENCES "emr_Headers" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "material_SerialNumbers" (
        "Id" RAW(16) NOT NULL,
        "SerialNumber" NVARCHAR2(50),
        "MaterialId" RAW(16) NOT NULL,
        "LotId" RAW(16),
        "Status" NVARCHAR2(50) NOT NULL,
        "StorageLocationId" RAW(16),
        "ProducedByOrderId" RAW(16),
        "ConsumedByOrderId" RAW(16),
        "StatusReason" NVARCHAR2(500),
        "LastMovedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_material_SerialNumbers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_material_SerialNumbers_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id"),
        CONSTRAINT "FK_material_SerialNumbers_material_Lots_LotId" FOREIGN KEY ("LotId") REFERENCES "material_Lots" ("Id"),
        CONSTRAINT "FK_material_SerialNumbers_organization_StorageLocations_StorageLocationId" FOREIGN KEY ("StorageLocationId") REFERENCES "organization_StorageLocations" ("Id"),
        CONSTRAINT "FK_material_SerialNumbers_production_ProductionOrders_ConsumedByOrderId" FOREIGN KEY ("ConsumedByOrderId") REFERENCES "production_ProductionOrders" ("Id"),
        CONSTRAINT "FK_material_SerialNumbers_production_ProductionOrders_ProducedByOrderId" FOREIGN KEY ("ProducedByOrderId") REFERENCES "production_ProductionOrders" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "quality_InspectionLots" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "InspectionType" NVARCHAR2(50) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "PlantId" RAW(16),
        "MaterialLotId" RAW(16),
        "ProductionOrderId" RAW(16),
        "SupplierId" RAW(16),
        "LotQuantity" DECIMAL(18,6) NOT NULL,
        "UomId" RAW(16),
        "Reference" NVARCHAR2(100),
        "InspectionPlanId" RAW(16),
        "PlanCode" NVARCHAR2(50),
        "PlanVersion" NUMBER(10),
        "Status" NVARCHAR2(50) NOT NULL,
        "CreatedOnUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedByName" NVARCHAR2(256),
        "Verdict" NVARCHAR2(50),
        "Decision" NVARCHAR2(50),
        "DecisionReason" NVARCHAR2(1000),
        "DecidedBy" NVARCHAR2(256),
        "DecidedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "NonconformanceId" RAW(16),
        "CancelReason" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_quality_InspectionLots" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_quality_InspectionLots_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id"),
        CONSTRAINT "FK_quality_InspectionLots_masterdata_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "masterdata_Suppliers" ("Id"),
        CONSTRAINT "FK_quality_InspectionLots_masterdata_UnitsOfMeasure_UomId" FOREIGN KEY ("UomId") REFERENCES "masterdata_UnitsOfMeasure" ("Id"),
        CONSTRAINT "FK_quality_InspectionLots_material_Lots_MaterialLotId" FOREIGN KEY ("MaterialLotId") REFERENCES "material_Lots" ("Id"),
        CONSTRAINT "FK_quality_InspectionLots_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id"),
        CONSTRAINT "FK_quality_InspectionLots_production_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES "production_ProductionOrders" ("Id"),
        CONSTRAINT "FK_quality_InspectionLots_quality_InspectionPlans_InspectionPlanId" FOREIGN KEY ("InspectionPlanId") REFERENCES "quality_InspectionPlans" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "warehouse_StockBalances" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "Version" RAW(16) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "LotId" RAW(16),
        "StorageLocationId" RAW(16) NOT NULL,
        "WarehouseId" RAW(16) NOT NULL,
        "PlantId" RAW(16) NOT NULL,
        "Quantity" DECIMAL(18,6) NOT NULL,
        "LastMovementAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        CONSTRAINT "PK_warehouse_StockBalances" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_warehouse_StockBalances_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id"),
        CONSTRAINT "FK_warehouse_StockBalances_material_Lots_LotId" FOREIGN KEY ("LotId") REFERENCES "material_Lots" ("Id"),
        CONSTRAINT "FK_warehouse_StockBalances_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id"),
        CONSTRAINT "FK_warehouse_StockBalances_organization_StorageLocations_StorageLocationId" FOREIGN KEY ("StorageLocationId") REFERENCES "organization_StorageLocations" ("Id"),
        CONSTRAINT "FK_warehouse_StockBalances_organization_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "organization_Warehouses" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "pharmaceutical_BatchReviewItems" (
        "Id" RAW(16) NOT NULL,
        "BatchRecordReviewId" RAW(16) NOT NULL,
        "Kind" NVARCHAR2(50) NOT NULL,
        "Description" NVARCHAR2(500),
        "ReferenceType" NVARCHAR2(50),
        "ReferenceId" RAW(16),
        "Result" NVARCHAR2(50) NOT NULL,
        "Comment" NVARCHAR2(1000),
        "ReviewedBy" NVARCHAR2(256),
        "ReviewedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        CONSTRAINT "PK_pharmaceutical_BatchReviewItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_pharmaceutical_BatchReviewItems_pharmaceutical_BatchReviews_BatchRecordReviewId" FOREIGN KEY ("BatchRecordReviewId") REFERENCES "pharmaceutical_BatchReviews" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "machine_Alarms" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "AlarmRuleId" RAW(16) NOT NULL,
        "ConnectionId" RAW(16) NOT NULL,
        "MachineId" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Message" NVARCHAR2(500),
        "Severity" NVARCHAR2(50) NOT NULL,
        "TriggerValue" NVARCHAR2(100),
        "RaisedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ClearedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "AcknowledgedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "AcknowledgedBy" NVARCHAR2(256),
        "AndonCallId" RAW(16),
        CONSTRAINT "PK_machine_Alarms" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_machine_Alarms_machine_AlarmRules_AlarmRuleId" FOREIGN KEY ("AlarmRuleId") REFERENCES "machine_AlarmRules" ("Id"),
        CONSTRAINT "FK_machine_Alarms_organization_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES "organization_Machines" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "production_Confirmations" (
        "Id" RAW(16) NOT NULL,
        "ProductionOrderId" RAW(16) NOT NULL,
        "OperationId" RAW(16) NOT NULL,
        "OperationNumber" NUMBER(10) NOT NULL,
        "WorkCenterId" RAW(16),
        "GoodQuantity" DECIMAL(18,6) NOT NULL,
        "ScrapQuantity" DECIMAL(18,6) NOT NULL,
        "ReworkQuantity" DECIMAL(18,6) NOT NULL,
        "ScrapReason" NVARCHAR2(200),
        "ScrapReasonCodeId" RAW(16),
        "ReworkReasonCodeId" RAW(16),
        "OperatorId" RAW(16),
        "MachineId" RAW(16),
        "LaborMinutes" DECIMAL(12,3),
        "IsFinal" NUMBER(1) NOT NULL,
        "Comment" NVARCHAR2(1000),
        "ConfirmedBy" NVARCHAR2(256),
        "ConfirmedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ReversalOfId" RAW(16),
        "IsReversed" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_production_Confirmations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_production_Confirmations_masterdata_Operators_OperatorId" FOREIGN KEY ("OperatorId") REFERENCES "masterdata_Operators" ("Id"),
        CONSTRAINT "FK_production_Confirmations_organization_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES "organization_Machines" ("Id"),
        CONSTRAINT "FK_production_Confirmations_organization_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES "organization_WorkCenters" ("Id"),
        CONSTRAINT "FK_production_Confirmations_production_Confirmations_ReversalOfId" FOREIGN KEY ("ReversalOfId") REFERENCES "production_Confirmations" ("Id"),
        CONSTRAINT "FK_production_Confirmations_production_OrderOperations_OperationId" FOREIGN KEY ("OperationId") REFERENCES "production_OrderOperations" ("Id"),
        CONSTRAINT "FK_production_Confirmations_production_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES "production_ProductionOrders" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "routing_OperationTools" (
        "Id" RAW(16) NOT NULL,
        "RoutingOperationId" RAW(16) NOT NULL,
        "ToolId" RAW(16),
        "ToolType" NVARCHAR2(100),
        "Quantity" DECIMAL(18,6) NOT NULL,
        "Notes" NVARCHAR2(500),
        CONSTRAINT "PK_routing_OperationTools" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_routing_OperationTools_masterdata_Tools_ToolId" FOREIGN KEY ("ToolId") REFERENCES "masterdata_Tools" ("Id"),
        CONSTRAINT "FK_routing_OperationTools_routing_Operations_RoutingOperationId" FOREIGN KEY ("RoutingOperationId") REFERENCES "routing_Operations" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "routing_QualityCheckpoints" (
        "Id" RAW(16) NOT NULL,
        "RoutingOperationId" RAW(16) NOT NULL,
        "Sequence" NUMBER(10) NOT NULL,
        "Characteristic" NVARCHAR2(200),
        "Type" NVARCHAR2(50) NOT NULL,
        "NominalValue" DECIMAL(18,6),
        "LowerLimit" DECIMAL(18,6),
        "UpperLimit" DECIMAL(18,6),
        "UomId" RAW(16),
        "SamplingRule" NVARCHAR2(200),
        "IsMandatory" NUMBER(1) NOT NULL,
        "BlocksCompletion" NUMBER(1) NOT NULL,
        "Instructions" NVARCHAR2(1000),
        CONSTRAINT "PK_routing_QualityCheckpoints" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_routing_QualityCheckpoints_masterdata_UnitsOfMeasure_UomId" FOREIGN KEY ("UomId") REFERENCES "masterdata_UnitsOfMeasure" ("Id"),
        CONSTRAINT "FK_routing_QualityCheckpoints_routing_Operations_RoutingOperationId" FOREIGN KEY ("RoutingOperationId") REFERENCES "routing_Operations" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "maintenance_CalibrationRecords" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(30),
        "EquipmentId" RAW(16),
        "ToolId" RAW(16),
        "CalibratedOn" NVARCHAR2(10) NOT NULL,
        "PerformedBy" NVARCHAR2(256),
        "ExternalLaboratory" NVARCHAR2(200),
        "CertificateNumber" NVARCHAR2(100),
        "ReferenceStandard" NVARCHAR2(200),
        "Notes" NVARCHAR2(2000),
        "MaintenanceWorkOrderId" RAW(16),
        "Result" NVARCHAR2(50) NOT NULL,
        "NextDueOn" NVARCHAR2(10),
        "RecordedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "RecordedBy" NVARCHAR2(256),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_maintenance_CalibrationRecords" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_maintenance_CalibrationRecords_maintenance_WorkOrders_MaintenanceWorkOrderId" FOREIGN KEY ("MaintenanceWorkOrderId") REFERENCES "maintenance_WorkOrders" ("Id"),
        CONSTRAINT "FK_maintenance_CalibrationRecords_masterdata_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES "masterdata_Equipment" ("Id"),
        CONSTRAINT "FK_maintenance_CalibrationRecords_masterdata_Tools_ToolId" FOREIGN KEY ("ToolId") REFERENCES "masterdata_Tools" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "maintenance_WorkOrderLabor" (
        "Id" RAW(16) NOT NULL,
        "MaintenanceWorkOrderId" RAW(16) NOT NULL,
        "Technician" NVARCHAR2(256),
        "Minutes" NUMBER(10) NOT NULL,
        "WorkedOn" NVARCHAR2(10) NOT NULL,
        "Note" NVARCHAR2(500),
        "RecordedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_maintenance_WorkOrderLabor" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_maintenance_WorkOrderLabor_maintenance_WorkOrders_MaintenanceWorkOrderId" FOREIGN KEY ("MaintenanceWorkOrderId") REFERENCES "maintenance_WorkOrders" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "maintenance_WorkOrderSpareParts" (
        "Id" RAW(16) NOT NULL,
        "MaintenanceWorkOrderId" RAW(16) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "PlannedQuantity" DECIMAL(18,4) NOT NULL,
        "UsedQuantity" DECIMAL(18,4) NOT NULL,
        "LastLotId" RAW(16),
        CONSTRAINT "PK_maintenance_WorkOrderSpareParts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_maintenance_WorkOrderSpareParts_maintenance_WorkOrders_MaintenanceWorkOrderId" FOREIGN KEY ("MaintenanceWorkOrderId") REFERENCES "maintenance_WorkOrders" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_maintenance_WorkOrderSpareParts_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "maintenance_WorkOrderTasks" (
        "Id" RAW(16) NOT NULL,
        "MaintenanceWorkOrderId" RAW(16) NOT NULL,
        "Sequence" NUMBER(10) NOT NULL,
        "Description" NVARCHAR2(500),
        "RequiresMeasurement" NUMBER(1) NOT NULL,
        "Unit" NVARCHAR2(30),
        "LowerLimit" DECIMAL(18,6),
        "UpperLimit" DECIMAL(18,6),
        "IsDone" NUMBER(1) NOT NULL,
        "MeasuredValue" DECIMAL(18,6),
        "IsWithinLimits" NUMBER(1),
        "Remark" NVARCHAR2(1000),
        "DoneAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DoneBy" NVARCHAR2(256),
        CONSTRAINT "PK_maintenance_WorkOrderTasks" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_maintenance_WorkOrderTasks_maintenance_WorkOrders_MaintenanceWorkOrderId" FOREIGN KEY ("MaintenanceWorkOrderId") REFERENCES "maintenance_WorkOrders" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "emr_FieldValues" (
        "Id" RAW(16) NOT NULL,
        "EmrRecordId" RAW(16) NOT NULL,
        "FieldName" NVARCHAR2(100),
        "FieldType" NVARCHAR2(50) NOT NULL,
        "AllowNull" NUMBER(1) NOT NULL,
        "AllowEdit" NUMBER(1) NOT NULL,
        "Value" NVARCHAR2(2000),
        CONSTRAINT "PK_emr_FieldValues" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_emr_FieldValues_emr_Records_EmrRecordId" FOREIGN KEY ("EmrRecordId") REFERENCES "emr_Records" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "emr_Signatures" (
        "Id" RAW(16) NOT NULL,
        "EmrRecordId" RAW(16) NOT NULL,
        "StepCode" NVARCHAR2(50),
        "SignatureClass" NVARCHAR2(50),
        "RoleName" NVARCHAR2(100),
        "SequenceNumber" NUMBER(10) NOT NULL,
        "Timeline" NVARCHAR2(50) NOT NULL,
        "IsBlocking" NUMBER(1) NOT NULL,
        "IsRequested" NUMBER(1) NOT NULL,
        "Reason" NVARCHAR2(500),
        "Status" NVARCHAR2(50) NOT NULL,
        "SignerUserId" RAW(16),
        "SignerUserName" NVARCHAR2(256),
        "SignedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "Comment" NVARCHAR2(1000),
        "RecordDigest" NVARCHAR2(100),
        "PreviousSignatureHash" NVARCHAR2(100),
        "SignatureHash" NVARCHAR2(100),
        "CancelledBy" NVARCHAR2(256),
        "CancelledAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        CONSTRAINT "PK_emr_Signatures" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_emr_Signatures_emr_Records_EmrRecordId" FOREIGN KEY ("EmrRecordId") REFERENCES "emr_Records" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "traceability_GenealogyLinks" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "ProductionOrderId" RAW(16) NOT NULL,
        "OrderComponentId" RAW(16) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "LotId" RAW(16),
        "SerialUnitId" RAW(16),
        "Quantity" DECIMAL(18,6) NOT NULL,
        "UomId" RAW(16) NOT NULL,
        "FirstLinkedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "LastLinkedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_traceability_GenealogyLinks" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_traceability_GenealogyLinks_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id"),
        CONSTRAINT "FK_traceability_GenealogyLinks_material_Lots_LotId" FOREIGN KEY ("LotId") REFERENCES "material_Lots" ("Id"),
        CONSTRAINT "FK_traceability_GenealogyLinks_material_SerialNumbers_SerialUnitId" FOREIGN KEY ("SerialUnitId") REFERENCES "material_SerialNumbers" ("Id"),
        CONSTRAINT "FK_traceability_GenealogyLinks_production_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES "production_ProductionOrders" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "quality_InspectionResults" (
        "Id" RAW(16) NOT NULL,
        "InspectionLotId" RAW(16) NOT NULL,
        "InspectionCharacteristicId" RAW(16),
        "Sequence" NUMBER(10) NOT NULL,
        "Name" NVARCHAR2(200),
        "Type" NVARCHAR2(50) NOT NULL,
        "NominalValue" DECIMAL(18,6),
        "LowerLimit" DECIMAL(18,6),
        "UpperLimit" DECIMAL(18,6),
        "UomId" RAW(16),
        "Severity" NVARCHAR2(50) NOT NULL,
        "IsMandatory" NUMBER(1) NOT NULL,
        "IsSpcRelevant" NUMBER(1) NOT NULL,
        "InspectionMethod" NVARCHAR2(200),
        "Instructions" NVARCHAR2(2000),
        "SampleSize" NUMBER(10) NOT NULL,
        "AcceptanceNumber" NUMBER(10) NOT NULL,
        "InspectedCount" NUMBER(10) NOT NULL,
        "DefectiveCount" NUMBER(10) NOT NULL,
        "MeanValue" DECIMAL(18,6),
        "MinimumValue" DECIMAL(18,6),
        "MaximumValue" DECIMAL(18,6),
        "Verdict" NVARCHAR2(50),
        "DefectCodeId" RAW(16),
        "Comment" NVARCHAR2(1000),
        "RecordedBy" NVARCHAR2(256),
        "RecordedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ResetCount" NUMBER(10) NOT NULL,
        "LastResetReason" NVARCHAR2(800),
        CONSTRAINT "PK_quality_InspectionResults" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_quality_InspectionResults_masterdata_UnitsOfMeasure_UomId" FOREIGN KEY ("UomId") REFERENCES "masterdata_UnitsOfMeasure" ("Id"),
        CONSTRAINT "FK_quality_InspectionResults_quality_DefectCodes_DefectCodeId" FOREIGN KEY ("DefectCodeId") REFERENCES "quality_DefectCodes" ("Id"),
        CONSTRAINT "FK_quality_InspectionResults_quality_InspectionLots_InspectionLotId" FOREIGN KEY ("InspectionLotId") REFERENCES "quality_InspectionLots" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "quality_Nonconformances" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "Title" NVARCHAR2(200),
        "Description" NCLOB,
        "Source" NVARCHAR2(50) NOT NULL,
        "Severity" NVARCHAR2(50) NOT NULL,
        "DefectCodeId" RAW(16),
        "PlantId" RAW(16),
        "MaterialId" RAW(16),
        "MaterialLotId" RAW(16),
        "SerialUnitId" RAW(16),
        "ProductionOrderId" RAW(16),
        "OrderOperationId" RAW(16),
        "InspectionLotId" RAW(16),
        "QualityCheckpointId" RAW(16),
        "SupplierId" RAW(16),
        "CustomerId" RAW(16),
        "AffectedQuantity" DECIMAL(18,6),
        "ReasonCodeId" RAW(16),
        "ContainmentAction" NVARCHAR2(2000),
        "Status" NVARCHAR2(50) NOT NULL,
        "ReportedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ReportedBy" NVARCHAR2(256),
        "Disposition" NVARCHAR2(50),
        "DispositionReason" NVARCHAR2(1000),
        "DispositionedBy" NVARCHAR2(256),
        "DispositionedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ClosingComment" NVARCHAR2(1000),
        "ClosedBy" NVARCHAR2(256),
        "ClosedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CorrectiveActionId" RAW(16),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_quality_Nonconformances" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_quality_Nonconformances_masterdata_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "masterdata_Customers" ("Id"),
        CONSTRAINT "FK_quality_Nonconformances_masterdata_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "masterdata_Materials" ("Id"),
        CONSTRAINT "FK_quality_Nonconformances_masterdata_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "masterdata_Suppliers" ("Id"),
        CONSTRAINT "FK_quality_Nonconformances_material_Lots_MaterialLotId" FOREIGN KEY ("MaterialLotId") REFERENCES "material_Lots" ("Id"),
        CONSTRAINT "FK_quality_Nonconformances_material_SerialNumbers_SerialUnitId" FOREIGN KEY ("SerialUnitId") REFERENCES "material_SerialNumbers" ("Id"),
        CONSTRAINT "FK_quality_Nonconformances_organization_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES "organization_Plants" ("Id"),
        CONSTRAINT "FK_quality_Nonconformances_production_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES "production_ProductionOrders" ("Id"),
        CONSTRAINT "FK_quality_Nonconformances_quality_CorrectiveActions_CorrectiveActionId" FOREIGN KEY ("CorrectiveActionId") REFERENCES "quality_CorrectiveActions" ("Id"),
        CONSTRAINT "FK_quality_Nonconformances_quality_DefectCodes_DefectCodeId" FOREIGN KEY ("DefectCodeId") REFERENCES "quality_DefectCodes" ("Id"),
        CONSTRAINT "FK_quality_Nonconformances_quality_InspectionLots_InspectionLotId" FOREIGN KEY ("InspectionLotId") REFERENCES "quality_InspectionLots" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "maintenance_CalibrationPoints" (
        "Id" RAW(16) NOT NULL,
        "CalibrationRecordId" RAW(16) NOT NULL,
        "Sequence" NUMBER(10) NOT NULL,
        "Description" NVARCHAR2(200),
        "NominalValue" DECIMAL(18,6) NOT NULL,
        "Tolerance" DECIMAL(18,6) NOT NULL,
        "Unit" NVARCHAR2(30),
        "AsFoundValue" DECIMAL(18,6) NOT NULL,
        "AsLeftValue" DECIMAL(18,6),
        "IsAsFoundInTolerance" NUMBER(1) NOT NULL,
        "IsAsLeftInTolerance" NUMBER(1) NOT NULL,
        CONSTRAINT "PK_maintenance_CalibrationPoints" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_maintenance_CalibrationPoints_maintenance_CalibrationRecords_CalibrationRecordId" FOREIGN KEY ("CalibrationRecordId") REFERENCES "maintenance_CalibrationRecords" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "emr_FieldValueChanges" (
        "Id" RAW(16) NOT NULL,
        "EmrFieldValueId" RAW(16) NOT NULL,
        "OldValue" NVARCHAR2(2000),
        "NewValue" NVARCHAR2(2000),
        "Reason" NVARCHAR2(1000),
        "ChangedBy" NVARCHAR2(256),
        "ChangedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        CONSTRAINT "PK_emr_FieldValueChanges" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_emr_FieldValueChanges_emr_FieldValues_EmrFieldValueId" FOREIGN KEY ("EmrFieldValueId") REFERENCES "emr_FieldValues" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "modeldefects_Defects" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "Model3DId" RAW(16) NOT NULL,
        "PartName" NVARCHAR2(200),
        "MarkerPosition" NVARCHAR2(100),
        "DefectCodeId" RAW(16),
        "DefectTypeCode" NVARCHAR2(50),
        "ReasonCode" NVARCHAR2(50),
        "ReasonCodeId" RAW(16),
        "Severity" NVARCHAR2(50) NOT NULL,
        "Quantity" DECIMAL(18,3) NOT NULL,
        "Notes" NVARCHAR2(2000),
        "OccurredAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "ReportedBy" NVARCHAR2(256),
        "ComponentKind" NVARCHAR2(50),
        "ComponentCode" NVARCHAR2(50),
        "ProductionOrderId" RAW(16),
        "ProductionOrderNumber" NVARCHAR2(50),
        "MaterialLotId" RAW(16),
        "LotNumber" NVARCHAR2(100),
        "SerialUnitId" RAW(16),
        "SerialNumber" NVARCHAR2(100),
        "InspectionLotId" RAW(16),
        "NonconformanceId" RAW(16),
        "NonconformanceNumber" NVARCHAR2(50),
        "ResolutionComment" NVARCHAR2(1000),
        "ResolvedBy" NVARCHAR2(256),
        "ResolvedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "HasPhoto" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_modeldefects_Defects" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_modeldefects_Defects_models3d_Models_Model3DId" FOREIGN KEY ("Model3DId") REFERENCES "models3d_Models" ("Id"),
        CONSTRAINT "FK_modeldefects_Defects_quality_DefectCodes_DefectCodeId" FOREIGN KEY ("DefectCodeId") REFERENCES "quality_DefectCodes" ("Id"),
        CONSTRAINT "FK_modeldefects_Defects_quality_Nonconformances_NonconformanceId" FOREIGN KEY ("NonconformanceId") REFERENCES "quality_Nonconformances" ("Id"),
        CONSTRAINT "FK_modeldefects_Defects_reasoncodes_ReasonCodes_ReasonCodeId" FOREIGN KEY ("ReasonCodeId") REFERENCES "reasoncodes_ReasonCodes" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "modeldefects_DefectPhotos" (
        "Id" RAW(16) NOT NULL,
        "ModelDefectId" RAW(16) NOT NULL,
        "ContentType" NVARCHAR2(50),
        "Bytes" RAW(2000) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_modeldefects_DefectPhotos" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_modeldefects_DefectPhotos_modeldefects_Defects_ModelDefectId" FOREIGN KEY ("ModelDefectId") REFERENCES "modeldefects_Defects" ("Id") ON DELETE CASCADE
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_audit_AuditEntries_EntityType_EntityId" ON "audit_AuditEntries" ("EntityType", "EntityId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_audit_AuditEntries_TenantId_OccurredAtUtc" ON "audit_AuditEntries" ("TenantId", "OccurredAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_automation_AndonCalls_MachineId" ON "automation_AndonCalls" ("MachineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_automation_AndonCalls_PlantId_RaisedAtUtc" ON "automation_AndonCalls" ("PlantId", "RaisedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_automation_AndonCalls_ProductionLineId" ON "automation_AndonCalls" ("ProductionLineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_automation_AndonCalls_TenantId_Number" ON "automation_AndonCalls" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_automation_AndonCalls_TenantId_Status" ON "automation_AndonCalls" ("TenantId", "Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_automation_AndonCalls_WorkCenterId" ON "automation_AndonCalls" ("WorkCenterId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_automation_AndonEscalationRules_PlantId" ON "automation_AndonEscalationRules" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_automation_AndonEscalationRules_TenantId_Category_Level" ON "automation_AndonEscalationRules" ("TenantId", "Category", "Level")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_automotive_FmeaLines_FmeaStudyId_LineNumber" ON "automotive_FmeaLines" ("FmeaStudyId", "LineNumber")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_automotive_FmeaStudies_ProductId" ON "automotive_FmeaStudies" ("ProductId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_automotive_FmeaStudies_TenantId_Code" ON "automotive_FmeaStudies" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_automotive_PpapElements_PpapSubmissionId_Type" ON "automotive_PpapElements" ("PpapSubmissionId", "Type")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_automotive_PpapSubmissions_ProductId" ON "automotive_PpapSubmissions" ("ProductId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_automotive_PpapSubmissions_TenantId_Number" ON "automotive_PpapSubmissions" ("TenantId", "Number")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_automotive_PpapSubmissions_TenantId_ProductId" ON "automotive_PpapSubmissions" ("TenantId", "ProductId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_bom_BomItems_BomRevisionId_ItemNumber" ON "bom_BomItems" ("BomRevisionId", "ItemNumber")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_bom_BomItems_MaterialId" ON "bom_BomItems" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_bom_BomItems_UomId" ON "bom_BomItems" ("UomId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_bom_BomItemSubstitutes_BomItemId_MaterialId" ON "bom_BomItemSubstitutes" ("BomItemId", "MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_bom_BomItemSubstitutes_MaterialId" ON "bom_BomItemSubstitutes" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_bom_BomRevisions_BomId_RevisionCode" ON "bom_BomRevisions" ("BomId", "RevisionCode")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_bom_BomRevisions_BomId_Status" ON "bom_BomRevisions" ("BomId", "Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_bom_BomRevisions_ChangeOrderId" ON "bom_BomRevisions" ("ChangeOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_bom_Boms_BaseUomId" ON "bom_Boms" ("BaseUomId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_bom_Boms_DerivedFromBomId" ON "bom_Boms" ("DerivedFromBomId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_bom_Boms_PlantId" ON "bom_Boms" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_bom_Boms_ProductId" ON "bom_Boms" ("ProductId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_bom_Boms_ProductVariantId" ON "bom_Boms" ("ProductVariantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_bom_Boms_TenantId_ProductId_Usage_PlantId_ProductVariantId_Alternative" ON "bom_Boms" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "ProductId" END, CASE WHEN "IsDeleted" = 0 THEN "Usage" END, CASE WHEN "IsDeleted" = 0 THEN "PlantId" END, CASE WHEN "IsDeleted" = 0 THEN "ProductVariantId" END, CASE WHEN "IsDeleted" = 0 THEN "Alternative" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_configuration_CalendarExceptions_CalendarId_Date" ON "configuration_CalendarExceptions" ("CalendarId", "Date")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_configuration_Calendars_PlantId_Code" ON "configuration_Calendars" (CASE WHEN "IsDeleted" = 0 THEN "PlantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_configuration_Parameters_TenantId_Key_Scope_ScopeId" ON "configuration_Parameters" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Key" END, CASE WHEN "IsDeleted" = 0 THEN "Scope" END, CASE WHEN "IsDeleted" = 0 THEN "ScopeId" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_configuration_Shifts_PlantId_Code" ON "configuration_Shifts" (CASE WHEN "IsDeleted" = 0 THEN "PlantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_custom_CustomDefinitions_TenantId_Kind_Code" ON "custom_CustomDefinitions" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Kind" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_custom_CustomProjectEnablements_TenantId_ProjectCode_PlantId" ON "custom_CustomProjectEnablements" ("TenantId", "ProjectCode", "PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_custom_CustomTableRows_CustomTableId" ON "custom_CustomTableRows" ("CustomTableId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_custom_CustomTableRows_TenantId_CustomTableId_CreatedAtUtc" ON "custom_CustomTableRows" ("TenantId", "CustomTableId", "CreatedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_documents_ControlledDocuments_TenantId_Code" ON "documents_ControlledDocuments" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_documents_DocumentAcknowledgements_DocumentId" ON "documents_DocumentAcknowledgements" ("DocumentId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_documents_DocumentAcknowledgements_RevisionId_UserName" ON "documents_DocumentAcknowledgements" (CASE WHEN "IsDeleted" = 0 THEN "RevisionId" END, CASE WHEN "IsDeleted" = 0 THEN "UserName" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_documents_DocumentRevisions_DocumentId_Number" ON "documents_DocumentRevisions" (CASE WHEN "IsDeleted" = 0 THEN "DocumentId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_electronics_MoistureItems_MaterialId" ON "electronics_MoistureItems" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_electronics_MoistureItems_TenantId_Code" ON "electronics_MoistureItems" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_electronics_MoistureItems_TenantId_Status" ON "electronics_MoistureItems" ("TenantId", "Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_electronics_SolderPasteJars_MaterialId" ON "electronics_SolderPasteJars" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_electronics_SolderPasteJars_TenantId_Code" ON "electronics_SolderPasteJars" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_electronics_SolderPasteJars_TenantId_Status" ON "electronics_SolderPasteJars" ("TenantId", "Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_emr_Annotations_EmrHeaderId" ON "emr_Annotations" ("EmrHeaderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_emr_Definitions_TenantId_Code" ON "emr_Definitions" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_emr_FieldDefinitions_EmrRecordDefinitionId_Name" ON "emr_FieldDefinitions" ("EmrRecordDefinitionId", "Name")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_emr_FieldValueChanges_EmrFieldValueId" ON "emr_FieldValueChanges" ("EmrFieldValueId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_emr_FieldValues_EmrRecordId_FieldName" ON "emr_FieldValues" ("EmrRecordId", "FieldName")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_emr_Headers_EmrDefinitionId" ON "emr_Headers" ("EmrDefinitionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_emr_Headers_ProductionOrderId" ON "emr_Headers" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_emr_Headers_TenantId_EmrDefinitionId_KeyText" ON "emr_Headers" ("TenantId", "EmrDefinitionId", "KeyText")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_emr_Headers_TenantId_Number" ON "emr_Headers" ("TenantId", "Number")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_emr_Headers_TenantId_Status" ON "emr_Headers" ("TenantId", "Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_emr_RecordDefinitions_EmrDefinitionId_Name" ON "emr_RecordDefinitions" ("EmrDefinitionId", "Name")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_emr_RecordDefinitions_SignatureDefinitionId" ON "emr_RecordDefinitions" ("SignatureDefinitionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_emr_Records_EmrHeaderId" ON "emr_Records" ("EmrHeaderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_emr_SignatureDefinitions_TenantId_Code" ON "emr_SignatureDefinitions" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_emr_Signatures_EmrRecordId" ON "emr_Signatures" ("EmrRecordId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_emr_Signatures_RoleName_Status" ON "emr_Signatures" ("RoleName", "Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_emr_SignatureStepDefinitions_EmrSignatureDefinitionId_Code" ON "emr_SignatureStepDefinitions" ("EmrSignatureDefinitionId", "Code")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_energy_EmissionFactors_EnergyType_UomCode_ValidFromUtc" ON "energy_EmissionFactors" ("EnergyType", "UomCode", "ValidFromUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_energy_EnergyMeters_TenantId_Code" ON "energy_EnergyMeters" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_energy_EnergyReadings_MeterId_ReadingAtUtc" ON "energy_EnergyReadings" ("MeterId", "ReadingAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_energy_EnergyReadings_ProductionOrderNumber" ON "energy_EnergyReadings" ("ProductionOrderNumber")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_engineering_ChangeOrderApprovals_ChangeOrderId_Sequence" ON "engineering_ChangeOrderApprovals" ("ChangeOrderId", "Sequence")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_engineering_ChangeOrderItems_ChangeOrderId_RevisionId" ON "engineering_ChangeOrderItems" ("ChangeOrderId", "RevisionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_engineering_ChangeOrderItems_RevisionId" ON "engineering_ChangeOrderItems" ("RevisionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_engineering_ChangeOrders_TenantId_NoticeNumber" ON "engineering_ChangeOrders" (CASE WHEN "IsDeleted" = 0 AND "NoticeNumber" IS NOT NULL THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 AND "NoticeNumber" IS NOT NULL THEN "NoticeNumber" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_engineering_ChangeOrders_TenantId_Number" ON "engineering_ChangeOrders" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_engineering_ChangeOrders_TenantId_Status" ON "engineering_ChangeOrders" ("TenantId", "Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_gpm_Actions_DeploymentPackageId" ON "gpm_Actions" ("DeploymentPackageId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_gpm_Actions_TenantId_EnvironmentId_ProjectCode_RequestedAtUtc" ON "gpm_Actions" ("TenantId", "EnvironmentId", "ProjectCode", "RequestedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_gpm_Actions_TenantId_Status_ScheduledForUtc" ON "gpm_Actions" ("TenantId", "Status", "ScheduledForUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_gpm_DeployedItems_TenantId_Kind_ItemCode" ON "gpm_DeployedItems" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Kind" END, CASE WHEN "IsDeleted" = 0 THEN "ItemCode" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_gpm_EnvironmentBuilds_TenantId_EnvironmentId_ProjectCode" ON "gpm_EnvironmentBuilds" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "EnvironmentId" END, CASE WHEN "IsDeleted" = 0 THEN "ProjectCode" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_gpm_Environments_TenantId_Code" ON "gpm_Environments" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_gpm_ItemResults_DeploymentActionId" ON "gpm_ItemResults" ("DeploymentActionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_gpm_PackageDependencies_DeploymentPackageId_RequiredProjectCode_RequiredBuildNumber" ON "gpm_PackageDependencies" ("DeploymentPackageId", "RequiredProjectCode", "RequiredBuildNumber")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_gpm_Packages_TenantId_ProjectCode_BuildNumber_SourceSite" ON "gpm_Packages" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "ProjectCode" END, CASE WHEN "IsDeleted" = 0 THEN "BuildNumber" END, CASE WHEN "IsDeleted" = 0 THEN "SourceSite" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_gpm_ProjectItems_DeploymentProjectId_Kind_ItemCode" ON "gpm_ProjectItems" ("DeploymentProjectId", "Kind", "ItemCode")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_gpm_ProjectRequirements_DeploymentProjectId_RequiredProjectCode" ON "gpm_ProjectRequirements" ("DeploymentProjectId", "RequiredProjectCode")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_gpm_Projects_TenantId_Code" ON "gpm_Projects" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_gpm_ServiceEvents_TenantId_ServiceId_OccurredAtUtc" ON "gpm_ServiceEvents" ("TenantId", "ServiceId", "OccurredAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_gpm_Services_TenantId_Code" ON "gpm_Services" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_integration_FlowFields_FlowId_Sequence" ON "integration_FlowFields" ("FlowId", "Sequence")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_integration_Flows_ConnectionId" ON "integration_Flows" ("ConnectionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_integration_Flows_TenantId_ConnectionId_Direction_EntityType" ON "integration_Flows" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "ConnectionId" END, CASE WHEN "IsDeleted" = 0 THEN "Direction" END, CASE WHEN "IsDeleted" = 0 THEN "EntityType" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_integration_Messages_ConnectionId" ON "integration_Messages" ("ConnectionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_integration_Messages_TenantId_BusinessKey" ON "integration_Messages" ("TenantId", "BusinessKey")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_integration_Messages_TenantId_ConnectionId_Direction_IdempotencyKey" ON "integration_Messages" (CASE WHEN "IsDeleted" = 0 AND "IdempotencyKey" IS NOT NULL THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 AND "IdempotencyKey" IS NOT NULL THEN "ConnectionId" END, CASE WHEN "IsDeleted" = 0 AND "IdempotencyKey" IS NOT NULL THEN "Direction" END, CASE WHEN "IsDeleted" = 0 AND "IdempotencyKey" IS NOT NULL THEN "IdempotencyKey" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_integration_Messages_TenantId_ConnectionId_ReceivedAtUtc" ON "integration_Messages" ("TenantId", "ConnectionId", "ReceivedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_integration_Messages_TenantId_Status_NextAttemptAtUtc" ON "integration_Messages" ("TenantId", "Status", "NextAttemptAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_integration_SystemConnections_TenantId_Code" ON "integration_SystemConnections" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_kitting_KitLines_KitId_ComponentId" ON "kitting_KitLines" ("KitId", "ComponentId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_kitting_Kits_ProductionOrderId" ON "kitting_Kits" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_kitting_Kits_Status" ON "kitting_Kits" ("Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_kitting_Kits_TenantId_Number" ON "kitting_Kits" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_ActionExecutions_ActionGroupId_CreatedAtUtc" ON "machine_ActionExecutions" ("ActionGroupId", "CreatedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_ActionExecutions_Status_NextAttemptAtUtc" ON "machine_ActionExecutions" ("Status", "NextAttemptAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_ActionExecutions_TenantId_CreatedAtUtc" ON "machine_ActionExecutions" ("TenantId", "CreatedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_machine_ActionGroupPoints_ActionGroupId_TagId" ON "machine_ActionGroupPoints" (CASE WHEN "IsDeleted" = 0 THEN "ActionGroupId" END, CASE WHEN "IsDeleted" = 0 THEN "TagId" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_ActionGroupPoints_TagId" ON "machine_ActionGroupPoints" ("TagId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_ActionGroups_EdgeGatewayId" ON "machine_ActionGroups" ("EdgeGatewayId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_machine_ActionGroups_TenantId_Code" ON "machine_ActionGroups" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_machine_Actions_ActionGroupId_Code" ON "machine_Actions" (CASE WHEN "IsDeleted" = 0 THEN "ActionGroupId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_machine_AlarmRules_ConnectionId_Code" ON "machine_AlarmRules" (CASE WHEN "IsDeleted" = 0 THEN "ConnectionId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_AlarmRules_TagId" ON "machine_AlarmRules" ("TagId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_Alarms_AlarmRuleId_ClearedAtUtc" ON "machine_Alarms" ("AlarmRuleId", "ClearedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_Alarms_MachineId_RaisedAtUtc" ON "machine_Alarms" ("MachineId", "RaisedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_Connections_EdgeGatewayId" ON "machine_Connections" ("EdgeGatewayId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_Connections_MachineId" ON "machine_Connections" ("MachineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_machine_Connections_TenantId_Code" ON "machine_Connections" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_ConnectionStatus_MachineId" ON "machine_ConnectionStatus" ("MachineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_EdgeGateways_PlantId" ON "machine_EdgeGateways" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_machine_EdgeGateways_TenantId_Code" ON "machine_EdgeGateways" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_Events_MachineId_OccurredAtUtc" ON "machine_Events" ("MachineId", "OccurredAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_Events_TenantId_OccurredAtUtc" ON "machine_Events" ("TenantId", "OccurredAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_machine_GatewayBatches_EdgeGatewayId_BatchId" ON "machine_GatewayBatches" ("EdgeGatewayId", "BatchId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_GatewayBatches_ReceivedAtUtc" ON "machine_GatewayBatches" ("ReceivedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_Handshakes_AcknowledgeTagId" ON "machine_Handshakes" ("AcknowledgeTagId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_machine_Handshakes_ConnectionId_Code" ON "machine_Handshakes" (CASE WHEN "IsDeleted" = 0 THEN "ConnectionId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_Handshakes_TriggerTagId" ON "machine_Handshakes" ("TriggerTagId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_StateHistory_MachineId_StartUtc" ON "machine_StateHistory" ("MachineId", "StartUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_TagHistory_TagId_TimestampUtc" ON "machine_TagHistory" ("TagId", "TimestampUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_TagHistory_TenantId_TimestampUtc" ON "machine_TagHistory" ("TenantId", "TimestampUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_machine_Tags_ConnectionId_Code" ON "machine_Tags" (CASE WHEN "IsDeleted" = 0 THEN "ConnectionId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_TagValues_ConnectionId" ON "machine_TagValues" ("ConnectionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_TagValues_MachineId" ON "machine_TagValues" ("MachineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_WriteCommands_EdgeGatewayId_Status" ON "machine_WriteCommands" ("EdgeGatewayId", "Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_WriteCommands_MachineId_RequestedAtUtc" ON "machine_WriteCommands" ("MachineId", "RequestedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_machine_WriteCommands_TagId" ON "machine_WriteCommands" ("TagId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_maintenance_CalibrationPoints_CalibrationRecordId_Sequence" ON "maintenance_CalibrationPoints" ("CalibrationRecordId", "Sequence")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_CalibrationRecords_EquipmentId" ON "maintenance_CalibrationRecords" ("EquipmentId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_CalibrationRecords_MaintenanceWorkOrderId" ON "maintenance_CalibrationRecords" ("MaintenanceWorkOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_CalibrationRecords_TenantId_EquipmentId_CalibratedOn" ON "maintenance_CalibrationRecords" ("TenantId", "EquipmentId", "CalibratedOn")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_maintenance_CalibrationRecords_TenantId_Number" ON "maintenance_CalibrationRecords" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_CalibrationRecords_TenantId_ToolId_CalibratedOn" ON "maintenance_CalibrationRecords" ("TenantId", "ToolId", "CalibratedOn")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_CalibrationRecords_ToolId" ON "maintenance_CalibrationRecords" ("ToolId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_MaintenancePlans_EquipmentId" ON "maintenance_MaintenancePlans" ("EquipmentId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_MaintenancePlans_PlantId" ON "maintenance_MaintenancePlans" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_maintenance_MaintenancePlans_TenantId_Code" ON "maintenance_MaintenancePlans" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_MaintenancePlans_TenantId_EquipmentId" ON "maintenance_MaintenancePlans" ("TenantId", "EquipmentId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_MaintenancePlans_TenantId_IsActive_NextDueOn" ON "maintenance_MaintenancePlans" ("TenantId", "IsActive", "NextDueOn")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_MaintenancePlans_TenantId_ToolId" ON "maintenance_MaintenancePlans" ("TenantId", "ToolId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_MaintenancePlans_ToolId" ON "maintenance_MaintenancePlans" ("ToolId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_maintenance_MaintenancePlanSpareParts_MaintenancePlanId_MaterialId" ON "maintenance_MaintenancePlanSpareParts" ("MaintenancePlanId", "MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_MaintenancePlanSpareParts_MaterialId" ON "maintenance_MaintenancePlanSpareParts" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_maintenance_MaintenancePlanTasks_MaintenancePlanId_Sequence" ON "maintenance_MaintenancePlanTasks" ("MaintenancePlanId", "Sequence")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_ToolUsage_ProductionOrderId" ON "maintenance_ToolUsage" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_ToolUsage_TenantId_RecordedAtUtc" ON "maintenance_ToolUsage" ("TenantId", "RecordedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_ToolUsage_TenantId_ToolId_RecordedAtUtc" ON "maintenance_ToolUsage" ("TenantId", "ToolId", "RecordedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_ToolUsage_ToolId" ON "maintenance_ToolUsage" ("ToolId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_WorkOrderLabor_MaintenanceWorkOrderId" ON "maintenance_WorkOrderLabor" ("MaintenanceWorkOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_WorkOrderLabor_Technician_WorkedOn" ON "maintenance_WorkOrderLabor" ("Technician", "WorkedOn")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_WorkOrders_AndonCallId" ON "maintenance_WorkOrders" ("AndonCallId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_WorkOrders_EquipmentId" ON "maintenance_WorkOrders" ("EquipmentId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_WorkOrders_MaintenancePlanId" ON "maintenance_WorkOrders" ("MaintenancePlanId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_WorkOrders_PlantId" ON "maintenance_WorkOrders" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_WorkOrders_TenantId_AssignedTechnician" ON "maintenance_WorkOrders" ("TenantId", "AssignedTechnician")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_WorkOrders_TenantId_EquipmentId_Type" ON "maintenance_WorkOrders" ("TenantId", "EquipmentId", "Type")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_WorkOrders_TenantId_MaintenancePlanId" ON "maintenance_WorkOrders" ("TenantId", "MaintenancePlanId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_maintenance_WorkOrders_TenantId_Number" ON "maintenance_WorkOrders" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_WorkOrders_TenantId_Status_DueOn" ON "maintenance_WorkOrders" ("TenantId", "Status", "DueOn")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_WorkOrders_TenantId_ToolId" ON "maintenance_WorkOrders" ("TenantId", "ToolId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_WorkOrders_ToolId" ON "maintenance_WorkOrders" ("ToolId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_maintenance_WorkOrderSpareParts_MaintenanceWorkOrderId_MaterialId" ON "maintenance_WorkOrderSpareParts" ("MaintenanceWorkOrderId", "MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_maintenance_WorkOrderSpareParts_MaterialId" ON "maintenance_WorkOrderSpareParts" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_maintenance_WorkOrderTasks_MaintenanceWorkOrderId_Sequence" ON "maintenance_WorkOrderTasks" ("MaintenanceWorkOrderId", "Sequence")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_Customers_TenantId_Code" ON "masterdata_Customers" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Equipment_MachineId" ON "masterdata_Equipment" ("MachineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Equipment_ParentEquipmentId" ON "masterdata_Equipment" ("ParentEquipmentId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Equipment_PlantId" ON "masterdata_Equipment" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_Equipment_TenantId_Code" ON "masterdata_Equipment" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Equipment_WorkCenterId" ON "masterdata_Equipment" ("WorkCenterId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_EquipmentProperties_EquipmentId_Name" ON "masterdata_EquipmentProperties" ("EquipmentId", "Name")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Materials_BaseUomId" ON "masterdata_Materials" ("BaseUomId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Materials_ProductFamilyId" ON "masterdata_Materials" ("ProductFamilyId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_Materials_TenantId_Code" ON "masterdata_Materials" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Materials_TenantId_Type_Status" ON "masterdata_Materials" ("TenantId", "Type", "Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Operations_DefaultWorkCenterId" ON "masterdata_Operations" ("DefaultWorkCenterId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_Operations_TenantId_Code" ON "masterdata_Operations" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Operators_PlantId" ON "masterdata_Operators" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Operators_TenantId_BadgeId" ON "masterdata_Operators" ("TenantId", "BadgeId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_Operators_TenantId_EmployeeNumber" ON "masterdata_Operators" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "EmployeeNumber" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_ProductFamilies_TenantId_Code" ON "masterdata_ProductFamilies" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_ProductRevisions_ProductId_RevisionCode" ON "masterdata_ProductRevisions" ("ProductId", "RevisionCode")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Products_BaseUomId" ON "masterdata_Products" ("BaseUomId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Products_MaterialId" ON "masterdata_Products" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Products_ProductFamilyId" ON "masterdata_Products" ("ProductFamilyId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_Products_TenantId_Code" ON "masterdata_Products" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_ProductVariants_ProductId_Code" ON "masterdata_ProductVariants" ("ProductId", "Code")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Resources_EquipmentId" ON "masterdata_Resources" ("EquipmentId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Resources_PlantId" ON "masterdata_Resources" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_Resources_TenantId_Code" ON "masterdata_Resources" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Resources_WorkCenterId" ON "masterdata_Resources" ("WorkCenterId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_Suppliers_TenantId_Code" ON "masterdata_Suppliers" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Tools_AssignedMachineId" ON "masterdata_Tools" ("AssignedMachineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Tools_AssignedWorkCenterId" ON "masterdata_Tools" ("AssignedWorkCenterId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Tools_PlantId" ON "masterdata_Tools" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_Tools_TenantId_AssignedMachineId" ON "masterdata_Tools" ("TenantId", "AssignedMachineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_Tools_TenantId_Code" ON "masterdata_Tools" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_UnitsOfMeasure_TenantId_Code" ON "masterdata_UnitsOfMeasure" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_masterdata_UomConversions_FromUomId_ToUomId" ON "masterdata_UomConversions" (CASE WHEN "IsDeleted" = 0 THEN "FromUomId" END, CASE WHEN "IsDeleted" = 0 THEN "ToUomId" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_masterdata_UomConversions_ToUomId" ON "masterdata_UomConversions" ("ToUomId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_material_Lots_MaterialId" ON "material_Lots" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_material_Lots_ProductionOrderId" ON "material_Lots" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_material_Lots_SupplierId" ON "material_Lots" ("SupplierId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_material_Lots_TenantId_LotNumber" ON "material_Lots" ("TenantId", "LotNumber")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_material_Lots_TenantId_MaterialId_LotNumber" ON "material_Lots" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "MaterialId" END, CASE WHEN "IsDeleted" = 0 THEN "LotNumber" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_material_Lots_TenantId_Status_ExpiresOn" ON "material_Lots" ("TenantId", "Status", "ExpiresOn")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_material_SerialNumbers_ConsumedByOrderId" ON "material_SerialNumbers" ("ConsumedByOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_material_SerialNumbers_LotId" ON "material_SerialNumbers" ("LotId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_material_SerialNumbers_MaterialId" ON "material_SerialNumbers" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_material_SerialNumbers_ProducedByOrderId" ON "material_SerialNumbers" ("ProducedByOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_material_SerialNumbers_StorageLocationId" ON "material_SerialNumbers" ("StorageLocationId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_material_SerialNumbers_TenantId_MaterialId_SerialNumber" ON "material_SerialNumbers" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "MaterialId" END, CASE WHEN "IsDeleted" = 0 THEN "SerialNumber" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_material_SerialNumbers_TenantId_SerialNumber" ON "material_SerialNumbers" ("TenantId", "SerialNumber")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_modeldefects_ComponentMappings_Model3DId" ON "modeldefects_ComponentMappings" ("Model3DId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_modeldefects_ComponentMappings_TargetKind_TargetCode" ON "modeldefects_ComponentMappings" ("TargetKind", "TargetCode")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_modeldefects_ComponentMappings_TenantId_Model3DId_PartName_TargetKind" ON "modeldefects_ComponentMappings" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Model3DId" END, CASE WHEN "IsDeleted" = 0 THEN "PartName" END, CASE WHEN "IsDeleted" = 0 THEN "TargetKind" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_modeldefects_DefectPhotos_ModelDefectId" ON "modeldefects_DefectPhotos" ("ModelDefectId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_modeldefects_DefectPhotos_TenantId_ModelDefectId" ON "modeldefects_DefectPhotos" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "ModelDefectId" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_modeldefects_Defects_DefectCodeId" ON "modeldefects_Defects" ("DefectCodeId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_modeldefects_Defects_LotNumber" ON "modeldefects_Defects" ("LotNumber")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_modeldefects_Defects_Model3DId_OccurredAtUtc" ON "modeldefects_Defects" ("Model3DId", "OccurredAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_modeldefects_Defects_Model3DId_PartName" ON "modeldefects_Defects" ("Model3DId", "PartName")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_modeldefects_Defects_NonconformanceId" ON "modeldefects_Defects" ("NonconformanceId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_modeldefects_Defects_ProductionOrderNumber" ON "modeldefects_Defects" ("ProductionOrderNumber")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_modeldefects_Defects_ReasonCodeId" ON "modeldefects_Defects" ("ReasonCodeId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_modeldefects_Defects_TenantId_Number" ON "modeldefects_Defects" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_models3d_Annotations_Model3DId_StepNumber" ON "models3d_Annotations" ("Model3DId", "StepNumber")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_models3d_Contents_Model3DId" ON "models3d_Contents" ("Model3DId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_models3d_Contents_TenantId_Model3DId" ON "models3d_Contents" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Model3DId" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_models3d_Links_Model3DId_TargetKind_TargetCode" ON "models3d_Links" ("Model3DId", "TargetKind", "TargetCode")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_models3d_Links_TargetKind_TargetCode" ON "models3d_Links" ("TargetKind", "TargetCode")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_models3d_Models_TenantId_Code" ON "models3d_Models" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_notification_Notifications_EmailRequested_EmailSentAtUtc" ON "notification_Notifications" ("EmailRequested", "EmailSentAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_notification_Notifications_UserId_ReadAtUtc_CreatedAtUtc" ON "notification_Notifications" ("UserId", "ReadAtUtc", "CreatedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_organization_BusinessUnits_CompanyId_Code" ON "organization_BusinessUnits" (CASE WHEN "IsDeleted" = 0 THEN "CompanyId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_BusinessUnits_TenantId" ON "organization_BusinessUnits" ("TenantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_Companies_TenantId" ON "organization_Companies" ("TenantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_organization_Companies_TenantId_Code" ON "organization_Companies" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_organization_Departments_PlantId_Code" ON "organization_Departments" (CASE WHEN "IsDeleted" = 0 THEN "PlantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_Departments_TenantId" ON "organization_Departments" ("TenantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_organization_Factories_PlantId_Code" ON "organization_Factories" (CASE WHEN "IsDeleted" = 0 THEN "PlantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_Factories_TenantId" ON "organization_Factories" ("TenantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_Machines_TenantId" ON "organization_Machines" ("TenantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_organization_Machines_TenantId_Code" ON "organization_Machines" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_Machines_WorkCenterId" ON "organization_Machines" ("WorkCenterId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_Machines_WorkstationId" ON "organization_Machines" ("WorkstationId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_Plants_BusinessUnitId" ON "organization_Plants" ("BusinessUnitId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_organization_Plants_CompanyId_Code" ON "organization_Plants" (CASE WHEN "IsDeleted" = 0 THEN "CompanyId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_Plants_TenantId" ON "organization_Plants" ("TenantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_organization_ProductionAreas_FactoryId_Code" ON "organization_ProductionAreas" (CASE WHEN "IsDeleted" = 0 THEN "FactoryId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_ProductionAreas_TenantId" ON "organization_ProductionAreas" ("TenantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_organization_ProductionLines_ProductionAreaId_Code" ON "organization_ProductionLines" (CASE WHEN "IsDeleted" = 0 THEN "ProductionAreaId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_ProductionLines_TenantId" ON "organization_ProductionLines" ("TenantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_StorageLocations_ParentLocationId" ON "organization_StorageLocations" ("ParentLocationId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_StorageLocations_TenantId" ON "organization_StorageLocations" ("TenantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_organization_StorageLocations_WarehouseId_Code" ON "organization_StorageLocations" (CASE WHEN "IsDeleted" = 0 THEN "WarehouseId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_organization_Tenants_Code" ON "organization_Tenants" ("Code")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_organization_Warehouses_PlantId_Code" ON "organization_Warehouses" (CASE WHEN "IsDeleted" = 0 THEN "PlantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_Warehouses_TenantId" ON "organization_Warehouses" ("TenantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_organization_WorkCenters_ProductionLineId_Code" ON "organization_WorkCenters" (CASE WHEN "IsDeleted" = 0 THEN "ProductionLineId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_WorkCenters_TenantId" ON "organization_WorkCenters" ("TenantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_organization_Workstations_TenantId" ON "organization_Workstations" ("TenantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_organization_Workstations_WorkCenterId_Code" ON "organization_Workstations" (CASE WHEN "IsDeleted" = 0 THEN "WorkCenterId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_pharmaceutical_BatchReviewItems_BatchRecordReviewId" ON "pharmaceutical_BatchReviewItems" ("BatchRecordReviewId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_pharmaceutical_BatchReviews_ProductionOrderId" ON "pharmaceutical_BatchReviews" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_pharmaceutical_BatchReviews_TenantId_Number" ON "pharmaceutical_BatchReviews" ("TenantId", "Number")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_pharmaceutical_BatchReviews_TenantId_ProductionOrderId" ON "pharmaceutical_BatchReviews" ("TenantId", "ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_pharmaceutical_ElectronicSignatures_TenantId_EntityType_EntityId_SignedAtUtc" ON "pharmaceutical_ElectronicSignatures" ("TenantId", "EntityType", "EntityId", "SignedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_BusinessRules_PlantId" ON "processengine_BusinessRules" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_processengine_BusinessRules_TenantId_Code" ON "processengine_BusinessRules" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_BusinessRules_TenantId_TriggerPoint_Status_Priority" ON "processengine_BusinessRules" ("TenantId", "TriggerPoint", "Status", "Priority")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessDefinitions_PlantId" ON "processengine_ProcessDefinitions" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_processengine_ProcessDefinitions_TenantId_Code" ON "processengine_ProcessDefinitions" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessDefinitions_TenantId_IsTemplate" ON "processengine_ProcessDefinitions" ("TenantId", "IsTemplate")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_processengine_ProcessDefinitionVersions_ProcessDefinitionId_VersionNumber" ON "processengine_ProcessDefinitionVersions" ("ProcessDefinitionId", "VersionNumber")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessInstances_ParentInstanceId" ON "processengine_ProcessInstances" ("ParentInstanceId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessInstances_PlantId" ON "processengine_ProcessInstances" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessInstances_ProcessDefinitionId" ON "processengine_ProcessInstances" ("ProcessDefinitionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessInstances_ProcessDefinitionVersionId" ON "processengine_ProcessInstances" ("ProcessDefinitionVersionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessInstances_TenantId_BusinessKey" ON "processengine_ProcessInstances" ("TenantId", "BusinessKey")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_processengine_ProcessInstances_TenantId_Number" ON "processengine_ProcessInstances" ("TenantId", "Number")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessInstances_TenantId_ProcessDefinitionId_StartedAtUtc" ON "processengine_ProcessInstances" ("TenantId", "ProcessDefinitionId", "StartedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessInstances_TenantId_Status_StartedAtUtc" ON "processengine_ProcessInstances" ("TenantId", "Status", "StartedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_processengine_ProcessStepRecords_ProcessInstanceId_Sequence" ON "processengine_ProcessStepRecords" ("ProcessInstanceId", "Sequence")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessStepRecords_TenantId_FinishedAtUtc" ON "processengine_ProcessStepRecords" ("TenantId", "FinishedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessTasks_ChildInstanceId" ON "processengine_ProcessTasks" ("ChildInstanceId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessTasks_ProcessInstanceId" ON "processengine_ProcessTasks" ("ProcessInstanceId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessTasks_TenantId_Status_AssignedRole" ON "processengine_ProcessTasks" ("TenantId", "Status", "AssignedRole")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessTasks_TenantId_Status_EventName_CorrelationKey" ON "processengine_ProcessTasks" ("TenantId", "Status", "EventName", "CorrelationKey")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessTasks_TenantId_Status_Kind_DueAtUtc" ON "processengine_ProcessTasks" ("TenantId", "Status", "Kind", "DueAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessTriggers_ProcessDefinitionId" ON "processengine_ProcessTriggers" ("ProcessDefinitionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessTriggers_TenantId_EventName" ON "processengine_ProcessTriggers" ("TenantId", "EventName")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_ProcessTriggers_TenantId_Kind_IsActive_NextRunAtUtc" ON "processengine_ProcessTriggers" ("TenantId", "Kind", "IsActive", "NextRunAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_RuleEvaluations_TenantId_EvaluatedAtUtc" ON "processengine_RuleEvaluations" ("TenantId", "EvaluatedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_processengine_RuleEvaluations_TenantId_RuleCode_EvaluatedAtUtc" ON "processengine_RuleEvaluations" ("TenantId", "RuleCode", "EvaluatedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_Confirmations_ConfirmedAtUtc_WorkCenterId" ON "production_Confirmations" ("ConfirmedAtUtc", "WorkCenterId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_Confirmations_MachineId" ON "production_Confirmations" ("MachineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_Confirmations_OperationId" ON "production_Confirmations" ("OperationId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_Confirmations_OperatorId" ON "production_Confirmations" ("OperatorId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_Confirmations_ProductionOrderId" ON "production_Confirmations" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_Confirmations_ReversalOfId" ON "production_Confirmations" ("ReversalOfId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_Confirmations_ScrapReasonCodeId" ON "production_Confirmations" ("ScrapReasonCodeId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_Confirmations_WorkCenterId" ON "production_Confirmations" ("WorkCenterId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_OrderComponents_MaterialId" ON "production_OrderComponents" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_OrderComponents_ProductionOrderId" ON "production_OrderComponents" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_OrderComponents_UomId" ON "production_OrderComponents" ("UomId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_OrderEvents_OccurredAtUtc" ON "production_OrderEvents" ("OccurredAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_OrderEvents_ProductionOrderId_OccurredAtUtc" ON "production_OrderEvents" ("ProductionOrderId", "OccurredAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_OrderOperations_AssignedMachineId" ON "production_OrderOperations" ("AssignedMachineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_OrderOperations_AssignedOperatorId" ON "production_OrderOperations" ("AssignedOperatorId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_OrderOperations_MachineId" ON "production_OrderOperations" ("MachineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_production_OrderOperations_ProductionOrderId_OperationNumber" ON "production_OrderOperations" ("ProductionOrderId", "OperationNumber")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_OrderOperations_ResourceId" ON "production_OrderOperations" ("ResourceId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_OrderOperations_WorkCenterId_Status" ON "production_OrderOperations" ("WorkCenterId", "Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_BomId" ON "production_ProductionOrders" ("BomId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_BomRevisionId" ON "production_ProductionOrders" ("BomRevisionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_CustomerId" ON "production_ProductionOrders" ("CustomerId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_MergedIntoOrderId" ON "production_ProductionOrders" ("MergedIntoOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_ParentOrderId" ON "production_ProductionOrders" ("ParentOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_PlantId" ON "production_ProductionOrders" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_ProductId" ON "production_ProductionOrders" ("ProductId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_ProductionLineId" ON "production_ProductionOrders" ("ProductionLineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_ProductVariantId" ON "production_ProductionOrders" ("ProductVariantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_ReworkOfOrderId" ON "production_ProductionOrders" ("ReworkOfOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_RoutingId" ON "production_ProductionOrders" ("RoutingId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_RoutingRevisionId" ON "production_ProductionOrders" ("RoutingRevisionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_TenantId_DueDate" ON "production_ProductionOrders" ("TenantId", "DueDate")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_production_ProductionOrders_TenantId_Number" ON "production_ProductionOrders" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_TenantId_ProductId" ON "production_ProductionOrders" ("TenantId", "ProductId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_TenantId_Status_PlantId" ON "production_ProductionOrders" ("TenantId", "Status", "PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_production_ProductionOrders_UomId" ON "production_ProductionOrders" ("UomId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_CapaActions_CorrectiveActionId" ON "quality_CapaActions" ("CorrectiveActionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_CorrectiveActions_PlantId" ON "quality_CorrectiveActions" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_quality_CorrectiveActions_TenantId_Number" ON "quality_CorrectiveActions" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_CorrectiveActions_TenantId_Status_DueDate" ON "quality_CorrectiveActions" ("TenantId", "Status", "DueDate")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_quality_DefectCodes_TenantId_Code" ON "quality_DefectCodes" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_quality_InspectionCharacteristics_InspectionPlanId_Sequence" ON "quality_InspectionCharacteristics" ("InspectionPlanId", "Sequence")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionCharacteristics_SamplingPlanId" ON "quality_InspectionCharacteristics" ("SamplingPlanId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionCharacteristics_UomId" ON "quality_InspectionCharacteristics" ("UomId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionLots_InspectionPlanId" ON "quality_InspectionLots" ("InspectionPlanId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionLots_MaterialId" ON "quality_InspectionLots" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionLots_MaterialLotId" ON "quality_InspectionLots" ("MaterialLotId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionLots_PlantId" ON "quality_InspectionLots" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionLots_ProductionOrderId" ON "quality_InspectionLots" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionLots_SupplierId" ON "quality_InspectionLots" ("SupplierId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_quality_InspectionLots_TenantId_Number" ON "quality_InspectionLots" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionLots_TenantId_Status_InspectionType" ON "quality_InspectionLots" ("TenantId", "Status", "InspectionType")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionLots_TenantId_SupplierId_CreatedOnUtc" ON "quality_InspectionLots" ("TenantId", "SupplierId", "CreatedOnUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionLots_UomId" ON "quality_InspectionLots" ("UomId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionPlans_MaterialId" ON "quality_InspectionPlans" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionPlans_PlantId" ON "quality_InspectionPlans" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionPlans_SupplierId" ON "quality_InspectionPlans" ("SupplierId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_quality_InspectionPlans_TenantId_Code_PlanVersion" ON "quality_InspectionPlans" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END, CASE WHEN "IsDeleted" = 0 THEN "PlanVersion" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionPlans_TenantId_MaterialId_InspectionType_Status" ON "quality_InspectionPlans" ("TenantId", "MaterialId", "InspectionType", "Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionResults_DefectCodeId" ON "quality_InspectionResults" ("DefectCodeId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionResults_InspectionCharacteristicId" ON "quality_InspectionResults" ("InspectionCharacteristicId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_quality_InspectionResults_InspectionLotId_Sequence" ON "quality_InspectionResults" ("InspectionLotId", "Sequence")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_InspectionResults_UomId" ON "quality_InspectionResults" ("UomId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Measurements_InspectionCharacteristicId_RecordedAtUtc" ON "quality_Measurements" ("InspectionCharacteristicId", "RecordedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Measurements_InspectionResultId" ON "quality_Measurements" ("InspectionResultId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Measurements_OrderOperationId_QualityCheckpointId" ON "quality_Measurements" ("OrderOperationId", "QualityCheckpointId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Measurements_QualityCheckpointId_RecordedAtUtc" ON "quality_Measurements" ("QualityCheckpointId", "RecordedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Measurements_TenantId_RecordedAtUtc" ON "quality_Measurements" ("TenantId", "RecordedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Nonconformances_CorrectiveActionId" ON "quality_Nonconformances" ("CorrectiveActionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Nonconformances_CustomerId" ON "quality_Nonconformances" ("CustomerId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Nonconformances_DefectCodeId" ON "quality_Nonconformances" ("DefectCodeId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Nonconformances_InspectionLotId" ON "quality_Nonconformances" ("InspectionLotId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Nonconformances_MaterialId" ON "quality_Nonconformances" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Nonconformances_MaterialLotId" ON "quality_Nonconformances" ("MaterialLotId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Nonconformances_PlantId" ON "quality_Nonconformances" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Nonconformances_ProductionOrderId" ON "quality_Nonconformances" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Nonconformances_ReasonCodeId" ON "quality_Nonconformances" ("ReasonCodeId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Nonconformances_SerialUnitId" ON "quality_Nonconformances" ("SerialUnitId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Nonconformances_SupplierId" ON "quality_Nonconformances" ("SupplierId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_quality_Nonconformances_TenantId_Number" ON "quality_Nonconformances" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Nonconformances_TenantId_Status_Severity" ON "quality_Nonconformances" ("TenantId", "Status", "Severity")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_Nonconformances_TenantId_SupplierId_ReportedAtUtc" ON "quality_Nonconformances" ("TenantId", "SupplierId", "ReportedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_quality_RootCauses_CorrectiveActionId" ON "quality_RootCauses" ("CorrectiveActionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_quality_SamplingPlanRows_SamplingPlanId_FromLotSize" ON "quality_SamplingPlanRows" ("SamplingPlanId", "FromLotSize")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_quality_SamplingPlans_TenantId_Code" ON "quality_SamplingPlans" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_reasoncodes_ReasonCodes_Category_IsActive" ON "reasoncodes_ReasonCodes" ("Category", "IsActive")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_reasoncodes_ReasonCodes_ParentId" ON "reasoncodes_ReasonCodes" ("ParentId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_reasoncodes_ReasonCodes_TenantId_Code" ON "reasoncodes_ReasonCodes" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_reasoncodes_Translations_ReasonCodeId_Culture" ON "reasoncodes_Translations" ("ReasonCodeId", "Culture")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_reasoncodes_Usages_Category_OccurredAtUtc" ON "reasoncodes_Usages" ("Category", "OccurredAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_reasoncodes_Usages_MachineId" ON "reasoncodes_Usages" ("MachineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_reasoncodes_Usages_NonconformanceId" ON "reasoncodes_Usages" ("NonconformanceId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_reasoncodes_Usages_ReasonCodeId_OccurredAtUtc" ON "reasoncodes_Usages" ("ReasonCodeId", "OccurredAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_reasoncodes_Usages_SourceType_SourceId" ON "reasoncodes_Usages" ("SourceType", "SourceId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_reasoncodes_Usages_TenantId_OccurredAtUtc" ON "reasoncodes_Usages" ("TenantId", "OccurredAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_recipes_Batches_Status" ON "recipes_Batches" ("Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_recipes_Batches_TenantId_Number" ON "recipes_Batches" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_recipes_BatchIngredients_BatchId" ON "recipes_BatchIngredients" ("BatchId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_recipes_BatchPhases_BatchId_Sequence" ON "recipes_BatchPhases" ("BatchId", "Sequence")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_recipes_BatchValues_PhaseId" ON "recipes_BatchValues" ("PhaseId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_recipes_RecipeIngredients_RecipeId" ON "recipes_RecipeIngredients" ("RecipeId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_recipes_RecipeParameters_PhaseId" ON "recipes_RecipeParameters" ("PhaseId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_recipes_RecipePhases_RecipeId_Sequence" ON "recipes_RecipePhases" ("RecipeId", "Sequence")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_recipes_Recipes_TenantId_Code_Revision" ON "recipes_Recipes" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END, CASE WHEN "IsDeleted" = 0 THEN "Revision" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_reporting_ReportDefinitions_TenantId_Code" ON "reporting_ReportDefinitions" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_rework_Orders_ProductionOrderId" ON "rework_Orders" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_rework_Orders_SerialUnitId" ON "rework_Orders" ("SerialUnitId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_rework_Orders_Status" ON "rework_Orders" ("Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_rework_Orders_TenantId_Number" ON "rework_Orders" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_rework_Steps_ReworkOrderId_AttemptNumber_Sequence" ON "rework_Steps" ("ReworkOrderId", "AttemptNumber", "Sequence")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_routing_OperationLinks_RoutingRevisionId_PredecessorNumber_SuccessorNumber" ON "routing_OperationLinks" ("RoutingRevisionId", "PredecessorNumber", "SuccessorNumber")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_routing_Operations_MachineId" ON "routing_Operations" ("MachineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_routing_Operations_OperationDefinitionId" ON "routing_Operations" ("OperationDefinitionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_routing_Operations_ResourceId" ON "routing_Operations" ("ResourceId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_routing_Operations_RoutingRevisionId_OperationNumber" ON "routing_Operations" ("RoutingRevisionId", "OperationNumber")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_routing_Operations_WorkCenterId" ON "routing_Operations" ("WorkCenterId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_routing_OperationTools_RoutingOperationId" ON "routing_OperationTools" ("RoutingOperationId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_routing_OperationTools_ToolId" ON "routing_OperationTools" ("ToolId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_routing_QualityCheckpoints_RoutingOperationId_Sequence" ON "routing_QualityCheckpoints" ("RoutingOperationId", "Sequence")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_routing_QualityCheckpoints_UomId" ON "routing_QualityCheckpoints" ("UomId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_routing_RoutingRevisions_ChangeOrderId" ON "routing_RoutingRevisions" ("ChangeOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_routing_RoutingRevisions_RoutingId_RevisionCode" ON "routing_RoutingRevisions" ("RoutingId", "RevisionCode")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_routing_Routings_PlantId" ON "routing_Routings" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_routing_Routings_ProductId" ON "routing_Routings" ("ProductId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_routing_Routings_ProductionLineId" ON "routing_Routings" ("ProductionLineId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_routing_Routings_ProductVariantId" ON "routing_Routings" ("ProductVariantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_routing_Routings_TenantId_Code" ON "routing_Routings" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_routing_Routings_TenantId_ProductId_Type" ON "routing_Routings" ("TenantId", "ProductId", "Type")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_routing_Routings_WorkCenterId" ON "routing_Routings" ("WorkCenterId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_security_LoginAttempts_TenantId_OccurredAtUtc" ON "security_LoginAttempts" ("TenantId", "OccurredAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_security_LoginAttempts_UserId" ON "security_LoginAttempts" ("UserId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_security_RoleClaims_RoleId" ON "security_RoleClaims" ("RoleId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_security_Roles_TenantId_NormalizedName" ON "security_Roles" ("TenantId", "NormalizedName")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "RoleNameIndex" ON "security_Roles" ("NormalizedName")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_security_UserClaims_UserId" ON "security_UserClaims" ("UserId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_security_UserLogins_UserId" ON "security_UserLogins" ("UserId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_security_UserRoles_RoleId" ON "security_UserRoles" ("RoleId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "EmailIndex" ON "security_Users" ("NormalizedEmail")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_security_Users_TenantId" ON "security_Users" ("TenantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "UserNameIndex" ON "security_Users" ("NormalizedUserName")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_security_UserSessions_RefreshTokenHash" ON "security_UserSessions" ("RefreshTokenHash")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_security_UserSessions_TenantId_ExpiresAtUtc" ON "security_UserSessions" ("TenantId", "ExpiresAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_security_UserSessions_UserId" ON "security_UserSessions" ("UserId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_serialization_DefectGranularityRules_TenantId_Scope_ScopeId" ON "serialization_DefectGranularityRules" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Scope" END, CASE WHEN "IsDeleted" = 0 THEN "ScopeId" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_serialization_Schemes_TenantId_MaterialId" ON "serialization_Schemes" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "MaterialId" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_shipping_PackedSerials_PackUnitId_SerialUnitId" ON "shipping_PackedSerials" ("PackUnitId", "SerialUnitId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_shipping_PackedSerials_SerialUnitId" ON "shipping_PackedSerials" ("SerialUnitId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_shipping_PackUnits_ParentId" ON "shipping_PackUnits" ("ParentId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_shipping_PackUnits_ShipmentId" ON "shipping_PackUnits" ("ShipmentId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_shipping_PackUnits_TenantId_Number" ON "shipping_PackUnits" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_shipping_Shipments_Status" ON "shipping_Shipments" ("Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_shipping_Shipments_TenantId_Number" ON "shipping_Shipments" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_supplierquality_SupplierCorrectiveActions_SupplierId_Status" ON "supplierquality_SupplierCorrectiveActions" ("SupplierId", "Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_supplierquality_SupplierCorrectiveActions_TenantId_Number" ON "supplierquality_SupplierCorrectiveActions" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_traceability_GenealogyLinks_LotId" ON "traceability_GenealogyLinks" ("LotId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_traceability_GenealogyLinks_MaterialId" ON "traceability_GenealogyLinks" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_traceability_GenealogyLinks_ProductionOrderId" ON "traceability_GenealogyLinks" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_traceability_GenealogyLinks_SerialUnitId" ON "traceability_GenealogyLinks" ("SerialUnitId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_traceability_GenealogyLinks_TenantId_MaterialId" ON "traceability_GenealogyLinks" ("TenantId", "MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_traceability_GenealogyLinks_TenantId_ProductionOrderId_OrderComponentId_LotId_SerialUnitId" ON "traceability_GenealogyLinks" ("TenantId", "ProductionOrderId", "OrderComponentId", "LotId", "SerialUnitId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_warehouse_Movements_LotId" ON "warehouse_Movements" ("LotId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_warehouse_Movements_MaterialId_PostedAtUtc" ON "warehouse_Movements" ("MaterialId", "PostedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_warehouse_Movements_ProductionOrderId" ON "warehouse_Movements" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_warehouse_Movements_SerialUnitId" ON "warehouse_Movements" ("SerialUnitId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_warehouse_Movements_TenantId_PostedAtUtc" ON "warehouse_Movements" ("TenantId", "PostedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_warehouse_StockBalances_LotId" ON "warehouse_StockBalances" ("LotId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_warehouse_StockBalances_MaterialId" ON "warehouse_StockBalances" ("MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_warehouse_StockBalances_PlantId" ON "warehouse_StockBalances" ("PlantId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_warehouse_StockBalances_StorageLocationId" ON "warehouse_StockBalances" ("StorageLocationId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_warehouse_StockBalances_TenantId_MaterialId_LotId_StorageLocationId" ON "warehouse_StockBalances" ("TenantId", "MaterialId", "LotId", "StorageLocationId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_warehouse_StockBalances_TenantId_PlantId_MaterialId" ON "warehouse_StockBalances" ("TenantId", "PlantId", "MaterialId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_warehouse_StockBalances_WarehouseId" ON "warehouse_StockBalances" ("WarehouseId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_workforce_OperatorQualifications_OperatorId" ON "workforce_OperatorQualifications" ("OperatorId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_workforce_OperatorQualifications_SkillId" ON "workforce_OperatorQualifications" ("SkillId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_workforce_OperatorQualifications_TenantId_OperatorId_SkillId_WorkCenterId" ON "workforce_OperatorQualifications" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "OperatorId" END, CASE WHEN "IsDeleted" = 0 THEN "SkillId" END, CASE WHEN "IsDeleted" = 0 THEN "WorkCenterId" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_workforce_OperatorQualifications_TenantId_SkillId_ValidUntil" ON "workforce_OperatorQualifications" ("TenantId", "SkillId", "ValidUntil")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_workforce_OperatorQualifications_WorkCenterId" ON "workforce_OperatorQualifications" ("WorkCenterId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_workforce_Skills_TenantId_Code" ON "workforce_Skills" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225143507_InitialSchema';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES (N''20261225143507_InitialSchema'', N''10.0.16'')'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225150756_OrganizationAccessAndWorkingContext';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "security_OrganizationAccessGrants" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "SubjectKind" NVARCHAR2(50) NOT NULL,
        "SubjectId" RAW(16) NOT NULL,
        "Level" NVARCHAR2(50) NOT NULL,
        "UnitId" RAW(16) NOT NULL,
        CONSTRAINT "PK_security_OrganizationAccessGrants" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225150756_OrganizationAccessAndWorkingContext';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "security_UserWorkingContexts" (
        "Id" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        "UserId" RAW(16) NOT NULL,
        "CompanyId" RAW(16),
        "PlantId" RAW(16),
        "FactoryId" RAW(16),
        CONSTRAINT "PK_security_UserWorkingContexts" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225150756_OrganizationAccessAndWorkingContext';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_security_OrganizationAccessGrants_SubjectKind_SubjectId_UnitId" ON "security_OrganizationAccessGrants" ("SubjectKind", "SubjectId", "UnitId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225150756_OrganizationAccessAndWorkingContext';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_security_OrganizationAccessGrants_TenantId_SubjectKind_SubjectId" ON "security_OrganizationAccessGrants" ("TenantId", "SubjectKind", "SubjectId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225150756_OrganizationAccessAndWorkingContext';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_security_UserWorkingContexts_TenantId_UserId" ON "security_UserWorkingContexts" ("TenantId", "UserId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261225150756_OrganizationAccessAndWorkingContext';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES (N''20261225150756_OrganizationAccessAndWorkingContext'', N''10.0.16'')'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "wms_CountSessions" (
        "Id" RAW(16) NOT NULL,
        "SessionNumber" NVARCHAR2(50),
        "PlantId" RAW(16) NOT NULL,
        "WarehouseId" RAW(16),
        "StorageLocationId" RAW(16),
        "IsBlind" NUMBER(1) NOT NULL,
        "TolerancePercent" DECIMAL(9,4) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "PostedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "PostedBy" NVARCHAR2(256),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_wms_CountSessions" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "wms_InboundDeliveries" (
        "Id" RAW(16) NOT NULL,
        "DeliveryNumber" NVARCHAR2(50),
        "PlantId" RAW(16) NOT NULL,
        "ReceivingLocationId" RAW(16) NOT NULL,
        "SupplierName" NVARCHAR2(200),
        "ReferenceNumber" NVARCHAR2(100),
        "ExpectedOnUtc" TIMESTAMP(7) WITH TIME ZONE,
        "Status" NVARCHAR2(50) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_wms_InboundDeliveries" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "wms_PickLists" (
        "Id" RAW(16) NOT NULL,
        "PickListNumber" NVARCHAR2(50),
        "PlantId" RAW(16) NOT NULL,
        "DestinationLocationId" RAW(16) NOT NULL,
        "ProductionOrderId" RAW(16),
        "OrderNumber" NVARCHAR2(50),
        "Status" NVARCHAR2(50) NOT NULL,
        "ShortQuantity" DECIMAL(18,6) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_wms_PickLists" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "wms_PutawayRules" (
        "Id" RAW(16) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "StorageLocationId" RAW(16) NOT NULL,
        "Priority" NUMBER(10) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_wms_PutawayRules" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "wms_ReplenishmentRules" (
        "Id" RAW(16) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "TargetLocationId" RAW(16) NOT NULL,
        "MinimumQuantity" DECIMAL(18,6) NOT NULL,
        "MaximumQuantity" DECIMAL(18,6) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_wms_ReplenishmentRules" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "wms_WarehouseTasks" (
        "Id" RAW(16) NOT NULL,
        "TaskNumber" NVARCHAR2(50),
        "Type" NVARCHAR2(50) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "LotId" RAW(16),
        "Quantity" DECIMAL(18,6) NOT NULL,
        "FromLocationId" RAW(16) NOT NULL,
        "ToLocationId" RAW(16) NOT NULL,
        "Priority" NUMBER(10) NOT NULL,
        "SourceReference" NVARCHAR2(100),
        "PickListId" RAW(16),
        "InboundDeliveryId" RAW(16),
        "AssignedTo" NVARCHAR2(256),
        "CompletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CompletedBy" NVARCHAR2(256),
        "Notes" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_wms_WarehouseTasks" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "wms_CountLines" (
        "Id" RAW(16) NOT NULL,
        "SessionId" RAW(16) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "LotId" RAW(16),
        "StorageLocationId" RAW(16) NOT NULL,
        "BookQuantity" DECIMAL(18,6) NOT NULL,
        "CountedQuantity" DECIMAL(18,6),
        "CountedBy" NVARCHAR2(256),
        "CountedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CountAttempts" NUMBER(10) NOT NULL,
        "IsPosted" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_wms_CountLines" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_wms_CountLines_wms_CountSessions_SessionId" FOREIGN KEY ("SessionId") REFERENCES "wms_CountSessions" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "wms_InboundDeliveryLines" (
        "Id" RAW(16) NOT NULL,
        "DeliveryId" RAW(16) NOT NULL,
        "LineNumber" NUMBER(10) NOT NULL,
        "MaterialId" RAW(16) NOT NULL,
        "ExpectedQuantity" DECIMAL(18,6) NOT NULL,
        "ReceivedQuantity" DECIMAL(18,6) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_wms_InboundDeliveryLines" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_wms_InboundDeliveryLines_wms_InboundDeliveries_DeliveryId" FOREIGN KEY ("DeliveryId") REFERENCES "wms_InboundDeliveries" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_wms_CountLines_SessionId" ON "wms_CountLines" ("SessionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_wms_CountSessions_TenantId_SessionNumber" ON "wms_CountSessions" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "SessionNumber" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_wms_InboundDeliveries_Status" ON "wms_InboundDeliveries" ("Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_wms_InboundDeliveries_TenantId_DeliveryNumber" ON "wms_InboundDeliveries" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "DeliveryNumber" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_wms_InboundDeliveryLines_DeliveryId" ON "wms_InboundDeliveryLines" ("DeliveryId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_wms_PickLists_ProductionOrderId" ON "wms_PickLists" ("ProductionOrderId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_wms_PickLists_TenantId_PickListNumber" ON "wms_PickLists" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "PickListNumber" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_wms_PutawayRules_MaterialId_Priority" ON "wms_PutawayRules" ("MaterialId", "Priority")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_wms_ReplenishmentRules_MaterialId_TargetLocationId" ON "wms_ReplenishmentRules" ("MaterialId", "TargetLocationId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_wms_WarehouseTasks_PickListId" ON "wms_WarehouseTasks" ("PickListId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_wms_WarehouseTasks_Status_Type" ON "wms_WarehouseTasks" ("Status", "Type")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_wms_WarehouseTasks_TenantId_TaskNumber" ON "wms_WarehouseTasks" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "TaskNumber" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226124456_WarehouseManagement';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES (N''20261226124456_WarehouseManagement'', N''10.0.16'')'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226131359_GatewayIntegratorMode';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'ALTER TABLE "machine_EdgeGateways" ADD "IntegratorMode" NVARCHAR2(50) DEFAULT N''Server'' NOT NULL'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226131359_GatewayIntegratorMode';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES (N''20261226131359_GatewayIntegratorMode'', N''10.0.16'')'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "shop_ActivityCodes" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "IsProductive" NUMBER(1) NOT NULL,
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_shop_ActivityCodes" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "shop_AttendanceRecords" (
        "Id" RAW(16) NOT NULL,
        "UserName" NVARCHAR2(256),
        "PlantId" RAW(16),
        "ActivityCodeId" RAW(16),
        "ProductionOrderNumber" NVARCHAR2(50),
        "ClockInUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ClockOutUtc" TIMESTAMP(7) WITH TIME ZONE,
        "Status" NVARCHAR2(50) NOT NULL,
        "ApprovedBy" NVARCHAR2(256),
        "CorrectionReason" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_shop_AttendanceRecords" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "shop_LabelPrinters" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Language" NVARCHAR2(50) NOT NULL,
        "Host" NVARCHAR2(200),
        "Port" NUMBER(10),
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_shop_LabelPrinters" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "shop_LabelPrintJobs" (
        "Id" RAW(16) NOT NULL,
        "TemplateId" RAW(16) NOT NULL,
        "PrinterId" RAW(16) NOT NULL,
        "SubjectKey" NVARCHAR2(200),
        "Content" NCLOB,
        "Copies" NUMBER(10) NOT NULL,
        "RequestedBy" NVARCHAR2(256),
        "Status" NVARCHAR2(50) NOT NULL,
        "Error" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_shop_LabelPrintJobs" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "shop_LabelTemplates" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "Subject" NVARCHAR2(50) NOT NULL,
        "Language" NVARCHAR2(50) NOT NULL,
        "Body" NCLOB,
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_shop_LabelTemplates" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "shop_ShopIssues" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "Title" NVARCHAR2(200),
        "Description" NVARCHAR2(2000),
        "Category" NVARCHAR2(50) NOT NULL,
        "Severity" NVARCHAR2(50) NOT NULL,
        "Status" NVARCHAR2(50) NOT NULL,
        "ReportedBy" NVARCHAR2(256),
        "AssignedTo" NVARCHAR2(256),
        "PlantId" RAW(16),
        "ProductionOrderNumber" NVARCHAR2(50),
        "EquipmentCode" NVARCHAR2(50),
        "ReportedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "DueUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ResolvedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "Resolution" NVARCHAR2(2000),
        "EscalationLevel" NUMBER(10) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_shop_ShopIssues" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "shop_IssueComments" (
        "Id" RAW(16) NOT NULL,
        "IssueId" RAW(16) NOT NULL,
        "Author" NVARCHAR2(256),
        "Text" NVARCHAR2(2000),
        "AtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_shop_IssueComments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_shop_IssueComments_shop_ShopIssues_IssueId" FOREIGN KEY ("IssueId") REFERENCES "shop_ShopIssues" ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_shop_ActivityCodes_TenantId_Code" ON "shop_ActivityCodes" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_shop_AttendanceRecords_ClockInUtc" ON "shop_AttendanceRecords" ("ClockInUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_shop_AttendanceRecords_UserName_Status" ON "shop_AttendanceRecords" ("UserName", "Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_shop_IssueComments_IssueId" ON "shop_IssueComments" ("IssueId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_shop_LabelPrinters_TenantId_Code" ON "shop_LabelPrinters" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_shop_LabelPrintJobs_CreatedAtUtc" ON "shop_LabelPrintJobs" ("CreatedAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_shop_LabelTemplates_TenantId_Code" ON "shop_LabelTemplates" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_shop_ShopIssues_Status_Severity" ON "shop_ShopIssues" ("Status", "Severity")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_shop_ShopIssues_TenantId_Number" ON "shop_ShopIssues" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226133041_ShopSupport';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES (N''20261226133041_ShopSupport'', N''10.0.16'')'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226135325_Dispensing';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "dispensing_DispensingRecords" (
        "Id" RAW(16) NOT NULL,
        "BatchId" RAW(16) NOT NULL,
        "BatchNumber" NVARCHAR2(50),
        "BatchIngredientId" RAW(16) NOT NULL,
        "MaterialCode" NVARCHAR2(50),
        "ScaleId" RAW(16) NOT NULL,
        "ScaleCode" NVARCHAR2(50),
        "LotNumber" NVARCHAR2(50),
        "TareWeight" DECIMAL(18,4) NOT NULL,
        "GrossWeight" DECIMAL(18,4) NOT NULL,
        "NetQuantity" DECIMAL(18,4) NOT NULL,
        "WeighedBy" NVARCHAR2(256),
        "WeighedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "VerifiedBy" NVARCHAR2(256),
        "VerifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_dispensing_DispensingRecords" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226135325_Dispensing';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "dispensing_WeighingScales" (
        "Id" RAW(16) NOT NULL,
        "Code" NVARCHAR2(50),
        "Name" NVARCHAR2(200),
        "UnitCode" NVARCHAR2(20),
        "Capacity" DECIMAL(18,4) NOT NULL,
        "Resolution" DECIMAL(18,6) NOT NULL,
        "CalibrationIntervalDays" NUMBER(10) NOT NULL,
        "LastCalibratedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastCalibratedBy" NVARCHAR2(256),
        "Location" NVARCHAR2(200),
        "IsActive" NUMBER(1) NOT NULL,
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_dispensing_WeighingScales" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226135325_Dispensing';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_dispensing_DispensingRecords_BatchId" ON "dispensing_DispensingRecords" ("BatchId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226135325_Dispensing';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_dispensing_DispensingRecords_BatchIngredientId" ON "dispensing_DispensingRecords" ("BatchIngredientId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226135325_Dispensing';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_dispensing_WeighingScales_TenantId_Code" ON "dispensing_WeighingScales" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Code" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226135325_Dispensing';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES (N''20261226135325_Dispensing'', N''10.0.16'')'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226140502_Containment';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "ops_ContainmentActions" (
        "Id" RAW(16) NOT NULL,
        "CaseId" RAW(16) NOT NULL,
        "Kind" NVARCHAR2(50) NOT NULL,
        "Description" NVARCHAR2(500),
        "AssignedTo" NVARCHAR2(256),
        "DueAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "CompletedBy" NVARCHAR2(256),
        "CompletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ResultNote" NVARCHAR2(500),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_ops_ContainmentActions" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226140502_Containment';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "ops_ContainmentCases" (
        "Id" RAW(16) NOT NULL,
        "Number" NVARCHAR2(50),
        "Title" NVARCHAR2(200),
        "Reason" NVARCHAR2(1000),
        "MaterialCode" NVARCHAR2(50),
        "LotNumber" NVARCHAR2(50),
        "ProductionOrderNumber" NVARCHAR2(50),
        "Status" NVARCHAR2(50) NOT NULL,
        "OpenedBy" NVARCHAR2(256),
        "OpenedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ClosedBy" NVARCHAR2(256),
        "ClosedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ClosingNote" NVARCHAR2(1000),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_ops_ContainmentCases" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226140502_Containment';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_ops_ContainmentActions_CaseId" ON "ops_ContainmentActions" ("CaseId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226140502_Containment';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_ops_ContainmentCases_Status" ON "ops_ContainmentCases" ("Status")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226140502_Containment';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_ops_ContainmentCases_TenantId_Number" ON "ops_ContainmentCases" (CASE WHEN "IsDeleted" = 0 THEN "TenantId" END, CASE WHEN "IsDeleted" = 0 THEN "Number" END)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226140502_Containment';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES (N''20261226140502_Containment'', N''10.0.16'')'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226144105_ShopFloorCompletion';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'ALTER TABLE "routing_Operations" ADD "DocumentCode" NVARCHAR2(100)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226144105_ShopFloorCompletion';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'ALTER TABLE "production_OrderOperations" ADD "DocumentCode" NVARCHAR2(100)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226144105_ShopFloorCompletion';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'ALTER TABLE "dispensing_WeighingScales" ADD "BaudRate" NUMBER(10)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226144105_ShopFloorCompletion';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'ALTER TABLE "dispensing_WeighingScales" ADD "ConnectionAddress" NVARCHAR2(200)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226144105_ShopFloorCompletion';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'ALTER TABLE "dispensing_WeighingScales" ADD "ConnectionPort" NUMBER(10)'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226144105_ShopFloorCompletion';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'ALTER TABLE "dispensing_WeighingScales" ADD "ConnectionType" NVARCHAR2(50) DEFAULT N''Manual'' NOT NULL'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226144105_ShopFloorCompletion';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'ALTER TABLE "dispensing_WeighingScales" ADD "Protocol" NVARCHAR2(50) DEFAULT N''Sics'' NOT NULL'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226144105_ShopFloorCompletion';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "production_OfflineActions" (
        "Id" RAW(16) NOT NULL,
        "ClientActionId" RAW(16) NOT NULL,
        "Kind" NVARCHAR2(30),
        "OperationId" RAW(16) NOT NULL,
        "Actor" NVARCHAR2(256),
        "OccurredAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "ProcessedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "Applied" NUMBER(1) NOT NULL,
        "Message" NVARCHAR2(1000),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_production_OfflineActions" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226144105_ShopFloorCompletion';
IF v_Count = 0 THEN

    BEGIN 
    EXECUTE IMMEDIATE 'CREATE TABLE 
    "reporting_ReportSchedules" (
        "Id" RAW(16) NOT NULL,
        "ReportDefinitionId" RAW(16) NOT NULL,
        "Frequency" NVARCHAR2(50) NOT NULL,
        "HourUtc" NUMBER(10) NOT NULL,
        "DayOfWeek" NVARCHAR2(50),
        "DayOfMonth" NUMBER(10),
        "Recipients" NVARCHAR2(1000),
        "IsActive" NUMBER(1) NOT NULL,
        "Owner" NVARCHAR2(256),
        "NextRunAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "LastRunAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "LastRunSucceeded" NUMBER(1),
        "LastError" NVARCHAR2(1000),
        "CreatedAtUtc" TIMESTAMP(7) WITH TIME ZONE NOT NULL,
        "CreatedBy" NVARCHAR2(256),
        "ModifiedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "ModifiedBy" NVARCHAR2(256),
        "IsDeleted" NUMBER(1) NOT NULL,
        "DeletedAtUtc" TIMESTAMP(7) WITH TIME ZONE,
        "DeletedBy" NVARCHAR2(256),
        "Version" RAW(16) NOT NULL,
        "TenantId" RAW(16) NOT NULL,
        CONSTRAINT "PK_reporting_ReportSchedules" PRIMARY KEY ("Id")
    )';
    END;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226144105_ShopFloorCompletion';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE UNIQUE INDEX "IX_production_OfflineActions_TenantId_ClientActionId" ON "production_OfflineActions" ("TenantId", "ClientActionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226144105_ShopFloorCompletion';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_reporting_ReportSchedules_NextRunAtUtc" ON "reporting_ReportSchedules" ("NextRunAtUtc")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226144105_ShopFloorCompletion';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'CREATE INDEX "IX_reporting_ReportSchedules_ReportDefinitionId" ON "reporting_ReportSchedules" ("ReportDefinitionId")'
    ;
 END IF;
END;

/

DECLARE
    v_Count INTEGER;
BEGIN
SELECT COUNT(*) INTO v_Count FROM "__EFMigrationsHistory" WHERE "MigrationId" = N'20261226144105_ShopFloorCompletion';
IF v_Count = 0 THEN

    EXECUTE IMMEDIATE 
    'INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES (N''20261226144105_ShopFloorCompletion'', N''10.0.16'')'
    ;
 END IF;
END;

/

