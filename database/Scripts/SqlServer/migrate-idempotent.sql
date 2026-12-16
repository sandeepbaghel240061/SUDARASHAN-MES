IF OBJECT_ID(N'[configuration].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'configuration') IS NULL EXEC(N'CREATE SCHEMA [configuration];');
    CREATE TABLE [configuration].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    IF SCHEMA_ID(N'audit') IS NULL EXEC(N'CREATE SCHEMA [audit];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    IF SCHEMA_ID(N'organization') IS NULL EXEC(N'CREATE SCHEMA [organization];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    IF SCHEMA_ID(N'configuration') IS NULL EXEC(N'CREATE SCHEMA [configuration];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    IF SCHEMA_ID(N'masterdata') IS NULL EXEC(N'CREATE SCHEMA [masterdata];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    IF SCHEMA_ID(N'security') IS NULL EXEC(N'CREATE SCHEMA [security];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [audit].[AuditEntries] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NULL,
        [UserId] nvarchar(64) NULL,
        [UserName] nvarchar(256) NULL,
        [Action] nvarchar(50) NOT NULL,
        [EntityType] nvarchar(100) NOT NULL,
        [EntityId] nvarchar(200) NOT NULL,
        [Changes] nvarchar(max) NULL,
        [Reason] nvarchar(1000) NULL,
        [CorrelationId] nvarchar(100) NULL,
        [OccurredAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_AuditEntries] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [masterdata].[Customers] (
        [Id] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [ContactName] nvarchar(150) NULL,
        [Email] nvarchar(256) NULL,
        [Phone] nvarchar(50) NULL,
        [CountryCode] nvarchar(2) NULL,
        [ErpReference] nvarchar(50) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Customers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [security].[LoginAttempts] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NULL,
        [UserId] uniqueidentifier NULL,
        [UserName] nvarchar(256) NOT NULL,
        [Result] nvarchar(50) NOT NULL,
        [Client] nvarchar(50) NOT NULL,
        [IpAddress] nvarchar(64) NULL,
        [UserAgent] nvarchar(512) NULL,
        [OccurredAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_LoginAttempts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [configuration].[Parameters] (
        [Id] uniqueidentifier NOT NULL,
        [Key] nvarchar(150) NOT NULL,
        [Scope] nvarchar(50) NOT NULL,
        [ScopeId] uniqueidentifier NULL,
        [DataType] nvarchar(50) NOT NULL,
        [Value] nvarchar(4000) NOT NULL,
        [Description] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Parameters] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [masterdata].[ProductFamilies] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [Industry] nvarchar(50) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ProductFamilies] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [security].[Roles] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Description] nvarchar(500) NULL,
        [IsSystemRole] bit NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [masterdata].[Suppliers] (
        [Id] uniqueidentifier NOT NULL,
        [ApprovalStatus] nvarchar(50) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [ContactName] nvarchar(150) NULL,
        [Email] nvarchar(256) NULL,
        [Phone] nvarchar(50) NULL,
        [CountryCode] nvarchar(2) NULL,
        [ErpReference] nvarchar(50) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Suppliers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [organization].[Tenants] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Tenants] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [masterdata].[UnitsOfMeasure] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [DecimalPlaces] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_UnitsOfMeasure] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [security].[Users] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [DisplayName] nvarchar(150) NOT NULL,
        [IsActive] bit NOT NULL,
        [MustChangePassword] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [LastLoginAtUtc] datetimeoffset NULL,
        [PasswordChangedAtUtc] datetimeoffset NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [security].[UserSessions] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Client] nvarchar(50) NOT NULL,
        [IpAddress] nvarchar(64) NULL,
        [UserAgent] nvarchar(512) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [LastSeenAtUtc] datetimeoffset NOT NULL,
        [ExpiresAtUtc] datetimeoffset NOT NULL,
        [RevokedAtUtc] datetimeoffset NULL,
        [RevokedBy] nvarchar(256) NULL,
        [RevocationReason] nvarchar(200) NULL,
        [RefreshTokenHash] nvarchar(128) NULL,
        CONSTRAINT [PK_UserSessions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [security].[RoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_RoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RoleClaims_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [security].[Roles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [organization].[Companies] (
        [Id] uniqueidentifier NOT NULL,
        [LegalName] nvarchar(200) NOT NULL,
        [CountryCode] nvarchar(2) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [TimeZoneId] nvarchar(64) NOT NULL,
        [DefaultCulture] nvarchar(10) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Companies] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Companies_Tenants_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [organization].[Tenants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [masterdata].[Materials] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [Type] nvarchar(50) NOT NULL,
        [BaseUomId] uniqueidentifier NOT NULL,
        [ProductFamilyId] uniqueidentifier NULL,
        [IsLotControlled] bit NOT NULL,
        [IsSerialControlled] bit NOT NULL,
        [ShelfLifeDays] int NULL,
        [ErpReference] nvarchar(50) NULL,
        [Status] nvarchar(50) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Materials] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Materials_ProductFamilies_ProductFamilyId] FOREIGN KEY ([ProductFamilyId]) REFERENCES [masterdata].[ProductFamilies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Materials_UnitsOfMeasure_BaseUomId] FOREIGN KEY ([BaseUomId]) REFERENCES [masterdata].[UnitsOfMeasure] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [masterdata].[UomConversions] (
        [Id] uniqueidentifier NOT NULL,
        [FromUomId] uniqueidentifier NOT NULL,
        [ToUomId] uniqueidentifier NOT NULL,
        [Factor] decimal(28,10) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_UomConversions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UomConversions_UnitsOfMeasure_FromUomId] FOREIGN KEY ([FromUomId]) REFERENCES [masterdata].[UnitsOfMeasure] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_UomConversions_UnitsOfMeasure_ToUomId] FOREIGN KEY ([ToUomId]) REFERENCES [masterdata].[UnitsOfMeasure] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [security].[UserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_UserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserClaims_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [security].[Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [security].[UserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_UserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_UserLogins_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [security].[Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [security].[UserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_UserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_UserRoles_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [security].[Roles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_UserRoles_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [security].[Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [security].[UserTokens] (
        [UserId] uniqueidentifier NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_UserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_UserTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [security].[Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [organization].[BusinessUnits] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_BusinessUnits] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BusinessUnits_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [organization].[Companies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [masterdata].[Products] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [ProductFamilyId] uniqueidentifier NULL,
        [BaseUomId] uniqueidentifier NOT NULL,
        [MaterialId] uniqueidentifier NULL,
        [Industry] nvarchar(50) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Products] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Products_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Products_ProductFamilies_ProductFamilyId] FOREIGN KEY ([ProductFamilyId]) REFERENCES [masterdata].[ProductFamilies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Products_UnitsOfMeasure_BaseUomId] FOREIGN KEY ([BaseUomId]) REFERENCES [masterdata].[UnitsOfMeasure] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [organization].[Plants] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [BusinessUnitId] uniqueidentifier NULL,
        [TimeZoneId] nvarchar(64) NOT NULL,
        [CurrencyCode] nvarchar(3) NULL,
        [Address] nvarchar(300) NULL,
        [City] nvarchar(100) NULL,
        [CountryCode] nvarchar(2) NOT NULL,
        [Industry] nvarchar(50) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Plants] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Plants_BusinessUnits_BusinessUnitId] FOREIGN KEY ([BusinessUnitId]) REFERENCES [organization].[BusinessUnits] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Plants_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [organization].[Companies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [masterdata].[ProductRevisions] (
        [Id] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [RevisionCode] nvarchar(50) NOT NULL,
        [ChangeDescription] nvarchar(1000) NULL,
        [Status] nvarchar(50) NOT NULL,
        [EffectiveFrom] datetimeoffset NULL,
        [EffectiveTo] datetimeoffset NULL,
        [SubmittedBy] nvarchar(256) NULL,
        [SubmittedAtUtc] datetimeoffset NULL,
        [ApprovedBy] nvarchar(256) NULL,
        [ApprovedAtUtc] datetimeoffset NULL,
        [ReviewComment] nvarchar(1000) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ProductRevisions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductRevisions_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [masterdata].[Products] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [masterdata].[ProductVariants] (
        [Id] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [Attributes] nvarchar(1000) NULL,
        CONSTRAINT [PK_ProductVariants] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductVariants_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [masterdata].[Products] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [configuration].[Calendars] (
        [Id] uniqueidentifier NOT NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Calendars] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Calendars_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [organization].[Departments] (
        [Id] uniqueidentifier NOT NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [CostCenter] nvarchar(50) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Departments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Departments_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [organization].[Factories] (
        [Id] uniqueidentifier NOT NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Factories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Factories_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [masterdata].[Operators] (
        [Id] uniqueidentifier NOT NULL,
        [EmployeeNumber] nvarchar(50) NOT NULL,
        [FirstName] nvarchar(100) NOT NULL,
        [LastName] nvarchar(100) NOT NULL,
        [PlantId] uniqueidentifier NULL,
        [BadgeId] nvarchar(50) NULL,
        [UserId] uniqueidentifier NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Operators] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Operators_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [configuration].[Shifts] (
        [Id] uniqueidentifier NOT NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [BreakMinutes] int NOT NULL,
        [WorkDays] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Shifts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Shifts_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [masterdata].[Tools] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [ToolType] nvarchar(100) NULL,
        [SerialNumber] nvarchar(100) NULL,
        [PlantId] uniqueidentifier NULL,
        [CalibrationDueOn] date NULL,
        [Status] nvarchar(50) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Tools] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Tools_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [organization].[Warehouses] (
        [Id] uniqueidentifier NOT NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Warehouses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Warehouses_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [configuration].[CalendarExceptions] (
        [Id] uniqueidentifier NOT NULL,
        [CalendarId] uniqueidentifier NOT NULL,
        [Date] date NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [Reason] nvarchar(200) NULL,
        CONSTRAINT [PK_CalendarExceptions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CalendarExceptions_Calendars_CalendarId] FOREIGN KEY ([CalendarId]) REFERENCES [configuration].[Calendars] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [organization].[ProductionAreas] (
        [Id] uniqueidentifier NOT NULL,
        [FactoryId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_ProductionAreas] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductionAreas_Factories_FactoryId] FOREIGN KEY ([FactoryId]) REFERENCES [organization].[Factories] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [organization].[StorageLocations] (
        [Id] uniqueidentifier NOT NULL,
        [WarehouseId] uniqueidentifier NOT NULL,
        [ParentLocationId] uniqueidentifier NULL,
        [Type] nvarchar(50) NOT NULL,
        [IsBlocked] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_StorageLocations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StorageLocations_StorageLocations_ParentLocationId] FOREIGN KEY ([ParentLocationId]) REFERENCES [organization].[StorageLocations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StorageLocations_Warehouses_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [organization].[Warehouses] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [organization].[ProductionLines] (
        [Id] uniqueidentifier NOT NULL,
        [ProductionAreaId] uniqueidentifier NOT NULL,
        [Mode] nvarchar(50) NOT NULL,
        [TaktTimeSeconds] decimal(12,3) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_ProductionLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductionLines_ProductionAreas_ProductionAreaId] FOREIGN KEY ([ProductionAreaId]) REFERENCES [organization].[ProductionAreas] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [organization].[WorkCenters] (
        [Id] uniqueidentifier NOT NULL,
        [ProductionLineId] uniqueidentifier NOT NULL,
        [CapacityPerHour] decimal(12,3) NULL,
        [CostCenter] nvarchar(50) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_WorkCenters] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WorkCenters_ProductionLines_ProductionLineId] FOREIGN KEY ([ProductionLineId]) REFERENCES [organization].[ProductionLines] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [masterdata].[Operations] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [Type] nvarchar(50) NOT NULL,
        [SetupTimeSeconds] decimal(12,3) NOT NULL,
        [CycleTimeSeconds] decimal(12,3) NOT NULL,
        [DefaultWorkCenterId] uniqueidentifier NULL,
        [RequiresQualityCheck] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Operations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Operations_WorkCenters_DefaultWorkCenterId] FOREIGN KEY ([DefaultWorkCenterId]) REFERENCES [organization].[WorkCenters] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [organization].[Workstations] (
        [Id] uniqueidentifier NOT NULL,
        [WorkCenterId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Workstations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Workstations_WorkCenters_WorkCenterId] FOREIGN KEY ([WorkCenterId]) REFERENCES [organization].[WorkCenters] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE TABLE [organization].[Machines] (
        [Id] uniqueidentifier NOT NULL,
        [WorkCenterId] uniqueidentifier NOT NULL,
        [WorkstationId] uniqueidentifier NULL,
        [MachineType] nvarchar(100) NULL,
        [Manufacturer] nvarchar(100) NULL,
        [Model] nvarchar(100) NULL,
        [SerialNumber] nvarchar(100) NULL,
        [CommissionedOn] date NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Machines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Machines_WorkCenters_WorkCenterId] FOREIGN KEY ([WorkCenterId]) REFERENCES [organization].[WorkCenters] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Machines_Workstations_WorkstationId] FOREIGN KEY ([WorkstationId]) REFERENCES [organization].[Workstations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_AuditEntries_EntityType_EntityId] ON [audit].[AuditEntries] ([EntityType], [EntityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_AuditEntries_TenantId_OccurredAtUtc] ON [audit].[AuditEntries] ([TenantId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BusinessUnits_CompanyId_Code] ON [organization].[BusinessUnits] ([CompanyId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_BusinessUnits_TenantId] ON [organization].[BusinessUnits] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CalendarExceptions_CalendarId_Date] ON [configuration].[CalendarExceptions] ([CalendarId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Calendars_PlantId_Code] ON [configuration].[Calendars] ([PlantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Companies_TenantId] ON [organization].[Companies] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Companies_TenantId_Code] ON [organization].[Companies] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Customers_TenantId_Code] ON [masterdata].[Customers] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Departments_PlantId_Code] ON [organization].[Departments] ([PlantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Departments_TenantId] ON [organization].[Departments] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Factories_PlantId_Code] ON [organization].[Factories] ([PlantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Factories_TenantId] ON [organization].[Factories] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_LoginAttempts_TenantId_OccurredAtUtc] ON [security].[LoginAttempts] ([TenantId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_LoginAttempts_UserId] ON [security].[LoginAttempts] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Machines_TenantId] ON [organization].[Machines] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Machines_TenantId_Code] ON [organization].[Machines] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Machines_WorkCenterId] ON [organization].[Machines] ([WorkCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Machines_WorkstationId] ON [organization].[Machines] ([WorkstationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Materials_BaseUomId] ON [masterdata].[Materials] ([BaseUomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Materials_ProductFamilyId] ON [masterdata].[Materials] ([ProductFamilyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Materials_TenantId_Code] ON [masterdata].[Materials] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Materials_TenantId_Type_Status] ON [masterdata].[Materials] ([TenantId], [Type], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Operations_DefaultWorkCenterId] ON [masterdata].[Operations] ([DefaultWorkCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Operations_TenantId_Code] ON [masterdata].[Operations] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Operators_PlantId] ON [masterdata].[Operators] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Operators_TenantId_BadgeId] ON [masterdata].[Operators] ([TenantId], [BadgeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Operators_TenantId_EmployeeNumber] ON [masterdata].[Operators] ([TenantId], [EmployeeNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Parameters_TenantId_Key_Scope_ScopeId] ON [configuration].[Parameters] ([TenantId], [Key], [Scope], [ScopeId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Plants_BusinessUnitId] ON [organization].[Plants] ([BusinessUnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Plants_CompanyId_Code] ON [organization].[Plants] ([CompanyId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Plants_TenantId] ON [organization].[Plants] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProductFamilies_TenantId_Code] ON [masterdata].[ProductFamilies] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProductionAreas_FactoryId_Code] ON [organization].[ProductionAreas] ([FactoryId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_ProductionAreas_TenantId] ON [organization].[ProductionAreas] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProductionLines_ProductionAreaId_Code] ON [organization].[ProductionLines] ([ProductionAreaId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_ProductionLines_TenantId] ON [organization].[ProductionLines] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductRevisions_ProductId_RevisionCode] ON [masterdata].[ProductRevisions] ([ProductId], [RevisionCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Products_BaseUomId] ON [masterdata].[Products] ([BaseUomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Products_MaterialId] ON [masterdata].[Products] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Products_ProductFamilyId] ON [masterdata].[Products] ([ProductFamilyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Products_TenantId_Code] ON [masterdata].[Products] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductVariants_ProductId_Code] ON [masterdata].[ProductVariants] ([ProductId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_RoleClaims_RoleId] ON [security].[RoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Roles_TenantId_NormalizedName] ON [security].[Roles] ([TenantId], [NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [RoleNameIndex] ON [security].[Roles] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Shifts_PlantId_Code] ON [configuration].[Shifts] ([PlantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_StorageLocations_ParentLocationId] ON [organization].[StorageLocations] ([ParentLocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_StorageLocations_TenantId] ON [organization].[StorageLocations] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StorageLocations_WarehouseId_Code] ON [organization].[StorageLocations] ([WarehouseId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Suppliers_TenantId_Code] ON [masterdata].[Suppliers] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Tenants_Code] ON [organization].[Tenants] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Tools_PlantId] ON [masterdata].[Tools] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Tools_TenantId_Code] ON [masterdata].[Tools] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_UnitsOfMeasure_TenantId_Code] ON [masterdata].[UnitsOfMeasure] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_UomConversions_FromUomId_ToUomId] ON [masterdata].[UomConversions] ([FromUomId], [ToUomId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_UomConversions_ToUomId] ON [masterdata].[UomConversions] ([ToUomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_UserClaims_UserId] ON [security].[UserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_UserLogins_UserId] ON [security].[UserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_UserRoles_RoleId] ON [security].[UserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [security].[Users] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Users_TenantId] ON [security].[Users] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [security].[Users] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_UserSessions_RefreshTokenHash] ON [security].[UserSessions] ([RefreshTokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_UserSessions_TenantId_ExpiresAtUtc] ON [security].[UserSessions] ([TenantId], [ExpiresAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_UserSessions_UserId] ON [security].[UserSessions] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Warehouses_PlantId_Code] ON [organization].[Warehouses] ([PlantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Warehouses_TenantId] ON [organization].[Warehouses] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_WorkCenters_ProductionLineId_Code] ON [organization].[WorkCenters] ([ProductionLineId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_WorkCenters_TenantId] ON [organization].[WorkCenters] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_Workstations_TenantId] ON [organization].[Workstations] ([TenantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Workstations_WorkCenterId_Code] ON [organization].[Workstations] ([WorkCenterId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131516_InitialFoundation'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261216131516_InitialFoundation', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'engineering') IS NULL EXEC(N'CREATE SCHEMA [engineering];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'bom') IS NULL EXEC(N'CREATE SCHEMA [bom];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'routing') IS NULL EXEC(N'CREATE SCHEMA [routing];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'processengine') IS NULL EXEC(N'CREATE SCHEMA [processengine];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'production') IS NULL EXEC(N'CREATE SCHEMA [production];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'machine') IS NULL EXEC(N'CREATE SCHEMA [machine];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'automation') IS NULL EXEC(N'CREATE SCHEMA [automation];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'automotive') IS NULL EXEC(N'CREATE SCHEMA [automotive];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'pharmaceutical') IS NULL EXEC(N'CREATE SCHEMA [pharmaceutical];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'electronics') IS NULL EXEC(N'CREATE SCHEMA [electronics];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'quality') IS NULL EXEC(N'CREATE SCHEMA [quality];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'maintenance') IS NULL EXEC(N'CREATE SCHEMA [maintenance];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'warehouse') IS NULL EXEC(N'CREATE SCHEMA [warehouse];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'material') IS NULL EXEC(N'CREATE SCHEMA [material];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'workforce') IS NULL EXEC(N'CREATE SCHEMA [workforce];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'traceability') IS NULL EXEC(N'CREATE SCHEMA [traceability];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'integration') IS NULL EXEC(N'CREATE SCHEMA [integration];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'reporting') IS NULL EXEC(N'CREATE SCHEMA [reporting];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    IF SCHEMA_ID(N'notification') IS NULL EXEC(N'CREATE SCHEMA [notification];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216131545_ReserveModuleSchemas'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261216131545_ReserveModuleSchemas', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    IF SCHEMA_ID(N'bom') IS NULL EXEC(N'CREATE SCHEMA [bom];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    IF SCHEMA_ID(N'engineering') IS NULL EXEC(N'CREATE SCHEMA [engineering];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    IF SCHEMA_ID(N'routing') IS NULL EXEC(N'CREATE SCHEMA [routing];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [bom].[Boms] (
        [Id] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [Usage] nvarchar(50) NOT NULL,
        [PlantId] uniqueidentifier NULL,
        [ProductVariantId] uniqueidentifier NULL,
        [Alternative] int NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [BaseQuantity] decimal(18,6) NOT NULL,
        [BaseUomId] uniqueidentifier NOT NULL,
        [YieldPercent] decimal(7,3) NOT NULL,
        [IsActive] bit NOT NULL,
        [DerivedFromBomId] uniqueidentifier NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Boms] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Boms_Boms_DerivedFromBomId] FOREIGN KEY ([DerivedFromBomId]) REFERENCES [bom].[Boms] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Boms_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Boms_ProductVariants_ProductVariantId] FOREIGN KEY ([ProductVariantId]) REFERENCES [masterdata].[ProductVariants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Boms_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [masterdata].[Products] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Boms_UnitsOfMeasure_BaseUomId] FOREIGN KEY ([BaseUomId]) REFERENCES [masterdata].[UnitsOfMeasure] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [engineering].[ChangeOrders] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(4000) NULL,
        [Reason] nvarchar(50) NOT NULL,
        [Priority] nvarchar(50) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [RequestedBy] nvarchar(256) NOT NULL,
        [PlannedEffectiveDate] datetimeoffset NULL,
        [ImpactAssessment] nvarchar(4000) NULL,
        [Disposition] nvarchar(50) NOT NULL,
        [SubmittedBy] nvarchar(256) NULL,
        [SubmittedAtUtc] datetimeoffset NULL,
        [ClosedBy] nvarchar(256) NULL,
        [ClosedAtUtc] datetimeoffset NULL,
        [ClosingComment] nvarchar(1000) NULL,
        [ImplementedBy] nvarchar(256) NULL,
        [ImplementedAtUtc] datetimeoffset NULL,
        [EffectiveFrom] datetimeoffset NULL,
        [NoticeNumber] nvarchar(50) NULL,
        [NoticeText] nvarchar(4000) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ChangeOrders] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [masterdata].[Equipment] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [Class] nvarchar(50) NOT NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [ParentEquipmentId] uniqueidentifier NULL,
        [WorkCenterId] uniqueidentifier NULL,
        [MachineId] uniqueidentifier NULL,
        [Manufacturer] nvarchar(100) NULL,
        [Model] nvarchar(100) NULL,
        [SerialNumber] nvarchar(100) NULL,
        [AssetNumber] nvarchar(50) NULL,
        [CommissionedOn] date NULL,
        [Status] nvarchar(50) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Equipment] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Equipment_Equipment_ParentEquipmentId] FOREIGN KEY ([ParentEquipmentId]) REFERENCES [masterdata].[Equipment] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Equipment_Machines_MachineId] FOREIGN KEY ([MachineId]) REFERENCES [organization].[Machines] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Equipment_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Equipment_WorkCenters_WorkCenterId] FOREIGN KEY ([WorkCenterId]) REFERENCES [organization].[WorkCenters] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [routing].[Routings] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [Alternative] int NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [PlantId] uniqueidentifier NULL,
        [ProductionLineId] uniqueidentifier NULL,
        [WorkCenterId] uniqueidentifier NULL,
        [ProductVariantId] uniqueidentifier NULL,
        [MinLotSize] decimal(18,6) NULL,
        [MaxLotSize] decimal(18,6) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Routings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Routings_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Routings_ProductVariants_ProductVariantId] FOREIGN KEY ([ProductVariantId]) REFERENCES [masterdata].[ProductVariants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Routings_ProductionLines_ProductionLineId] FOREIGN KEY ([ProductionLineId]) REFERENCES [organization].[ProductionLines] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Routings_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [masterdata].[Products] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Routings_WorkCenters_WorkCenterId] FOREIGN KEY ([WorkCenterId]) REFERENCES [organization].[WorkCenters] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [bom].[BomRevisions] (
        [Id] uniqueidentifier NOT NULL,
        [BomId] uniqueidentifier NOT NULL,
        [SourceRevisionId] uniqueidentifier NULL,
        [RevisionCode] nvarchar(50) NOT NULL,
        [ChangeDescription] nvarchar(1000) NULL,
        [Status] nvarchar(50) NOT NULL,
        [EffectiveFrom] datetimeoffset NULL,
        [EffectiveTo] datetimeoffset NULL,
        [SubmittedBy] nvarchar(256) NULL,
        [SubmittedAtUtc] datetimeoffset NULL,
        [ApprovedBy] nvarchar(256) NULL,
        [ApprovedAtUtc] datetimeoffset NULL,
        [ReviewComment] nvarchar(1000) NULL,
        [ChangeOrderId] uniqueidentifier NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_BomRevisions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BomRevisions_Boms_BomId] FOREIGN KEY ([BomId]) REFERENCES [bom].[Boms] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_BomRevisions_ChangeOrders_ChangeOrderId] FOREIGN KEY ([ChangeOrderId]) REFERENCES [engineering].[ChangeOrders] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [engineering].[ChangeOrderApprovals] (
        [Id] uniqueidentifier NOT NULL,
        [ChangeOrderId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [StepName] nvarchar(100) NOT NULL,
        [Decision] nvarchar(50) NOT NULL,
        [DecidedBy] nvarchar(256) NULL,
        [DecidedAtUtc] datetimeoffset NULL,
        [Comment] nvarchar(1000) NULL,
        CONSTRAINT [PK_ChangeOrderApprovals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ChangeOrderApprovals_ChangeOrders_ChangeOrderId] FOREIGN KEY ([ChangeOrderId]) REFERENCES [engineering].[ChangeOrders] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [engineering].[ChangeOrderItems] (
        [Id] uniqueidentifier NOT NULL,
        [ChangeOrderId] uniqueidentifier NOT NULL,
        [ObjectType] nvarchar(50) NOT NULL,
        [ObjectId] uniqueidentifier NOT NULL,
        [RevisionId] uniqueidentifier NOT NULL,
        [Label] nvarchar(300) NOT NULL,
        [Description] nvarchar(1000) NULL,
        CONSTRAINT [PK_ChangeOrderItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ChangeOrderItems_ChangeOrders_ChangeOrderId] FOREIGN KEY ([ChangeOrderId]) REFERENCES [engineering].[ChangeOrders] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [masterdata].[EquipmentProperties] (
        [Id] uniqueidentifier NOT NULL,
        [EquipmentId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Value] nvarchar(500) NOT NULL,
        [Unit] nvarchar(20) NULL,
        CONSTRAINT [PK_EquipmentProperties] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_EquipmentProperties_Equipment_EquipmentId] FOREIGN KEY ([EquipmentId]) REFERENCES [masterdata].[Equipment] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [masterdata].[Resources] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [Type] nvarchar(50) NOT NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [WorkCenterId] uniqueidentifier NULL,
        [EquipmentId] uniqueidentifier NULL,
        [Units] int NOT NULL,
        [HoursPerDay] decimal(5,2) NOT NULL,
        [EfficiencyPercent] decimal(7,3) NOT NULL,
        [CostRatePerHour] decimal(18,4) NULL,
        [CurrencyCode] nvarchar(3) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Resources] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Resources_Equipment_EquipmentId] FOREIGN KEY ([EquipmentId]) REFERENCES [masterdata].[Equipment] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Resources_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Resources_WorkCenters_WorkCenterId] FOREIGN KEY ([WorkCenterId]) REFERENCES [organization].[WorkCenters] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [routing].[RoutingRevisions] (
        [Id] uniqueidentifier NOT NULL,
        [RoutingId] uniqueidentifier NOT NULL,
        [SourceRevisionId] uniqueidentifier NULL,
        [RevisionCode] nvarchar(50) NOT NULL,
        [ChangeDescription] nvarchar(1000) NULL,
        [Status] nvarchar(50) NOT NULL,
        [EffectiveFrom] datetimeoffset NULL,
        [EffectiveTo] datetimeoffset NULL,
        [SubmittedBy] nvarchar(256) NULL,
        [SubmittedAtUtc] datetimeoffset NULL,
        [ApprovedBy] nvarchar(256) NULL,
        [ApprovedAtUtc] datetimeoffset NULL,
        [ReviewComment] nvarchar(1000) NULL,
        [ChangeOrderId] uniqueidentifier NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_RoutingRevisions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RoutingRevisions_ChangeOrders_ChangeOrderId] FOREIGN KEY ([ChangeOrderId]) REFERENCES [engineering].[ChangeOrders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RoutingRevisions_Routings_RoutingId] FOREIGN KEY ([RoutingId]) REFERENCES [routing].[Routings] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [bom].[BomItems] (
        [Id] uniqueidentifier NOT NULL,
        [BomRevisionId] uniqueidentifier NOT NULL,
        [ItemNumber] int NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [Quantity] decimal(18,6) NOT NULL,
        [UomId] uniqueidentifier NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [ScrapPercent] decimal(7,3) NOT NULL,
        [IsFixedQuantity] bit NOT NULL,
        [OperationNumber] int NULL,
        [AlternateGroup] nvarchar(50) NULL,
        [AlternatePriority] int NOT NULL,
        [UsageProbabilityPercent] decimal(7,3) NOT NULL,
        [ReferenceDesignators] nvarchar(2000) NULL,
        [VariantCondition] nvarchar(500) NULL,
        [ValidFrom] datetimeoffset NULL,
        [ValidTo] datetimeoffset NULL,
        [IsCritical] bit NOT NULL,
        [IsBackflushed] bit NOT NULL,
        [Notes] nvarchar(1000) NULL,
        CONSTRAINT [PK_BomItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BomItems_BomRevisions_BomRevisionId] FOREIGN KEY ([BomRevisionId]) REFERENCES [bom].[BomRevisions] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_BomItems_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BomItems_UnitsOfMeasure_UomId] FOREIGN KEY ([UomId]) REFERENCES [masterdata].[UnitsOfMeasure] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [routing].[OperationLinks] (
        [Id] uniqueidentifier NOT NULL,
        [RoutingRevisionId] uniqueidentifier NOT NULL,
        [PredecessorNumber] int NOT NULL,
        [SuccessorNumber] int NOT NULL,
        CONSTRAINT [PK_OperationLinks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OperationLinks_RoutingRevisions_RoutingRevisionId] FOREIGN KEY ([RoutingRevisionId]) REFERENCES [routing].[RoutingRevisions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [routing].[Operations] (
        [Id] uniqueidentifier NOT NULL,
        [RoutingRevisionId] uniqueidentifier NOT NULL,
        [OperationNumber] int NOT NULL,
        [OperationDefinitionId] uniqueidentifier NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [Type] nvarchar(50) NOT NULL,
        [WorkCenterId] uniqueidentifier NULL,
        [MachineId] uniqueidentifier NULL,
        [ResourceId] uniqueidentifier NULL,
        [SetupTimeSeconds] decimal(12,3) NOT NULL,
        [CycleTimeSeconds] decimal(12,3) NOT NULL,
        [TeardownTimeSeconds] decimal(12,3) NOT NULL,
        [BaseQuantity] decimal(18,6) NOT NULL,
        [TaktTimeSeconds] decimal(12,3) NULL,
        [LaborCount] decimal(7,2) NOT NULL,
        [SkillCode] nvarchar(50) NULL,
        [IsReportingPoint] bit NOT NULL,
        [WorkInstructions] nvarchar(4000) NULL,
        CONSTRAINT [PK_Operations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Operations_Machines_MachineId] FOREIGN KEY ([MachineId]) REFERENCES [organization].[Machines] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Operations_Operations_OperationDefinitionId] FOREIGN KEY ([OperationDefinitionId]) REFERENCES [masterdata].[Operations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Operations_Resources_ResourceId] FOREIGN KEY ([ResourceId]) REFERENCES [masterdata].[Resources] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Operations_RoutingRevisions_RoutingRevisionId] FOREIGN KEY ([RoutingRevisionId]) REFERENCES [routing].[RoutingRevisions] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Operations_WorkCenters_WorkCenterId] FOREIGN KEY ([WorkCenterId]) REFERENCES [organization].[WorkCenters] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [bom].[BomItemSubstitutes] (
        [Id] uniqueidentifier NOT NULL,
        [BomItemId] uniqueidentifier NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [QuantityFactor] decimal(18,6) NOT NULL,
        [Priority] int NOT NULL,
        [Reason] nvarchar(500) NULL,
        [ValidFrom] datetimeoffset NULL,
        [ValidTo] datetimeoffset NULL,
        CONSTRAINT [PK_BomItemSubstitutes] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BomItemSubstitutes_BomItems_BomItemId] FOREIGN KEY ([BomItemId]) REFERENCES [bom].[BomItems] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_BomItemSubstitutes_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [routing].[OperationTools] (
        [Id] uniqueidentifier NOT NULL,
        [RoutingOperationId] uniqueidentifier NOT NULL,
        [ToolId] uniqueidentifier NULL,
        [ToolType] nvarchar(100) NULL,
        [Quantity] decimal(18,6) NOT NULL,
        [Notes] nvarchar(500) NULL,
        CONSTRAINT [PK_OperationTools] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OperationTools_Operations_RoutingOperationId] FOREIGN KEY ([RoutingOperationId]) REFERENCES [routing].[Operations] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_OperationTools_Tools_ToolId] FOREIGN KEY ([ToolId]) REFERENCES [masterdata].[Tools] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE TABLE [routing].[QualityCheckpoints] (
        [Id] uniqueidentifier NOT NULL,
        [RoutingOperationId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [Characteristic] nvarchar(200) NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [NominalValue] decimal(18,6) NULL,
        [LowerLimit] decimal(18,6) NULL,
        [UpperLimit] decimal(18,6) NULL,
        [UomId] uniqueidentifier NULL,
        [SamplingRule] nvarchar(200) NULL,
        [IsMandatory] bit NOT NULL,
        [BlocksCompletion] bit NOT NULL,
        [Instructions] nvarchar(1000) NULL,
        CONSTRAINT [PK_QualityCheckpoints] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_QualityCheckpoints_Operations_RoutingOperationId] FOREIGN KEY ([RoutingOperationId]) REFERENCES [routing].[Operations] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_QualityCheckpoints_UnitsOfMeasure_UomId] FOREIGN KEY ([UomId]) REFERENCES [masterdata].[UnitsOfMeasure] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BomItems_BomRevisionId_ItemNumber] ON [bom].[BomItems] ([BomRevisionId], [ItemNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_BomItems_MaterialId] ON [bom].[BomItems] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_BomItems_UomId] ON [bom].[BomItems] ([UomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BomItemSubstitutes_BomItemId_MaterialId] ON [bom].[BomItemSubstitutes] ([BomItemId], [MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_BomItemSubstitutes_MaterialId] ON [bom].[BomItemSubstitutes] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BomRevisions_BomId_RevisionCode] ON [bom].[BomRevisions] ([BomId], [RevisionCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_BomRevisions_BomId_Status] ON [bom].[BomRevisions] ([BomId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_BomRevisions_ChangeOrderId] ON [bom].[BomRevisions] ([ChangeOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Boms_BaseUomId] ON [bom].[Boms] ([BaseUomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Boms_DerivedFromBomId] ON [bom].[Boms] ([DerivedFromBomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Boms_PlantId] ON [bom].[Boms] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Boms_ProductId] ON [bom].[Boms] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Boms_ProductVariantId] ON [bom].[Boms] ([ProductVariantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Boms_TenantId_ProductId_Usage_PlantId_ProductVariantId_Alternative] ON [bom].[Boms] ([TenantId], [ProductId], [Usage], [PlantId], [ProductVariantId], [Alternative]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_ChangeOrderApprovals_ChangeOrderId_Sequence] ON [engineering].[ChangeOrderApprovals] ([ChangeOrderId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ChangeOrderItems_ChangeOrderId_RevisionId] ON [engineering].[ChangeOrderItems] ([ChangeOrderId], [RevisionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_ChangeOrderItems_RevisionId] ON [engineering].[ChangeOrderItems] ([RevisionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ChangeOrders_TenantId_NoticeNumber] ON [engineering].[ChangeOrders] ([TenantId], [NoticeNumber]) WHERE [IsDeleted] = 0 AND [NoticeNumber] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ChangeOrders_TenantId_Number] ON [engineering].[ChangeOrders] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_ChangeOrders_TenantId_Status] ON [engineering].[ChangeOrders] ([TenantId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Equipment_MachineId] ON [masterdata].[Equipment] ([MachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Equipment_ParentEquipmentId] ON [masterdata].[Equipment] ([ParentEquipmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Equipment_PlantId] ON [masterdata].[Equipment] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Equipment_TenantId_Code] ON [masterdata].[Equipment] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Equipment_WorkCenterId] ON [masterdata].[Equipment] ([WorkCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EquipmentProperties_EquipmentId_Name] ON [masterdata].[EquipmentProperties] ([EquipmentId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OperationLinks_RoutingRevisionId_PredecessorNumber_SuccessorNumber] ON [routing].[OperationLinks] ([RoutingRevisionId], [PredecessorNumber], [SuccessorNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Operations_MachineId] ON [routing].[Operations] ([MachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Operations_OperationDefinitionId] ON [routing].[Operations] ([OperationDefinitionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Operations_ResourceId] ON [routing].[Operations] ([ResourceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Operations_RoutingRevisionId_OperationNumber] ON [routing].[Operations] ([RoutingRevisionId], [OperationNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Operations_WorkCenterId] ON [routing].[Operations] ([WorkCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_OperationTools_RoutingOperationId] ON [routing].[OperationTools] ([RoutingOperationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_OperationTools_ToolId] ON [routing].[OperationTools] ([ToolId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE UNIQUE INDEX [IX_QualityCheckpoints_RoutingOperationId_Sequence] ON [routing].[QualityCheckpoints] ([RoutingOperationId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_QualityCheckpoints_UomId] ON [routing].[QualityCheckpoints] ([UomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Resources_EquipmentId] ON [masterdata].[Resources] ([EquipmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Resources_PlantId] ON [masterdata].[Resources] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Resources_TenantId_Code] ON [masterdata].[Resources] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Resources_WorkCenterId] ON [masterdata].[Resources] ([WorkCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_RoutingRevisions_ChangeOrderId] ON [routing].[RoutingRevisions] ([ChangeOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RoutingRevisions_RoutingId_RevisionCode] ON [routing].[RoutingRevisions] ([RoutingId], [RevisionCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Routings_PlantId] ON [routing].[Routings] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Routings_ProductId] ON [routing].[Routings] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Routings_ProductionLineId] ON [routing].[Routings] ([ProductionLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Routings_ProductVariantId] ON [routing].[Routings] ([ProductVariantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Routings_TenantId_Code] ON [routing].[Routings] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Routings_TenantId_ProductId_Type] ON [routing].[Routings] ([TenantId], [ProductId], [Type]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    CREATE INDEX [IX_Routings_WorkCenterId] ON [routing].[Routings] ([WorkCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216140835_ProductEngineering'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261216140835_ProductEngineering', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    IF SCHEMA_ID(N'production') IS NULL EXEC(N'CREATE SCHEMA [production];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE TABLE [production].[ProductionOrders] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [Mode] nvarchar(50) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [ProductVariantId] uniqueidentifier NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [ProductionLineId] uniqueidentifier NULL,
        [BomId] uniqueidentifier NULL,
        [BomRevisionId] uniqueidentifier NULL,
        [RoutingId] uniqueidentifier NOT NULL,
        [RoutingRevisionId] uniqueidentifier NOT NULL,
        [Quantity] decimal(18,6) NOT NULL,
        [UomId] uniqueidentifier NOT NULL,
        [Priority] int NOT NULL,
        [PlannedStart] datetimeoffset NULL,
        [DueDate] datetimeoffset NULL,
        [ScheduledStart] datetimeoffset NULL,
        [ScheduledEnd] datetimeoffset NULL,
        [ActualStart] datetimeoffset NULL,
        [ActualEnd] datetimeoffset NULL,
        [BatchNumber] nvarchar(50) NULL,
        [CustomerId] uniqueidentifier NULL,
        [ExternalReference] nvarchar(100) NULL,
        [OverDeliveryTolerancePercent] decimal(7,3) NOT NULL,
        [Notes] nvarchar(2000) NULL,
        [ParentOrderId] uniqueidentifier NULL,
        [MergedIntoOrderId] uniqueidentifier NULL,
        [ReworkOfOrderId] uniqueidentifier NULL,
        [GoodQuantity] decimal(18,6) NOT NULL,
        [ScrapQuantity] decimal(18,6) NOT NULL,
        [ReworkQuantity] decimal(18,6) NOT NULL,
        [ReworkOrderedQuantity] decimal(18,6) NOT NULL,
        [StatusReason] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ProductionOrders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductionOrders_BomRevisions_BomRevisionId] FOREIGN KEY ([BomRevisionId]) REFERENCES [bom].[BomRevisions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionOrders_Boms_BomId] FOREIGN KEY ([BomId]) REFERENCES [bom].[Boms] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionOrders_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [masterdata].[Customers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionOrders_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionOrders_ProductVariants_ProductVariantId] FOREIGN KEY ([ProductVariantId]) REFERENCES [masterdata].[ProductVariants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionOrders_ProductionLines_ProductionLineId] FOREIGN KEY ([ProductionLineId]) REFERENCES [organization].[ProductionLines] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionOrders_ProductionOrders_MergedIntoOrderId] FOREIGN KEY ([MergedIntoOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionOrders_ProductionOrders_ParentOrderId] FOREIGN KEY ([ParentOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionOrders_ProductionOrders_ReworkOfOrderId] FOREIGN KEY ([ReworkOfOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionOrders_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [masterdata].[Products] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionOrders_RoutingRevisions_RoutingRevisionId] FOREIGN KEY ([RoutingRevisionId]) REFERENCES [routing].[RoutingRevisions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionOrders_Routings_RoutingId] FOREIGN KEY ([RoutingId]) REFERENCES [routing].[Routings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionOrders_UnitsOfMeasure_UomId] FOREIGN KEY ([UomId]) REFERENCES [masterdata].[UnitsOfMeasure] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE TABLE [production].[OrderComponents] (
        [Id] uniqueidentifier NOT NULL,
        [ProductionOrderId] uniqueidentifier NOT NULL,
        [BomItemId] uniqueidentifier NULL,
        [ItemNumber] int NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [UomId] uniqueidentifier NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [RequiredQuantity] decimal(18,6) NOT NULL,
        [QuantityPerUnit] decimal(24,10) NOT NULL,
        [IsFixedQuantity] bit NOT NULL,
        [ConsumedQuantity] decimal(18,6) NOT NULL,
        [OperationNumber] int NOT NULL,
        [IsBackflushed] bit NOT NULL,
        [IsCritical] bit NOT NULL,
        [LastConsumedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_OrderComponents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OrderComponents_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OrderComponents_ProductionOrders_ProductionOrderId] FOREIGN KEY ([ProductionOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_OrderComponents_UnitsOfMeasure_UomId] FOREIGN KEY ([UomId]) REFERENCES [masterdata].[UnitsOfMeasure] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE TABLE [production].[OrderEvents] (
        [Id] uniqueidentifier NOT NULL,
        [ProductionOrderId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(50) NOT NULL,
        [OccurredAtUtc] datetimeoffset NOT NULL,
        [Actor] nvarchar(256) NOT NULL,
        [Message] nvarchar(1000) NOT NULL,
        [OperationNumber] int NULL,
        CONSTRAINT [PK_OrderEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OrderEvents_ProductionOrders_ProductionOrderId] FOREIGN KEY ([ProductionOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE TABLE [production].[OrderOperations] (
        [Id] uniqueidentifier NOT NULL,
        [ProductionOrderId] uniqueidentifier NOT NULL,
        [RoutingOperationId] uniqueidentifier NULL,
        [OperationNumber] int NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [Type] nvarchar(50) NOT NULL,
        [WorkCenterId] uniqueidentifier NULL,
        [MachineId] uniqueidentifier NULL,
        [ResourceId] uniqueidentifier NULL,
        [SetupTimeSeconds] decimal(18,6) NOT NULL,
        [CycleTimeSeconds] decimal(18,6) NOT NULL,
        [TeardownTimeSeconds] decimal(18,6) NOT NULL,
        [BaseQuantity] decimal(18,6) NOT NULL,
        [LaborCount] decimal(9,3) NOT NULL,
        [SkillCode] nvarchar(50) NULL,
        [IsReportingPoint] bit NOT NULL,
        [WorkInstructions] nvarchar(4000) NULL,
        [PredecessorNumbers] nvarchar(500) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [GoodQuantity] decimal(18,6) NOT NULL,
        [ScrapQuantity] decimal(18,6) NOT NULL,
        [ReworkQuantity] decimal(18,6) NOT NULL,
        [ScheduledStart] datetimeoffset NULL,
        [ScheduledEnd] datetimeoffset NULL,
        [ActualStart] datetimeoffset NULL,
        [ActualEnd] datetimeoffset NULL,
        [AssignedMachineId] uniqueidentifier NULL,
        [AssignedOperatorId] uniqueidentifier NULL,
        [DispatchSequence] int NULL,
        [DispatchedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_OrderOperations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OrderOperations_Machines_AssignedMachineId] FOREIGN KEY ([AssignedMachineId]) REFERENCES [organization].[Machines] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OrderOperations_Machines_MachineId] FOREIGN KEY ([MachineId]) REFERENCES [organization].[Machines] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OrderOperations_Operators_AssignedOperatorId] FOREIGN KEY ([AssignedOperatorId]) REFERENCES [masterdata].[Operators] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OrderOperations_ProductionOrders_ProductionOrderId] FOREIGN KEY ([ProductionOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_OrderOperations_Resources_ResourceId] FOREIGN KEY ([ResourceId]) REFERENCES [masterdata].[Resources] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OrderOperations_WorkCenters_WorkCenterId] FOREIGN KEY ([WorkCenterId]) REFERENCES [organization].[WorkCenters] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE TABLE [production].[Confirmations] (
        [Id] uniqueidentifier NOT NULL,
        [ProductionOrderId] uniqueidentifier NOT NULL,
        [OperationId] uniqueidentifier NOT NULL,
        [OperationNumber] int NOT NULL,
        [WorkCenterId] uniqueidentifier NULL,
        [GoodQuantity] decimal(18,6) NOT NULL,
        [ScrapQuantity] decimal(18,6) NOT NULL,
        [ReworkQuantity] decimal(18,6) NOT NULL,
        [ScrapReason] nvarchar(200) NULL,
        [OperatorId] uniqueidentifier NULL,
        [MachineId] uniqueidentifier NULL,
        [LaborMinutes] decimal(12,3) NULL,
        [IsFinal] bit NOT NULL,
        [Comment] nvarchar(1000) NULL,
        [ConfirmedBy] nvarchar(256) NOT NULL,
        [ConfirmedAtUtc] datetimeoffset NOT NULL,
        [ReversalOfId] uniqueidentifier NULL,
        [IsReversed] bit NOT NULL,
        CONSTRAINT [PK_Confirmations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Confirmations_Confirmations_ReversalOfId] FOREIGN KEY ([ReversalOfId]) REFERENCES [production].[Confirmations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Confirmations_Machines_MachineId] FOREIGN KEY ([MachineId]) REFERENCES [organization].[Machines] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Confirmations_Operators_OperatorId] FOREIGN KEY ([OperatorId]) REFERENCES [masterdata].[Operators] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Confirmations_OrderOperations_OperationId] FOREIGN KEY ([OperationId]) REFERENCES [production].[OrderOperations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Confirmations_ProductionOrders_ProductionOrderId] FOREIGN KEY ([ProductionOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Confirmations_WorkCenters_WorkCenterId] FOREIGN KEY ([WorkCenterId]) REFERENCES [organization].[WorkCenters] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_Confirmations_ConfirmedAtUtc_WorkCenterId] ON [production].[Confirmations] ([ConfirmedAtUtc], [WorkCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_Confirmations_MachineId] ON [production].[Confirmations] ([MachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_Confirmations_OperationId] ON [production].[Confirmations] ([OperationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_Confirmations_OperatorId] ON [production].[Confirmations] ([OperatorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_Confirmations_ProductionOrderId] ON [production].[Confirmations] ([ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_Confirmations_ReversalOfId] ON [production].[Confirmations] ([ReversalOfId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_Confirmations_WorkCenterId] ON [production].[Confirmations] ([WorkCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_OrderComponents_MaterialId] ON [production].[OrderComponents] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_OrderComponents_ProductionOrderId] ON [production].[OrderComponents] ([ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_OrderComponents_UomId] ON [production].[OrderComponents] ([UomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_OrderEvents_OccurredAtUtc] ON [production].[OrderEvents] ([OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_OrderEvents_ProductionOrderId_OccurredAtUtc] ON [production].[OrderEvents] ([ProductionOrderId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_OrderOperations_AssignedMachineId] ON [production].[OrderOperations] ([AssignedMachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_OrderOperations_AssignedOperatorId] ON [production].[OrderOperations] ([AssignedOperatorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_OrderOperations_MachineId] ON [production].[OrderOperations] ([MachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OrderOperations_ProductionOrderId_OperationNumber] ON [production].[OrderOperations] ([ProductionOrderId], [OperationNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_OrderOperations_ResourceId] ON [production].[OrderOperations] ([ResourceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_OrderOperations_WorkCenterId_Status] ON [production].[OrderOperations] ([WorkCenterId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_BomId] ON [production].[ProductionOrders] ([BomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_BomRevisionId] ON [production].[ProductionOrders] ([BomRevisionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_CustomerId] ON [production].[ProductionOrders] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_MergedIntoOrderId] ON [production].[ProductionOrders] ([MergedIntoOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_ParentOrderId] ON [production].[ProductionOrders] ([ParentOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_PlantId] ON [production].[ProductionOrders] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_ProductId] ON [production].[ProductionOrders] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_ProductionLineId] ON [production].[ProductionOrders] ([ProductionLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_ProductVariantId] ON [production].[ProductionOrders] ([ProductVariantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_ReworkOfOrderId] ON [production].[ProductionOrders] ([ReworkOfOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_RoutingId] ON [production].[ProductionOrders] ([RoutingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_RoutingRevisionId] ON [production].[ProductionOrders] ([RoutingRevisionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_TenantId_DueDate] ON [production].[ProductionOrders] ([TenantId], [DueDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProductionOrders_TenantId_Number] ON [production].[ProductionOrders] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_TenantId_ProductId] ON [production].[ProductionOrders] ([TenantId], [ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_TenantId_Status_PlantId] ON [production].[ProductionOrders] ([TenantId], [Status], [PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_UomId] ON [production].[ProductionOrders] ([UomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216174733_ProductionExecution'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261216174733_ProductionExecution', N'10.0.16');
END;

COMMIT;
GO

