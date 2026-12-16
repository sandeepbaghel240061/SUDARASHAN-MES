DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'configuration') THEN
        CREATE SCHEMA configuration;
    END IF;
END $EF$;
CREATE TABLE IF NOT EXISTS configuration."__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'audit') THEN
            CREATE SCHEMA audit;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'organization') THEN
            CREATE SCHEMA organization;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'configuration') THEN
            CREATE SCHEMA configuration;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'masterdata') THEN
            CREATE SCHEMA masterdata;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'security') THEN
            CREATE SCHEMA security;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE audit."AuditEntries" (
        "Id" uuid NOT NULL,
        "TenantId" uuid,
        "UserId" character varying(64),
        "UserName" character varying(256),
        "Action" character varying(50) NOT NULL,
        "EntityType" character varying(100) NOT NULL,
        "EntityId" character varying(200) NOT NULL,
        "Changes" text,
        "Reason" character varying(1000),
        "CorrelationId" character varying(100),
        "OccurredAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_AuditEntries" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE masterdata."Customers" (
        "Id" uuid NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "ContactName" character varying(150),
        "Email" character varying(256),
        "Phone" character varying(50),
        "CountryCode" character varying(2),
        "ErpReference" character varying(50),
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_Customers" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE security."LoginAttempts" (
        "Id" uuid NOT NULL,
        "TenantId" uuid,
        "UserId" uuid,
        "UserName" character varying(256) NOT NULL,
        "Result" character varying(50) NOT NULL,
        "Client" character varying(50) NOT NULL,
        "IpAddress" character varying(64),
        "UserAgent" character varying(512),
        "OccurredAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_LoginAttempts" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE configuration."Parameters" (
        "Id" uuid NOT NULL,
        "Key" character varying(150) NOT NULL,
        "Scope" character varying(50) NOT NULL,
        "ScopeId" uuid,
        "DataType" character varying(50) NOT NULL,
        "Value" character varying(4000) NOT NULL,
        "Description" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Parameters" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE masterdata."ProductFamilies" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "Industry" character varying(50) NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ProductFamilies" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE security."Roles" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Description" character varying(500),
        "IsSystemRole" boolean NOT NULL,
        "Name" character varying(256),
        "NormalizedName" character varying(256),
        "ConcurrencyStamp" text,
        CONSTRAINT "PK_Roles" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE masterdata."Suppliers" (
        "Id" uuid NOT NULL,
        "ApprovalStatus" character varying(50) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "ContactName" character varying(150),
        "Email" character varying(256),
        "Phone" character varying(50),
        "CountryCode" character varying(2),
        "ErpReference" character varying(50),
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_Suppliers" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE organization."Tenants" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_Tenants" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE masterdata."UnitsOfMeasure" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(100) NOT NULL,
        "Category" character varying(50) NOT NULL,
        "DecimalPlaces" integer NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_UnitsOfMeasure" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE security."Users" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "DisplayName" character varying(150) NOT NULL,
        "IsActive" boolean NOT NULL,
        "MustChangePassword" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "LastLoginAtUtc" timestamp with time zone,
        "PasswordChangedAtUtc" timestamp with time zone,
        "UserName" character varying(256),
        "NormalizedUserName" character varying(256),
        "Email" character varying(256),
        "NormalizedEmail" character varying(256),
        "EmailConfirmed" boolean NOT NULL,
        "PasswordHash" text,
        "SecurityStamp" text,
        "ConcurrencyStamp" text,
        "PhoneNumber" text,
        "PhoneNumberConfirmed" boolean NOT NULL,
        "TwoFactorEnabled" boolean NOT NULL,
        "LockoutEnd" timestamp with time zone,
        "LockoutEnabled" boolean NOT NULL,
        "AccessFailedCount" integer NOT NULL,
        CONSTRAINT "PK_Users" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE security."UserSessions" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "Client" character varying(50) NOT NULL,
        "IpAddress" character varying(64),
        "UserAgent" character varying(512),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "LastSeenAtUtc" timestamp with time zone NOT NULL,
        "ExpiresAtUtc" timestamp with time zone NOT NULL,
        "RevokedAtUtc" timestamp with time zone,
        "RevokedBy" character varying(256),
        "RevocationReason" character varying(200),
        "RefreshTokenHash" character varying(128),
        CONSTRAINT "PK_UserSessions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE security."RoleClaims" (
        "Id" integer GENERATED BY DEFAULT AS IDENTITY,
        "RoleId" uuid NOT NULL,
        "ClaimType" text,
        "ClaimValue" text,
        CONSTRAINT "PK_RoleClaims" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RoleClaims_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES security."Roles" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE organization."Companies" (
        "Id" uuid NOT NULL,
        "LegalName" character varying(200) NOT NULL,
        "CountryCode" character varying(2) NOT NULL,
        "CurrencyCode" character varying(3) NOT NULL,
        "TimeZoneId" character varying(64) NOT NULL,
        "DefaultCulture" character varying(10) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_Companies" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Companies_Tenants_TenantId" FOREIGN KEY ("TenantId") REFERENCES organization."Tenants" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE masterdata."Materials" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "Type" character varying(50) NOT NULL,
        "BaseUomId" uuid NOT NULL,
        "ProductFamilyId" uuid,
        "IsLotControlled" boolean NOT NULL,
        "IsSerialControlled" boolean NOT NULL,
        "ShelfLifeDays" integer,
        "ErpReference" character varying(50),
        "Status" character varying(50) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Materials" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Materials_ProductFamilies_ProductFamilyId" FOREIGN KEY ("ProductFamilyId") REFERENCES masterdata."ProductFamilies" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Materials_UnitsOfMeasure_BaseUomId" FOREIGN KEY ("BaseUomId") REFERENCES masterdata."UnitsOfMeasure" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE masterdata."UomConversions" (
        "Id" uuid NOT NULL,
        "FromUomId" uuid NOT NULL,
        "ToUomId" uuid NOT NULL,
        "Factor" numeric(28,10) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_UomConversions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_UomConversions_UnitsOfMeasure_FromUomId" FOREIGN KEY ("FromUomId") REFERENCES masterdata."UnitsOfMeasure" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_UomConversions_UnitsOfMeasure_ToUomId" FOREIGN KEY ("ToUomId") REFERENCES masterdata."UnitsOfMeasure" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE security."UserClaims" (
        "Id" integer GENERATED BY DEFAULT AS IDENTITY,
        "UserId" uuid NOT NULL,
        "ClaimType" text,
        "ClaimValue" text,
        CONSTRAINT "PK_UserClaims" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_UserClaims_Users_UserId" FOREIGN KEY ("UserId") REFERENCES security."Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE security."UserLogins" (
        "LoginProvider" text NOT NULL,
        "ProviderKey" text NOT NULL,
        "ProviderDisplayName" text,
        "UserId" uuid NOT NULL,
        CONSTRAINT "PK_UserLogins" PRIMARY KEY ("LoginProvider", "ProviderKey"),
        CONSTRAINT "FK_UserLogins_Users_UserId" FOREIGN KEY ("UserId") REFERENCES security."Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE security."UserRoles" (
        "UserId" uuid NOT NULL,
        "RoleId" uuid NOT NULL,
        CONSTRAINT "PK_UserRoles" PRIMARY KEY ("UserId", "RoleId"),
        CONSTRAINT "FK_UserRoles_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES security."Roles" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_UserRoles_Users_UserId" FOREIGN KEY ("UserId") REFERENCES security."Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE security."UserTokens" (
        "UserId" uuid NOT NULL,
        "LoginProvider" text NOT NULL,
        "Name" text NOT NULL,
        "Value" text,
        CONSTRAINT "PK_UserTokens" PRIMARY KEY ("UserId", "LoginProvider", "Name"),
        CONSTRAINT "FK_UserTokens_Users_UserId" FOREIGN KEY ("UserId") REFERENCES security."Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE organization."BusinessUnits" (
        "Id" uuid NOT NULL,
        "CompanyId" uuid NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_BusinessUnits" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_BusinessUnits_Companies_CompanyId" FOREIGN KEY ("CompanyId") REFERENCES organization."Companies" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE masterdata."Products" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "ProductFamilyId" uuid,
        "BaseUomId" uuid NOT NULL,
        "MaterialId" uuid,
        "Industry" character varying(50) NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Products" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Products_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Products_ProductFamilies_ProductFamilyId" FOREIGN KEY ("ProductFamilyId") REFERENCES masterdata."ProductFamilies" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Products_UnitsOfMeasure_BaseUomId" FOREIGN KEY ("BaseUomId") REFERENCES masterdata."UnitsOfMeasure" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE organization."Plants" (
        "Id" uuid NOT NULL,
        "CompanyId" uuid NOT NULL,
        "BusinessUnitId" uuid,
        "TimeZoneId" character varying(64) NOT NULL,
        "CurrencyCode" character varying(3),
        "Address" character varying(300),
        "City" character varying(100),
        "CountryCode" character varying(2) NOT NULL,
        "Industry" character varying(50) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_Plants" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Plants_BusinessUnits_BusinessUnitId" FOREIGN KEY ("BusinessUnitId") REFERENCES organization."BusinessUnits" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Plants_Companies_CompanyId" FOREIGN KEY ("CompanyId") REFERENCES organization."Companies" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE masterdata."ProductRevisions" (
        "Id" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "RevisionCode" character varying(50) NOT NULL,
        "ChangeDescription" character varying(1000),
        "Status" character varying(50) NOT NULL,
        "EffectiveFrom" timestamp with time zone,
        "EffectiveTo" timestamp with time zone,
        "SubmittedBy" character varying(256),
        "SubmittedAtUtc" timestamp with time zone,
        "ApprovedBy" character varying(256),
        "ApprovedAtUtc" timestamp with time zone,
        "ReviewComment" character varying(1000),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_ProductRevisions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductRevisions_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES masterdata."Products" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE masterdata."ProductVariants" (
        "Id" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "Attributes" character varying(1000),
        CONSTRAINT "PK_ProductVariants" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductVariants_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES masterdata."Products" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE configuration."Calendars" (
        "Id" uuid NOT NULL,
        "PlantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(100) NOT NULL,
        "Description" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Calendars" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Calendars_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE organization."Departments" (
        "Id" uuid NOT NULL,
        "PlantId" uuid NOT NULL,
        "CostCenter" character varying(50),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_Departments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Departments_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE organization."Factories" (
        "Id" uuid NOT NULL,
        "PlantId" uuid NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_Factories" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Factories_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE masterdata."Operators" (
        "Id" uuid NOT NULL,
        "EmployeeNumber" character varying(50) NOT NULL,
        "FirstName" character varying(100) NOT NULL,
        "LastName" character varying(100) NOT NULL,
        "PlantId" uuid,
        "BadgeId" character varying(50),
        "UserId" uuid,
        "IsActive" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Operators" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Operators_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE configuration."Shifts" (
        "Id" uuid NOT NULL,
        "PlantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(100) NOT NULL,
        "StartTime" time without time zone NOT NULL,
        "EndTime" time without time zone NOT NULL,
        "BreakMinutes" integer NOT NULL,
        "WorkDays" integer NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Shifts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Shifts_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE masterdata."Tools" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "ToolType" character varying(100),
        "SerialNumber" character varying(100),
        "PlantId" uuid,
        "CalibrationDueOn" date,
        "Status" character varying(50) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Tools" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Tools_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE organization."Warehouses" (
        "Id" uuid NOT NULL,
        "PlantId" uuid NOT NULL,
        "Type" character varying(50) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_Warehouses" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Warehouses_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE configuration."CalendarExceptions" (
        "Id" uuid NOT NULL,
        "CalendarId" uuid NOT NULL,
        "Date" date NOT NULL,
        "Type" character varying(50) NOT NULL,
        "Reason" character varying(200),
        CONSTRAINT "PK_CalendarExceptions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_CalendarExceptions_Calendars_CalendarId" FOREIGN KEY ("CalendarId") REFERENCES configuration."Calendars" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE organization."ProductionAreas" (
        "Id" uuid NOT NULL,
        "FactoryId" uuid NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_ProductionAreas" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductionAreas_Factories_FactoryId" FOREIGN KEY ("FactoryId") REFERENCES organization."Factories" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE organization."StorageLocations" (
        "Id" uuid NOT NULL,
        "WarehouseId" uuid NOT NULL,
        "ParentLocationId" uuid,
        "Type" character varying(50) NOT NULL,
        "IsBlocked" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_StorageLocations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StorageLocations_StorageLocations_ParentLocationId" FOREIGN KEY ("ParentLocationId") REFERENCES organization."StorageLocations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StorageLocations_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES organization."Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE organization."ProductionLines" (
        "Id" uuid NOT NULL,
        "ProductionAreaId" uuid NOT NULL,
        "Mode" character varying(50) NOT NULL,
        "TaktTimeSeconds" numeric(12,3),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_ProductionLines" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductionLines_ProductionAreas_ProductionAreaId" FOREIGN KEY ("ProductionAreaId") REFERENCES organization."ProductionAreas" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE organization."WorkCenters" (
        "Id" uuid NOT NULL,
        "ProductionLineId" uuid NOT NULL,
        "CapacityPerHour" numeric(12,3),
        "CostCenter" character varying(50),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_WorkCenters" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_WorkCenters_ProductionLines_ProductionLineId" FOREIGN KEY ("ProductionLineId") REFERENCES organization."ProductionLines" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE masterdata."Operations" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "Type" character varying(50) NOT NULL,
        "SetupTimeSeconds" numeric(12,3) NOT NULL,
        "CycleTimeSeconds" numeric(12,3) NOT NULL,
        "DefaultWorkCenterId" uuid,
        "RequiresQualityCheck" boolean NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Operations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Operations_WorkCenters_DefaultWorkCenterId" FOREIGN KEY ("DefaultWorkCenterId") REFERENCES organization."WorkCenters" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE organization."Workstations" (
        "Id" uuid NOT NULL,
        "WorkCenterId" uuid NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_Workstations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Workstations_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES organization."WorkCenters" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE TABLE organization."Machines" (
        "Id" uuid NOT NULL,
        "WorkCenterId" uuid NOT NULL,
        "WorkstationId" uuid,
        "MachineType" character varying(100),
        "Manufacturer" character varying(100),
        "Model" character varying(100),
        "SerialNumber" character varying(100),
        "CommissionedOn" date,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "IsActive" boolean NOT NULL,
        CONSTRAINT "PK_Machines" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Machines_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES organization."WorkCenters" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Machines_Workstations_WorkstationId" FOREIGN KEY ("WorkstationId") REFERENCES organization."Workstations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_AuditEntries_EntityType_EntityId" ON audit."AuditEntries" ("EntityType", "EntityId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_AuditEntries_TenantId_OccurredAtUtc" ON audit."AuditEntries" ("TenantId", "OccurredAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_BusinessUnits_CompanyId_Code" ON organization."BusinessUnits" ("CompanyId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_BusinessUnits_TenantId" ON organization."BusinessUnits" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_CalendarExceptions_CalendarId_Date" ON configuration."CalendarExceptions" ("CalendarId", "Date");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Calendars_PlantId_Code" ON configuration."Calendars" ("PlantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Companies_TenantId" ON organization."Companies" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Companies_TenantId_Code" ON organization."Companies" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Customers_TenantId_Code" ON masterdata."Customers" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Departments_PlantId_Code" ON organization."Departments" ("PlantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Departments_TenantId" ON organization."Departments" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Factories_PlantId_Code" ON organization."Factories" ("PlantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Factories_TenantId" ON organization."Factories" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_LoginAttempts_TenantId_OccurredAtUtc" ON security."LoginAttempts" ("TenantId", "OccurredAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_LoginAttempts_UserId" ON security."LoginAttempts" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Machines_TenantId" ON organization."Machines" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Machines_TenantId_Code" ON organization."Machines" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Machines_WorkCenterId" ON organization."Machines" ("WorkCenterId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Machines_WorkstationId" ON organization."Machines" ("WorkstationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Materials_BaseUomId" ON masterdata."Materials" ("BaseUomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Materials_ProductFamilyId" ON masterdata."Materials" ("ProductFamilyId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Materials_TenantId_Code" ON masterdata."Materials" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Materials_TenantId_Type_Status" ON masterdata."Materials" ("TenantId", "Type", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Operations_DefaultWorkCenterId" ON masterdata."Operations" ("DefaultWorkCenterId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Operations_TenantId_Code" ON masterdata."Operations" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Operators_PlantId" ON masterdata."Operators" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Operators_TenantId_BadgeId" ON masterdata."Operators" ("TenantId", "BadgeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Operators_TenantId_EmployeeNumber" ON masterdata."Operators" ("TenantId", "EmployeeNumber") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Parameters_TenantId_Key_Scope_ScopeId" ON configuration."Parameters" ("TenantId", "Key", "Scope", "ScopeId") NULLS NOT DISTINCT WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Plants_BusinessUnitId" ON organization."Plants" ("BusinessUnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Plants_CompanyId_Code" ON organization."Plants" ("CompanyId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Plants_TenantId" ON organization."Plants" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_ProductFamilies_TenantId_Code" ON masterdata."ProductFamilies" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_ProductionAreas_FactoryId_Code" ON organization."ProductionAreas" ("FactoryId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_ProductionAreas_TenantId" ON organization."ProductionAreas" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_ProductionLines_ProductionAreaId_Code" ON organization."ProductionLines" ("ProductionAreaId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_ProductionLines_TenantId" ON organization."ProductionLines" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_ProductRevisions_ProductId_RevisionCode" ON masterdata."ProductRevisions" ("ProductId", "RevisionCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Products_BaseUomId" ON masterdata."Products" ("BaseUomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Products_MaterialId" ON masterdata."Products" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Products_ProductFamilyId" ON masterdata."Products" ("ProductFamilyId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Products_TenantId_Code" ON masterdata."Products" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_ProductVariants_ProductId_Code" ON masterdata."ProductVariants" ("ProductId", "Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_RoleClaims_RoleId" ON security."RoleClaims" ("RoleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Roles_TenantId_NormalizedName" ON security."Roles" ("TenantId", "NormalizedName");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "RoleNameIndex" ON security."Roles" ("NormalizedName");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Shifts_PlantId_Code" ON configuration."Shifts" ("PlantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_StorageLocations_ParentLocationId" ON organization."StorageLocations" ("ParentLocationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_StorageLocations_TenantId" ON organization."StorageLocations" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_StorageLocations_WarehouseId_Code" ON organization."StorageLocations" ("WarehouseId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Suppliers_TenantId_Code" ON masterdata."Suppliers" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Tenants_Code" ON organization."Tenants" ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Tools_PlantId" ON masterdata."Tools" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Tools_TenantId_Code" ON masterdata."Tools" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_UnitsOfMeasure_TenantId_Code" ON masterdata."UnitsOfMeasure" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_UomConversions_FromUomId_ToUomId" ON masterdata."UomConversions" ("FromUomId", "ToUomId") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_UomConversions_ToUomId" ON masterdata."UomConversions" ("ToUomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_UserClaims_UserId" ON security."UserClaims" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_UserLogins_UserId" ON security."UserLogins" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_UserRoles_RoleId" ON security."UserRoles" ("RoleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "EmailIndex" ON security."Users" ("NormalizedEmail");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Users_TenantId" ON security."Users" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "UserNameIndex" ON security."Users" ("NormalizedUserName");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_UserSessions_RefreshTokenHash" ON security."UserSessions" ("RefreshTokenHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_UserSessions_TenantId_ExpiresAtUtc" ON security."UserSessions" ("TenantId", "ExpiresAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_UserSessions_UserId" ON security."UserSessions" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Warehouses_PlantId_Code" ON organization."Warehouses" ("PlantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Warehouses_TenantId" ON organization."Warehouses" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_WorkCenters_ProductionLineId_Code" ON organization."WorkCenters" ("ProductionLineId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_WorkCenters_TenantId" ON organization."WorkCenters" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE INDEX "IX_Workstations_TenantId" ON organization."Workstations" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_Workstations_WorkCenterId_Code" ON organization."Workstations" ("WorkCenterId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131508_InitialFoundation') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261216131508_InitialFoundation', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'engineering') THEN
            CREATE SCHEMA engineering;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'bom') THEN
            CREATE SCHEMA bom;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'routing') THEN
            CREATE SCHEMA routing;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'processengine') THEN
            CREATE SCHEMA processengine;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'production') THEN
            CREATE SCHEMA production;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'machine') THEN
            CREATE SCHEMA machine;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'automation') THEN
            CREATE SCHEMA automation;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'automotive') THEN
            CREATE SCHEMA automotive;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'pharmaceutical') THEN
            CREATE SCHEMA pharmaceutical;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'electronics') THEN
            CREATE SCHEMA electronics;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'quality') THEN
            CREATE SCHEMA quality;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'maintenance') THEN
            CREATE SCHEMA maintenance;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'warehouse') THEN
            CREATE SCHEMA warehouse;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'material') THEN
            CREATE SCHEMA material;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'workforce') THEN
            CREATE SCHEMA workforce;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'traceability') THEN
            CREATE SCHEMA traceability;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'integration') THEN
            CREATE SCHEMA integration;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'reporting') THEN
            CREATE SCHEMA reporting;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'notification') THEN
            CREATE SCHEMA notification;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216131537_ReserveModuleSchemas') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261216131537_ReserveModuleSchemas', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    ALTER TABLE masterdata."Operations" DROP CONSTRAINT "PK_Operations";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'bom') THEN
            CREATE SCHEMA bom;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'engineering') THEN
            CREATE SCHEMA engineering;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'routing') THEN
            CREATE SCHEMA routing;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    ALTER TABLE masterdata."Operations" ADD CONSTRAINT "PK_Operations1" PRIMARY KEY ("Id");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE bom."Boms" (
        "Id" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "Usage" character varying(50) NOT NULL,
        "PlantId" uuid,
        "ProductVariantId" uuid,
        "Alternative" integer NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "BaseQuantity" numeric(18,6) NOT NULL,
        "BaseUomId" uuid NOT NULL,
        "YieldPercent" numeric(7,3) NOT NULL,
        "IsActive" boolean NOT NULL,
        "DerivedFromBomId" uuid,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Boms" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Boms_Boms_DerivedFromBomId" FOREIGN KEY ("DerivedFromBomId") REFERENCES bom."Boms" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Boms_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Boms_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES masterdata."ProductVariants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Boms_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES masterdata."Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Boms_UnitsOfMeasure_BaseUomId" FOREIGN KEY ("BaseUomId") REFERENCES masterdata."UnitsOfMeasure" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE engineering."ChangeOrders" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Description" character varying(4000),
        "Reason" character varying(50) NOT NULL,
        "Priority" character varying(50) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "RequestedBy" character varying(256) NOT NULL,
        "PlannedEffectiveDate" timestamp with time zone,
        "ImpactAssessment" character varying(4000),
        "Disposition" character varying(50) NOT NULL,
        "SubmittedBy" character varying(256),
        "SubmittedAtUtc" timestamp with time zone,
        "ClosedBy" character varying(256),
        "ClosedAtUtc" timestamp with time zone,
        "ClosingComment" character varying(1000),
        "ImplementedBy" character varying(256),
        "ImplementedAtUtc" timestamp with time zone,
        "EffectiveFrom" timestamp with time zone,
        "NoticeNumber" character varying(50),
        "NoticeText" character varying(4000),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ChangeOrders" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE masterdata."Equipment" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "Class" character varying(50) NOT NULL,
        "PlantId" uuid NOT NULL,
        "ParentEquipmentId" uuid,
        "WorkCenterId" uuid,
        "MachineId" uuid,
        "Manufacturer" character varying(100),
        "Model" character varying(100),
        "SerialNumber" character varying(100),
        "AssetNumber" character varying(50),
        "CommissionedOn" date,
        "Status" character varying(50) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Equipment" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Equipment_Equipment_ParentEquipmentId" FOREIGN KEY ("ParentEquipmentId") REFERENCES masterdata."Equipment" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Equipment_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES organization."Machines" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Equipment_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Equipment_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES organization."WorkCenters" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE routing."Routings" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "ProductId" uuid NOT NULL,
        "Type" character varying(50) NOT NULL,
        "Alternative" integer NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "PlantId" uuid,
        "ProductionLineId" uuid,
        "WorkCenterId" uuid,
        "ProductVariantId" uuid,
        "MinLotSize" numeric(18,6),
        "MaxLotSize" numeric(18,6),
        "IsActive" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Routings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Routings_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Routings_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES masterdata."ProductVariants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Routings_ProductionLines_ProductionLineId" FOREIGN KEY ("ProductionLineId") REFERENCES organization."ProductionLines" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Routings_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES masterdata."Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Routings_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES organization."WorkCenters" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE bom."BomRevisions" (
        "Id" uuid NOT NULL,
        "BomId" uuid NOT NULL,
        "SourceRevisionId" uuid,
        "RevisionCode" character varying(50) NOT NULL,
        "ChangeDescription" character varying(1000),
        "Status" character varying(50) NOT NULL,
        "EffectiveFrom" timestamp with time zone,
        "EffectiveTo" timestamp with time zone,
        "SubmittedBy" character varying(256),
        "SubmittedAtUtc" timestamp with time zone,
        "ApprovedBy" character varying(256),
        "ApprovedAtUtc" timestamp with time zone,
        "ReviewComment" character varying(1000),
        "ChangeOrderId" uuid,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_BomRevisions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_BomRevisions_Boms_BomId" FOREIGN KEY ("BomId") REFERENCES bom."Boms" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_BomRevisions_ChangeOrders_ChangeOrderId" FOREIGN KEY ("ChangeOrderId") REFERENCES engineering."ChangeOrders" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE engineering."ChangeOrderApprovals" (
        "Id" uuid NOT NULL,
        "ChangeOrderId" uuid NOT NULL,
        "Sequence" integer NOT NULL,
        "StepName" character varying(100) NOT NULL,
        "Decision" character varying(50) NOT NULL,
        "DecidedBy" character varying(256),
        "DecidedAtUtc" timestamp with time zone,
        "Comment" character varying(1000),
        CONSTRAINT "PK_ChangeOrderApprovals" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ChangeOrderApprovals_ChangeOrders_ChangeOrderId" FOREIGN KEY ("ChangeOrderId") REFERENCES engineering."ChangeOrders" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE engineering."ChangeOrderItems" (
        "Id" uuid NOT NULL,
        "ChangeOrderId" uuid NOT NULL,
        "ObjectType" character varying(50) NOT NULL,
        "ObjectId" uuid NOT NULL,
        "RevisionId" uuid NOT NULL,
        "Label" character varying(300) NOT NULL,
        "Description" character varying(1000),
        CONSTRAINT "PK_ChangeOrderItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ChangeOrderItems_ChangeOrders_ChangeOrderId" FOREIGN KEY ("ChangeOrderId") REFERENCES engineering."ChangeOrders" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE masterdata."EquipmentProperties" (
        "Id" uuid NOT NULL,
        "EquipmentId" uuid NOT NULL,
        "Name" character varying(100) NOT NULL,
        "Value" character varying(500) NOT NULL,
        "Unit" character varying(20),
        CONSTRAINT "PK_EquipmentProperties" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_EquipmentProperties_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES masterdata."Equipment" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE masterdata."Resources" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "Type" character varying(50) NOT NULL,
        "PlantId" uuid NOT NULL,
        "WorkCenterId" uuid,
        "EquipmentId" uuid,
        "Units" integer NOT NULL,
        "HoursPerDay" numeric(5,2) NOT NULL,
        "EfficiencyPercent" numeric(7,3) NOT NULL,
        "CostRatePerHour" numeric(18,4),
        "CurrencyCode" character varying(3),
        "IsActive" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Resources" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Resources_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES masterdata."Equipment" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Resources_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Resources_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES organization."WorkCenters" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE routing."RoutingRevisions" (
        "Id" uuid NOT NULL,
        "RoutingId" uuid NOT NULL,
        "SourceRevisionId" uuid,
        "RevisionCode" character varying(50) NOT NULL,
        "ChangeDescription" character varying(1000),
        "Status" character varying(50) NOT NULL,
        "EffectiveFrom" timestamp with time zone,
        "EffectiveTo" timestamp with time zone,
        "SubmittedBy" character varying(256),
        "SubmittedAtUtc" timestamp with time zone,
        "ApprovedBy" character varying(256),
        "ApprovedAtUtc" timestamp with time zone,
        "ReviewComment" character varying(1000),
        "ChangeOrderId" uuid,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_RoutingRevisions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RoutingRevisions_ChangeOrders_ChangeOrderId" FOREIGN KEY ("ChangeOrderId") REFERENCES engineering."ChangeOrders" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_RoutingRevisions_Routings_RoutingId" FOREIGN KEY ("RoutingId") REFERENCES routing."Routings" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE bom."BomItems" (
        "Id" uuid NOT NULL,
        "BomRevisionId" uuid NOT NULL,
        "ItemNumber" integer NOT NULL,
        "MaterialId" uuid NOT NULL,
        "Quantity" numeric(18,6) NOT NULL,
        "UomId" uuid NOT NULL,
        "Category" character varying(50) NOT NULL,
        "ScrapPercent" numeric(7,3) NOT NULL,
        "IsFixedQuantity" boolean NOT NULL,
        "OperationNumber" integer,
        "AlternateGroup" character varying(50),
        "AlternatePriority" integer NOT NULL,
        "UsageProbabilityPercent" numeric(7,3) NOT NULL,
        "ReferenceDesignators" character varying(2000),
        "VariantCondition" character varying(500),
        "ValidFrom" timestamp with time zone,
        "ValidTo" timestamp with time zone,
        "IsCritical" boolean NOT NULL,
        "IsBackflushed" boolean NOT NULL,
        "Notes" character varying(1000),
        CONSTRAINT "PK_BomItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_BomItems_BomRevisions_BomRevisionId" FOREIGN KEY ("BomRevisionId") REFERENCES bom."BomRevisions" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_BomItems_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_BomItems_UnitsOfMeasure_UomId" FOREIGN KEY ("UomId") REFERENCES masterdata."UnitsOfMeasure" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE routing."OperationLinks" (
        "Id" uuid NOT NULL,
        "RoutingRevisionId" uuid NOT NULL,
        "PredecessorNumber" integer NOT NULL,
        "SuccessorNumber" integer NOT NULL,
        CONSTRAINT "PK_OperationLinks" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_OperationLinks_RoutingRevisions_RoutingRevisionId" FOREIGN KEY ("RoutingRevisionId") REFERENCES routing."RoutingRevisions" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE routing."Operations" (
        "Id" uuid NOT NULL,
        "RoutingRevisionId" uuid NOT NULL,
        "OperationNumber" integer NOT NULL,
        "OperationDefinitionId" uuid,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(2000),
        "Type" character varying(50) NOT NULL,
        "WorkCenterId" uuid,
        "MachineId" uuid,
        "ResourceId" uuid,
        "SetupTimeSeconds" numeric(12,3) NOT NULL,
        "CycleTimeSeconds" numeric(12,3) NOT NULL,
        "TeardownTimeSeconds" numeric(12,3) NOT NULL,
        "BaseQuantity" numeric(18,6) NOT NULL,
        "TaktTimeSeconds" numeric(12,3),
        "LaborCount" numeric(7,2) NOT NULL,
        "SkillCode" character varying(50),
        "IsReportingPoint" boolean NOT NULL,
        "WorkInstructions" character varying(4000),
        CONSTRAINT "PK_Operations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Operations_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES organization."Machines" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Operations_Operations_OperationDefinitionId" FOREIGN KEY ("OperationDefinitionId") REFERENCES masterdata."Operations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Operations_Resources_ResourceId" FOREIGN KEY ("ResourceId") REFERENCES masterdata."Resources" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Operations_RoutingRevisions_RoutingRevisionId" FOREIGN KEY ("RoutingRevisionId") REFERENCES routing."RoutingRevisions" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Operations_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES organization."WorkCenters" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE bom."BomItemSubstitutes" (
        "Id" uuid NOT NULL,
        "BomItemId" uuid NOT NULL,
        "MaterialId" uuid NOT NULL,
        "QuantityFactor" numeric(18,6) NOT NULL,
        "Priority" integer NOT NULL,
        "Reason" character varying(500),
        "ValidFrom" timestamp with time zone,
        "ValidTo" timestamp with time zone,
        CONSTRAINT "PK_BomItemSubstitutes" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_BomItemSubstitutes_BomItems_BomItemId" FOREIGN KEY ("BomItemId") REFERENCES bom."BomItems" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_BomItemSubstitutes_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE routing."OperationTools" (
        "Id" uuid NOT NULL,
        "RoutingOperationId" uuid NOT NULL,
        "ToolId" uuid,
        "ToolType" character varying(100),
        "Quantity" numeric(18,6) NOT NULL,
        "Notes" character varying(500),
        CONSTRAINT "PK_OperationTools" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_OperationTools_Operations_RoutingOperationId" FOREIGN KEY ("RoutingOperationId") REFERENCES routing."Operations" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_OperationTools_Tools_ToolId" FOREIGN KEY ("ToolId") REFERENCES masterdata."Tools" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE TABLE routing."QualityCheckpoints" (
        "Id" uuid NOT NULL,
        "RoutingOperationId" uuid NOT NULL,
        "Sequence" integer NOT NULL,
        "Characteristic" character varying(200) NOT NULL,
        "Type" character varying(50) NOT NULL,
        "NominalValue" numeric(18,6),
        "LowerLimit" numeric(18,6),
        "UpperLimit" numeric(18,6),
        "UomId" uuid,
        "SamplingRule" character varying(200),
        "IsMandatory" boolean NOT NULL,
        "BlocksCompletion" boolean NOT NULL,
        "Instructions" character varying(1000),
        CONSTRAINT "PK_QualityCheckpoints" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_QualityCheckpoints_Operations_RoutingOperationId" FOREIGN KEY ("RoutingOperationId") REFERENCES routing."Operations" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_QualityCheckpoints_UnitsOfMeasure_UomId" FOREIGN KEY ("UomId") REFERENCES masterdata."UnitsOfMeasure" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_BomItems_BomRevisionId_ItemNumber" ON bom."BomItems" ("BomRevisionId", "ItemNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_BomItems_MaterialId" ON bom."BomItems" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_BomItems_UomId" ON bom."BomItems" ("UomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_BomItemSubstitutes_BomItemId_MaterialId" ON bom."BomItemSubstitutes" ("BomItemId", "MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_BomItemSubstitutes_MaterialId" ON bom."BomItemSubstitutes" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_BomRevisions_BomId_RevisionCode" ON bom."BomRevisions" ("BomId", "RevisionCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_BomRevisions_BomId_Status" ON bom."BomRevisions" ("BomId", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_BomRevisions_ChangeOrderId" ON bom."BomRevisions" ("ChangeOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Boms_BaseUomId" ON bom."Boms" ("BaseUomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Boms_DerivedFromBomId" ON bom."Boms" ("DerivedFromBomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Boms_PlantId" ON bom."Boms" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Boms_ProductId" ON bom."Boms" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Boms_ProductVariantId" ON bom."Boms" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_Boms_TenantId_ProductId_Usage_PlantId_ProductVariantId_Alte~" ON bom."Boms" ("TenantId", "ProductId", "Usage", "PlantId", "ProductVariantId", "Alternative") NULLS NOT DISTINCT WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_ChangeOrderApprovals_ChangeOrderId_Sequence" ON engineering."ChangeOrderApprovals" ("ChangeOrderId", "Sequence");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_ChangeOrderItems_ChangeOrderId_RevisionId" ON engineering."ChangeOrderItems" ("ChangeOrderId", "RevisionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_ChangeOrderItems_RevisionId" ON engineering."ChangeOrderItems" ("RevisionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_ChangeOrders_TenantId_NoticeNumber" ON engineering."ChangeOrders" ("TenantId", "NoticeNumber") WHERE "IsDeleted" = false AND "NoticeNumber" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_ChangeOrders_TenantId_Number" ON engineering."ChangeOrders" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_ChangeOrders_TenantId_Status" ON engineering."ChangeOrders" ("TenantId", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Equipment_MachineId" ON masterdata."Equipment" ("MachineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Equipment_ParentEquipmentId" ON masterdata."Equipment" ("ParentEquipmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Equipment_PlantId" ON masterdata."Equipment" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_Equipment_TenantId_Code" ON masterdata."Equipment" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Equipment_WorkCenterId" ON masterdata."Equipment" ("WorkCenterId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_EquipmentProperties_EquipmentId_Name" ON masterdata."EquipmentProperties" ("EquipmentId", "Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_OperationLinks_RoutingRevisionId_PredecessorNumber_Successo~" ON routing."OperationLinks" ("RoutingRevisionId", "PredecessorNumber", "SuccessorNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Operations_MachineId" ON routing."Operations" ("MachineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Operations_OperationDefinitionId" ON routing."Operations" ("OperationDefinitionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Operations_ResourceId" ON routing."Operations" ("ResourceId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_Operations_RoutingRevisionId_OperationNumber" ON routing."Operations" ("RoutingRevisionId", "OperationNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Operations_WorkCenterId" ON routing."Operations" ("WorkCenterId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_OperationTools_RoutingOperationId" ON routing."OperationTools" ("RoutingOperationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_OperationTools_ToolId" ON routing."OperationTools" ("ToolId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_QualityCheckpoints_RoutingOperationId_Sequence" ON routing."QualityCheckpoints" ("RoutingOperationId", "Sequence");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_QualityCheckpoints_UomId" ON routing."QualityCheckpoints" ("UomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Resources_EquipmentId" ON masterdata."Resources" ("EquipmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Resources_PlantId" ON masterdata."Resources" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_Resources_TenantId_Code" ON masterdata."Resources" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Resources_WorkCenterId" ON masterdata."Resources" ("WorkCenterId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_RoutingRevisions_ChangeOrderId" ON routing."RoutingRevisions" ("ChangeOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_RoutingRevisions_RoutingId_RevisionCode" ON routing."RoutingRevisions" ("RoutingId", "RevisionCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Routings_PlantId" ON routing."Routings" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Routings_ProductId" ON routing."Routings" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Routings_ProductionLineId" ON routing."Routings" ("ProductionLineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Routings_ProductVariantId" ON routing."Routings" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE UNIQUE INDEX "IX_Routings_TenantId_Code" ON routing."Routings" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Routings_TenantId_ProductId_Type" ON routing."Routings" ("TenantId", "ProductId", "Type");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    CREATE INDEX "IX_Routings_WorkCenterId" ON routing."Routings" ("WorkCenterId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216140808_ProductEngineering') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261216140808_ProductEngineering', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'production') THEN
            CREATE SCHEMA production;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE TABLE production."ProductionOrders" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "Type" character varying(50) NOT NULL,
        "Mode" character varying(50) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "ProductId" uuid NOT NULL,
        "ProductVariantId" uuid,
        "PlantId" uuid NOT NULL,
        "ProductionLineId" uuid,
        "BomId" uuid,
        "BomRevisionId" uuid,
        "RoutingId" uuid NOT NULL,
        "RoutingRevisionId" uuid NOT NULL,
        "Quantity" numeric(18,6) NOT NULL,
        "UomId" uuid NOT NULL,
        "Priority" integer NOT NULL,
        "PlannedStart" timestamp with time zone,
        "DueDate" timestamp with time zone,
        "ScheduledStart" timestamp with time zone,
        "ScheduledEnd" timestamp with time zone,
        "ActualStart" timestamp with time zone,
        "ActualEnd" timestamp with time zone,
        "BatchNumber" character varying(50),
        "CustomerId" uuid,
        "ExternalReference" character varying(100),
        "OverDeliveryTolerancePercent" numeric(7,3) NOT NULL,
        "Notes" character varying(2000),
        "ParentOrderId" uuid,
        "MergedIntoOrderId" uuid,
        "ReworkOfOrderId" uuid,
        "GoodQuantity" numeric(18,6) NOT NULL,
        "ScrapQuantity" numeric(18,6) NOT NULL,
        "ReworkQuantity" numeric(18,6) NOT NULL,
        "ReworkOrderedQuantity" numeric(18,6) NOT NULL,
        "StatusReason" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ProductionOrders" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductionOrders_BomRevisions_BomRevisionId" FOREIGN KEY ("BomRevisionId") REFERENCES bom."BomRevisions" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_Boms_BomId" FOREIGN KEY ("BomId") REFERENCES bom."Boms" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES masterdata."Customers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES masterdata."ProductVariants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_ProductionLines_ProductionLineId" FOREIGN KEY ("ProductionLineId") REFERENCES organization."ProductionLines" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_ProductionOrders_MergedIntoOrderId" FOREIGN KEY ("MergedIntoOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_ProductionOrders_ParentOrderId" FOREIGN KEY ("ParentOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_ProductionOrders_ReworkOfOrderId" FOREIGN KEY ("ReworkOfOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES masterdata."Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_RoutingRevisions_RoutingRevisionId" FOREIGN KEY ("RoutingRevisionId") REFERENCES routing."RoutingRevisions" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_Routings_RoutingId" FOREIGN KEY ("RoutingId") REFERENCES routing."Routings" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_UnitsOfMeasure_UomId" FOREIGN KEY ("UomId") REFERENCES masterdata."UnitsOfMeasure" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE TABLE production."OrderComponents" (
        "Id" uuid NOT NULL,
        "ProductionOrderId" uuid NOT NULL,
        "BomItemId" uuid,
        "ItemNumber" integer NOT NULL,
        "MaterialId" uuid NOT NULL,
        "UomId" uuid NOT NULL,
        "Category" character varying(50) NOT NULL,
        "RequiredQuantity" numeric(18,6) NOT NULL,
        "QuantityPerUnit" numeric(24,10) NOT NULL,
        "IsFixedQuantity" boolean NOT NULL,
        "ConsumedQuantity" numeric(18,6) NOT NULL,
        "OperationNumber" integer NOT NULL,
        "IsBackflushed" boolean NOT NULL,
        "IsCritical" boolean NOT NULL,
        "LastConsumedAtUtc" timestamp with time zone,
        CONSTRAINT "PK_OrderComponents" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_OrderComponents_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_OrderComponents_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_OrderComponents_UnitsOfMeasure_UomId" FOREIGN KEY ("UomId") REFERENCES masterdata."UnitsOfMeasure" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE TABLE production."OrderEvents" (
        "Id" uuid NOT NULL,
        "ProductionOrderId" uuid NOT NULL,
        "Kind" character varying(50) NOT NULL,
        "OccurredAtUtc" timestamp with time zone NOT NULL,
        "Actor" character varying(256) NOT NULL,
        "Message" character varying(1000) NOT NULL,
        "OperationNumber" integer,
        CONSTRAINT "PK_OrderEvents" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_OrderEvents_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE TABLE production."OrderOperations" (
        "Id" uuid NOT NULL,
        "ProductionOrderId" uuid NOT NULL,
        "RoutingOperationId" uuid,
        "OperationNumber" integer NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(2000),
        "Type" character varying(50) NOT NULL,
        "WorkCenterId" uuid,
        "MachineId" uuid,
        "ResourceId" uuid,
        "SetupTimeSeconds" numeric(18,6) NOT NULL,
        "CycleTimeSeconds" numeric(18,6) NOT NULL,
        "TeardownTimeSeconds" numeric(18,6) NOT NULL,
        "BaseQuantity" numeric(18,6) NOT NULL,
        "LaborCount" numeric(9,3) NOT NULL,
        "SkillCode" character varying(50),
        "IsReportingPoint" boolean NOT NULL,
        "WorkInstructions" character varying(4000),
        "PredecessorNumbers" character varying(500) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "GoodQuantity" numeric(18,6) NOT NULL,
        "ScrapQuantity" numeric(18,6) NOT NULL,
        "ReworkQuantity" numeric(18,6) NOT NULL,
        "ScheduledStart" timestamp with time zone,
        "ScheduledEnd" timestamp with time zone,
        "ActualStart" timestamp with time zone,
        "ActualEnd" timestamp with time zone,
        "AssignedMachineId" uuid,
        "AssignedOperatorId" uuid,
        "DispatchSequence" integer,
        "DispatchedAtUtc" timestamp with time zone,
        CONSTRAINT "PK_OrderOperations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_OrderOperations_Machines_AssignedMachineId" FOREIGN KEY ("AssignedMachineId") REFERENCES organization."Machines" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_OrderOperations_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES organization."Machines" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_OrderOperations_Operators_AssignedOperatorId" FOREIGN KEY ("AssignedOperatorId") REFERENCES masterdata."Operators" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_OrderOperations_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_OrderOperations_Resources_ResourceId" FOREIGN KEY ("ResourceId") REFERENCES masterdata."Resources" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_OrderOperations_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES organization."WorkCenters" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE TABLE production."Confirmations" (
        "Id" uuid NOT NULL,
        "ProductionOrderId" uuid NOT NULL,
        "OperationId" uuid NOT NULL,
        "OperationNumber" integer NOT NULL,
        "WorkCenterId" uuid,
        "GoodQuantity" numeric(18,6) NOT NULL,
        "ScrapQuantity" numeric(18,6) NOT NULL,
        "ReworkQuantity" numeric(18,6) NOT NULL,
        "ScrapReason" character varying(200),
        "OperatorId" uuid,
        "MachineId" uuid,
        "LaborMinutes" numeric(12,3),
        "IsFinal" boolean NOT NULL,
        "Comment" character varying(1000),
        "ConfirmedBy" character varying(256) NOT NULL,
        "ConfirmedAtUtc" timestamp with time zone NOT NULL,
        "ReversalOfId" uuid,
        "IsReversed" boolean NOT NULL,
        CONSTRAINT "PK_Confirmations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Confirmations_Confirmations_ReversalOfId" FOREIGN KEY ("ReversalOfId") REFERENCES production."Confirmations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Confirmations_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES organization."Machines" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Confirmations_Operators_OperatorId" FOREIGN KEY ("OperatorId") REFERENCES masterdata."Operators" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Confirmations_OrderOperations_OperationId" FOREIGN KEY ("OperationId") REFERENCES production."OrderOperations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Confirmations_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Confirmations_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES organization."WorkCenters" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_Confirmations_ConfirmedAtUtc_WorkCenterId" ON production."Confirmations" ("ConfirmedAtUtc", "WorkCenterId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_Confirmations_MachineId" ON production."Confirmations" ("MachineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_Confirmations_OperationId" ON production."Confirmations" ("OperationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_Confirmations_OperatorId" ON production."Confirmations" ("OperatorId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_Confirmations_ProductionOrderId" ON production."Confirmations" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_Confirmations_ReversalOfId" ON production."Confirmations" ("ReversalOfId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_Confirmations_WorkCenterId" ON production."Confirmations" ("WorkCenterId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_OrderComponents_MaterialId" ON production."OrderComponents" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_OrderComponents_ProductionOrderId" ON production."OrderComponents" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_OrderComponents_UomId" ON production."OrderComponents" ("UomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_OrderEvents_OccurredAtUtc" ON production."OrderEvents" ("OccurredAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_OrderEvents_ProductionOrderId_OccurredAtUtc" ON production."OrderEvents" ("ProductionOrderId", "OccurredAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_OrderOperations_AssignedMachineId" ON production."OrderOperations" ("AssignedMachineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_OrderOperations_AssignedOperatorId" ON production."OrderOperations" ("AssignedOperatorId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_OrderOperations_MachineId" ON production."OrderOperations" ("MachineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE UNIQUE INDEX "IX_OrderOperations_ProductionOrderId_OperationNumber" ON production."OrderOperations" ("ProductionOrderId", "OperationNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_OrderOperations_ResourceId" ON production."OrderOperations" ("ResourceId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_OrderOperations_WorkCenterId_Status" ON production."OrderOperations" ("WorkCenterId", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_BomId" ON production."ProductionOrders" ("BomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_BomRevisionId" ON production."ProductionOrders" ("BomRevisionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_CustomerId" ON production."ProductionOrders" ("CustomerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_MergedIntoOrderId" ON production."ProductionOrders" ("MergedIntoOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_ParentOrderId" ON production."ProductionOrders" ("ParentOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_PlantId" ON production."ProductionOrders" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_ProductId" ON production."ProductionOrders" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_ProductionLineId" ON production."ProductionOrders" ("ProductionLineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_ProductVariantId" ON production."ProductionOrders" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_ReworkOfOrderId" ON production."ProductionOrders" ("ReworkOfOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_RoutingId" ON production."ProductionOrders" ("RoutingId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_RoutingRevisionId" ON production."ProductionOrders" ("RoutingRevisionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_TenantId_DueDate" ON production."ProductionOrders" ("TenantId", "DueDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE UNIQUE INDEX "IX_ProductionOrders_TenantId_Number" ON production."ProductionOrders" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_TenantId_ProductId" ON production."ProductionOrders" ("TenantId", "ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_TenantId_Status_PlantId" ON production."ProductionOrders" ("TenantId", "Status", "PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    CREATE INDEX "IX_ProductionOrders_UomId" ON production."ProductionOrders" ("UomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261216174728_ProductionExecution') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261216174728_ProductionExecution', '10.0.16');
    END IF;
END $EF$;
COMMIT;

