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

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'machine') THEN
            CREATE SCHEMA machine;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'automation') THEN
            CREATE SCHEMA automation;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'notification') THEN
            CREATE SCHEMA notification;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE automation."AndonCalls" (
        "Id" uuid NOT NULL,
        "Number" character varying(30) NOT NULL,
        "PlantId" uuid NOT NULL,
        "ProductionLineId" uuid,
        "WorkCenterId" uuid,
        "MachineId" uuid,
        "Category" character varying(50) NOT NULL,
        "Source" character varying(50) NOT NULL,
        "MachineAlarmId" uuid,
        "Message" character varying(500) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "RaisedBy" character varying(256) NOT NULL,
        "RaisedAtUtc" timestamp with time zone NOT NULL,
        "EscalationLevel" integer NOT NULL,
        "LastEscalatedAtUtc" timestamp with time zone,
        "AcknowledgedBy" character varying(256),
        "AcknowledgedAtUtc" timestamp with time zone,
        "ResolvedBy" character varying(256),
        "ResolvedAtUtc" timestamp with time zone,
        "Resolution" character varying(1000),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_AndonCalls" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_AndonCalls_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES organization."Machines" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_AndonCalls_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_AndonCalls_ProductionLines_ProductionLineId" FOREIGN KEY ("ProductionLineId") REFERENCES organization."ProductionLines" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_AndonCalls_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES organization."WorkCenters" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE automation."AndonEscalationRules" (
        "Id" uuid NOT NULL,
        "PlantId" uuid,
        "Category" character varying(50) NOT NULL,
        "Level" integer NOT NULL,
        "AfterMinutes" integer NOT NULL,
        "RoleName" character varying(256) NOT NULL,
        "NotifyByEmail" boolean NOT NULL,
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
        CONSTRAINT "PK_AndonEscalationRules" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_AndonEscalationRules_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."EdgeGateways" (
        "Id" uuid NOT NULL,
        "PlantId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "IsEnabled" boolean NOT NULL,
        "KeyHash" character varying(128),
        "KeyIssuedAtUtc" timestamp with time zone,
        "ConfigurationVersion" integer NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_EdgeGateways" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_EdgeGateways_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."Events" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "MachineId" uuid NOT NULL,
        "ConnectionId" uuid,
        "Kind" character varying(50) NOT NULL,
        "Message" character varying(1000) NOT NULL,
        "OccurredAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_Events" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."GatewayBatches" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "EdgeGatewayId" uuid NOT NULL,
        "BatchId" uuid NOT NULL,
        "SampleCount" integer NOT NULL,
        "ReceivedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_GatewayBatches" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."MachineStatus" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "State" character varying(50) NOT NULL,
        "StateSinceUtc" timestamp with time zone,
        "IsConnected" boolean NOT NULL,
        "IsRunning" boolean,
        "HasFault" boolean,
        "IsInSetup" boolean,
        "LastCycleTimeSeconds" numeric(18,4),
        "LastCycleAtUtc" timestamp with time zone,
        CONSTRAINT "PK_MachineStatus" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_MachineStatus_Machines_Id" FOREIGN KEY ("Id") REFERENCES organization."Machines" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE notification."Notifications" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Message" character varying(2000) NOT NULL,
        "Severity" character varying(50) NOT NULL,
        "Link" character varying(500),
        "SourceType" character varying(50) NOT NULL,
        "SourceId" uuid,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "ReadAtUtc" timestamp with time zone,
        "EmailRequested" boolean NOT NULL,
        "EmailAttempts" integer NOT NULL,
        "EmailSentAtUtc" timestamp with time zone,
        "EmailError" character varying(500),
        CONSTRAINT "PK_Notifications" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."StateHistory" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "MachineId" uuid NOT NULL,
        "State" character varying(50) NOT NULL,
        "StartUtc" timestamp with time zone NOT NULL,
        "EndUtc" timestamp with time zone,
        CONSTRAINT "PK_StateHistory" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StateHistory_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES organization."Machines" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."TagHistory" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "TagId" uuid NOT NULL,
        "MachineId" uuid NOT NULL,
        "Value" character varying(1000) NOT NULL,
        "NumericValue" numeric(28,8),
        "Quality" character varying(50) NOT NULL,
        "TimestampUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_TagHistory" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."Connections" (
        "Id" uuid NOT NULL,
        "MachineId" uuid NOT NULL,
        "EdgeGatewayId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Protocol" character varying(50) NOT NULL,
        "Endpoint" character varying(300) NOT NULL,
        "Port" integer,
        "OptionsJson" character varying(4000),
        "PollingIntervalMilliseconds" integer NOT NULL,
        "TimeoutMilliseconds" integer NOT NULL,
        "ReconnectMinimumSeconds" integer NOT NULL,
        "ReconnectMaximumSeconds" integer NOT NULL,
        "AutoReportProduction" boolean NOT NULL,
        "IsEnabled" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Connections" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Connections_EdgeGateways_EdgeGatewayId" FOREIGN KEY ("EdgeGatewayId") REFERENCES machine."EdgeGateways" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Connections_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES organization."Machines" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."GatewayStatus" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "LastSeenAtUtc" timestamp with time zone,
        "AgentVersion" character varying(50),
        "HostName" character varying(200),
        "ReportedConfigurationVersion" integer NOT NULL,
        "BufferedSampleCount" bigint NOT NULL,
        "DroppedSampleCount" bigint NOT NULL,
        "OldestBufferedSampleUtc" timestamp with time zone,
        CONSTRAINT "PK_GatewayStatus" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_GatewayStatus_EdgeGateways_Id" FOREIGN KEY ("Id") REFERENCES machine."EdgeGateways" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."ConnectionStatus" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "MachineId" uuid NOT NULL,
        "State" character varying(50) NOT NULL,
        "StateSinceUtc" timestamp with time zone,
        "LastConnectedAtUtc" timestamp with time zone,
        "LastDataAtUtc" timestamp with time zone,
        "LastError" character varying(1000),
        "ReconnectCount" integer NOT NULL,
        CONSTRAINT "PK_ConnectionStatus" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ConnectionStatus_Connections_Id" FOREIGN KEY ("Id") REFERENCES machine."Connections" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."Tags" (
        "Id" uuid NOT NULL,
        "ConnectionId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Address" character varying(300) NOT NULL,
        "DataType" character varying(50) NOT NULL,
        "Access" character varying(50) NOT NULL,
        "Role" character varying(50) NOT NULL,
        "ScaleFactor" numeric(18,6) NOT NULL,
        "Offset" numeric(18,6) NOT NULL,
        "Deadband" numeric(18,6) NOT NULL,
        "EngineeringUnit" character varying(20),
        "IsHistorized" boolean NOT NULL,
        "IsEnabled" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_Tags" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Tags_Connections_ConnectionId" FOREIGN KEY ("ConnectionId") REFERENCES machine."Connections" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."AlarmRules" (
        "Id" uuid NOT NULL,
        "ConnectionId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "TagId" uuid NOT NULL,
        "Condition" character varying(50) NOT NULL,
        "Threshold" character varying(100) NOT NULL,
        "Severity" character varying(50) NOT NULL,
        "Message" character varying(500) NOT NULL,
        "RaiseAndon" boolean NOT NULL,
        "AndonCategory" character varying(50) NOT NULL,
        "IsEnabled" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_AlarmRules" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_AlarmRules_Connections_ConnectionId" FOREIGN KEY ("ConnectionId") REFERENCES machine."Connections" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_AlarmRules_Tags_TagId" FOREIGN KEY ("TagId") REFERENCES machine."Tags" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."Handshakes" (
        "Id" uuid NOT NULL,
        "ConnectionId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "TriggerTagId" uuid NOT NULL,
        "TriggerValue" character varying(100) NOT NULL,
        "Action" character varying(50) NOT NULL,
        "AcknowledgeTagId" uuid NOT NULL,
        "SuccessValue" character varying(100) NOT NULL,
        "FailureValue" character varying(100) NOT NULL,
        "IsEnabled" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_Handshakes" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Handshakes_Connections_ConnectionId" FOREIGN KEY ("ConnectionId") REFERENCES machine."Connections" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Handshakes_Tags_AcknowledgeTagId" FOREIGN KEY ("AcknowledgeTagId") REFERENCES machine."Tags" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Handshakes_Tags_TriggerTagId" FOREIGN KEY ("TriggerTagId") REFERENCES machine."Tags" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."TagValues" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ConnectionId" uuid NOT NULL,
        "MachineId" uuid NOT NULL,
        "Value" character varying(1000),
        "NumericValue" numeric(28,8),
        "Quality" character varying(50) NOT NULL,
        "SourceTimestampUtc" timestamp with time zone,
        "ReceivedAtUtc" timestamp with time zone,
        CONSTRAINT "PK_TagValues" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_TagValues_Tags_Id" FOREIGN KEY ("Id") REFERENCES machine."Tags" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."WriteCommands" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "EdgeGatewayId" uuid NOT NULL,
        "ConnectionId" uuid NOT NULL,
        "MachineId" uuid NOT NULL,
        "TagId" uuid NOT NULL,
        "Value" character varying(1000) NOT NULL,
        "Reason" character varying(500) NOT NULL,
        "RequestedBy" character varying(256) NOT NULL,
        "RequestedAtUtc" timestamp with time zone NOT NULL,
        "ExpiresAtUtc" timestamp with time zone NOT NULL,
        "Status" character varying(50) NOT NULL,
        "SentAtUtc" timestamp with time zone,
        "CompletedAtUtc" timestamp with time zone,
        "Error" character varying(1000),
        CONSTRAINT "PK_WriteCommands" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_WriteCommands_Tags_TagId" FOREIGN KEY ("TagId") REFERENCES machine."Tags" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE TABLE machine."Alarms" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "AlarmRuleId" uuid NOT NULL,
        "ConnectionId" uuid NOT NULL,
        "MachineId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Message" character varying(500) NOT NULL,
        "Severity" character varying(50) NOT NULL,
        "TriggerValue" character varying(100) NOT NULL,
        "RaisedAtUtc" timestamp with time zone NOT NULL,
        "ClearedAtUtc" timestamp with time zone,
        "AcknowledgedAtUtc" timestamp with time zone,
        "AcknowledgedBy" character varying(256),
        "AndonCallId" uuid,
        CONSTRAINT "PK_Alarms" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Alarms_AlarmRules_AlarmRuleId" FOREIGN KEY ("AlarmRuleId") REFERENCES machine."AlarmRules" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Alarms_Machines_MachineId" FOREIGN KEY ("MachineId") REFERENCES organization."Machines" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE UNIQUE INDEX "IX_AlarmRules_ConnectionId_Code" ON machine."AlarmRules" ("ConnectionId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_AlarmRules_TagId" ON machine."AlarmRules" ("TagId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_Alarms_AlarmRuleId_ClearedAtUtc" ON machine."Alarms" ("AlarmRuleId", "ClearedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_Alarms_MachineId_RaisedAtUtc" ON machine."Alarms" ("MachineId", "RaisedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_AndonCalls_MachineId" ON automation."AndonCalls" ("MachineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_AndonCalls_PlantId_RaisedAtUtc" ON automation."AndonCalls" ("PlantId", "RaisedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_AndonCalls_ProductionLineId" ON automation."AndonCalls" ("ProductionLineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE UNIQUE INDEX "IX_AndonCalls_TenantId_Number" ON automation."AndonCalls" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_AndonCalls_TenantId_Status" ON automation."AndonCalls" ("TenantId", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_AndonCalls_WorkCenterId" ON automation."AndonCalls" ("WorkCenterId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_AndonEscalationRules_PlantId" ON automation."AndonEscalationRules" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_AndonEscalationRules_TenantId_Category_Level" ON automation."AndonEscalationRules" ("TenantId", "Category", "Level");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_Connections_EdgeGatewayId" ON machine."Connections" ("EdgeGatewayId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_Connections_MachineId" ON machine."Connections" ("MachineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE UNIQUE INDEX "IX_Connections_TenantId_Code" ON machine."Connections" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_ConnectionStatus_MachineId" ON machine."ConnectionStatus" ("MachineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_EdgeGateways_PlantId" ON machine."EdgeGateways" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE UNIQUE INDEX "IX_EdgeGateways_TenantId_Code" ON machine."EdgeGateways" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_Events_MachineId_OccurredAtUtc" ON machine."Events" ("MachineId", "OccurredAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_Events_TenantId_OccurredAtUtc" ON machine."Events" ("TenantId", "OccurredAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE UNIQUE INDEX "IX_GatewayBatches_EdgeGatewayId_BatchId" ON machine."GatewayBatches" ("EdgeGatewayId", "BatchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_GatewayBatches_ReceivedAtUtc" ON machine."GatewayBatches" ("ReceivedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_Handshakes_AcknowledgeTagId" ON machine."Handshakes" ("AcknowledgeTagId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE UNIQUE INDEX "IX_Handshakes_ConnectionId_Code" ON machine."Handshakes" ("ConnectionId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_Handshakes_TriggerTagId" ON machine."Handshakes" ("TriggerTagId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_Notifications_EmailRequested_EmailSentAtUtc" ON notification."Notifications" ("EmailRequested", "EmailSentAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_Notifications_UserId_ReadAtUtc_CreatedAtUtc" ON notification."Notifications" ("UserId", "ReadAtUtc", "CreatedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_StateHistory_MachineId_StartUtc" ON machine."StateHistory" ("MachineId", "StartUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_TagHistory_TagId_TimestampUtc" ON machine."TagHistory" ("TagId", "TimestampUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_TagHistory_TenantId_TimestampUtc" ON machine."TagHistory" ("TenantId", "TimestampUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE UNIQUE INDEX "IX_Tags_ConnectionId_Code" ON machine."Tags" ("ConnectionId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_TagValues_ConnectionId" ON machine."TagValues" ("ConnectionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_TagValues_MachineId" ON machine."TagValues" ("MachineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_WriteCommands_EdgeGatewayId_Status" ON machine."WriteCommands" ("EdgeGatewayId", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_WriteCommands_MachineId_RequestedAtUtc" ON machine."WriteCommands" ("MachineId", "RequestedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    CREATE INDEX "IX_WriteCommands_TagId" ON machine."WriteCommands" ("TagId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261217143907_MachineIntegration') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261217143907_MachineIntegration', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'traceability') THEN
            CREATE SCHEMA traceability;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'material') THEN
            CREATE SCHEMA material;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'warehouse') THEN
            CREATE SCHEMA warehouse;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE TABLE material."Lots" (
        "Id" uuid NOT NULL,
        "LotNumber" character varying(50) NOT NULL,
        "MaterialId" uuid NOT NULL,
        "Origin" character varying(50) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "StatusReason" character varying(500),
        "StatusChangedAtUtc" timestamp with time zone NOT NULL,
        "StatusChangedBy" character varying(256) NOT NULL,
        "CreatedFirstAtUtc" timestamp with time zone NOT NULL,
        "ManufacturedOn" date,
        "ExpiresOn" date,
        "SupplierId" uuid,
        "SupplierLotNumber" character varying(100),
        "ReceiptReference" character varying(100),
        "ProductionOrderId" uuid,
        "ReceivedQuantity" numeric(18,6) NOT NULL,
        "Notes" character varying(1000),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Lots" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Lots_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Lots_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Lots_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES masterdata."Suppliers" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE TABLE warehouse."Movements" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Type" character varying(50) NOT NULL,
        "PlantId" uuid NOT NULL,
        "MaterialId" uuid NOT NULL,
        "LotId" uuid,
        "SerialUnitId" uuid,
        "FromLocationId" uuid,
        "ToLocationId" uuid,
        "Quantity" numeric(18,6) NOT NULL,
        "UomId" uuid NOT NULL,
        "ProductionOrderId" uuid,
        "OrderComponentId" uuid,
        "OperationNumber" integer,
        "Reason" character varying(500),
        "Reference" character varying(100),
        "PostedAtUtc" timestamp with time zone NOT NULL,
        "PostedBy" character varying(256) NOT NULL,
        CONSTRAINT "PK_Movements" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE TABLE material."SerialNumbers" (
        "Id" uuid NOT NULL,
        "SerialNumber" character varying(50) NOT NULL,
        "MaterialId" uuid NOT NULL,
        "LotId" uuid,
        "Status" character varying(50) NOT NULL,
        "StorageLocationId" uuid,
        "ProducedByOrderId" uuid,
        "ConsumedByOrderId" uuid,
        "StatusReason" character varying(500),
        "LastMovedAtUtc" timestamp with time zone NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_SerialNumbers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SerialNumbers_Lots_LotId" FOREIGN KEY ("LotId") REFERENCES material."Lots" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SerialNumbers_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SerialNumbers_ProductionOrders_ConsumedByOrderId" FOREIGN KEY ("ConsumedByOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SerialNumbers_ProductionOrders_ProducedByOrderId" FOREIGN KEY ("ProducedByOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SerialNumbers_StorageLocations_StorageLocationId" FOREIGN KEY ("StorageLocationId") REFERENCES organization."StorageLocations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE TABLE warehouse."StockBalances" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Version" uuid NOT NULL,
        "MaterialId" uuid NOT NULL,
        "LotId" uuid,
        "StorageLocationId" uuid NOT NULL,
        "WarehouseId" uuid NOT NULL,
        "PlantId" uuid NOT NULL,
        "Quantity" numeric(18,6) NOT NULL,
        "LastMovementAtUtc" timestamp with time zone,
        CONSTRAINT "PK_StockBalances" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockBalances_Lots_LotId" FOREIGN KEY ("LotId") REFERENCES material."Lots" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockBalances_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockBalances_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockBalances_StorageLocations_StorageLocationId" FOREIGN KEY ("StorageLocationId") REFERENCES organization."StorageLocations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockBalances_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES organization."Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE TABLE traceability."GenealogyLinks" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ProductionOrderId" uuid NOT NULL,
        "OrderComponentId" uuid NOT NULL,
        "MaterialId" uuid NOT NULL,
        "LotId" uuid,
        "SerialUnitId" uuid,
        "Quantity" numeric(18,6) NOT NULL,
        "UomId" uuid NOT NULL,
        "FirstLinkedAtUtc" timestamp with time zone NOT NULL,
        "LastLinkedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_GenealogyLinks" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_GenealogyLinks_Lots_LotId" FOREIGN KEY ("LotId") REFERENCES material."Lots" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_GenealogyLinks_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_GenealogyLinks_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_GenealogyLinks_SerialNumbers_SerialUnitId" FOREIGN KEY ("SerialUnitId") REFERENCES material."SerialNumbers" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_GenealogyLinks_LotId" ON traceability."GenealogyLinks" ("LotId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_GenealogyLinks_MaterialId" ON traceability."GenealogyLinks" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_GenealogyLinks_ProductionOrderId" ON traceability."GenealogyLinks" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_GenealogyLinks_SerialUnitId" ON traceability."GenealogyLinks" ("SerialUnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_GenealogyLinks_TenantId_MaterialId" ON traceability."GenealogyLinks" ("TenantId", "MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE UNIQUE INDEX "IX_GenealogyLinks_TenantId_ProductionOrderId_OrderComponentId_~" ON traceability."GenealogyLinks" ("TenantId", "ProductionOrderId", "OrderComponentId", "LotId", "SerialUnitId") NULLS NOT DISTINCT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_Lots_MaterialId" ON material."Lots" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_Lots_ProductionOrderId" ON material."Lots" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_Lots_SupplierId" ON material."Lots" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_Lots_TenantId_LotNumber" ON material."Lots" ("TenantId", "LotNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE UNIQUE INDEX "IX_Lots_TenantId_MaterialId_LotNumber" ON material."Lots" ("TenantId", "MaterialId", "LotNumber") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_Lots_TenantId_Status_ExpiresOn" ON material."Lots" ("TenantId", "Status", "ExpiresOn");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_Movements_LotId" ON warehouse."Movements" ("LotId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_Movements_MaterialId_PostedAtUtc" ON warehouse."Movements" ("MaterialId", "PostedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_Movements_ProductionOrderId" ON warehouse."Movements" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_Movements_SerialUnitId" ON warehouse."Movements" ("SerialUnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_Movements_TenantId_PostedAtUtc" ON warehouse."Movements" ("TenantId", "PostedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_SerialNumbers_ConsumedByOrderId" ON material."SerialNumbers" ("ConsumedByOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_SerialNumbers_LotId" ON material."SerialNumbers" ("LotId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_SerialNumbers_MaterialId" ON material."SerialNumbers" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_SerialNumbers_ProducedByOrderId" ON material."SerialNumbers" ("ProducedByOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_SerialNumbers_StorageLocationId" ON material."SerialNumbers" ("StorageLocationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE UNIQUE INDEX "IX_SerialNumbers_TenantId_MaterialId_SerialNumber" ON material."SerialNumbers" ("TenantId", "MaterialId", "SerialNumber") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_SerialNumbers_TenantId_SerialNumber" ON material."SerialNumbers" ("TenantId", "SerialNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_StockBalances_LotId" ON warehouse."StockBalances" ("LotId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_StockBalances_MaterialId" ON warehouse."StockBalances" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_StockBalances_PlantId" ON warehouse."StockBalances" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_StockBalances_StorageLocationId" ON warehouse."StockBalances" ("StorageLocationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE UNIQUE INDEX "IX_StockBalances_TenantId_MaterialId_LotId_StorageLocationId" ON warehouse."StockBalances" ("TenantId", "MaterialId", "LotId", "StorageLocationId") NULLS NOT DISTINCT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_StockBalances_TenantId_PlantId_MaterialId" ON warehouse."StockBalances" ("TenantId", "PlantId", "MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    CREATE INDEX "IX_StockBalances_WarehouseId" ON warehouse."StockBalances" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218011927_MaterialTraceability') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261218011927_MaterialTraceability', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'quality') THEN
            CREATE SCHEMA quality;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE TABLE quality."CorrectiveActions" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "Type" character varying(50) NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Source" character varying(500),
        "PlantId" uuid,
        "Owner" character varying(256) NOT NULL,
        "DueDate" date,
        "Status" character varying(50) NOT NULL,
        "OpenedAtUtc" timestamp with time zone NOT NULL,
        "OpenedBy" character varying(256) NOT NULL,
        "TeamMembers" character varying(1000),
        "ProblemStatement" character varying(4000),
        "ContainmentSummary" character varying(2000),
        "RootCauseSummary" character varying(2000),
        "PreventRecurrence" character varying(2000),
        "EffectivenessEvidence" character varying(4000),
        "VerifiedBy" character varying(256),
        "VerifiedAtUtc" timestamp with time zone,
        "ClosedAtUtc" timestamp with time zone,
        "CancelReason" character varying(1000),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_CorrectiveActions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_CorrectiveActions_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE TABLE quality."DefectCodes" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Category" character varying(100),
        "DefaultSeverity" character varying(50) NOT NULL,
        "Description" character varying(1000),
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
        CONSTRAINT "PK_DefectCodes" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE TABLE quality."InspectionPlans" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "PlanVersion" integer NOT NULL,
        "Name" character varying(200) NOT NULL,
        "InspectionType" character varying(50) NOT NULL,
        "MaterialId" uuid NOT NULL,
        "SupplierId" uuid,
        "PlantId" uuid,
        "Description" character varying(2000),
        "Status" character varying(50) NOT NULL,
        "LastEditedBy" character varying(256) NOT NULL,
        "ReleasedBy" character varying(256),
        "ReleasedAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_InspectionPlans" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_InspectionPlans_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_InspectionPlans_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_InspectionPlans_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES masterdata."Suppliers" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE TABLE quality."Measurements" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Source" character varying(50) NOT NULL,
        "MaterialId" uuid,
        "PlantId" uuid,
        "InspectionLotId" uuid,
        "InspectionResultId" uuid,
        "InspectionCharacteristicId" uuid,
        "ProductionOrderId" uuid,
        "OrderOperationId" uuid,
        "QualityCheckpointId" uuid,
        "MachineId" uuid,
        "CharacteristicName" character varying(200) NOT NULL,
        "LowerLimit" numeric(18,6),
        "UpperLimit" numeric(18,6),
        "SampleNumber" integer NOT NULL,
        "Value" numeric(18,6),
        "IsConforming" boolean NOT NULL,
        "SerialNumber" character varying(50),
        "DefectCodeId" uuid,
        "Comment" character varying(500),
        "IsValid" boolean NOT NULL,
        "RecordedAtUtc" timestamp with time zone NOT NULL,
        "RecordedBy" character varying(256) NOT NULL,
        CONSTRAINT "PK_Measurements" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE TABLE quality."SamplingPlans" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Method" character varying(50) NOT NULL,
        "FixedSampleSize" integer,
        "SamplePercent" numeric(7,3),
        "AcceptanceNumber" integer NOT NULL,
        "Description" character varying(1000),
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
        CONSTRAINT "PK_SamplingPlans" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE TABLE quality."CapaActions" (
        "Id" uuid NOT NULL,
        "CorrectiveActionId" uuid NOT NULL,
        "Type" character varying(50) NOT NULL,
        "Description" character varying(1000) NOT NULL,
        "Responsible" character varying(256) NOT NULL,
        "DueDate" date,
        "Status" character varying(50) NOT NULL,
        "Result" character varying(1000),
        "CompletedBy" character varying(256),
        "CompletedAtUtc" timestamp with time zone,
        CONSTRAINT "PK_CapaActions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_CapaActions_CorrectiveActions_CorrectiveActionId" FOREIGN KEY ("CorrectiveActionId") REFERENCES quality."CorrectiveActions" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE TABLE quality."RootCauses" (
        "Id" uuid NOT NULL,
        "CorrectiveActionId" uuid NOT NULL,
        "Method" character varying(50) NOT NULL,
        "Category" character varying(50),
        "Description" character varying(1000) NOT NULL,
        "WhyChain" character varying(2000),
        "IsConfirmed" boolean NOT NULL,
        CONSTRAINT "PK_RootCauses" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RootCauses_CorrectiveActions_CorrectiveActionId" FOREIGN KEY ("CorrectiveActionId") REFERENCES quality."CorrectiveActions" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE TABLE quality."InspectionLots" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "InspectionType" character varying(50) NOT NULL,
        "MaterialId" uuid NOT NULL,
        "PlantId" uuid,
        "MaterialLotId" uuid,
        "ProductionOrderId" uuid,
        "SupplierId" uuid,
        "LotQuantity" numeric(18,6) NOT NULL,
        "UomId" uuid,
        "Reference" character varying(100),
        "InspectionPlanId" uuid,
        "PlanCode" character varying(50),
        "PlanVersion" integer,
        "Status" character varying(50) NOT NULL,
        "CreatedOnUtc" timestamp with time zone NOT NULL,
        "CreatedByName" character varying(256) NOT NULL,
        "Verdict" character varying(50),
        "Decision" character varying(50),
        "DecisionReason" character varying(1000),
        "DecidedBy" character varying(256),
        "DecidedAtUtc" timestamp with time zone,
        "NonconformanceId" uuid,
        "CancelReason" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_InspectionLots" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_InspectionLots_InspectionPlans_InspectionPlanId" FOREIGN KEY ("InspectionPlanId") REFERENCES quality."InspectionPlans" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_InspectionLots_Lots_MaterialLotId" FOREIGN KEY ("MaterialLotId") REFERENCES material."Lots" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_InspectionLots_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_InspectionLots_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_InspectionLots_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_InspectionLots_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES masterdata."Suppliers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_InspectionLots_UnitsOfMeasure_UomId" FOREIGN KEY ("UomId") REFERENCES masterdata."UnitsOfMeasure" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE TABLE quality."InspectionCharacteristics" (
        "Id" uuid NOT NULL,
        "InspectionPlanId" uuid NOT NULL,
        "Sequence" integer NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Type" character varying(50) NOT NULL,
        "NominalValue" numeric(18,6),
        "LowerLimit" numeric(18,6),
        "UpperLimit" numeric(18,6),
        "UomId" uuid,
        "SamplingPlanId" uuid,
        "Severity" character varying(50) NOT NULL,
        "IsMandatory" boolean NOT NULL,
        "IsSpcRelevant" boolean NOT NULL,
        "InspectionMethod" character varying(200),
        "Instructions" character varying(2000),
        CONSTRAINT "PK_InspectionCharacteristics" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_InspectionCharacteristics_InspectionPlans_InspectionPlanId" FOREIGN KEY ("InspectionPlanId") REFERENCES quality."InspectionPlans" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_InspectionCharacteristics_SamplingPlans_SamplingPlanId" FOREIGN KEY ("SamplingPlanId") REFERENCES quality."SamplingPlans" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_InspectionCharacteristics_UnitsOfMeasure_UomId" FOREIGN KEY ("UomId") REFERENCES masterdata."UnitsOfMeasure" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE TABLE quality."SamplingPlanRows" (
        "Id" uuid NOT NULL,
        "SamplingPlanId" uuid NOT NULL,
        "FromLotSize" integer NOT NULL,
        "ToLotSize" integer,
        "SampleSize" integer NOT NULL,
        "AcceptanceNumber" integer NOT NULL,
        CONSTRAINT "PK_SamplingPlanRows" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SamplingPlanRows_SamplingPlans_SamplingPlanId" FOREIGN KEY ("SamplingPlanId") REFERENCES quality."SamplingPlans" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE TABLE quality."InspectionResults" (
        "Id" uuid NOT NULL,
        "InspectionLotId" uuid NOT NULL,
        "InspectionCharacteristicId" uuid,
        "Sequence" integer NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Type" character varying(50) NOT NULL,
        "NominalValue" numeric(18,6),
        "LowerLimit" numeric(18,6),
        "UpperLimit" numeric(18,6),
        "UomId" uuid,
        "Severity" character varying(50) NOT NULL,
        "IsMandatory" boolean NOT NULL,
        "IsSpcRelevant" boolean NOT NULL,
        "InspectionMethod" character varying(200),
        "Instructions" character varying(2000),
        "SampleSize" integer NOT NULL,
        "AcceptanceNumber" integer NOT NULL,
        "InspectedCount" integer NOT NULL,
        "DefectiveCount" integer NOT NULL,
        "MeanValue" numeric(18,6),
        "MinimumValue" numeric(18,6),
        "MaximumValue" numeric(18,6),
        "Verdict" character varying(50),
        "DefectCodeId" uuid,
        "Comment" character varying(1000),
        "RecordedBy" character varying(256),
        "RecordedAtUtc" timestamp with time zone,
        "ResetCount" integer NOT NULL,
        "LastResetReason" character varying(800),
        CONSTRAINT "PK_InspectionResults" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_InspectionResults_DefectCodes_DefectCodeId" FOREIGN KEY ("DefectCodeId") REFERENCES quality."DefectCodes" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_InspectionResults_InspectionLots_InspectionLotId" FOREIGN KEY ("InspectionLotId") REFERENCES quality."InspectionLots" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_InspectionResults_UnitsOfMeasure_UomId" FOREIGN KEY ("UomId") REFERENCES masterdata."UnitsOfMeasure" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE TABLE quality."Nonconformances" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Description" character varying(4000),
        "Source" character varying(50) NOT NULL,
        "Severity" character varying(50) NOT NULL,
        "DefectCodeId" uuid,
        "PlantId" uuid,
        "MaterialId" uuid,
        "MaterialLotId" uuid,
        "SerialUnitId" uuid,
        "ProductionOrderId" uuid,
        "OrderOperationId" uuid,
        "InspectionLotId" uuid,
        "QualityCheckpointId" uuid,
        "SupplierId" uuid,
        "CustomerId" uuid,
        "AffectedQuantity" numeric(18,6),
        "ContainmentAction" character varying(2000),
        "Status" character varying(50) NOT NULL,
        "ReportedAtUtc" timestamp with time zone NOT NULL,
        "ReportedBy" character varying(256) NOT NULL,
        "Disposition" character varying(50),
        "DispositionReason" character varying(1000),
        "DispositionedBy" character varying(256),
        "DispositionedAtUtc" timestamp with time zone,
        "ClosingComment" character varying(1000),
        "ClosedBy" character varying(256),
        "ClosedAtUtc" timestamp with time zone,
        "CorrectiveActionId" uuid,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Nonconformances" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Nonconformances_CorrectiveActions_CorrectiveActionId" FOREIGN KEY ("CorrectiveActionId") REFERENCES quality."CorrectiveActions" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Nonconformances_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES masterdata."Customers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Nonconformances_DefectCodes_DefectCodeId" FOREIGN KEY ("DefectCodeId") REFERENCES quality."DefectCodes" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Nonconformances_InspectionLots_InspectionLotId" FOREIGN KEY ("InspectionLotId") REFERENCES quality."InspectionLots" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Nonconformances_Lots_MaterialLotId" FOREIGN KEY ("MaterialLotId") REFERENCES material."Lots" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Nonconformances_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Nonconformances_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Nonconformances_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Nonconformances_SerialNumbers_SerialUnitId" FOREIGN KEY ("SerialUnitId") REFERENCES material."SerialNumbers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Nonconformances_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES masterdata."Suppliers" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_CapaActions_CorrectiveActionId" ON quality."CapaActions" ("CorrectiveActionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_CorrectiveActions_PlantId" ON quality."CorrectiveActions" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE UNIQUE INDEX "IX_CorrectiveActions_TenantId_Number" ON quality."CorrectiveActions" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_CorrectiveActions_TenantId_Status_DueDate" ON quality."CorrectiveActions" ("TenantId", "Status", "DueDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE UNIQUE INDEX "IX_DefectCodes_TenantId_Code" ON quality."DefectCodes" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE UNIQUE INDEX "IX_InspectionCharacteristics_InspectionPlanId_Sequence" ON quality."InspectionCharacteristics" ("InspectionPlanId", "Sequence");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionCharacteristics_SamplingPlanId" ON quality."InspectionCharacteristics" ("SamplingPlanId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionCharacteristics_UomId" ON quality."InspectionCharacteristics" ("UomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionLots_InspectionPlanId" ON quality."InspectionLots" ("InspectionPlanId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionLots_MaterialId" ON quality."InspectionLots" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionLots_MaterialLotId" ON quality."InspectionLots" ("MaterialLotId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionLots_PlantId" ON quality."InspectionLots" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionLots_ProductionOrderId" ON quality."InspectionLots" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionLots_SupplierId" ON quality."InspectionLots" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE UNIQUE INDEX "IX_InspectionLots_TenantId_Number" ON quality."InspectionLots" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionLots_TenantId_Status_InspectionType" ON quality."InspectionLots" ("TenantId", "Status", "InspectionType");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionLots_TenantId_SupplierId_CreatedOnUtc" ON quality."InspectionLots" ("TenantId", "SupplierId", "CreatedOnUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionLots_UomId" ON quality."InspectionLots" ("UomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionPlans_MaterialId" ON quality."InspectionPlans" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionPlans_PlantId" ON quality."InspectionPlans" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionPlans_SupplierId" ON quality."InspectionPlans" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE UNIQUE INDEX "IX_InspectionPlans_TenantId_Code_PlanVersion" ON quality."InspectionPlans" ("TenantId", "Code", "PlanVersion") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionPlans_TenantId_MaterialId_InspectionType_Status" ON quality."InspectionPlans" ("TenantId", "MaterialId", "InspectionType", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionResults_DefectCodeId" ON quality."InspectionResults" ("DefectCodeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionResults_InspectionCharacteristicId" ON quality."InspectionResults" ("InspectionCharacteristicId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE UNIQUE INDEX "IX_InspectionResults_InspectionLotId_Sequence" ON quality."InspectionResults" ("InspectionLotId", "Sequence");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_InspectionResults_UomId" ON quality."InspectionResults" ("UomId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Measurements_InspectionCharacteristicId_RecordedAtUtc" ON quality."Measurements" ("InspectionCharacteristicId", "RecordedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Measurements_InspectionResultId" ON quality."Measurements" ("InspectionResultId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Measurements_OrderOperationId_QualityCheckpointId" ON quality."Measurements" ("OrderOperationId", "QualityCheckpointId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Measurements_QualityCheckpointId_RecordedAtUtc" ON quality."Measurements" ("QualityCheckpointId", "RecordedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Measurements_TenantId_RecordedAtUtc" ON quality."Measurements" ("TenantId", "RecordedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Nonconformances_CorrectiveActionId" ON quality."Nonconformances" ("CorrectiveActionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Nonconformances_CustomerId" ON quality."Nonconformances" ("CustomerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Nonconformances_DefectCodeId" ON quality."Nonconformances" ("DefectCodeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Nonconformances_InspectionLotId" ON quality."Nonconformances" ("InspectionLotId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Nonconformances_MaterialId" ON quality."Nonconformances" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Nonconformances_MaterialLotId" ON quality."Nonconformances" ("MaterialLotId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Nonconformances_PlantId" ON quality."Nonconformances" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Nonconformances_ProductionOrderId" ON quality."Nonconformances" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Nonconformances_SerialUnitId" ON quality."Nonconformances" ("SerialUnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Nonconformances_SupplierId" ON quality."Nonconformances" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE UNIQUE INDEX "IX_Nonconformances_TenantId_Number" ON quality."Nonconformances" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Nonconformances_TenantId_Status_Severity" ON quality."Nonconformances" ("TenantId", "Status", "Severity");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_Nonconformances_TenantId_SupplierId_ReportedAtUtc" ON quality."Nonconformances" ("TenantId", "SupplierId", "ReportedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE INDEX "IX_RootCauses_CorrectiveActionId" ON quality."RootCauses" ("CorrectiveActionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE UNIQUE INDEX "IX_SamplingPlanRows_SamplingPlanId_FromLotSize" ON quality."SamplingPlanRows" ("SamplingPlanId", "FromLotSize");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    CREATE UNIQUE INDEX "IX_SamplingPlans_TenantId_Code" ON quality."SamplingPlans" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218120049_QualityManagement') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261218120049_QualityManagement', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'maintenance') THEN
            CREATE SCHEMA maintenance;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'workforce') THEN
            CREATE SCHEMA workforce;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "AssignedAtUtc" timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "AssignedMachineId" uuid;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "AssignedWorkCenterId" uuid;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "CalibrationIntervalDays" integer;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "IsTorqueTool" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "LastCalibratedOn" date;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "LastCalibrationFailed" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "LastUsedAtUtc" timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "LifeLimit" numeric(18,4);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "LifeUnit" character varying(30);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "LifeWarningPercent" integer NOT NULL DEFAULT 90;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "RegrindCount" integer NOT NULL DEFAULT 0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "TorqueMaximumNewtonMetres" numeric(18,4);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "TorqueMinimumNewtonMetres" numeric(18,4);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "TotalUsageCount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD "UsageCount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Equipment" ADD "CalibrationDueOn" date;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Equipment" ADD "CalibrationIntervalDays" integer;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Equipment" ADD "DecommissionedOn" date;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Equipment" ADD "LastCalibratedOn" date;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Equipment" ADD "LastCalibrationResult" character varying(50);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE TABLE maintenance."MaintenancePlans" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(2000),
        "EquipmentId" uuid,
        "ToolId" uuid,
        "PlantId" uuid,
        "Type" character varying(50) NOT NULL,
        "Trigger" character varying(50) NOT NULL,
        "IntervalDays" integer,
        "UsageInterval" numeric(18,4),
        "UsageUnit" character varying(30),
        "LeadDays" integer NOT NULL,
        "Priority" character varying(50) NOT NULL,
        "EstimatedMinutes" integer NOT NULL,
        "IsActive" boolean NOT NULL,
        "LastPerformedOn" date,
        "MeterAtLastPerformance" numeric(18,4) NOT NULL,
        "CurrentMeterReading" numeric(18,4) NOT NULL,
        "MeterReadAtUtc" timestamp with time zone,
        "NextDueOn" date,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_MaintenancePlans" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_MaintenancePlans_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES masterdata."Equipment" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_MaintenancePlans_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_MaintenancePlans_Tools_ToolId" FOREIGN KEY ("ToolId") REFERENCES masterdata."Tools" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE TABLE workforce."Skills" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Category" character varying(100),
        "Description" character varying(1000),
        "RequiresCertificate" boolean NOT NULL,
        "ValidityMonths" integer,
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
        CONSTRAINT "PK_Skills" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE TABLE maintenance."ToolUsage" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ToolId" uuid NOT NULL,
        "Quantity" numeric(18,4) NOT NULL,
        "UsageCountAfter" numeric(18,4) NOT NULL,
        "ProductionOrderId" uuid,
        "OrderNumber" character varying(50),
        "OrderOperationId" uuid,
        "OperationNumber" integer,
        "MachineId" uuid,
        "OperatorId" uuid,
        "RecordedAtUtc" timestamp with time zone NOT NULL,
        "RecordedBy" character varying(256) NOT NULL,
        CONSTRAINT "PK_ToolUsage" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ToolUsage_Tools_ToolId" FOREIGN KEY ("ToolId") REFERENCES masterdata."Tools" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE TABLE maintenance."MaintenancePlanSpareParts" (
        "Id" uuid NOT NULL,
        "MaintenancePlanId" uuid NOT NULL,
        "MaterialId" uuid NOT NULL,
        "Quantity" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_MaintenancePlanSpareParts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_MaintenancePlanSpareParts_MaintenancePlans_MaintenancePlanId" FOREIGN KEY ("MaintenancePlanId") REFERENCES maintenance."MaintenancePlans" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_MaintenancePlanSpareParts_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE TABLE maintenance."MaintenancePlanTasks" (
        "Id" uuid NOT NULL,
        "MaintenancePlanId" uuid NOT NULL,
        "Sequence" integer NOT NULL,
        "Description" character varying(500) NOT NULL,
        "RequiresMeasurement" boolean NOT NULL,
        "Unit" character varying(30),
        "LowerLimit" numeric(18,6),
        "UpperLimit" numeric(18,6),
        CONSTRAINT "PK_MaintenancePlanTasks" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_MaintenancePlanTasks_MaintenancePlans_MaintenancePlanId" FOREIGN KEY ("MaintenancePlanId") REFERENCES maintenance."MaintenancePlans" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE TABLE maintenance."WorkOrders" (
        "Id" uuid NOT NULL,
        "Number" character varying(30) NOT NULL,
        "EquipmentId" uuid,
        "ToolId" uuid,
        "PlantId" uuid,
        "Type" character varying(50) NOT NULL,
        "Priority" character varying(50) NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Description" character varying(2000),
        "DueOn" date,
        "MaintenancePlanId" uuid,
        "AndonCallId" uuid,
        "Status" character varying(50) NOT NULL,
        "ReportedAtUtc" timestamp with time zone NOT NULL,
        "ReportedBy" character varying(256) NOT NULL,
        "AssignedTechnician" character varying(256),
        "AssignedAtUtc" timestamp with time zone,
        "FailureStartedAtUtc" timestamp with time zone,
        "StartedAtUtc" timestamp with time zone,
        "HoldReason" character varying(500),
        "CompletedAtUtc" timestamp with time zone,
        "CompletedBy" character varying(256),
        "RestoredAtUtc" timestamp with time zone,
        "FailureCode" character varying(50),
        "Cause" character varying(1000),
        "Remedy" character varying(1000),
        "CompletionNotes" character varying(2000),
        "ClosedAtUtc" timestamp with time zone,
        "ClosedBy" character varying(256),
        "CancelReason" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_WorkOrders" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_WorkOrders_AndonCalls_AndonCallId" FOREIGN KEY ("AndonCallId") REFERENCES automation."AndonCalls" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_WorkOrders_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES masterdata."Equipment" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_WorkOrders_MaintenancePlans_MaintenancePlanId" FOREIGN KEY ("MaintenancePlanId") REFERENCES maintenance."MaintenancePlans" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_WorkOrders_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_WorkOrders_Tools_ToolId" FOREIGN KEY ("ToolId") REFERENCES masterdata."Tools" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE TABLE workforce."OperatorQualifications" (
        "Id" uuid NOT NULL,
        "OperatorId" uuid NOT NULL,
        "SkillId" uuid NOT NULL,
        "Level" character varying(50) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "QualifiedOn" date NOT NULL,
        "ValidUntil" date,
        "CertificateNumber" character varying(100),
        "TrainingReference" character varying(200),
        "WorkCenterId" uuid,
        "Notes" character varying(1000),
        "GrantedBy" character varying(256) NOT NULL,
        "GrantedAtUtc" timestamp with time zone NOT NULL,
        "RevokedBy" character varying(256),
        "RevokedAtUtc" timestamp with time zone,
        "RevokeReason" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_OperatorQualifications" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_OperatorQualifications_Operators_OperatorId" FOREIGN KEY ("OperatorId") REFERENCES masterdata."Operators" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_OperatorQualifications_Skills_SkillId" FOREIGN KEY ("SkillId") REFERENCES workforce."Skills" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_OperatorQualifications_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES organization."WorkCenters" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE TABLE maintenance."CalibrationRecords" (
        "Id" uuid NOT NULL,
        "Number" character varying(30) NOT NULL,
        "EquipmentId" uuid,
        "ToolId" uuid,
        "CalibratedOn" date NOT NULL,
        "PerformedBy" character varying(256) NOT NULL,
        "ExternalLaboratory" character varying(200),
        "CertificateNumber" character varying(100),
        "ReferenceStandard" character varying(200),
        "Notes" character varying(2000),
        "MaintenanceWorkOrderId" uuid,
        "Result" character varying(50) NOT NULL,
        "NextDueOn" date,
        "RecordedAtUtc" timestamp with time zone NOT NULL,
        "RecordedBy" character varying(256) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_CalibrationRecords" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_CalibrationRecords_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES masterdata."Equipment" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_CalibrationRecords_Tools_ToolId" FOREIGN KEY ("ToolId") REFERENCES masterdata."Tools" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_CalibrationRecords_WorkOrders_MaintenanceWorkOrderId" FOREIGN KEY ("MaintenanceWorkOrderId") REFERENCES maintenance."WorkOrders" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE TABLE maintenance."WorkOrderLabor" (
        "Id" uuid NOT NULL,
        "MaintenanceWorkOrderId" uuid NOT NULL,
        "Technician" character varying(256) NOT NULL,
        "Minutes" integer NOT NULL,
        "WorkedOn" date NOT NULL,
        "Note" character varying(500),
        "RecordedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_WorkOrderLabor" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_WorkOrderLabor_WorkOrders_MaintenanceWorkOrderId" FOREIGN KEY ("MaintenanceWorkOrderId") REFERENCES maintenance."WorkOrders" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE TABLE maintenance."WorkOrderSpareParts" (
        "Id" uuid NOT NULL,
        "MaintenanceWorkOrderId" uuid NOT NULL,
        "MaterialId" uuid NOT NULL,
        "PlannedQuantity" numeric(18,4) NOT NULL,
        "UsedQuantity" numeric(18,4) NOT NULL,
        "LastLotId" uuid,
        CONSTRAINT "PK_WorkOrderSpareParts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_WorkOrderSpareParts_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_WorkOrderSpareParts_WorkOrders_MaintenanceWorkOrderId" FOREIGN KEY ("MaintenanceWorkOrderId") REFERENCES maintenance."WorkOrders" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE TABLE maintenance."WorkOrderTasks" (
        "Id" uuid NOT NULL,
        "MaintenanceWorkOrderId" uuid NOT NULL,
        "Sequence" integer NOT NULL,
        "Description" character varying(500) NOT NULL,
        "RequiresMeasurement" boolean NOT NULL,
        "Unit" character varying(30),
        "LowerLimit" numeric(18,6),
        "UpperLimit" numeric(18,6),
        "IsDone" boolean NOT NULL,
        "MeasuredValue" numeric(18,6),
        "IsWithinLimits" boolean,
        "Remark" character varying(1000),
        "DoneAtUtc" timestamp with time zone,
        "DoneBy" character varying(256),
        CONSTRAINT "PK_WorkOrderTasks" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_WorkOrderTasks_WorkOrders_MaintenanceWorkOrderId" FOREIGN KEY ("MaintenanceWorkOrderId") REFERENCES maintenance."WorkOrders" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE TABLE maintenance."CalibrationPoints" (
        "Id" uuid NOT NULL,
        "CalibrationRecordId" uuid NOT NULL,
        "Sequence" integer NOT NULL,
        "Description" character varying(200) NOT NULL,
        "NominalValue" numeric(18,6) NOT NULL,
        "Tolerance" numeric(18,6) NOT NULL,
        "Unit" character varying(30),
        "AsFoundValue" numeric(18,6) NOT NULL,
        "AsLeftValue" numeric(18,6),
        "IsAsFoundInTolerance" boolean NOT NULL,
        "IsAsLeftInTolerance" boolean NOT NULL,
        CONSTRAINT "PK_CalibrationPoints" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_CalibrationPoints_CalibrationRecords_CalibrationRecordId" FOREIGN KEY ("CalibrationRecordId") REFERENCES maintenance."CalibrationRecords" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_Tools_AssignedMachineId" ON masterdata."Tools" ("AssignedMachineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_Tools_AssignedWorkCenterId" ON masterdata."Tools" ("AssignedWorkCenterId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_Tools_TenantId_AssignedMachineId" ON masterdata."Tools" ("TenantId", "AssignedMachineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE UNIQUE INDEX "IX_CalibrationPoints_CalibrationRecordId_Sequence" ON maintenance."CalibrationPoints" ("CalibrationRecordId", "Sequence");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_CalibrationRecords_EquipmentId" ON maintenance."CalibrationRecords" ("EquipmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_CalibrationRecords_MaintenanceWorkOrderId" ON maintenance."CalibrationRecords" ("MaintenanceWorkOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_CalibrationRecords_TenantId_EquipmentId_CalibratedOn" ON maintenance."CalibrationRecords" ("TenantId", "EquipmentId", "CalibratedOn");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE UNIQUE INDEX "IX_CalibrationRecords_TenantId_Number" ON maintenance."CalibrationRecords" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_CalibrationRecords_TenantId_ToolId_CalibratedOn" ON maintenance."CalibrationRecords" ("TenantId", "ToolId", "CalibratedOn");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_CalibrationRecords_ToolId" ON maintenance."CalibrationRecords" ("ToolId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_MaintenancePlans_EquipmentId" ON maintenance."MaintenancePlans" ("EquipmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_MaintenancePlans_PlantId" ON maintenance."MaintenancePlans" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE UNIQUE INDEX "IX_MaintenancePlans_TenantId_Code" ON maintenance."MaintenancePlans" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_MaintenancePlans_TenantId_EquipmentId" ON maintenance."MaintenancePlans" ("TenantId", "EquipmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_MaintenancePlans_TenantId_IsActive_NextDueOn" ON maintenance."MaintenancePlans" ("TenantId", "IsActive", "NextDueOn");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_MaintenancePlans_TenantId_ToolId" ON maintenance."MaintenancePlans" ("TenantId", "ToolId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_MaintenancePlans_ToolId" ON maintenance."MaintenancePlans" ("ToolId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE UNIQUE INDEX "IX_MaintenancePlanSpareParts_MaintenancePlanId_MaterialId" ON maintenance."MaintenancePlanSpareParts" ("MaintenancePlanId", "MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_MaintenancePlanSpareParts_MaterialId" ON maintenance."MaintenancePlanSpareParts" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE UNIQUE INDEX "IX_MaintenancePlanTasks_MaintenancePlanId_Sequence" ON maintenance."MaintenancePlanTasks" ("MaintenancePlanId", "Sequence");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_OperatorQualifications_OperatorId" ON workforce."OperatorQualifications" ("OperatorId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_OperatorQualifications_SkillId" ON workforce."OperatorQualifications" ("SkillId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE UNIQUE INDEX "IX_OperatorQualifications_TenantId_OperatorId_SkillId_WorkCent~" ON workforce."OperatorQualifications" ("TenantId", "OperatorId", "SkillId", "WorkCenterId") NULLS NOT DISTINCT WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_OperatorQualifications_TenantId_SkillId_ValidUntil" ON workforce."OperatorQualifications" ("TenantId", "SkillId", "ValidUntil");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_OperatorQualifications_WorkCenterId" ON workforce."OperatorQualifications" ("WorkCenterId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE UNIQUE INDEX "IX_Skills_TenantId_Code" ON workforce."Skills" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_ToolUsage_ProductionOrderId" ON maintenance."ToolUsage" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_ToolUsage_TenantId_RecordedAtUtc" ON maintenance."ToolUsage" ("TenantId", "RecordedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_ToolUsage_TenantId_ToolId_RecordedAtUtc" ON maintenance."ToolUsage" ("TenantId", "ToolId", "RecordedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_ToolUsage_ToolId" ON maintenance."ToolUsage" ("ToolId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_WorkOrderLabor_MaintenanceWorkOrderId" ON maintenance."WorkOrderLabor" ("MaintenanceWorkOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_WorkOrderLabor_Technician_WorkedOn" ON maintenance."WorkOrderLabor" ("Technician", "WorkedOn");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_WorkOrders_AndonCallId" ON maintenance."WorkOrders" ("AndonCallId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_WorkOrders_EquipmentId" ON maintenance."WorkOrders" ("EquipmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_WorkOrders_MaintenancePlanId" ON maintenance."WorkOrders" ("MaintenancePlanId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_WorkOrders_PlantId" ON maintenance."WorkOrders" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_WorkOrders_TenantId_AssignedTechnician" ON maintenance."WorkOrders" ("TenantId", "AssignedTechnician");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_WorkOrders_TenantId_EquipmentId_Type" ON maintenance."WorkOrders" ("TenantId", "EquipmentId", "Type");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_WorkOrders_TenantId_MaintenancePlanId" ON maintenance."WorkOrders" ("TenantId", "MaintenancePlanId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE UNIQUE INDEX "IX_WorkOrders_TenantId_Number" ON maintenance."WorkOrders" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_WorkOrders_TenantId_Status_DueOn" ON maintenance."WorkOrders" ("TenantId", "Status", "DueOn");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_WorkOrders_TenantId_ToolId" ON maintenance."WorkOrders" ("TenantId", "ToolId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_WorkOrders_ToolId" ON maintenance."WorkOrders" ("ToolId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE UNIQUE INDEX "IX_WorkOrderSpareParts_MaintenanceWorkOrderId_MaterialId" ON maintenance."WorkOrderSpareParts" ("MaintenanceWorkOrderId", "MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE INDEX "IX_WorkOrderSpareParts_MaterialId" ON maintenance."WorkOrderSpareParts" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    CREATE UNIQUE INDEX "IX_WorkOrderTasks_MaintenanceWorkOrderId_Sequence" ON maintenance."WorkOrderTasks" ("MaintenanceWorkOrderId", "Sequence");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD CONSTRAINT "FK_Tools_Machines_AssignedMachineId" FOREIGN KEY ("AssignedMachineId") REFERENCES organization."Machines" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    ALTER TABLE masterdata."Tools" ADD CONSTRAINT "FK_Tools_WorkCenters_AssignedWorkCenterId" FOREIGN KEY ("AssignedWorkCenterId") REFERENCES organization."WorkCenters" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261218124400_MaintenanceWorkforce') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261218124400_MaintenanceWorkforce', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'processengine') THEN
            CREATE SCHEMA processengine;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE TABLE processengine."BusinessRules" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(2000),
        "TriggerPoint" character varying(100) NOT NULL,
        "ConditionExpression" character varying(2000) NOT NULL,
        "Action" character varying(50) NOT NULL,
        "Message" character varying(500) NOT NULL,
        "ActionTarget" character varying(100),
        "Severity" character varying(50),
        "Priority" integer NOT NULL,
        "PlantId" uuid,
        "Status" character varying(50) NOT NULL,
        "RevisionNumber" integer NOT NULL,
        "LastEditedBy" character varying(256) NOT NULL,
        "ActivatedBy" character varying(256),
        "ActivatedAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_BusinessRules" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_BusinessRules_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE TABLE processengine."ProcessDefinitions" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(2000),
        "Category" character varying(100),
        "IsTemplate" boolean NOT NULL,
        "PlantId" uuid,
        "ActiveVersionNumber" integer,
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
        CONSTRAINT "PK_ProcessDefinitions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProcessDefinitions_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE TABLE processengine."RuleEvaluations" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BusinessRuleId" uuid NOT NULL,
        "RuleCode" character varying(50) NOT NULL,
        "RuleRevision" integer NOT NULL,
        "TriggerPoint" character varying(100) NOT NULL,
        "Action" character varying(50) NOT NULL,
        "EntityType" character varying(100),
        "EntityReference" character varying(200),
        "Message" character varying(1000) NOT NULL,
        "FactsJson" character varying(8000) NOT NULL,
        "Result" character varying(500),
        "EvaluatedAtUtc" timestamp with time zone NOT NULL,
        "Actor" character varying(256) NOT NULL,
        CONSTRAINT "PK_RuleEvaluations" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE TABLE processengine."ProcessDefinitionVersions" (
        "Id" uuid NOT NULL,
        "ProcessDefinitionId" uuid NOT NULL,
        "VersionNumber" integer NOT NULL,
        "Status" character varying(50) NOT NULL,
        "GraphJson" text NOT NULL,
        "ChangeNote" character varying(1000),
        "LastEditedBy" character varying(256) NOT NULL,
        "ReleasedBy" character varying(256),
        "ReleasedAtUtc" timestamp with time zone,
        "ReleaseNote" character varying(1000),
        "RetiredAtUtc" timestamp with time zone,
        CONSTRAINT "PK_ProcessDefinitionVersions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProcessDefinitionVersions_ProcessDefinitions_ProcessDefinit~" FOREIGN KEY ("ProcessDefinitionId") REFERENCES processengine."ProcessDefinitions" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE TABLE processengine."ProcessTriggers" (
        "Id" uuid NOT NULL,
        "ProcessDefinitionId" uuid NOT NULL,
        "Kind" character varying(50) NOT NULL,
        "IntervalMinutes" integer,
        "DailyAtUtc" time without time zone,
        "EventName" character varying(100),
        "ConditionExpression" character varying(2000),
        "InputJson" character varying(4000),
        "IsActive" boolean NOT NULL,
        "NextRunAtUtc" timestamp with time zone,
        "LastRunAtUtc" timestamp with time zone,
        "LastResult" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ProcessTriggers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProcessTriggers_ProcessDefinitions_ProcessDefinitionId" FOREIGN KEY ("ProcessDefinitionId") REFERENCES processengine."ProcessDefinitions" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE TABLE processengine."ProcessInstances" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Version" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "ProcessDefinitionId" uuid NOT NULL,
        "ProcessCode" character varying(50) NOT NULL,
        "ProcessName" character varying(200) NOT NULL,
        "ProcessDefinitionVersionId" uuid NOT NULL,
        "VersionNumber" integer NOT NULL,
        "Status" character varying(50) NOT NULL,
        "BusinessKey" character varying(200),
        "PlantId" uuid,
        "ParentInstanceId" uuid,
        "ParentTaskId" uuid,
        "TriggerId" uuid,
        "VariablesJson" text NOT NULL,
        "StateJson" text NOT NULL,
        "StartedBy" character varying(256) NOT NULL,
        "StartedAtUtc" timestamp with time zone NOT NULL,
        "LastActivityAtUtc" timestamp with time zone NOT NULL,
        "FinishedAtUtc" timestamp with time zone,
        "ErrorMessage" character varying(2000),
        "FailedNodeId" character varying(50),
        "StepCount" integer NOT NULL,
        "CancelledBy" character varying(256),
        "CancelReason" character varying(500),
        CONSTRAINT "PK_ProcessInstances" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProcessInstances_Plants_PlantId" FOREIGN KEY ("PlantId") REFERENCES organization."Plants" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProcessInstances_ProcessDefinitionVersions_ProcessDefinitio~" FOREIGN KEY ("ProcessDefinitionVersionId") REFERENCES processengine."ProcessDefinitionVersions" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProcessInstances_ProcessDefinitions_ProcessDefinitionId" FOREIGN KEY ("ProcessDefinitionId") REFERENCES processengine."ProcessDefinitions" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE TABLE processengine."ProcessStepRecords" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ProcessInstanceId" uuid NOT NULL,
        "Sequence" integer NOT NULL,
        "NodeId" character varying(50) NOT NULL,
        "NodeName" character varying(200) NOT NULL,
        "ActivityType" character varying(100) NOT NULL,
        "Outcome" character varying(50) NOT NULL,
        "OutcomeName" character varying(100),
        "Message" character varying(2000),
        "VariablesJson" text,
        "Attempt" integer NOT NULL,
        "StartedAtUtc" timestamp with time zone NOT NULL,
        "FinishedAtUtc" timestamp with time zone NOT NULL,
        "Actor" character varying(256) NOT NULL,
        CONSTRAINT "PK_ProcessStepRecords" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProcessStepRecords_ProcessInstances_ProcessInstanceId" FOREIGN KEY ("ProcessInstanceId") REFERENCES processengine."ProcessInstances" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE TABLE processengine."ProcessTasks" (
        "Id" uuid NOT NULL,
        "ProcessInstanceId" uuid NOT NULL,
        "InstanceNumber" character varying(50) NOT NULL,
        "NodeId" character varying(50) NOT NULL,
        "TokenId" character varying(50) NOT NULL,
        "Kind" character varying(50) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Instructions" character varying(2000),
        "AssignedRole" character varying(100),
        "InputVariable" character varying(100),
        "InputPattern" character varying(500),
        "DueAtUtc" timestamp with time zone,
        "EscalateAtUtc" timestamp with time zone,
        "EscalationRole" character varying(100),
        "EscalatedAtUtc" timestamp with time zone,
        "EventName" character varying(100),
        "CorrelationKey" character varying(200),
        "ChildInstanceId" uuid,
        "InstanceStartedBy" character varying(256) NOT NULL,
        "StarterMayNotComplete" boolean NOT NULL,
        "Outcome" character varying(100),
        "ResultValue" character varying(2000),
        "Comment" character varying(2000),
        "CompletedBy" character varying(256),
        "CompletedAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ProcessTasks" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProcessTasks_ProcessInstances_ProcessInstanceId" FOREIGN KEY ("ProcessInstanceId") REFERENCES processengine."ProcessInstances" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_BusinessRules_PlantId" ON processengine."BusinessRules" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE UNIQUE INDEX "IX_BusinessRules_TenantId_Code" ON processengine."BusinessRules" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_BusinessRules_TenantId_TriggerPoint_Status_Priority" ON processengine."BusinessRules" ("TenantId", "TriggerPoint", "Status", "Priority");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessDefinitions_PlantId" ON processengine."ProcessDefinitions" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE UNIQUE INDEX "IX_ProcessDefinitions_TenantId_Code" ON processengine."ProcessDefinitions" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessDefinitions_TenantId_IsTemplate" ON processengine."ProcessDefinitions" ("TenantId", "IsTemplate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE UNIQUE INDEX "IX_ProcessDefinitionVersions_ProcessDefinitionId_VersionNumber" ON processengine."ProcessDefinitionVersions" ("ProcessDefinitionId", "VersionNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessInstances_ParentInstanceId" ON processengine."ProcessInstances" ("ParentInstanceId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessInstances_PlantId" ON processengine."ProcessInstances" ("PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessInstances_ProcessDefinitionId" ON processengine."ProcessInstances" ("ProcessDefinitionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessInstances_ProcessDefinitionVersionId" ON processengine."ProcessInstances" ("ProcessDefinitionVersionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessInstances_TenantId_BusinessKey" ON processengine."ProcessInstances" ("TenantId", "BusinessKey");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE UNIQUE INDEX "IX_ProcessInstances_TenantId_Number" ON processengine."ProcessInstances" ("TenantId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessInstances_TenantId_ProcessDefinitionId_StartedAtUtc" ON processengine."ProcessInstances" ("TenantId", "ProcessDefinitionId", "StartedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessInstances_TenantId_Status_StartedAtUtc" ON processengine."ProcessInstances" ("TenantId", "Status", "StartedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE UNIQUE INDEX "IX_ProcessStepRecords_ProcessInstanceId_Sequence" ON processengine."ProcessStepRecords" ("ProcessInstanceId", "Sequence");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessStepRecords_TenantId_FinishedAtUtc" ON processengine."ProcessStepRecords" ("TenantId", "FinishedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessTasks_ChildInstanceId" ON processengine."ProcessTasks" ("ChildInstanceId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessTasks_ProcessInstanceId" ON processengine."ProcessTasks" ("ProcessInstanceId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessTasks_TenantId_Status_AssignedRole" ON processengine."ProcessTasks" ("TenantId", "Status", "AssignedRole");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessTasks_TenantId_Status_EventName_CorrelationKey" ON processengine."ProcessTasks" ("TenantId", "Status", "EventName", "CorrelationKey");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessTasks_TenantId_Status_Kind_DueAtUtc" ON processengine."ProcessTasks" ("TenantId", "Status", "Kind", "DueAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessTriggers_ProcessDefinitionId" ON processengine."ProcessTriggers" ("ProcessDefinitionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessTriggers_TenantId_EventName" ON processengine."ProcessTriggers" ("TenantId", "EventName");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_ProcessTriggers_TenantId_Kind_IsActive_NextRunAtUtc" ON processengine."ProcessTriggers" ("TenantId", "Kind", "IsActive", "NextRunAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_RuleEvaluations_TenantId_EvaluatedAtUtc" ON processengine."RuleEvaluations" ("TenantId", "EvaluatedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    CREATE INDEX "IX_RuleEvaluations_TenantId_RuleCode_EvaluatedAtUtc" ON processengine."RuleEvaluations" ("TenantId", "RuleCode", "EvaluatedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219040432_ProcessEngine') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261219040432_ProcessEngine', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'integration') THEN
            CREATE SCHEMA integration;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
    CREATE TABLE integration."SystemConnections" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "SystemType" character varying(50) NOT NULL,
        "Description" character varying(1000),
        "BaseUrl" character varying(500),
        "AuthMode" character varying(50) NOT NULL,
        "AuthHeaderName" character varying(100),
        "SecretName" character varying(100),
        "TimeoutSeconds" integer NOT NULL,
        "IsActive" boolean NOT NULL,
        "LastTestedAtUtc" timestamp with time zone,
        "LastTestSucceeded" boolean,
        "LastTestMessage" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_SystemConnections" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
    CREATE TABLE integration."Flows" (
        "Id" uuid NOT NULL,
        "ConnectionId" uuid NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Direction" character varying(50) NOT NULL,
        "EntityType" character varying(50) NOT NULL,
        "RelativeUrl" character varying(300),
        "HttpMethod" character varying(10) NOT NULL,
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
        CONSTRAINT "PK_Flows" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Flows_SystemConnections_ConnectionId" FOREIGN KEY ("ConnectionId") REFERENCES integration."SystemConnections" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
    CREATE TABLE integration."Messages" (
        "Id" uuid NOT NULL,
        "ConnectionId" uuid NOT NULL,
        "FlowId" uuid,
        "Direction" character varying(50) NOT NULL,
        "EntityType" character varying(50) NOT NULL,
        "EventType" character varying(100) NOT NULL,
        "BusinessKey" character varying(100),
        "IdempotencyKey" character varying(200),
        "Payload" text NOT NULL,
        "Status" character varying(50) NOT NULL,
        "AttemptCount" integer NOT NULL,
        "ReceivedAtUtc" timestamp with time zone NOT NULL,
        "NextAttemptAtUtc" timestamp with time zone,
        "LastAttemptAtUtc" timestamp with time zone,
        "CompletedAtUtc" timestamp with time zone,
        "ResponseStatusCode" integer,
        "ErrorMessage" character varying(2000),
        "ContentHash" character varying(64),
        "ResultReference" character varying(200),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Messages" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Messages_SystemConnections_ConnectionId" FOREIGN KEY ("ConnectionId") REFERENCES integration."SystemConnections" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
    CREATE TABLE integration."FlowFields" (
        "Id" uuid NOT NULL,
        "FlowId" uuid NOT NULL,
        "Sequence" integer NOT NULL,
        "SourcePath" character varying(200) NOT NULL,
        "TargetField" character varying(200) NOT NULL,
        "Transform" character varying(50) NOT NULL,
        "IsRequired" boolean NOT NULL,
        "DefaultValue" character varying(500),
        "LookupTable" character varying(2000),
        CONSTRAINT "PK_FlowFields" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_FlowFields_Flows_FlowId" FOREIGN KEY ("FlowId") REFERENCES integration."Flows" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
    CREATE INDEX "IX_FlowFields_FlowId_Sequence" ON integration."FlowFields" ("FlowId", "Sequence");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
    CREATE INDEX "IX_Flows_ConnectionId" ON integration."Flows" ("ConnectionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
    CREATE UNIQUE INDEX "IX_Flows_TenantId_ConnectionId_Direction_EntityType" ON integration."Flows" ("TenantId", "ConnectionId", "Direction", "EntityType") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
    CREATE INDEX "IX_Messages_ConnectionId" ON integration."Messages" ("ConnectionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
    CREATE INDEX "IX_Messages_TenantId_BusinessKey" ON integration."Messages" ("TenantId", "BusinessKey");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
    CREATE UNIQUE INDEX "IX_Messages_TenantId_ConnectionId_Direction_IdempotencyKey" ON integration."Messages" ("TenantId", "ConnectionId", "Direction", "IdempotencyKey") WHERE "IsDeleted" = false AND "IdempotencyKey" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
    CREATE INDEX "IX_Messages_TenantId_ConnectionId_ReceivedAtUtc" ON integration."Messages" ("TenantId", "ConnectionId", "ReceivedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
    CREATE INDEX "IX_Messages_TenantId_Status_NextAttemptAtUtc" ON integration."Messages" ("TenantId", "Status", "NextAttemptAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
    CREATE UNIQUE INDEX "IX_SystemConnections_TenantId_Code" ON integration."SystemConnections" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219051006_IntegrationHub') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261219051006_IntegrationHub', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'pharmaceutical') THEN
            CREATE SCHEMA pharmaceutical;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'automotive') THEN
            CREATE SCHEMA automotive;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'electronics') THEN
            CREATE SCHEMA electronics;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE TABLE pharmaceutical."BatchReviews" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "ProductionOrderId" uuid NOT NULL,
        "OrderNumber" character varying(50) NOT NULL,
        "BatchNumber" character varying(100),
        "Status" character varying(50) NOT NULL,
        "OpenedBy" character varying(256) NOT NULL,
        "ReviewedBy" character varying(256),
        "ReviewCompletedAtUtc" timestamp with time zone,
        "DecidedBy" character varying(256),
        "DecidedAtUtc" timestamp with time zone,
        "DecisionComment" character varying(1000),
        "DecisionSignatureId" uuid,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_BatchReviews" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_BatchReviews_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE TABLE pharmaceutical."ElectronicSignatures" (
        "Id" uuid NOT NULL,
        "SignerUserId" uuid NOT NULL,
        "SignerUserName" character varying(256) NOT NULL,
        "Meaning" character varying(50) NOT NULL,
        "EntityType" character varying(100) NOT NULL,
        "EntityId" uuid NOT NULL,
        "RecordDigest" character varying(100) NOT NULL,
        "Comment" character varying(1000),
        "SignedAtUtc" timestamp with time zone NOT NULL,
        "PreviousSignatureHash" character varying(100),
        "SignatureHash" character varying(100) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ElectronicSignatures" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE TABLE automotive."FmeaStudies" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Type" character varying(50) NOT NULL,
        "ProductId" uuid,
        "Revision" integer NOT NULL,
        "Status" character varying(50) NOT NULL,
        "Team" character varying(500),
        "Description" character varying(1000),
        "ReleasedBy" character varying(256),
        "ReleasedAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_FmeaStudies" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_FmeaStudies_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES masterdata."Products" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE TABLE electronics."MoistureItems" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "MaterialId" uuid,
        "MaterialLotId" uuid,
        "MoistureLevel" character varying(50) NOT NULL,
        "LabelFloorLifeHours" numeric(10,2),
        "BagSealedExpiryDate" date,
        "StorageLocation" character varying(100),
        "Status" character varying(50) NOT NULL,
        "AccumulatedExposureHours" numeric(12,4) NOT NULL,
        "ExposureStartedAtUtc" timestamp with time zone,
        "LastBakedAtUtc" timestamp with time zone,
        "BakeCount" integer NOT NULL,
        "Notes" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_MoistureItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_MoistureItems_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE TABLE automotive."PpapSubmissions" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "ProductId" uuid NOT NULL,
        "CustomerId" uuid,
        "PartRevision" character varying(50) NOT NULL,
        "Level" character varying(50) NOT NULL,
        "Reason" character varying(50) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "Notes" character varying(1000),
        "PreparedBy" character varying(256) NOT NULL,
        "SubmittedBy" character varying(256),
        "SubmittedAtUtc" timestamp with time zone,
        "DecidedBy" character varying(256),
        "DecidedAtUtc" timestamp with time zone,
        "DecisionComment" character varying(1000),
        "InterimExpiresOn" date,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_PpapSubmissions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PpapSubmissions_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES masterdata."Products" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE TABLE electronics."SolderPasteJars" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "MaterialId" uuid,
        "MaterialLotId" uuid,
        "SupplierLotNumber" character varying(100),
        "ExpiryDate" date NOT NULL,
        "MinimumThawHours" numeric(8,2) NOT NULL,
        "MaximumOutOfRefrigeratorHours" numeric(8,2) NOT NULL,
        "MaximumUseHours" numeric(8,2) NOT NULL,
        "StorageLocation" character varying(100),
        "Status" character varying(50) NOT NULL,
        "ThawStartedAtUtc" timestamp with time zone,
        "OpenedAtUtc" timestamp with time zone,
        "OpenedBy" character varying(256),
        "UsedOn" character varying(200),
        "EndReason" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_SolderPasteJars" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SolderPasteJars_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES masterdata."Materials" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE TABLE pharmaceutical."BatchReviewItems" (
        "Id" uuid NOT NULL,
        "BatchRecordReviewId" uuid NOT NULL,
        "Kind" character varying(50) NOT NULL,
        "Description" character varying(500) NOT NULL,
        "ReferenceType" character varying(50),
        "ReferenceId" uuid,
        "Result" character varying(50) NOT NULL,
        "Comment" character varying(1000),
        "ReviewedBy" character varying(256),
        "ReviewedAtUtc" timestamp with time zone,
        CONSTRAINT "PK_BatchReviewItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_BatchReviewItems_BatchReviews_BatchRecordReviewId" FOREIGN KEY ("BatchRecordReviewId") REFERENCES pharmaceutical."BatchReviews" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE TABLE automotive."FmeaLines" (
        "Id" uuid NOT NULL,
        "FmeaStudyId" uuid NOT NULL,
        "LineNumber" integer NOT NULL,
        "ItemOrStep" character varying(200) NOT NULL,
        "FunctionOrRequirement" character varying(500),
        "FailureMode" character varying(500) NOT NULL,
        "Effect" character varying(500),
        "Cause" character varying(500),
        "Severity" integer NOT NULL,
        "Occurrence" integer NOT NULL,
        "Detection" integer NOT NULL,
        "PreventionControl" character varying(500),
        "DetectionControl" character varying(500),
        "SpecialCharacteristic" character varying(20),
        "RecommendedAction" character varying(500),
        "Responsible" character varying(200),
        "TargetDate" date,
        "ActionTaken" character varying(500),
        "ActionCompletedOn" date,
        "NewSeverity" integer,
        "NewOccurrence" integer,
        "NewDetection" integer,
        CONSTRAINT "PK_FmeaLines" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_FmeaLines_FmeaStudies_FmeaStudyId" FOREIGN KEY ("FmeaStudyId") REFERENCES automotive."FmeaStudies" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE TABLE automotive."PpapElements" (
        "Id" uuid NOT NULL,
        "PpapSubmissionId" uuid NOT NULL,
        "Type" character varying(50) NOT NULL,
        "IsRequired" boolean NOT NULL,
        "Status" character varying(50) NOT NULL,
        "Reference" character varying(500),
        "Comment" character varying(1000),
        "FmeaStudyId" uuid,
        CONSTRAINT "PK_PpapElements" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PpapElements_PpapSubmissions_PpapSubmissionId" FOREIGN KEY ("PpapSubmissionId") REFERENCES automotive."PpapSubmissions" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE INDEX "IX_BatchReviewItems_BatchRecordReviewId" ON pharmaceutical."BatchReviewItems" ("BatchRecordReviewId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE INDEX "IX_BatchReviews_ProductionOrderId" ON pharmaceutical."BatchReviews" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE UNIQUE INDEX "IX_BatchReviews_TenantId_Number" ON pharmaceutical."BatchReviews" ("TenantId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE INDEX "IX_BatchReviews_TenantId_ProductionOrderId" ON pharmaceutical."BatchReviews" ("TenantId", "ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE INDEX "IX_ElectronicSignatures_TenantId_EntityType_EntityId_SignedAtU~" ON pharmaceutical."ElectronicSignatures" ("TenantId", "EntityType", "EntityId", "SignedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE UNIQUE INDEX "IX_FmeaLines_FmeaStudyId_LineNumber" ON automotive."FmeaLines" ("FmeaStudyId", "LineNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE INDEX "IX_FmeaStudies_ProductId" ON automotive."FmeaStudies" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE UNIQUE INDEX "IX_FmeaStudies_TenantId_Code" ON automotive."FmeaStudies" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE INDEX "IX_MoistureItems_MaterialId" ON electronics."MoistureItems" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE UNIQUE INDEX "IX_MoistureItems_TenantId_Code" ON electronics."MoistureItems" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE INDEX "IX_MoistureItems_TenantId_Status" ON electronics."MoistureItems" ("TenantId", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE UNIQUE INDEX "IX_PpapElements_PpapSubmissionId_Type" ON automotive."PpapElements" ("PpapSubmissionId", "Type");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE INDEX "IX_PpapSubmissions_ProductId" ON automotive."PpapSubmissions" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE UNIQUE INDEX "IX_PpapSubmissions_TenantId_Number" ON automotive."PpapSubmissions" ("TenantId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE INDEX "IX_PpapSubmissions_TenantId_ProductId" ON automotive."PpapSubmissions" ("TenantId", "ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE INDEX "IX_SolderPasteJars_MaterialId" ON electronics."SolderPasteJars" ("MaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE UNIQUE INDEX "IX_SolderPasteJars_TenantId_Code" ON electronics."SolderPasteJars" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    CREATE INDEX "IX_SolderPasteJars_TenantId_Status" ON electronics."SolderPasteJars" ("TenantId", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261219054205_IndustryPackages') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261219054205_IndustryPackages', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261221140500_ReportingAndAnalytics') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'reporting') THEN
            CREATE SCHEMA reporting;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261221140500_ReportingAndAnalytics') THEN
    CREATE TABLE reporting."ReportDefinitions" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "DatasetKey" character varying(50) NOT NULL,
        "SpecificationJson" character varying(8000) NOT NULL,
        "IsShared" boolean NOT NULL,
        "Owner" character varying(256) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ReportDefinitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261221140500_ReportingAndAnalytics') THEN
    CREATE UNIQUE INDEX "IX_ReportDefinitions_TenantId_Code" ON reporting."ReportDefinitions" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261221140500_ReportingAndAnalytics') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261221140500_ReportingAndAnalytics', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'emr') THEN
            CREATE SCHEMA emr;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE TABLE emr."Definitions" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "KeyNames" character varying(500) NOT NULL,
        "Reference" character varying(500),
        "RetentionDays" integer,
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
        CONSTRAINT "PK_Definitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE TABLE emr."SignatureDefinitions" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Description" character varying(500),
        "EnforceSequence" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_SignatureDefinitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE TABLE emr."Headers" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "EmrDefinitionId" uuid NOT NULL,
        "DefinitionCode" character varying(50) NOT NULL,
        "DefinitionName" character varying(200) NOT NULL,
        "KeyText" character varying(400) NOT NULL,
        "Description" character varying(500),
        "ProductionOrderId" uuid,
        "OrderNumber" character varying(50),
        "Status" character varying(50) NOT NULL,
        "RetentionDays" integer,
        "OpenedBy" character varying(256) NOT NULL,
        "OpenedAtUtc" timestamp with time zone NOT NULL,
        "ClosedAtUtc" timestamp with time zone,
        "RetainUntilUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Headers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Headers_Definitions_EmrDefinitionId" FOREIGN KEY ("EmrDefinitionId") REFERENCES emr."Definitions" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Headers_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES production."ProductionOrders" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE TABLE emr."RecordDefinitions" (
        "Id" uuid NOT NULL,
        "EmrDefinitionId" uuid NOT NULL,
        "Name" character varying(100) NOT NULL,
        "Description" character varying(500),
        "BreakdownCode" character varying(50) NOT NULL,
        "ExceptionOnly" boolean NOT NULL,
        "SignatureDefinitionId" uuid,
        CONSTRAINT "PK_RecordDefinitions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RecordDefinitions_Definitions_EmrDefinitionId" FOREIGN KEY ("EmrDefinitionId") REFERENCES emr."Definitions" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_RecordDefinitions_SignatureDefinitions_SignatureDefinitionId" FOREIGN KEY ("SignatureDefinitionId") REFERENCES emr."SignatureDefinitions" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE TABLE emr."SignatureStepDefinitions" (
        "Id" uuid NOT NULL,
        "EmrSignatureDefinitionId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "SignatureClass" character varying(50) NOT NULL,
        "RoleName" character varying(100) NOT NULL,
        "SequenceNumber" integer NOT NULL,
        "Timeline" character varying(50) NOT NULL,
        "IsBlocking" boolean NOT NULL,
        "Description" character varying(500),
        CONSTRAINT "PK_SignatureStepDefinitions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SignatureStepDefinitions_SignatureDefinitions_EmrSignatureD~" FOREIGN KEY ("EmrSignatureDefinitionId") REFERENCES emr."SignatureDefinitions" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE TABLE emr."Annotations" (
        "Id" uuid NOT NULL,
        "EmrHeaderId" uuid NOT NULL,
        "EmrRecordId" uuid,
        "Kind" character varying(50) NOT NULL,
        "Text" character varying(1500) NOT NULL,
        "CreatedBy" character varying(256) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_Annotations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Annotations_Headers_EmrHeaderId" FOREIGN KEY ("EmrHeaderId") REFERENCES emr."Headers" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE TABLE emr."Records" (
        "Id" uuid NOT NULL,
        "EmrHeaderId" uuid NOT NULL,
        "EmrRecordDefinitionId" uuid NOT NULL,
        "Name" character varying(100) NOT NULL,
        "BreakdownCode" character varying(50) NOT NULL,
        "IsException" boolean NOT NULL,
        "Status" character varying(50) NOT NULL,
        "EnforceSequence" boolean NOT NULL,
        "CreatedBy" character varying(256) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_Records" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Records_Headers_EmrHeaderId" FOREIGN KEY ("EmrHeaderId") REFERENCES emr."Headers" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE TABLE emr."FieldDefinitions" (
        "Id" uuid NOT NULL,
        "EmrRecordDefinitionId" uuid NOT NULL,
        "Name" character varying(100) NOT NULL,
        "Description" character varying(500),
        "FieldType" character varying(50) NOT NULL,
        "AllowNull" boolean NOT NULL,
        "AllowEdit" boolean NOT NULL,
        CONSTRAINT "PK_FieldDefinitions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_FieldDefinitions_RecordDefinitions_EmrRecordDefinitionId" FOREIGN KEY ("EmrRecordDefinitionId") REFERENCES emr."RecordDefinitions" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE TABLE emr."FieldValues" (
        "Id" uuid NOT NULL,
        "EmrRecordId" uuid NOT NULL,
        "FieldName" character varying(100) NOT NULL,
        "FieldType" character varying(50) NOT NULL,
        "AllowNull" boolean NOT NULL,
        "AllowEdit" boolean NOT NULL,
        "Value" character varying(2000),
        CONSTRAINT "PK_FieldValues" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_FieldValues_Records_EmrRecordId" FOREIGN KEY ("EmrRecordId") REFERENCES emr."Records" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE TABLE emr."Signatures" (
        "Id" uuid NOT NULL,
        "EmrRecordId" uuid NOT NULL,
        "StepCode" character varying(50) NOT NULL,
        "SignatureClass" character varying(50) NOT NULL,
        "RoleName" character varying(100) NOT NULL,
        "SequenceNumber" integer NOT NULL,
        "Timeline" character varying(50) NOT NULL,
        "IsBlocking" boolean NOT NULL,
        "IsRequested" boolean NOT NULL,
        "Reason" character varying(500),
        "Status" character varying(50) NOT NULL,
        "SignerUserId" uuid,
        "SignerUserName" character varying(256),
        "SignedAtUtc" timestamp with time zone,
        "Comment" character varying(1000),
        "RecordDigest" character varying(100),
        "PreviousSignatureHash" character varying(100),
        "SignatureHash" character varying(100),
        "CancelledBy" character varying(256),
        "CancelledAtUtc" timestamp with time zone,
        CONSTRAINT "PK_Signatures" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Signatures_Records_EmrRecordId" FOREIGN KEY ("EmrRecordId") REFERENCES emr."Records" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE TABLE emr."FieldValueChanges" (
        "Id" uuid NOT NULL,
        "EmrFieldValueId" uuid NOT NULL,
        "OldValue" character varying(2000),
        "NewValue" character varying(2000),
        "Reason" character varying(1000) NOT NULL,
        "ChangedBy" character varying(256) NOT NULL,
        "ChangedAtUtc" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_FieldValueChanges" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_FieldValueChanges_FieldValues_EmrFieldValueId" FOREIGN KEY ("EmrFieldValueId") REFERENCES emr."FieldValues" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE INDEX "IX_Annotations_EmrHeaderId" ON emr."Annotations" ("EmrHeaderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE UNIQUE INDEX "IX_Definitions_TenantId_Code" ON emr."Definitions" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE UNIQUE INDEX "IX_FieldDefinitions_EmrRecordDefinitionId_Name" ON emr."FieldDefinitions" ("EmrRecordDefinitionId", "Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE INDEX "IX_FieldValueChanges_EmrFieldValueId" ON emr."FieldValueChanges" ("EmrFieldValueId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE UNIQUE INDEX "IX_FieldValues_EmrRecordId_FieldName" ON emr."FieldValues" ("EmrRecordId", "FieldName");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE INDEX "IX_Headers_EmrDefinitionId" ON emr."Headers" ("EmrDefinitionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE INDEX "IX_Headers_ProductionOrderId" ON emr."Headers" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE UNIQUE INDEX "IX_Headers_TenantId_EmrDefinitionId_KeyText" ON emr."Headers" ("TenantId", "EmrDefinitionId", "KeyText");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE UNIQUE INDEX "IX_Headers_TenantId_Number" ON emr."Headers" ("TenantId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE INDEX "IX_Headers_TenantId_Status" ON emr."Headers" ("TenantId", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE UNIQUE INDEX "IX_RecordDefinitions_EmrDefinitionId_Name" ON emr."RecordDefinitions" ("EmrDefinitionId", "Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE INDEX "IX_RecordDefinitions_SignatureDefinitionId" ON emr."RecordDefinitions" ("SignatureDefinitionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE INDEX "IX_Records_EmrHeaderId" ON emr."Records" ("EmrHeaderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE UNIQUE INDEX "IX_SignatureDefinitions_TenantId_Code" ON emr."SignatureDefinitions" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE INDEX "IX_Signatures_EmrRecordId" ON emr."Signatures" ("EmrRecordId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE INDEX "IX_Signatures_RoleName_Status" ON emr."Signatures" ("RoleName", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    CREATE UNIQUE INDEX "IX_SignatureStepDefinitions_EmrSignatureDefinitionId_Code" ON emr."SignatureStepDefinitions" ("EmrSignatureDefinitionId", "Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223043724_ElectronicManufacturingRecords') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261223043724_ElectronicManufacturingRecords', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    ALTER TABLE machine."Tags" ADD "PointGroup" character varying(50);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    CREATE TABLE machine."ActionExecutions" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "EdgeGatewayId" uuid NOT NULL,
        "ActionGroupId" uuid NOT NULL,
        "ActionId" uuid NOT NULL,
        "ActionCode" character varying(50) NOT NULL,
        "GroupCode" character varying(50) NOT NULL,
        "Sequence" integer NOT NULL,
        "Trigger" character varying(50) NOT NULL,
        "TriggerTagId" uuid,
        "QueueName" character varying(50),
        "IsPersistent" boolean NOT NULL,
        "MaximumAttempts" integer NOT NULL,
        "SnapshotJson" text NOT NULL,
        "Status" character varying(50) NOT NULL,
        "Attempts" integer NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "NextAttemptAtUtc" timestamp with time zone NOT NULL,
        "StartedAtUtc" timestamp with time zone,
        "CompletedAtUtc" timestamp with time zone,
        "Error" character varying(1000),
        "Result" character varying(500),
        CONSTRAINT "PK_ActionExecutions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    CREATE TABLE machine."ActionGroups" (
        "Id" uuid NOT NULL,
        "EdgeGatewayId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Comment" character varying(1000),
        "IsEnabled" boolean NOT NULL,
        "ExecuteOnStartup" boolean NOT NULL,
        "ExecuteOnShutdown" boolean NOT NULL,
        "ExecuteOnRefresh" boolean NOT NULL,
        "IntervalSeconds" integer,
        "IntervalCondition" character varying(1000),
        "ExecuteOnPointChange" boolean NOT NULL,
        "ChangeCondition" character varying(1000),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ActionGroups" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ActionGroups_EdgeGateways_EdgeGatewayId" FOREIGN KEY ("EdgeGatewayId") REFERENCES machine."EdgeGateways" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    CREATE TABLE machine."ActionGroupPoints" (
        "Id" uuid NOT NULL,
        "ActionGroupId" uuid NOT NULL,
        "TagId" uuid NOT NULL,
        "IsTrigger" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_ActionGroupPoints" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ActionGroupPoints_ActionGroups_ActionGroupId" FOREIGN KEY ("ActionGroupId") REFERENCES machine."ActionGroups" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_ActionGroupPoints_Tags_TagId" FOREIGN KEY ("TagId") REFERENCES machine."Tags" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    CREATE TABLE machine."ActionGroupState" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "LastIntervalCheckUtc" timestamp with time zone,
        "LastTriggeredAtUtc" timestamp with time zone,
        "LastTrigger" character varying(50),
        "TriggerCount" bigint NOT NULL,
        "ConditionFalseCount" bigint NOT NULL,
        "LastConditionError" character varying(500),
        CONSTRAINT "PK_ActionGroupState" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ActionGroupState_ActionGroups_Id" FOREIGN KEY ("Id") REFERENCES machine."ActionGroups" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    CREATE TABLE machine."Actions" (
        "Id" uuid NOT NULL,
        "ActionGroupId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Comment" character varying(1000),
        "Sequence" integer NOT NULL,
        "Type" character varying(50) NOT NULL,
        "SynchronizationQueue" character varying(50),
        "IsPersistent" boolean NOT NULL,
        "MaximumAttempts" integer NOT NULL,
        "RetryDelaySeconds" integer NOT NULL,
        "IsEnabled" boolean NOT NULL,
        "ParametersJson" character varying(4000) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_Actions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Actions_ActionGroups_ActionGroupId" FOREIGN KEY ("ActionGroupId") REFERENCES machine."ActionGroups" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    CREATE INDEX "IX_ActionExecutions_ActionGroupId_CreatedAtUtc" ON machine."ActionExecutions" ("ActionGroupId", "CreatedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    CREATE INDEX "IX_ActionExecutions_Status_NextAttemptAtUtc" ON machine."ActionExecutions" ("Status", "NextAttemptAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    CREATE INDEX "IX_ActionExecutions_TenantId_CreatedAtUtc" ON machine."ActionExecutions" ("TenantId", "CreatedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    CREATE UNIQUE INDEX "IX_ActionGroupPoints_ActionGroupId_TagId" ON machine."ActionGroupPoints" ("ActionGroupId", "TagId") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    CREATE INDEX "IX_ActionGroupPoints_TagId" ON machine."ActionGroupPoints" ("TagId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    CREATE INDEX "IX_ActionGroups_EdgeGatewayId" ON machine."ActionGroups" ("EdgeGatewayId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    CREATE UNIQUE INDEX "IX_ActionGroups_TenantId_Code" ON machine."ActionGroups" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    CREATE UNIQUE INDEX "IX_Actions_ActionGroupId_Code" ON machine."Actions" ("ActionGroupId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223045341_MachineIntegrator') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261223045341_MachineIntegrator', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223060405_Models3D') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'models3d') THEN
            CREATE SCHEMA models3d;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223060405_Models3D') THEN
    CREATE TABLE models3d."Models" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "Revision" character varying(20) NOT NULL,
        "FileName" character varying(260) NOT NULL,
        "Format" character varying(50) NOT NULL,
        "SizeBytes" bigint NOT NULL,
        "ContentSha256" character varying(64) NOT NULL,
        "PartNames" character varying(8000) NOT NULL,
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
        CONSTRAINT "PK_Models" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223060405_Models3D') THEN
    CREATE TABLE models3d."Annotations" (
        "Id" uuid NOT NULL,
        "Model3DId" uuid NOT NULL,
        "StepNumber" integer NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Instruction" character varying(2000),
        "AnchorPosition" character varying(100),
        "HighlightPart" character varying(200),
        "CameraPosition" character varying(100),
        "CameraTarget" character varying(100),
        CONSTRAINT "PK_Annotations1" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Annotations_Models_Model3DId" FOREIGN KEY ("Model3DId") REFERENCES models3d."Models" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223060405_Models3D') THEN
    CREATE TABLE models3d."Contents" (
        "Id" uuid NOT NULL,
        "Model3DId" uuid NOT NULL,
        "Bytes" bytea NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Contents" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Contents_Models_Model3DId" FOREIGN KEY ("Model3DId") REFERENCES models3d."Models" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223060405_Models3D') THEN
    CREATE TABLE models3d."Links" (
        "Id" uuid NOT NULL,
        "Model3DId" uuid NOT NULL,
        "TargetKind" character varying(50) NOT NULL,
        "TargetCode" character varying(50) NOT NULL,
        CONSTRAINT "PK_Links" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Links_Models_Model3DId" FOREIGN KEY ("Model3DId") REFERENCES models3d."Models" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223060405_Models3D') THEN
    CREATE INDEX "IX_Annotations_Model3DId_StepNumber" ON models3d."Annotations" ("Model3DId", "StepNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223060405_Models3D') THEN
    CREATE INDEX "IX_Contents_Model3DId" ON models3d."Contents" ("Model3DId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223060405_Models3D') THEN
    CREATE UNIQUE INDEX "IX_Contents_TenantId_Model3DId" ON models3d."Contents" ("TenantId", "Model3DId") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223060405_Models3D') THEN
    CREATE UNIQUE INDEX "IX_Links_Model3DId_TargetKind_TargetCode" ON models3d."Links" ("Model3DId", "TargetKind", "TargetCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223060405_Models3D') THEN
    CREATE INDEX "IX_Links_TargetKind_TargetCode" ON models3d."Links" ("TargetKind", "TargetCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223060405_Models3D') THEN
    CREATE UNIQUE INDEX "IX_Models_TenantId_Code" ON models3d."Models" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223060405_Models3D') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261223060405_Models3D', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'reasoncodes') THEN
            CREATE SCHEMA reasoncodes;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    ALTER TABLE quality."Nonconformances" ADD "ReasonCodeId" uuid;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    ALTER TABLE production."Confirmations" ADD "ReworkReasonCodeId" uuid;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    ALTER TABLE production."Confirmations" ADD "ScrapReasonCodeId" uuid;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE TABLE reasoncodes."ReasonCodes" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "Category" character varying(50) NOT NULL,
        "ParentId" uuid,
        "ContextList" character varying(400) NOT NULL,
        "Severity" character varying(50) NOT NULL,
        "RequiresComment" boolean NOT NULL,
        "IsActive" boolean NOT NULL,
        "RetiredAtUtc" timestamp with time zone,
        "QualityAction" character varying(50) NOT NULL,
        "QualityDefectCodeId" uuid,
        "QualityMinimumQuantity" numeric(18,4) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ReasonCodes" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE TABLE reasoncodes."Usages" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ReasonCodeId" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Category" character varying(50) NOT NULL,
        "ParentCode" character varying(50),
        "Context" character varying(50) NOT NULL,
        "OccurredAtUtc" timestamp with time zone NOT NULL,
        "RecordedBy" character varying(256) NOT NULL,
        "Comment" character varying(500),
        "Quantity" numeric(18,4),
        "Minutes" numeric(18,2),
        "PlantId" uuid,
        "MaterialId" uuid,
        "MaterialLotId" uuid,
        "ProductionOrderId" uuid,
        "OrderOperationId" uuid,
        "MachineId" uuid,
        "MaintenanceWorkOrderId" uuid,
        "NonconformanceId" uuid,
        "SourceType" character varying(50),
        "SourceId" uuid,
        CONSTRAINT "PK_Usages" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE TABLE reasoncodes."Translations" (
        "Id" uuid NOT NULL,
        "ReasonCodeId" uuid NOT NULL,
        "Culture" character varying(10) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        CONSTRAINT "PK_Translations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Translations_ReasonCodes_ReasonCodeId" FOREIGN KEY ("ReasonCodeId") REFERENCES reasoncodes."ReasonCodes" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE INDEX "IX_Nonconformances_ReasonCodeId" ON quality."Nonconformances" ("ReasonCodeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE INDEX "IX_Confirmations_ScrapReasonCodeId" ON production."Confirmations" ("ScrapReasonCodeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE INDEX "IX_ReasonCodes_Category_IsActive" ON reasoncodes."ReasonCodes" ("Category", "IsActive");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE INDEX "IX_ReasonCodes_ParentId" ON reasoncodes."ReasonCodes" ("ParentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE UNIQUE INDEX "IX_ReasonCodes_TenantId_Code" ON reasoncodes."ReasonCodes" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE UNIQUE INDEX "IX_Translations_ReasonCodeId_Culture" ON reasoncodes."Translations" ("ReasonCodeId", "Culture");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE INDEX "IX_Usages_Category_OccurredAtUtc" ON reasoncodes."Usages" ("Category", "OccurredAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE INDEX "IX_Usages_MachineId" ON reasoncodes."Usages" ("MachineId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE INDEX "IX_Usages_NonconformanceId" ON reasoncodes."Usages" ("NonconformanceId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE INDEX "IX_Usages_ReasonCodeId_OccurredAtUtc" ON reasoncodes."Usages" ("ReasonCodeId", "OccurredAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE INDEX "IX_Usages_SourceType_SourceId" ON reasoncodes."Usages" ("SourceType", "SourceId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    CREATE INDEX "IX_Usages_TenantId_OccurredAtUtc" ON reasoncodes."Usages" ("TenantId", "OccurredAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223073653_ReasonCodes') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261223073653_ReasonCodes', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'modeldefects') THEN
            CREATE SCHEMA modeldefects;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE TABLE modeldefects."ComponentMappings" (
        "Id" uuid NOT NULL,
        "Model3DId" uuid NOT NULL,
        "PartName" character varying(200) NOT NULL,
        "TargetKind" character varying(50) NOT NULL,
        "TargetCode" character varying(50) NOT NULL,
        "TargetName" character varying(200),
        "Source" character varying(50) NOT NULL,
        "Notes" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ComponentMappings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ComponentMappings_Models_Model3DId" FOREIGN KEY ("Model3DId") REFERENCES models3d."Models" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE TABLE modeldefects."Defects" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "Model3DId" uuid NOT NULL,
        "PartName" character varying(200) NOT NULL,
        "MarkerPosition" character varying(100),
        "DefectCodeId" uuid,
        "DefectTypeCode" character varying(50) NOT NULL,
        "ReasonCode" character varying(50),
        "ReasonCodeId" uuid,
        "Severity" character varying(50) NOT NULL,
        "Quantity" numeric(18,3) NOT NULL,
        "Notes" character varying(2000),
        "OccurredAtUtc" timestamp with time zone NOT NULL,
        "Status" character varying(50) NOT NULL,
        "ReportedBy" character varying(256) NOT NULL,
        "ComponentKind" character varying(50),
        "ComponentCode" character varying(50),
        "ProductionOrderId" uuid,
        "ProductionOrderNumber" character varying(50),
        "MaterialLotId" uuid,
        "LotNumber" character varying(100),
        "SerialUnitId" uuid,
        "SerialNumber" character varying(100),
        "InspectionLotId" uuid,
        "NonconformanceId" uuid,
        "NonconformanceNumber" character varying(50),
        "ResolutionComment" character varying(1000),
        "ResolvedBy" character varying(256),
        "ResolvedAtUtc" timestamp with time zone,
        "HasPhoto" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Defects" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Defects_DefectCodes_DefectCodeId" FOREIGN KEY ("DefectCodeId") REFERENCES quality."DefectCodes" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Defects_Models_Model3DId" FOREIGN KEY ("Model3DId") REFERENCES models3d."Models" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Defects_Nonconformances_NonconformanceId" FOREIGN KEY ("NonconformanceId") REFERENCES quality."Nonconformances" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Defects_ReasonCodes_ReasonCodeId" FOREIGN KEY ("ReasonCodeId") REFERENCES reasoncodes."ReasonCodes" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE TABLE modeldefects."DefectPhotos" (
        "Id" uuid NOT NULL,
        "ModelDefectId" uuid NOT NULL,
        "ContentType" character varying(50) NOT NULL,
        "Bytes" bytea NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_DefectPhotos" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_DefectPhotos_Defects_ModelDefectId" FOREIGN KEY ("ModelDefectId") REFERENCES modeldefects."Defects" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE INDEX "IX_ComponentMappings_Model3DId" ON modeldefects."ComponentMappings" ("Model3DId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE INDEX "IX_ComponentMappings_TargetKind_TargetCode" ON modeldefects."ComponentMappings" ("TargetKind", "TargetCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE UNIQUE INDEX "IX_ComponentMappings_TenantId_Model3DId_PartName_TargetKind" ON modeldefects."ComponentMappings" ("TenantId", "Model3DId", "PartName", "TargetKind") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE INDEX "IX_DefectPhotos_ModelDefectId" ON modeldefects."DefectPhotos" ("ModelDefectId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE UNIQUE INDEX "IX_DefectPhotos_TenantId_ModelDefectId" ON modeldefects."DefectPhotos" ("TenantId", "ModelDefectId") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE INDEX "IX_Defects_DefectCodeId" ON modeldefects."Defects" ("DefectCodeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE INDEX "IX_Defects_LotNumber" ON modeldefects."Defects" ("LotNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE INDEX "IX_Defects_Model3DId_OccurredAtUtc" ON modeldefects."Defects" ("Model3DId", "OccurredAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE INDEX "IX_Defects_Model3DId_PartName" ON modeldefects."Defects" ("Model3DId", "PartName");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE INDEX "IX_Defects_NonconformanceId" ON modeldefects."Defects" ("NonconformanceId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE INDEX "IX_Defects_ProductionOrderNumber" ON modeldefects."Defects" ("ProductionOrderNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE INDEX "IX_Defects_ReasonCodeId" ON modeldefects."Defects" ("ReasonCodeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    CREATE UNIQUE INDEX "IX_Defects_TenantId_Number" ON modeldefects."Defects" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223075720_ModelDefects') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261223075720_ModelDefects', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    ALTER TABLE machine."Actions" DROP CONSTRAINT "PK_Actions";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'gpm') THEN
            CREATE SCHEMA gpm;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    ALTER TABLE machine."Actions" ADD CONSTRAINT "PK_Actions1" PRIMARY KEY ("Id");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE TABLE gpm."Actions" (
        "Id" uuid NOT NULL,
        "DeploymentPackageId" uuid NOT NULL,
        "ProjectCode" character varying(50) NOT NULL,
        "BuildNumber" integer NOT NULL,
        "EnvironmentId" uuid NOT NULL,
        "EnvironmentCode" character varying(50) NOT NULL,
        "Type" character varying(50) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "OptionsJson" text NOT NULL,
        "RequestedBy" character varying(200) NOT NULL,
        "RequestedAtUtc" timestamp with time zone NOT NULL,
        "ScheduledForUtc" timestamp with time zone,
        "DecidedBy" character varying(200),
        "DecidedAtUtc" timestamp with time zone,
        "DecisionComment" character varying(1000),
        "ProcessedAtUtc" timestamp with time zone,
        "ErrorDescription" character varying(1000),
        "RelatedActionId" uuid,
        "PrimaryNotifiedAtUtc" timestamp with time zone,
        "PrimaryNotificationNeeded" boolean NOT NULL,
        "RemoteReference" character varying(200),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Actions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE TABLE gpm."DeployedItems" (
        "Id" uuid NOT NULL,
        "Kind" character varying(50) NOT NULL,
        "ItemCode" character varying(50) NOT NULL,
        "ContentHash" character varying(100) NOT NULL,
        "ProjectCode" character varying(50) NOT NULL,
        "BuildNumber" integer NOT NULL,
        "SourceSite" character varying(50) NOT NULL,
        "DeployedAtUtc" timestamp with time zone NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_DeployedItems" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE TABLE gpm."EnvironmentBuilds" (
        "Id" uuid NOT NULL,
        "EnvironmentId" uuid NOT NULL,
        "ProjectCode" character varying(50) NOT NULL,
        "BuildNumber" integer NOT NULL,
        "DeployedAtUtc" timestamp with time zone NOT NULL,
        "DeployedBy" character varying(200) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_EnvironmentBuilds" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE TABLE gpm."Environments" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Kind" character varying(50) NOT NULL,
        "SiteName" character varying(100),
        "Region" character varying(100),
        "Address" character varying(500),
        "SecretName" character varying(100),
        "IsLocal" boolean NOT NULL,
        "IsPrimary" boolean NOT NULL,
        "RequiresApproval" boolean NOT NULL,
        "IsActive" boolean NOT NULL,
        "LastNotificationAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Environments" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE TABLE gpm."Packages" (
        "Id" uuid NOT NULL,
        "ProjectCode" character varying(50) NOT NULL,
        "ProjectName" character varying(200) NOT NULL,
        "BuildNumber" integer NOT NULL,
        "Method" character varying(50) NOT NULL,
        "Origin" character varying(50) NOT NULL,
        "SourceSite" character varying(50) NOT NULL,
        "ContentJson" text NOT NULL,
        "Checksum" character varying(100) NOT NULL,
        "SizeBytes" integer NOT NULL,
        "ItemCount" integer NOT NULL,
        "CaseReference" character varying(100),
        "Note" character varying(1000),
        "PackageCreatedBy" character varying(200) NOT NULL,
        "PackageCreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Packages" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE TABLE gpm."Projects" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(1000),
        "FolderPath" character varying(300),
        "OwnerSiteCode" character varying(50) NOT NULL,
        "IsImported" boolean NOT NULL,
        "LastBuildNumber" integer NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Projects" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE TABLE gpm."ItemResults" (
        "Id" uuid NOT NULL,
        "DeploymentActionId" uuid NOT NULL,
        "Kind" character varying(50) NOT NULL,
        "ItemCode" character varying(50) NOT NULL,
        "Outcome" character varying(50) NOT NULL,
        "Message" character varying(500) NOT NULL,
        "PreviousStateJson" text,
        CONSTRAINT "PK_ItemResults" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ItemResults_Actions_DeploymentActionId" FOREIGN KEY ("DeploymentActionId") REFERENCES gpm."Actions" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE TABLE gpm."PackageDependencies" (
        "Id" uuid NOT NULL,
        "DeploymentPackageId" uuid NOT NULL,
        "RequiredProjectCode" character varying(50) NOT NULL,
        "RequiredBuildNumber" integer NOT NULL,
        CONSTRAINT "PK_PackageDependencies" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PackageDependencies_Packages_DeploymentPackageId" FOREIGN KEY ("DeploymentPackageId") REFERENCES gpm."Packages" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE TABLE gpm."ProjectItems" (
        "Id" uuid NOT NULL,
        "DeploymentProjectId" uuid NOT NULL,
        "Kind" character varying(50) NOT NULL,
        "ItemCode" character varying(50) NOT NULL,
        "ItemName" character varying(200) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "IsAutomaticDependency" boolean NOT NULL,
        "LastPackagedHash" character varying(100),
        "LastPackagedBuild" integer,
        CONSTRAINT "PK_ProjectItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProjectItems_Projects_DeploymentProjectId" FOREIGN KEY ("DeploymentProjectId") REFERENCES gpm."Projects" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE TABLE gpm."ProjectRequirements" (
        "Id" uuid NOT NULL,
        "DeploymentProjectId" uuid NOT NULL,
        "RequiredProjectCode" character varying(50) NOT NULL,
        CONSTRAINT "PK_ProjectRequirements" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProjectRequirements_Projects_DeploymentProjectId" FOREIGN KEY ("DeploymentProjectId") REFERENCES gpm."Projects" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE INDEX "IX_Actions_DeploymentPackageId" ON gpm."Actions" ("DeploymentPackageId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE INDEX "IX_Actions_TenantId_EnvironmentId_ProjectCode_RequestedAtUtc" ON gpm."Actions" ("TenantId", "EnvironmentId", "ProjectCode", "RequestedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE INDEX "IX_Actions_TenantId_Status_ScheduledForUtc" ON gpm."Actions" ("TenantId", "Status", "ScheduledForUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE UNIQUE INDEX "IX_DeployedItems_TenantId_Kind_ItemCode" ON gpm."DeployedItems" ("TenantId", "Kind", "ItemCode") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE UNIQUE INDEX "IX_EnvironmentBuilds_TenantId_EnvironmentId_ProjectCode" ON gpm."EnvironmentBuilds" ("TenantId", "EnvironmentId", "ProjectCode") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE UNIQUE INDEX "IX_Environments_TenantId_Code" ON gpm."Environments" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE INDEX "IX_ItemResults_DeploymentActionId" ON gpm."ItemResults" ("DeploymentActionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE UNIQUE INDEX "IX_PackageDependencies_DeploymentPackageId_RequiredProjectCode~" ON gpm."PackageDependencies" ("DeploymentPackageId", "RequiredProjectCode", "RequiredBuildNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE UNIQUE INDEX "IX_Packages_TenantId_ProjectCode_BuildNumber_SourceSite" ON gpm."Packages" ("TenantId", "ProjectCode", "BuildNumber", "SourceSite") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE UNIQUE INDEX "IX_ProjectItems_DeploymentProjectId_Kind_ItemCode" ON gpm."ProjectItems" ("DeploymentProjectId", "Kind", "ItemCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE UNIQUE INDEX "IX_ProjectRequirements_DeploymentProjectId_RequiredProjectCode" ON gpm."ProjectRequirements" ("DeploymentProjectId", "RequiredProjectCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    CREATE UNIQUE INDEX "IX_Projects_TenantId_Code" ON gpm."Projects" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223080501_GlobalProcessManager') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261223080501_GlobalProcessManager', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223160135_OrderManagement') THEN
    ALTER TABLE production."ProductionOrders" ADD "ArchivedAtUtc" timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223160135_OrderManagement') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261223160135_OrderManagement', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223163049_OrderSource') THEN
    ALTER TABLE production."ProductionOrders" ADD "Source" character varying(50) NOT NULL DEFAULT 'Mes';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261223163049_OrderSource') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261223163049_OrderSource', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224151823_ServiceHub') THEN
    CREATE TABLE gpm."ServiceEvents" (
        "Id" uuid NOT NULL,
        "ServiceId" uuid NOT NULL,
        "Kind" character varying(30) NOT NULL,
        "IsSuccess" boolean NOT NULL,
        "Message" character varying(500) NOT NULL,
        "OccurredAtUtc" timestamp with time zone NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ServiceEvents" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224151823_ServiceHub') THEN
    CREATE TABLE gpm."Services" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Kind" character varying(50) NOT NULL,
        "BaseAddress" character varying(500) NOT NULL,
        "HealthPath" character varying(200) NOT NULL,
        "EnvironmentId" uuid,
        "SecretName" character varying(100),
        "AcceptsPackages" boolean NOT NULL,
        "IsActive" boolean NOT NULL,
        "Health" character varying(50) NOT NULL,
        "Version" character varying(100),
        "LastCheckedAtUtc" timestamp with time zone,
        "LastHealthyAtUtc" timestamp with time zone,
        "LastReportAtUtc" timestamp with time zone,
        "ConsecutiveFailures" integer NOT NULL,
        "LastError" character varying(500),
        "ReportedBuilds" character varying(4000),
        "HasReportedBuilds" boolean NOT NULL,
        "LastPushAtUtc" timestamp with time zone,
        "LastPushResult" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Services" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224151823_ServiceHub') THEN
    CREATE INDEX "IX_ServiceEvents_TenantId_ServiceId_OccurredAtUtc" ON gpm."ServiceEvents" ("TenantId", "ServiceId", "OccurredAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224151823_ServiceHub') THEN
    CREATE UNIQUE INDEX "IX_Services_TenantId_Code" ON gpm."Services" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224151823_ServiceHub') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261224151823_ServiceHub', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224153056_Rework') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'rework') THEN
            CREATE SCHEMA rework;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224153056_Rework') THEN
    CREATE TABLE rework."Orders" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "ProblemDescription" character varying(1000) NOT NULL,
        "Quantity" numeric(18,3) NOT NULL,
        "ReasonCode" character varying(50),
        "ReasonCodeId" uuid,
        "ProductionOrderId" uuid,
        "ProductionOrderNumber" character varying(50),
        "MaterialId" uuid,
        "MaterialCode" character varying(50),
        "SerialUnitId" uuid,
        "SerialNumber" character varying(100),
        "MaterialLotId" uuid,
        "LotNumber" character varying(100),
        "Status" character varying(50) NOT NULL,
        "Disposition" character varying(50),
        "DispositionNotes" character varying(1000),
        "DecidedBy" character varying(256),
        "DecidedAtUtc" timestamp with time zone,
        "AttemptNumber" integer NOT NULL,
        "MaximumAttempts" integer NOT NULL,
        "ReportedBy" character varying(256) NOT NULL,
        "ReportedAtUtc" timestamp with time zone NOT NULL,
        "ClosedAtUtc" timestamp with time zone,
        "ClosingNotes" character varying(1000),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Orders" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224153056_Rework') THEN
    CREATE TABLE rework."Steps" (
        "Id" uuid NOT NULL,
        "ReworkOrderId" uuid NOT NULL,
        "AttemptNumber" integer NOT NULL,
        "Sequence" integer NOT NULL,
        "Instruction" character varying(500) NOT NULL,
        "CompletedAtUtc" timestamp with time zone,
        "CompletedBy" character varying(256),
        "ResultNotes" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_Steps" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Steps_Orders_ReworkOrderId" FOREIGN KEY ("ReworkOrderId") REFERENCES rework."Orders" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224153056_Rework') THEN
    CREATE INDEX "IX_Orders_ProductionOrderId" ON rework."Orders" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224153056_Rework') THEN
    CREATE INDEX "IX_Orders_SerialUnitId" ON rework."Orders" ("SerialUnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224153056_Rework') THEN
    CREATE INDEX "IX_Orders_Status" ON rework."Orders" ("Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224153056_Rework') THEN
    CREATE UNIQUE INDEX "IX_Orders_TenantId_Number" ON rework."Orders" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224153056_Rework') THEN
    CREATE UNIQUE INDEX "IX_Steps_ReworkOrderId_AttemptNumber_Sequence" ON rework."Steps" ("ReworkOrderId", "AttemptNumber", "Sequence");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224153056_Rework') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261224153056_Rework', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224154412_Kitting') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'kitting') THEN
            CREATE SCHEMA kitting;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224154412_Kitting') THEN
    CREATE TABLE kitting."Kits" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "ProductionOrderId" uuid NOT NULL,
        "ProductionOrderNumber" character varying(50) NOT NULL,
        "StagingArea" character varying(100),
        "RequiredByUtc" timestamp with time zone,
        "Status" character varying(50) NOT NULL,
        "IssuedAtUtc" timestamp with time zone,
        "CancelReason" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Kits" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224154412_Kitting') THEN
    CREATE TABLE kitting."KitLines" (
        "Id" uuid NOT NULL,
        "KitId" uuid NOT NULL,
        "ComponentId" uuid NOT NULL,
        "ItemNumber" integer NOT NULL,
        "MaterialId" uuid NOT NULL,
        "MaterialCode" character varying(50) NOT NULL,
        "MaterialName" character varying(200) NOT NULL,
        "RequiredQuantity" numeric(18,4) NOT NULL,
        "UomCode" character varying(20) NOT NULL,
        "IsLotControlled" boolean NOT NULL,
        "ShortQuantityAtCreation" numeric(18,4) NOT NULL,
        "IsBackflushed" boolean NOT NULL,
        "PickedQuantity" numeric(18,4) NOT NULL,
        "FromStorageLocationId" uuid,
        "LotId" uuid,
        "LotNumber" character varying(100),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_KitLines" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_KitLines_Kits_KitId" FOREIGN KEY ("KitId") REFERENCES kitting."Kits" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224154412_Kitting') THEN
    CREATE UNIQUE INDEX "IX_KitLines_KitId_ComponentId" ON kitting."KitLines" ("KitId", "ComponentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224154412_Kitting') THEN
    CREATE INDEX "IX_Kits_ProductionOrderId" ON kitting."Kits" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224154412_Kitting') THEN
    CREATE INDEX "IX_Kits_Status" ON kitting."Kits" ("Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224154412_Kitting') THEN
    CREATE UNIQUE INDEX "IX_Kits_TenantId_Number" ON kitting."Kits" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224154412_Kitting') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261224154412_Kitting', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224155845_Serialization') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'serialization') THEN
            CREATE SCHEMA serialization;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224155845_Serialization') THEN
    CREATE TABLE serialization."DefectGranularityRules" (
        "Id" uuid NOT NULL,
        "Scope" character varying(50) NOT NULL,
        "ScopeId" uuid NOT NULL,
        "Granularity" character varying(50) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_DefectGranularityRules" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224155845_Serialization') THEN
    CREATE TABLE serialization."Schemes" (
        "Id" uuid NOT NULL,
        "MaterialId" uuid NOT NULL,
        "Pattern" character varying(100) NOT NULL,
        "SequenceLength" integer NOT NULL,
        "StartAt" integer NOT NULL,
        "ResetPolicy" character varying(50) NOT NULL,
        "NextSequence" bigint NOT NULL,
        "PeriodKey" character varying(20),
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
        CONSTRAINT "PK_Schemes" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224155845_Serialization') THEN
    CREATE UNIQUE INDEX "IX_DefectGranularityRules_TenantId_Scope_ScopeId" ON serialization."DefectGranularityRules" ("TenantId", "Scope", "ScopeId") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224155845_Serialization') THEN
    CREATE UNIQUE INDEX "IX_Schemes_TenantId_MaterialId" ON serialization."Schemes" ("TenantId", "MaterialId") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224155845_Serialization') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261224155845_Serialization', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224164217_Shipping') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'shipping') THEN
            CREATE SCHEMA shipping;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224164217_Shipping') THEN
    CREATE TABLE shipping."PackUnits" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "Kind" character varying(50) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "Note" character varying(500),
        "ParentId" uuid,
        "ShipmentId" uuid,
        "MaterialId" uuid,
        "MaterialCode" character varying(50),
        "Quantity" numeric(18,4) NOT NULL,
        "ClosedAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_PackUnits" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224164217_Shipping') THEN
    CREATE TABLE shipping."Shipments" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "CustomerId" uuid,
        "CustomerCode" character varying(50),
        "Carrier" character varying(100),
        "Reference" character varying(100),
        "TrackingNumber" character varying(100),
        "ShippedAtUtc" timestamp with time zone,
        "ShippedBy" character varying(256),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Shipments" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224164217_Shipping') THEN
    CREATE TABLE shipping."PackedSerials" (
        "Id" uuid NOT NULL,
        "PackUnitId" uuid NOT NULL,
        "SerialUnitId" uuid NOT NULL,
        "SerialNumber" character varying(50) NOT NULL,
        "MaterialCode" character varying(50) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_PackedSerials" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PackedSerials_PackUnits_PackUnitId" FOREIGN KEY ("PackUnitId") REFERENCES shipping."PackUnits" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224164217_Shipping') THEN
    CREATE UNIQUE INDEX "IX_PackedSerials_PackUnitId_SerialUnitId" ON shipping."PackedSerials" ("PackUnitId", "SerialUnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224164217_Shipping') THEN
    CREATE INDEX "IX_PackedSerials_SerialUnitId" ON shipping."PackedSerials" ("SerialUnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224164217_Shipping') THEN
    CREATE INDEX "IX_PackUnits_ParentId" ON shipping."PackUnits" ("ParentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224164217_Shipping') THEN
    CREATE INDEX "IX_PackUnits_ShipmentId" ON shipping."PackUnits" ("ShipmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224164217_Shipping') THEN
    CREATE UNIQUE INDEX "IX_PackUnits_TenantId_Number" ON shipping."PackUnits" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224164217_Shipping') THEN
    CREATE INDEX "IX_Shipments_Status" ON shipping."Shipments" ("Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224164217_Shipping') THEN
    CREATE UNIQUE INDEX "IX_Shipments_TenantId_Number" ON shipping."Shipments" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224164217_Shipping') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261224164217_Shipping', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'recipes') THEN
            CREATE SCHEMA recipes;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE TABLE recipes."Batches" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "RecipeId" uuid NOT NULL,
        "RecipeCode" character varying(50) NOT NULL,
        "RecipeRevision" character varying(50) NOT NULL,
        "ProductMaterialCode" character varying(50) NOT NULL,
        "PlannedQuantity" numeric(18,4) NOT NULL,
        "ActualQuantity" numeric(18,4),
        "UomCode" character varying(20) NOT NULL,
        "ProductionOrderNumber" character varying(50),
        "ProductLotNumber" character varying(50),
        "Status" character varying(50) NOT NULL,
        "StartedAtUtc" timestamp with time zone,
        "FinishedAtUtc" timestamp with time zone,
        "DeviationCount" integer NOT NULL,
        "AbortReason" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Batches" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE TABLE recipes."Recipes" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Revision" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "ProductMaterialId" uuid NOT NULL,
        "ProductMaterialCode" character varying(50) NOT NULL,
        "BatchSize" numeric(18,4) NOT NULL,
        "UomCode" character varying(20) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "ReleasedAtUtc" timestamp with time zone,
        "ReleasedBy" character varying(256),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_Recipes" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE TABLE recipes."BatchIngredients" (
        "Id" uuid NOT NULL,
        "BatchId" uuid NOT NULL,
        "MaterialId" uuid NOT NULL,
        "MaterialCode" character varying(50) NOT NULL,
        "PlannedQuantity" numeric(18,4) NOT NULL,
        "TolerancePercent" numeric(9,4) NOT NULL,
        "ActualQuantity" numeric(18,4),
        "LotNumber" character varying(50),
        "DeviationNote" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_BatchIngredients" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_BatchIngredients_Batches_BatchId" FOREIGN KEY ("BatchId") REFERENCES recipes."Batches" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE TABLE recipes."BatchPhases" (
        "Id" uuid NOT NULL,
        "BatchId" uuid NOT NULL,
        "Sequence" integer NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Instruction" character varying(1000),
        "Status" character varying(50) NOT NULL,
        "StartedAtUtc" timestamp with time zone,
        "StartedBy" character varying(256),
        "CompletedAtUtc" timestamp with time zone,
        "CompletedBy" character varying(256),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_BatchPhases" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_BatchPhases_Batches_BatchId" FOREIGN KEY ("BatchId") REFERENCES recipes."Batches" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE TABLE recipes."RecipeIngredients" (
        "Id" uuid NOT NULL,
        "RecipeId" uuid NOT NULL,
        "MaterialId" uuid NOT NULL,
        "MaterialCode" character varying(50) NOT NULL,
        "QuantityPerBatch" numeric(18,4) NOT NULL,
        "TolerancePercent" numeric(9,4) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_RecipeIngredients" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RecipeIngredients_Recipes_RecipeId" FOREIGN KEY ("RecipeId") REFERENCES recipes."Recipes" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE TABLE recipes."RecipePhases" (
        "Id" uuid NOT NULL,
        "RecipeId" uuid NOT NULL,
        "Sequence" integer NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Instruction" character varying(1000),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_RecipePhases" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RecipePhases_Recipes_RecipeId" FOREIGN KEY ("RecipeId") REFERENCES recipes."Recipes" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE TABLE recipes."BatchValues" (
        "Id" uuid NOT NULL,
        "PhaseId" uuid NOT NULL,
        "Name" character varying(100) NOT NULL,
        "Unit" character varying(20),
        "Target" numeric(18,4),
        "Minimum" numeric(18,4),
        "Maximum" numeric(18,4),
        "IsCritical" boolean NOT NULL,
        "ActualValue" numeric(18,4),
        "InSpecification" boolean,
        "DeviationNote" character varying(500),
        "RecordedBy" character varying(256),
        "RecordedAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_BatchValues" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_BatchValues_BatchPhases_PhaseId" FOREIGN KEY ("PhaseId") REFERENCES recipes."BatchPhases" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE TABLE recipes."RecipeParameters" (
        "Id" uuid NOT NULL,
        "PhaseId" uuid NOT NULL,
        "Name" character varying(100) NOT NULL,
        "Unit" character varying(20),
        "Target" numeric(18,4),
        "Minimum" numeric(18,4),
        "Maximum" numeric(18,4),
        "IsCritical" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_RecipeParameters" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RecipeParameters_RecipePhases_PhaseId" FOREIGN KEY ("PhaseId") REFERENCES recipes."RecipePhases" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE INDEX "IX_Batches_Status" ON recipes."Batches" ("Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE UNIQUE INDEX "IX_Batches_TenantId_Number" ON recipes."Batches" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE INDEX "IX_BatchIngredients_BatchId" ON recipes."BatchIngredients" ("BatchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE UNIQUE INDEX "IX_BatchPhases_BatchId_Sequence" ON recipes."BatchPhases" ("BatchId", "Sequence");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE INDEX "IX_BatchValues_PhaseId" ON recipes."BatchValues" ("PhaseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE INDEX "IX_RecipeIngredients_RecipeId" ON recipes."RecipeIngredients" ("RecipeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE INDEX "IX_RecipeParameters_PhaseId" ON recipes."RecipeParameters" ("PhaseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE UNIQUE INDEX "IX_RecipePhases_RecipeId_Sequence" ON recipes."RecipePhases" ("RecipeId", "Sequence");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    CREATE UNIQUE INDEX "IX_Recipes_TenantId_Code_Revision" ON recipes."Recipes" ("TenantId", "Code", "Revision") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261224165155_Recipes') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261224165155_Recipes', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225113306_Energy') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'energy') THEN
            CREATE SCHEMA energy;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225113306_Energy') THEN
    CREATE TABLE energy."EmissionFactors" (
        "Id" uuid NOT NULL,
        "EnergyType" character varying(50) NOT NULL,
        "UomCode" character varying(20) NOT NULL,
        "KilogramsCo2PerUnit" numeric(18,6) NOT NULL,
        "ValidFromUtc" timestamp with time zone NOT NULL,
        "Source" character varying(200),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_EmissionFactors" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225113306_Energy') THEN
    CREATE TABLE energy."EnergyMeters" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "EnergyType" character varying(50) NOT NULL,
        "UomCode" character varying(20) NOT NULL,
        "EquipmentCode" character varying(50),
        "ProductionLineCode" character varying(50),
        "IsActive" boolean NOT NULL,
        "LastReadingValue" numeric(18,4),
        "LastReadingAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_EnergyMeters" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225113306_Energy') THEN
    CREATE TABLE energy."EnergyReadings" (
        "Id" uuid NOT NULL,
        "MeterId" uuid NOT NULL,
        "ReadingAtUtc" timestamp with time zone NOT NULL,
        "ReadingValue" numeric(18,4) NOT NULL,
        "Consumption" numeric(18,4) NOT NULL,
        "MeterWasReplaced" boolean NOT NULL,
        "ProductionOrderNumber" character varying(50),
        "RecordedBy" character varying(256),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_EnergyReadings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_EnergyReadings_EnergyMeters_MeterId" FOREIGN KEY ("MeterId") REFERENCES energy."EnergyMeters" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225113306_Energy') THEN
    CREATE INDEX "IX_EmissionFactors_EnergyType_UomCode_ValidFromUtc" ON energy."EmissionFactors" ("EnergyType", "UomCode", "ValidFromUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225113306_Energy') THEN
    CREATE UNIQUE INDEX "IX_EnergyMeters_TenantId_Code" ON energy."EnergyMeters" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225113306_Energy') THEN
    CREATE INDEX "IX_EnergyReadings_MeterId_ReadingAtUtc" ON energy."EnergyReadings" ("MeterId", "ReadingAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225113306_Energy') THEN
    CREATE INDEX "IX_EnergyReadings_ProductionOrderNumber" ON energy."EnergyReadings" ("ProductionOrderNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225113306_Energy') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261225113306_Energy', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225113928_SupplierQuality') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'supplierquality') THEN
            CREATE SCHEMA supplierquality;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225113928_SupplierQuality') THEN
    CREATE TABLE supplierquality."SupplierCorrectiveActions" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "SupplierId" uuid NOT NULL,
        "SupplierCode" character varying(50) NOT NULL,
        "NonconformanceId" uuid,
        "Title" character varying(200) NOT NULL,
        "Description" character varying(2000),
        "Status" character varying(50) NOT NULL,
        "RequestedAtUtc" timestamp with time zone NOT NULL,
        "RequestedBy" character varying(256) NOT NULL,
        "DueAtUtc" timestamp with time zone NOT NULL,
        "RootCause" character varying(2000),
        "SupplierAction" character varying(2000),
        "ResponseReceivedAtUtc" timestamp with time zone,
        "WasEffective" boolean,
        "ClosingComment" character varying(1000),
        "ClosedBy" character varying(256),
        "ClosedAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_SupplierCorrectiveActions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225113928_SupplierQuality') THEN
    CREATE INDEX "IX_SupplierCorrectiveActions_SupplierId_Status" ON supplierquality."SupplierCorrectiveActions" ("SupplierId", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225113928_SupplierQuality') THEN
    CREATE UNIQUE INDEX "IX_SupplierCorrectiveActions_TenantId_Number" ON supplierquality."SupplierCorrectiveActions" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225113928_SupplierQuality') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261225113928_SupplierQuality', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225114721_DocumentControl') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'documents') THEN
            CREATE SCHEMA documents;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225114721_DocumentControl') THEN
    CREATE TABLE documents."ControlledDocuments" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Category" character varying(50) NOT NULL,
        "OwnerName" character varying(256) NOT NULL,
        "RequiresAcknowledgement" boolean NOT NULL,
        "ReviewIntervalMonths" integer,
        "IsObsolete" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ControlledDocuments" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225114721_DocumentControl') THEN
    CREATE TABLE documents."DocumentAcknowledgements" (
        "Id" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "RevisionId" uuid NOT NULL,
        "RevisionNumber" integer NOT NULL,
        "UserName" character varying(256) NOT NULL,
        "AcknowledgedAtUtc" timestamp with time zone NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_DocumentAcknowledgements" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225114721_DocumentControl') THEN
    CREATE TABLE documents."DocumentRevisions" (
        "Id" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "Number" integer NOT NULL,
        "ContentReference" character varying(500) NOT NULL,
        "ChangeSummary" character varying(1000) NOT NULL,
        "Author" character varying(256) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "Status" character varying(50) NOT NULL,
        "ApprovedBy" character varying(256),
        "EffectiveFromUtc" timestamp with time zone,
        "RejectionReason" character varying(1000),
        "ObsoleteReason" character varying(500),
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_DocumentRevisions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_DocumentRevisions_ControlledDocuments_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES documents."ControlledDocuments" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225114721_DocumentControl') THEN
    CREATE UNIQUE INDEX "IX_ControlledDocuments_TenantId_Code" ON documents."ControlledDocuments" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225114721_DocumentControl') THEN
    CREATE INDEX "IX_DocumentAcknowledgements_DocumentId" ON documents."DocumentAcknowledgements" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225114721_DocumentControl') THEN
    CREATE UNIQUE INDEX "IX_DocumentAcknowledgements_RevisionId_UserName" ON documents."DocumentAcknowledgements" ("RevisionId", "UserName") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225114721_DocumentControl') THEN
    CREATE UNIQUE INDEX "IX_DocumentRevisions_DocumentId_Number" ON documents."DocumentRevisions" ("DocumentId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225114721_DocumentControl') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261225114721_DocumentControl', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225120531_CustomItemsAndProjects') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'custom') THEN
            CREATE SCHEMA custom;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225120531_CustomItemsAndProjects') THEN
    CREATE TABLE custom."CustomDefinitions" (
        "Id" uuid NOT NULL,
        "Kind" character varying(50) NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Description" character varying(2000),
        "Status" character varying(50) NOT NULL,
        "IsActive" boolean NOT NULL,
        "DraftJson" text NOT NULL,
        "PublishedJson" text,
        "DraftRevision" integer NOT NULL,
        "PublishedRevision" integer NOT NULL,
        "LastEditedBy" character varying(256) NOT NULL,
        "PublishedBy" character varying(256),
        "PublishedAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_CustomDefinitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225120531_CustomItemsAndProjects') THEN
    CREATE TABLE custom."CustomProjectEnablements" (
        "Id" uuid NOT NULL,
        "ProjectCode" character varying(50) NOT NULL,
        "PlantId" uuid,
        "EnabledBy" character varying(256) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_CustomProjectEnablements" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225120531_CustomItemsAndProjects') THEN
    CREATE TABLE custom."CustomTableRows" (
        "Id" uuid NOT NULL,
        "CustomTableId" uuid NOT NULL,
        "DataJson" text NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_CustomTableRows" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_CustomTableRows_CustomDefinitions_CustomTableId" FOREIGN KEY ("CustomTableId") REFERENCES custom."CustomDefinitions" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225120531_CustomItemsAndProjects') THEN
    CREATE UNIQUE INDEX "IX_CustomDefinitions_TenantId_Kind_Code" ON custom."CustomDefinitions" ("TenantId", "Kind", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225120531_CustomItemsAndProjects') THEN
    CREATE INDEX "IX_CustomProjectEnablements_TenantId_ProjectCode_PlantId" ON custom."CustomProjectEnablements" ("TenantId", "ProjectCode", "PlantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225120531_CustomItemsAndProjects') THEN
    CREATE INDEX "IX_CustomTableRows_CustomTableId" ON custom."CustomTableRows" ("CustomTableId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225120531_CustomItemsAndProjects') THEN
    CREATE INDEX "IX_CustomTableRows_TenantId_CustomTableId_CreatedAtUtc" ON custom."CustomTableRows" ("TenantId", "CustomTableId", "CreatedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225120531_CustomItemsAndProjects') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261225120531_CustomItemsAndProjects', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225145630_OrganizationAccessAndWorkingContext') THEN
    CREATE TABLE security."OrganizationAccessGrants" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "SubjectKind" character varying(50) NOT NULL,
        "SubjectId" uuid NOT NULL,
        "Level" character varying(50) NOT NULL,
        "UnitId" uuid NOT NULL,
        CONSTRAINT "PK_OrganizationAccessGrants" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225145630_OrganizationAccessAndWorkingContext') THEN
    CREATE TABLE security."UserWorkingContexts" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "CompanyId" uuid,
        "PlantId" uuid,
        "FactoryId" uuid,
        CONSTRAINT "PK_UserWorkingContexts" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225145630_OrganizationAccessAndWorkingContext') THEN
    CREATE UNIQUE INDEX "IX_OrganizationAccessGrants_SubjectKind_SubjectId_UnitId" ON security."OrganizationAccessGrants" ("SubjectKind", "SubjectId", "UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225145630_OrganizationAccessAndWorkingContext') THEN
    CREATE INDEX "IX_OrganizationAccessGrants_TenantId_SubjectKind_SubjectId" ON security."OrganizationAccessGrants" ("TenantId", "SubjectKind", "SubjectId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225145630_OrganizationAccessAndWorkingContext') THEN
    CREATE UNIQUE INDEX "IX_UserWorkingContexts_TenantId_UserId" ON security."UserWorkingContexts" ("TenantId", "UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261225145630_OrganizationAccessAndWorkingContext') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261225145630_OrganizationAccessAndWorkingContext', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'wms') THEN
            CREATE SCHEMA wms;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE TABLE wms."CountSessions" (
        "Id" uuid NOT NULL,
        "SessionNumber" character varying(50) NOT NULL,
        "PlantId" uuid NOT NULL,
        "WarehouseId" uuid,
        "StorageLocationId" uuid,
        "IsBlind" boolean NOT NULL,
        "TolerancePercent" numeric(9,4) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "PostedAtUtc" timestamp with time zone,
        "PostedBy" character varying(256),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_CountSessions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE TABLE wms."InboundDeliveries" (
        "Id" uuid NOT NULL,
        "DeliveryNumber" character varying(50) NOT NULL,
        "PlantId" uuid NOT NULL,
        "ReceivingLocationId" uuid NOT NULL,
        "SupplierName" character varying(200),
        "ReferenceNumber" character varying(100),
        "ExpectedOnUtc" timestamp with time zone,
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
        CONSTRAINT "PK_InboundDeliveries" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE TABLE wms."PickLists" (
        "Id" uuid NOT NULL,
        "PickListNumber" character varying(50) NOT NULL,
        "PlantId" uuid NOT NULL,
        "DestinationLocationId" uuid NOT NULL,
        "ProductionOrderId" uuid,
        "OrderNumber" character varying(50),
        "Status" character varying(50) NOT NULL,
        "ShortQuantity" numeric(18,6) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_PickLists" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE TABLE wms."PutawayRules" (
        "Id" uuid NOT NULL,
        "MaterialId" uuid NOT NULL,
        "StorageLocationId" uuid NOT NULL,
        "Priority" integer NOT NULL,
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
        CONSTRAINT "PK_PutawayRules" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE TABLE wms."ReplenishmentRules" (
        "Id" uuid NOT NULL,
        "MaterialId" uuid NOT NULL,
        "TargetLocationId" uuid NOT NULL,
        "MinimumQuantity" numeric(18,6) NOT NULL,
        "MaximumQuantity" numeric(18,6) NOT NULL,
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
        CONSTRAINT "PK_ReplenishmentRules" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE TABLE wms."WarehouseTasks" (
        "Id" uuid NOT NULL,
        "TaskNumber" character varying(50) NOT NULL,
        "Type" character varying(50) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "MaterialId" uuid NOT NULL,
        "LotId" uuid,
        "Quantity" numeric(18,6) NOT NULL,
        "FromLocationId" uuid NOT NULL,
        "ToLocationId" uuid NOT NULL,
        "Priority" integer NOT NULL,
        "SourceReference" character varying(100),
        "PickListId" uuid,
        "InboundDeliveryId" uuid,
        "AssignedTo" character varying(256),
        "CompletedAtUtc" timestamp with time zone,
        "CompletedBy" character varying(256),
        "Notes" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_WarehouseTasks" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE TABLE wms."CountLines" (
        "Id" uuid NOT NULL,
        "SessionId" uuid NOT NULL,
        "MaterialId" uuid NOT NULL,
        "LotId" uuid,
        "StorageLocationId" uuid NOT NULL,
        "BookQuantity" numeric(18,6) NOT NULL,
        "CountedQuantity" numeric(18,6),
        "CountedBy" character varying(256),
        "CountedAtUtc" timestamp with time zone,
        "CountAttempts" integer NOT NULL,
        "IsPosted" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_CountLines" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_CountLines_CountSessions_SessionId" FOREIGN KEY ("SessionId") REFERENCES wms."CountSessions" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE TABLE wms."InboundDeliveryLines" (
        "Id" uuid NOT NULL,
        "DeliveryId" uuid NOT NULL,
        "LineNumber" integer NOT NULL,
        "MaterialId" uuid NOT NULL,
        "ExpectedQuantity" numeric(18,6) NOT NULL,
        "ReceivedQuantity" numeric(18,6) NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_InboundDeliveryLines" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_InboundDeliveryLines_InboundDeliveries_DeliveryId" FOREIGN KEY ("DeliveryId") REFERENCES wms."InboundDeliveries" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE INDEX "IX_CountLines_SessionId" ON wms."CountLines" ("SessionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE UNIQUE INDEX "IX_CountSessions_TenantId_SessionNumber" ON wms."CountSessions" ("TenantId", "SessionNumber") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE INDEX "IX_InboundDeliveries_Status" ON wms."InboundDeliveries" ("Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE UNIQUE INDEX "IX_InboundDeliveries_TenantId_DeliveryNumber" ON wms."InboundDeliveries" ("TenantId", "DeliveryNumber") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE INDEX "IX_InboundDeliveryLines_DeliveryId" ON wms."InboundDeliveryLines" ("DeliveryId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE INDEX "IX_PickLists_ProductionOrderId" ON wms."PickLists" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE UNIQUE INDEX "IX_PickLists_TenantId_PickListNumber" ON wms."PickLists" ("TenantId", "PickListNumber") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE INDEX "IX_PutawayRules_MaterialId_Priority" ON wms."PutawayRules" ("MaterialId", "Priority");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE INDEX "IX_ReplenishmentRules_MaterialId_TargetLocationId" ON wms."ReplenishmentRules" ("MaterialId", "TargetLocationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE INDEX "IX_WarehouseTasks_PickListId" ON wms."WarehouseTasks" ("PickListId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE INDEX "IX_WarehouseTasks_Status_Type" ON wms."WarehouseTasks" ("Status", "Type");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    CREATE UNIQUE INDEX "IX_WarehouseTasks_TenantId_TaskNumber" ON wms."WarehouseTasks" ("TenantId", "TaskNumber") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226124509_WarehouseManagement') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261226124509_WarehouseManagement', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226131411_GatewayIntegratorMode') THEN
    ALTER TABLE machine."EdgeGateways" ADD "IntegratorMode" character varying(50) NOT NULL DEFAULT 'Server';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226131411_GatewayIntegratorMode') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261226131411_GatewayIntegratorMode', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'shop') THEN
            CREATE SCHEMA shop;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE TABLE shop."ActivityCodes" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "IsProductive" boolean NOT NULL,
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
        CONSTRAINT "PK_ActivityCodes" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE TABLE shop."AttendanceRecords" (
        "Id" uuid NOT NULL,
        "UserName" character varying(256) NOT NULL,
        "PlantId" uuid,
        "ActivityCodeId" uuid,
        "ProductionOrderNumber" character varying(50),
        "ClockInUtc" timestamp with time zone NOT NULL,
        "ClockOutUtc" timestamp with time zone,
        "Status" character varying(50) NOT NULL,
        "ApprovedBy" character varying(256),
        "CorrectionReason" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_AttendanceRecords" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE TABLE shop."LabelPrinters" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Language" character varying(50) NOT NULL,
        "Host" character varying(200),
        "Port" integer,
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
        CONSTRAINT "PK_LabelPrinters" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE TABLE shop."LabelPrintJobs" (
        "Id" uuid NOT NULL,
        "TemplateId" uuid NOT NULL,
        "PrinterId" uuid NOT NULL,
        "SubjectKey" character varying(200) NOT NULL,
        "Content" character varying(8000) NOT NULL,
        "Copies" integer NOT NULL,
        "RequestedBy" character varying(256) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "Error" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_LabelPrintJobs" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE TABLE shop."LabelTemplates" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Subject" character varying(50) NOT NULL,
        "Language" character varying(50) NOT NULL,
        "Body" character varying(8000) NOT NULL,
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
        CONSTRAINT "PK_LabelTemplates" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE TABLE shop."ShopIssues" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Description" character varying(2000),
        "Category" character varying(50) NOT NULL,
        "Severity" character varying(50) NOT NULL,
        "Status" character varying(50) NOT NULL,
        "ReportedBy" character varying(256) NOT NULL,
        "AssignedTo" character varying(256),
        "PlantId" uuid,
        "ProductionOrderNumber" character varying(50),
        "EquipmentCode" character varying(50),
        "ReportedAtUtc" timestamp with time zone NOT NULL,
        "DueUtc" timestamp with time zone NOT NULL,
        "ResolvedAtUtc" timestamp with time zone,
        "Resolution" character varying(2000),
        "EscalationLevel" integer NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ShopIssues" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE TABLE shop."IssueComments" (
        "Id" uuid NOT NULL,
        "IssueId" uuid NOT NULL,
        "Author" character varying(256) NOT NULL,
        "Text" character varying(2000) NOT NULL,
        "AtUtc" timestamp with time zone NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_IssueComments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_IssueComments_ShopIssues_IssueId" FOREIGN KEY ("IssueId") REFERENCES shop."ShopIssues" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE UNIQUE INDEX "IX_ActivityCodes_TenantId_Code" ON shop."ActivityCodes" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE INDEX "IX_AttendanceRecords_ClockInUtc" ON shop."AttendanceRecords" ("ClockInUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE INDEX "IX_AttendanceRecords_UserName_Status" ON shop."AttendanceRecords" ("UserName", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE INDEX "IX_IssueComments_IssueId" ON shop."IssueComments" ("IssueId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE UNIQUE INDEX "IX_LabelPrinters_TenantId_Code" ON shop."LabelPrinters" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE INDEX "IX_LabelPrintJobs_CreatedAtUtc" ON shop."LabelPrintJobs" ("CreatedAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE UNIQUE INDEX "IX_LabelTemplates_TenantId_Code" ON shop."LabelTemplates" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE INDEX "IX_ShopIssues_Status_Severity" ON shop."ShopIssues" ("Status", "Severity");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    CREATE UNIQUE INDEX "IX_ShopIssues_TenantId_Number" ON shop."ShopIssues" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226133022_ShopSupport') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261226133022_ShopSupport', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226135215_Dispensing') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'dispensing') THEN
            CREATE SCHEMA dispensing;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226135215_Dispensing') THEN
    CREATE TABLE dispensing."DispensingRecords" (
        "Id" uuid NOT NULL,
        "BatchId" uuid NOT NULL,
        "BatchNumber" character varying(50) NOT NULL,
        "BatchIngredientId" uuid NOT NULL,
        "MaterialCode" character varying(50) NOT NULL,
        "ScaleId" uuid NOT NULL,
        "ScaleCode" character varying(50) NOT NULL,
        "LotNumber" character varying(50) NOT NULL,
        "TareWeight" numeric(18,4) NOT NULL,
        "GrossWeight" numeric(18,4) NOT NULL,
        "NetQuantity" numeric(18,4) NOT NULL,
        "WeighedBy" character varying(256) NOT NULL,
        "WeighedAtUtc" timestamp with time zone NOT NULL,
        "VerifiedBy" character varying(256),
        "VerifiedAtUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_DispensingRecords" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226135215_Dispensing') THEN
    CREATE TABLE dispensing."WeighingScales" (
        "Id" uuid NOT NULL,
        "Code" character varying(50) NOT NULL,
        "Name" character varying(200) NOT NULL,
        "UnitCode" character varying(20) NOT NULL,
        "Capacity" numeric(18,4) NOT NULL,
        "Resolution" numeric(18,6) NOT NULL,
        "CalibrationIntervalDays" integer NOT NULL,
        "LastCalibratedAtUtc" timestamp with time zone,
        "LastCalibratedBy" character varying(256),
        "Location" character varying(200),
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
        CONSTRAINT "PK_WeighingScales" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226135215_Dispensing') THEN
    CREATE INDEX "IX_DispensingRecords_BatchId" ON dispensing."DispensingRecords" ("BatchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226135215_Dispensing') THEN
    CREATE INDEX "IX_DispensingRecords_BatchIngredientId" ON dispensing."DispensingRecords" ("BatchIngredientId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226135215_Dispensing') THEN
    CREATE UNIQUE INDEX "IX_WeighingScales_TenantId_Code" ON dispensing."WeighingScales" ("TenantId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226135215_Dispensing') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261226135215_Dispensing', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226140353_Containment') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'ops') THEN
            CREATE SCHEMA ops;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226140353_Containment') THEN
    CREATE TABLE ops."ContainmentActions" (
        "Id" uuid NOT NULL,
        "CaseId" uuid NOT NULL,
        "Kind" character varying(50) NOT NULL,
        "Description" character varying(500) NOT NULL,
        "AssignedTo" character varying(256),
        "DueAtUtc" timestamp with time zone,
        "CompletedBy" character varying(256),
        "CompletedAtUtc" timestamp with time zone,
        "ResultNote" character varying(500),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ContainmentActions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226140353_Containment') THEN
    CREATE TABLE ops."ContainmentCases" (
        "Id" uuid NOT NULL,
        "Number" character varying(50) NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Reason" character varying(1000) NOT NULL,
        "MaterialCode" character varying(50),
        "LotNumber" character varying(50),
        "ProductionOrderNumber" character varying(50),
        "Status" character varying(50) NOT NULL,
        "OpenedBy" character varying(256) NOT NULL,
        "OpenedAtUtc" timestamp with time zone NOT NULL,
        "ClosedBy" character varying(256),
        "ClosedAtUtc" timestamp with time zone,
        "ClosingNote" character varying(1000),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ContainmentCases" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226140353_Containment') THEN
    CREATE INDEX "IX_ContainmentActions_CaseId" ON ops."ContainmentActions" ("CaseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226140353_Containment') THEN
    CREATE INDEX "IX_ContainmentCases_Status" ON ops."ContainmentCases" ("Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226140353_Containment') THEN
    CREATE UNIQUE INDEX "IX_ContainmentCases_TenantId_Number" ON ops."ContainmentCases" ("TenantId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226140353_Containment') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261226140353_Containment', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226144118_ShopFloorCompletion') THEN
    ALTER TABLE dispensing."WeighingScales" ADD "BaudRate" integer;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226144118_ShopFloorCompletion') THEN
    ALTER TABLE dispensing."WeighingScales" ADD "ConnectionAddress" character varying(200);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226144118_ShopFloorCompletion') THEN
    ALTER TABLE dispensing."WeighingScales" ADD "ConnectionPort" integer;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226144118_ShopFloorCompletion') THEN
    ALTER TABLE dispensing."WeighingScales" ADD "ConnectionType" character varying(50) NOT NULL DEFAULT 'Manual';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226144118_ShopFloorCompletion') THEN
    ALTER TABLE dispensing."WeighingScales" ADD "Protocol" character varying(50) NOT NULL DEFAULT 'Sics';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226144118_ShopFloorCompletion') THEN
    ALTER TABLE production."OrderOperations" ADD "DocumentCode" character varying(100);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226144118_ShopFloorCompletion') THEN
    ALTER TABLE routing."Operations" ADD "DocumentCode" character varying(100);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226144118_ShopFloorCompletion') THEN
    CREATE TABLE production."OfflineActions" (
        "Id" uuid NOT NULL,
        "ClientActionId" uuid NOT NULL,
        "Kind" character varying(30) NOT NULL,
        "OperationId" uuid NOT NULL,
        "Actor" character varying(256) NOT NULL,
        "OccurredAtUtc" timestamp with time zone NOT NULL,
        "ProcessedAtUtc" timestamp with time zone NOT NULL,
        "Applied" boolean NOT NULL,
        "Message" character varying(1000),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_OfflineActions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226144118_ShopFloorCompletion') THEN
    CREATE TABLE reporting."ReportSchedules" (
        "Id" uuid NOT NULL,
        "ReportDefinitionId" uuid NOT NULL,
        "Frequency" character varying(50) NOT NULL,
        "HourUtc" integer NOT NULL,
        "DayOfWeek" character varying(50),
        "DayOfMonth" integer,
        "Recipients" character varying(1000) NOT NULL,
        "IsActive" boolean NOT NULL,
        "Owner" character varying(256) NOT NULL,
        "NextRunAtUtc" timestamp with time zone NOT NULL,
        "LastRunAtUtc" timestamp with time zone,
        "LastRunSucceeded" boolean,
        "LastError" character varying(1000),
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "CreatedBy" character varying(256),
        "ModifiedAtUtc" timestamp with time zone,
        "ModifiedBy" character varying(256),
        "IsDeleted" boolean NOT NULL,
        "DeletedAtUtc" timestamp with time zone,
        "DeletedBy" character varying(256),
        "Version" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_ReportSchedules" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226144118_ShopFloorCompletion') THEN
    CREATE UNIQUE INDEX "IX_OfflineActions_TenantId_ClientActionId" ON production."OfflineActions" ("TenantId", "ClientActionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226144118_ShopFloorCompletion') THEN
    CREATE INDEX "IX_ReportSchedules_NextRunAtUtc" ON reporting."ReportSchedules" ("NextRunAtUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226144118_ShopFloorCompletion') THEN
    CREATE INDEX "IX_ReportSchedules_ReportDefinitionId" ON reporting."ReportSchedules" ("ReportDefinitionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM configuration."__EFMigrationsHistory" WHERE "MigrationId" = '20261226144118_ShopFloorCompletion') THEN
    INSERT INTO configuration."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261226144118_ShopFloorCompletion', '10.0.16');
    END IF;
END $EF$;
COMMIT;

