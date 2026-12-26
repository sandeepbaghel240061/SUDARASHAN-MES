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

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    IF SCHEMA_ID(N'machine') IS NULL EXEC(N'CREATE SCHEMA [machine];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    IF SCHEMA_ID(N'automation') IS NULL EXEC(N'CREATE SCHEMA [automation];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    IF SCHEMA_ID(N'notification') IS NULL EXEC(N'CREATE SCHEMA [notification];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [automation].[AndonCalls] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(30) NOT NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [ProductionLineId] uniqueidentifier NULL,
        [WorkCenterId] uniqueidentifier NULL,
        [MachineId] uniqueidentifier NULL,
        [Category] nvarchar(50) NOT NULL,
        [Source] nvarchar(50) NOT NULL,
        [MachineAlarmId] uniqueidentifier NULL,
        [Message] nvarchar(500) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [RaisedBy] nvarchar(256) NOT NULL,
        [RaisedAtUtc] datetimeoffset NOT NULL,
        [EscalationLevel] int NOT NULL,
        [LastEscalatedAtUtc] datetimeoffset NULL,
        [AcknowledgedBy] nvarchar(256) NULL,
        [AcknowledgedAtUtc] datetimeoffset NULL,
        [ResolvedBy] nvarchar(256) NULL,
        [ResolvedAtUtc] datetimeoffset NULL,
        [Resolution] nvarchar(1000) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AndonCalls] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AndonCalls_Machines_MachineId] FOREIGN KEY ([MachineId]) REFERENCES [organization].[Machines] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AndonCalls_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AndonCalls_ProductionLines_ProductionLineId] FOREIGN KEY ([ProductionLineId]) REFERENCES [organization].[ProductionLines] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AndonCalls_WorkCenters_WorkCenterId] FOREIGN KEY ([WorkCenterId]) REFERENCES [organization].[WorkCenters] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [automation].[AndonEscalationRules] (
        [Id] uniqueidentifier NOT NULL,
        [PlantId] uniqueidentifier NULL,
        [Category] nvarchar(50) NOT NULL,
        [Level] int NOT NULL,
        [AfterMinutes] int NOT NULL,
        [RoleName] nvarchar(256) NOT NULL,
        [NotifyByEmail] bit NOT NULL,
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
        CONSTRAINT [PK_AndonEscalationRules] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AndonEscalationRules_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[EdgeGateways] (
        [Id] uniqueidentifier NOT NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [IsEnabled] bit NOT NULL,
        [KeyHash] nvarchar(128) NULL,
        [KeyIssuedAtUtc] datetimeoffset NULL,
        [ConfigurationVersion] int NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_EdgeGateways] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_EdgeGateways_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[Events] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [MachineId] uniqueidentifier NOT NULL,
        [ConnectionId] uniqueidentifier NULL,
        [Kind] nvarchar(50) NOT NULL,
        [Message] nvarchar(1000) NOT NULL,
        [OccurredAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Events] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[GatewayBatches] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [EdgeGatewayId] uniqueidentifier NOT NULL,
        [BatchId] uniqueidentifier NOT NULL,
        [SampleCount] int NOT NULL,
        [ReceivedAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_GatewayBatches] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[MachineStatus] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [State] nvarchar(50) NOT NULL,
        [StateSinceUtc] datetimeoffset NULL,
        [IsConnected] bit NOT NULL,
        [IsRunning] bit NULL,
        [HasFault] bit NULL,
        [IsInSetup] bit NULL,
        [LastCycleTimeSeconds] decimal(18,4) NULL,
        [LastCycleAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_MachineStatus] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MachineStatus_Machines_Id] FOREIGN KEY ([Id]) REFERENCES [organization].[Machines] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [notification].[Notifications] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Message] nvarchar(2000) NOT NULL,
        [Severity] nvarchar(50) NOT NULL,
        [Link] nvarchar(500) NULL,
        [SourceType] nvarchar(50) NOT NULL,
        [SourceId] uniqueidentifier NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [ReadAtUtc] datetimeoffset NULL,
        [EmailRequested] bit NOT NULL,
        [EmailAttempts] int NOT NULL,
        [EmailSentAtUtc] datetimeoffset NULL,
        [EmailError] nvarchar(500) NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[StateHistory] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [MachineId] uniqueidentifier NOT NULL,
        [State] nvarchar(50) NOT NULL,
        [StartUtc] datetimeoffset NOT NULL,
        [EndUtc] datetimeoffset NULL,
        CONSTRAINT [PK_StateHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StateHistory_Machines_MachineId] FOREIGN KEY ([MachineId]) REFERENCES [organization].[Machines] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[TagHistory] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [TagId] uniqueidentifier NOT NULL,
        [MachineId] uniqueidentifier NOT NULL,
        [Value] nvarchar(1000) NOT NULL,
        [NumericValue] decimal(28,8) NULL,
        [Quality] nvarchar(50) NOT NULL,
        [TimestampUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_TagHistory] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[Connections] (
        [Id] uniqueidentifier NOT NULL,
        [MachineId] uniqueidentifier NOT NULL,
        [EdgeGatewayId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Protocol] nvarchar(50) NOT NULL,
        [Endpoint] nvarchar(300) NOT NULL,
        [Port] int NULL,
        [OptionsJson] nvarchar(4000) NULL,
        [PollingIntervalMilliseconds] int NOT NULL,
        [TimeoutMilliseconds] int NOT NULL,
        [ReconnectMinimumSeconds] int NOT NULL,
        [ReconnectMaximumSeconds] int NOT NULL,
        [AutoReportProduction] bit NOT NULL,
        [IsEnabled] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Connections] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Connections_EdgeGateways_EdgeGatewayId] FOREIGN KEY ([EdgeGatewayId]) REFERENCES [machine].[EdgeGateways] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Connections_Machines_MachineId] FOREIGN KEY ([MachineId]) REFERENCES [organization].[Machines] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[GatewayStatus] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [LastSeenAtUtc] datetimeoffset NULL,
        [AgentVersion] nvarchar(50) NULL,
        [HostName] nvarchar(200) NULL,
        [ReportedConfigurationVersion] int NOT NULL,
        [BufferedSampleCount] bigint NOT NULL,
        [DroppedSampleCount] bigint NOT NULL,
        [OldestBufferedSampleUtc] datetimeoffset NULL,
        CONSTRAINT [PK_GatewayStatus] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GatewayStatus_EdgeGateways_Id] FOREIGN KEY ([Id]) REFERENCES [machine].[EdgeGateways] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[ConnectionStatus] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [MachineId] uniqueidentifier NOT NULL,
        [State] nvarchar(50) NOT NULL,
        [StateSinceUtc] datetimeoffset NULL,
        [LastConnectedAtUtc] datetimeoffset NULL,
        [LastDataAtUtc] datetimeoffset NULL,
        [LastError] nvarchar(1000) NULL,
        [ReconnectCount] int NOT NULL,
        CONSTRAINT [PK_ConnectionStatus] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ConnectionStatus_Connections_Id] FOREIGN KEY ([Id]) REFERENCES [machine].[Connections] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[Tags] (
        [Id] uniqueidentifier NOT NULL,
        [ConnectionId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Address] nvarchar(300) NOT NULL,
        [DataType] nvarchar(50) NOT NULL,
        [Access] nvarchar(50) NOT NULL,
        [Role] nvarchar(50) NOT NULL,
        [ScaleFactor] decimal(18,6) NOT NULL,
        [Offset] decimal(18,6) NOT NULL,
        [Deadband] decimal(18,6) NOT NULL,
        [EngineeringUnit] nvarchar(20) NULL,
        [IsHistorized] bit NOT NULL,
        [IsEnabled] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Tags] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Tags_Connections_ConnectionId] FOREIGN KEY ([ConnectionId]) REFERENCES [machine].[Connections] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[AlarmRules] (
        [Id] uniqueidentifier NOT NULL,
        [ConnectionId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [TagId] uniqueidentifier NOT NULL,
        [Condition] nvarchar(50) NOT NULL,
        [Threshold] nvarchar(100) NOT NULL,
        [Severity] nvarchar(50) NOT NULL,
        [Message] nvarchar(500) NOT NULL,
        [RaiseAndon] bit NOT NULL,
        [AndonCategory] nvarchar(50) NOT NULL,
        [IsEnabled] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AlarmRules] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AlarmRules_Connections_ConnectionId] FOREIGN KEY ([ConnectionId]) REFERENCES [machine].[Connections] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AlarmRules_Tags_TagId] FOREIGN KEY ([TagId]) REFERENCES [machine].[Tags] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[Handshakes] (
        [Id] uniqueidentifier NOT NULL,
        [ConnectionId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [TriggerTagId] uniqueidentifier NOT NULL,
        [TriggerValue] nvarchar(100) NOT NULL,
        [Action] nvarchar(50) NOT NULL,
        [AcknowledgeTagId] uniqueidentifier NOT NULL,
        [SuccessValue] nvarchar(100) NOT NULL,
        [FailureValue] nvarchar(100) NOT NULL,
        [IsEnabled] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Handshakes] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Handshakes_Connections_ConnectionId] FOREIGN KEY ([ConnectionId]) REFERENCES [machine].[Connections] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Handshakes_Tags_AcknowledgeTagId] FOREIGN KEY ([AcknowledgeTagId]) REFERENCES [machine].[Tags] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Handshakes_Tags_TriggerTagId] FOREIGN KEY ([TriggerTagId]) REFERENCES [machine].[Tags] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[TagValues] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [ConnectionId] uniqueidentifier NOT NULL,
        [MachineId] uniqueidentifier NOT NULL,
        [Value] nvarchar(1000) NULL,
        [NumericValue] decimal(28,8) NULL,
        [Quality] nvarchar(50) NOT NULL,
        [SourceTimestampUtc] datetimeoffset NULL,
        [ReceivedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_TagValues] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TagValues_Tags_Id] FOREIGN KEY ([Id]) REFERENCES [machine].[Tags] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[WriteCommands] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [EdgeGatewayId] uniqueidentifier NOT NULL,
        [ConnectionId] uniqueidentifier NOT NULL,
        [MachineId] uniqueidentifier NOT NULL,
        [TagId] uniqueidentifier NOT NULL,
        [Value] nvarchar(1000) NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [RequestedBy] nvarchar(256) NOT NULL,
        [RequestedAtUtc] datetimeoffset NOT NULL,
        [ExpiresAtUtc] datetimeoffset NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [SentAtUtc] datetimeoffset NULL,
        [CompletedAtUtc] datetimeoffset NULL,
        [Error] nvarchar(1000) NULL,
        CONSTRAINT [PK_WriteCommands] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WriteCommands_Tags_TagId] FOREIGN KEY ([TagId]) REFERENCES [machine].[Tags] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE TABLE [machine].[Alarms] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [AlarmRuleId] uniqueidentifier NOT NULL,
        [ConnectionId] uniqueidentifier NOT NULL,
        [MachineId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Message] nvarchar(500) NOT NULL,
        [Severity] nvarchar(50) NOT NULL,
        [TriggerValue] nvarchar(100) NOT NULL,
        [RaisedAtUtc] datetimeoffset NOT NULL,
        [ClearedAtUtc] datetimeoffset NULL,
        [AcknowledgedAtUtc] datetimeoffset NULL,
        [AcknowledgedBy] nvarchar(256) NULL,
        [AndonCallId] uniqueidentifier NULL,
        CONSTRAINT [PK_Alarms] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Alarms_AlarmRules_AlarmRuleId] FOREIGN KEY ([AlarmRuleId]) REFERENCES [machine].[AlarmRules] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Alarms_Machines_MachineId] FOREIGN KEY ([MachineId]) REFERENCES [organization].[Machines] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AlarmRules_ConnectionId_Code] ON [machine].[AlarmRules] ([ConnectionId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_AlarmRules_TagId] ON [machine].[AlarmRules] ([TagId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_Alarms_AlarmRuleId_ClearedAtUtc] ON [machine].[Alarms] ([AlarmRuleId], [ClearedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_Alarms_MachineId_RaisedAtUtc] ON [machine].[Alarms] ([MachineId], [RaisedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_AndonCalls_MachineId] ON [automation].[AndonCalls] ([MachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_AndonCalls_PlantId_RaisedAtUtc] ON [automation].[AndonCalls] ([PlantId], [RaisedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_AndonCalls_ProductionLineId] ON [automation].[AndonCalls] ([ProductionLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AndonCalls_TenantId_Number] ON [automation].[AndonCalls] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_AndonCalls_TenantId_Status] ON [automation].[AndonCalls] ([TenantId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_AndonCalls_WorkCenterId] ON [automation].[AndonCalls] ([WorkCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_AndonEscalationRules_PlantId] ON [automation].[AndonEscalationRules] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_AndonEscalationRules_TenantId_Category_Level] ON [automation].[AndonEscalationRules] ([TenantId], [Category], [Level]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_Connections_EdgeGatewayId] ON [machine].[Connections] ([EdgeGatewayId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_Connections_MachineId] ON [machine].[Connections] ([MachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Connections_TenantId_Code] ON [machine].[Connections] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_ConnectionStatus_MachineId] ON [machine].[ConnectionStatus] ([MachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_EdgeGateways_PlantId] ON [machine].[EdgeGateways] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_EdgeGateways_TenantId_Code] ON [machine].[EdgeGateways] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_Events_MachineId_OccurredAtUtc] ON [machine].[Events] ([MachineId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_Events_TenantId_OccurredAtUtc] ON [machine].[Events] ([TenantId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GatewayBatches_EdgeGatewayId_BatchId] ON [machine].[GatewayBatches] ([EdgeGatewayId], [BatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_GatewayBatches_ReceivedAtUtc] ON [machine].[GatewayBatches] ([ReceivedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_Handshakes_AcknowledgeTagId] ON [machine].[Handshakes] ([AcknowledgeTagId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Handshakes_ConnectionId_Code] ON [machine].[Handshakes] ([ConnectionId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_Handshakes_TriggerTagId] ON [machine].[Handshakes] ([TriggerTagId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_Notifications_EmailRequested_EmailSentAtUtc] ON [notification].[Notifications] ([EmailRequested], [EmailSentAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_Notifications_UserId_ReadAtUtc_CreatedAtUtc] ON [notification].[Notifications] ([UserId], [ReadAtUtc], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_StateHistory_MachineId_StartUtc] ON [machine].[StateHistory] ([MachineId], [StartUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_TagHistory_TagId_TimestampUtc] ON [machine].[TagHistory] ([TagId], [TimestampUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_TagHistory_TenantId_TimestampUtc] ON [machine].[TagHistory] ([TenantId], [TimestampUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Tags_ConnectionId_Code] ON [machine].[Tags] ([ConnectionId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_TagValues_ConnectionId] ON [machine].[TagValues] ([ConnectionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_TagValues_MachineId] ON [machine].[TagValues] ([MachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_WriteCommands_EdgeGatewayId_Status] ON [machine].[WriteCommands] ([EdgeGatewayId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_WriteCommands_MachineId_RequestedAtUtc] ON [machine].[WriteCommands] ([MachineId], [RequestedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    CREATE INDEX [IX_WriteCommands_TagId] ON [machine].[WriteCommands] ([TagId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217143923_MachineIntegration'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217143923_MachineIntegration', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    IF SCHEMA_ID(N'traceability') IS NULL EXEC(N'CREATE SCHEMA [traceability];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    IF SCHEMA_ID(N'material') IS NULL EXEC(N'CREATE SCHEMA [material];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    IF SCHEMA_ID(N'warehouse') IS NULL EXEC(N'CREATE SCHEMA [warehouse];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE TABLE [material].[Lots] (
        [Id] uniqueidentifier NOT NULL,
        [LotNumber] nvarchar(50) NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [Origin] nvarchar(50) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [StatusReason] nvarchar(500) NULL,
        [StatusChangedAtUtc] datetimeoffset NOT NULL,
        [StatusChangedBy] nvarchar(256) NOT NULL,
        [CreatedFirstAtUtc] datetimeoffset NOT NULL,
        [ManufacturedOn] date NULL,
        [ExpiresOn] date NULL,
        [SupplierId] uniqueidentifier NULL,
        [SupplierLotNumber] nvarchar(100) NULL,
        [ReceiptReference] nvarchar(100) NULL,
        [ProductionOrderId] uniqueidentifier NULL,
        [ReceivedQuantity] decimal(18,6) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Lots] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Lots_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Lots_ProductionOrders_ProductionOrderId] FOREIGN KEY ([ProductionOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Lots_Suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [masterdata].[Suppliers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE TABLE [warehouse].[Movements] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [LotId] uniqueidentifier NULL,
        [SerialUnitId] uniqueidentifier NULL,
        [FromLocationId] uniqueidentifier NULL,
        [ToLocationId] uniqueidentifier NULL,
        [Quantity] decimal(18,6) NOT NULL,
        [UomId] uniqueidentifier NOT NULL,
        [ProductionOrderId] uniqueidentifier NULL,
        [OrderComponentId] uniqueidentifier NULL,
        [OperationNumber] int NULL,
        [Reason] nvarchar(500) NULL,
        [Reference] nvarchar(100) NULL,
        [PostedAtUtc] datetimeoffset NOT NULL,
        [PostedBy] nvarchar(256) NOT NULL,
        CONSTRAINT [PK_Movements] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE TABLE [material].[SerialNumbers] (
        [Id] uniqueidentifier NOT NULL,
        [SerialNumber] nvarchar(50) NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [LotId] uniqueidentifier NULL,
        [Status] nvarchar(50) NOT NULL,
        [StorageLocationId] uniqueidentifier NULL,
        [ProducedByOrderId] uniqueidentifier NULL,
        [ConsumedByOrderId] uniqueidentifier NULL,
        [StatusReason] nvarchar(500) NULL,
        [LastMovedAtUtc] datetimeoffset NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_SerialNumbers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SerialNumbers_Lots_LotId] FOREIGN KEY ([LotId]) REFERENCES [material].[Lots] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SerialNumbers_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SerialNumbers_ProductionOrders_ConsumedByOrderId] FOREIGN KEY ([ConsumedByOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SerialNumbers_ProductionOrders_ProducedByOrderId] FOREIGN KEY ([ProducedByOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SerialNumbers_StorageLocations_StorageLocationId] FOREIGN KEY ([StorageLocationId]) REFERENCES [organization].[StorageLocations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE TABLE [warehouse].[StockBalances] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [LotId] uniqueidentifier NULL,
        [StorageLocationId] uniqueidentifier NOT NULL,
        [WarehouseId] uniqueidentifier NOT NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [Quantity] decimal(18,6) NOT NULL,
        [LastMovementAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_StockBalances] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StockBalances_Lots_LotId] FOREIGN KEY ([LotId]) REFERENCES [material].[Lots] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockBalances_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockBalances_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockBalances_StorageLocations_StorageLocationId] FOREIGN KEY ([StorageLocationId]) REFERENCES [organization].[StorageLocations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockBalances_Warehouses_WarehouseId] FOREIGN KEY ([WarehouseId]) REFERENCES [organization].[Warehouses] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE TABLE [traceability].[GenealogyLinks] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [ProductionOrderId] uniqueidentifier NOT NULL,
        [OrderComponentId] uniqueidentifier NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [LotId] uniqueidentifier NULL,
        [SerialUnitId] uniqueidentifier NULL,
        [Quantity] decimal(18,6) NOT NULL,
        [UomId] uniqueidentifier NOT NULL,
        [FirstLinkedAtUtc] datetimeoffset NOT NULL,
        [LastLinkedAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_GenealogyLinks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GenealogyLinks_Lots_LotId] FOREIGN KEY ([LotId]) REFERENCES [material].[Lots] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GenealogyLinks_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GenealogyLinks_ProductionOrders_ProductionOrderId] FOREIGN KEY ([ProductionOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GenealogyLinks_SerialNumbers_SerialUnitId] FOREIGN KEY ([SerialUnitId]) REFERENCES [material].[SerialNumbers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_GenealogyLinks_LotId] ON [traceability].[GenealogyLinks] ([LotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_GenealogyLinks_MaterialId] ON [traceability].[GenealogyLinks] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_GenealogyLinks_ProductionOrderId] ON [traceability].[GenealogyLinks] ([ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_GenealogyLinks_SerialUnitId] ON [traceability].[GenealogyLinks] ([SerialUnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_GenealogyLinks_TenantId_MaterialId] ON [traceability].[GenealogyLinks] ([TenantId], [MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GenealogyLinks_TenantId_ProductionOrderId_OrderComponentId_LotId_SerialUnitId] ON [traceability].[GenealogyLinks] ([TenantId], [ProductionOrderId], [OrderComponentId], [LotId], [SerialUnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_Lots_MaterialId] ON [material].[Lots] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_Lots_ProductionOrderId] ON [material].[Lots] ([ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_Lots_SupplierId] ON [material].[Lots] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_Lots_TenantId_LotNumber] ON [material].[Lots] ([TenantId], [LotNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Lots_TenantId_MaterialId_LotNumber] ON [material].[Lots] ([TenantId], [MaterialId], [LotNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_Lots_TenantId_Status_ExpiresOn] ON [material].[Lots] ([TenantId], [Status], [ExpiresOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_Movements_LotId] ON [warehouse].[Movements] ([LotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_Movements_MaterialId_PostedAtUtc] ON [warehouse].[Movements] ([MaterialId], [PostedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_Movements_ProductionOrderId] ON [warehouse].[Movements] ([ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_Movements_SerialUnitId] ON [warehouse].[Movements] ([SerialUnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_Movements_TenantId_PostedAtUtc] ON [warehouse].[Movements] ([TenantId], [PostedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_SerialNumbers_ConsumedByOrderId] ON [material].[SerialNumbers] ([ConsumedByOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_SerialNumbers_LotId] ON [material].[SerialNumbers] ([LotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_SerialNumbers_MaterialId] ON [material].[SerialNumbers] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_SerialNumbers_ProducedByOrderId] ON [material].[SerialNumbers] ([ProducedByOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_SerialNumbers_StorageLocationId] ON [material].[SerialNumbers] ([StorageLocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SerialNumbers_TenantId_MaterialId_SerialNumber] ON [material].[SerialNumbers] ([TenantId], [MaterialId], [SerialNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_SerialNumbers_TenantId_SerialNumber] ON [material].[SerialNumbers] ([TenantId], [SerialNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_StockBalances_LotId] ON [warehouse].[StockBalances] ([LotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_StockBalances_MaterialId] ON [warehouse].[StockBalances] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_StockBalances_PlantId] ON [warehouse].[StockBalances] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_StockBalances_StorageLocationId] ON [warehouse].[StockBalances] ([StorageLocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StockBalances_TenantId_MaterialId_LotId_StorageLocationId] ON [warehouse].[StockBalances] ([TenantId], [MaterialId], [LotId], [StorageLocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_StockBalances_TenantId_PlantId_MaterialId] ON [warehouse].[StockBalances] ([TenantId], [PlantId], [MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    CREATE INDEX [IX_StockBalances_WarehouseId] ON [warehouse].[StockBalances] ([WarehouseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218011956_MaterialTraceability'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218011956_MaterialTraceability', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    IF SCHEMA_ID(N'quality') IS NULL EXEC(N'CREATE SCHEMA [quality];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE TABLE [quality].[CorrectiveActions] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Source] nvarchar(500) NULL,
        [PlantId] uniqueidentifier NULL,
        [Owner] nvarchar(256) NOT NULL,
        [DueDate] date NULL,
        [Status] nvarchar(50) NOT NULL,
        [OpenedAtUtc] datetimeoffset NOT NULL,
        [OpenedBy] nvarchar(256) NOT NULL,
        [TeamMembers] nvarchar(1000) NULL,
        [ProblemStatement] nvarchar(4000) NULL,
        [ContainmentSummary] nvarchar(2000) NULL,
        [RootCauseSummary] nvarchar(2000) NULL,
        [PreventRecurrence] nvarchar(2000) NULL,
        [EffectivenessEvidence] nvarchar(4000) NULL,
        [VerifiedBy] nvarchar(256) NULL,
        [VerifiedAtUtc] datetimeoffset NULL,
        [ClosedAtUtc] datetimeoffset NULL,
        [CancelReason] nvarchar(1000) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_CorrectiveActions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CorrectiveActions_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE TABLE [quality].[DefectCodes] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Category] nvarchar(100) NULL,
        [DefaultSeverity] nvarchar(50) NOT NULL,
        [Description] nvarchar(1000) NULL,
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
        CONSTRAINT [PK_DefectCodes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE TABLE [quality].[InspectionPlans] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [PlanVersion] int NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [InspectionType] nvarchar(50) NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [SupplierId] uniqueidentifier NULL,
        [PlantId] uniqueidentifier NULL,
        [Description] nvarchar(2000) NULL,
        [Status] nvarchar(50) NOT NULL,
        [LastEditedBy] nvarchar(256) NOT NULL,
        [ReleasedBy] nvarchar(256) NULL,
        [ReleasedAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_InspectionPlans] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InspectionPlans_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InspectionPlans_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InspectionPlans_Suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [masterdata].[Suppliers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE TABLE [quality].[Measurements] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Source] nvarchar(50) NOT NULL,
        [MaterialId] uniqueidentifier NULL,
        [PlantId] uniqueidentifier NULL,
        [InspectionLotId] uniqueidentifier NULL,
        [InspectionResultId] uniqueidentifier NULL,
        [InspectionCharacteristicId] uniqueidentifier NULL,
        [ProductionOrderId] uniqueidentifier NULL,
        [OrderOperationId] uniqueidentifier NULL,
        [QualityCheckpointId] uniqueidentifier NULL,
        [MachineId] uniqueidentifier NULL,
        [CharacteristicName] nvarchar(200) NOT NULL,
        [LowerLimit] decimal(18,6) NULL,
        [UpperLimit] decimal(18,6) NULL,
        [SampleNumber] int NOT NULL,
        [Value] decimal(18,6) NULL,
        [IsConforming] bit NOT NULL,
        [SerialNumber] nvarchar(50) NULL,
        [DefectCodeId] uniqueidentifier NULL,
        [Comment] nvarchar(500) NULL,
        [IsValid] bit NOT NULL,
        [RecordedAtUtc] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(256) NOT NULL,
        CONSTRAINT [PK_Measurements] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE TABLE [quality].[SamplingPlans] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Method] nvarchar(50) NOT NULL,
        [FixedSampleSize] int NULL,
        [SamplePercent] decimal(7,3) NULL,
        [AcceptanceNumber] int NOT NULL,
        [Description] nvarchar(1000) NULL,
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
        CONSTRAINT [PK_SamplingPlans] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE TABLE [quality].[CapaActions] (
        [Id] uniqueidentifier NOT NULL,
        [CorrectiveActionId] uniqueidentifier NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [Responsible] nvarchar(256) NOT NULL,
        [DueDate] date NULL,
        [Status] nvarchar(50) NOT NULL,
        [Result] nvarchar(1000) NULL,
        [CompletedBy] nvarchar(256) NULL,
        [CompletedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_CapaActions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CapaActions_CorrectiveActions_CorrectiveActionId] FOREIGN KEY ([CorrectiveActionId]) REFERENCES [quality].[CorrectiveActions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE TABLE [quality].[RootCauses] (
        [Id] uniqueidentifier NOT NULL,
        [CorrectiveActionId] uniqueidentifier NOT NULL,
        [Method] nvarchar(50) NOT NULL,
        [Category] nvarchar(50) NULL,
        [Description] nvarchar(1000) NOT NULL,
        [WhyChain] nvarchar(2000) NULL,
        [IsConfirmed] bit NOT NULL,
        CONSTRAINT [PK_RootCauses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RootCauses_CorrectiveActions_CorrectiveActionId] FOREIGN KEY ([CorrectiveActionId]) REFERENCES [quality].[CorrectiveActions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE TABLE [quality].[InspectionLots] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [InspectionType] nvarchar(50) NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [PlantId] uniqueidentifier NULL,
        [MaterialLotId] uniqueidentifier NULL,
        [ProductionOrderId] uniqueidentifier NULL,
        [SupplierId] uniqueidentifier NULL,
        [LotQuantity] decimal(18,6) NOT NULL,
        [UomId] uniqueidentifier NULL,
        [Reference] nvarchar(100) NULL,
        [InspectionPlanId] uniqueidentifier NULL,
        [PlanCode] nvarchar(50) NULL,
        [PlanVersion] int NULL,
        [Status] nvarchar(50) NOT NULL,
        [CreatedOnUtc] datetimeoffset NOT NULL,
        [CreatedByName] nvarchar(256) NOT NULL,
        [Verdict] nvarchar(50) NULL,
        [Decision] nvarchar(50) NULL,
        [DecisionReason] nvarchar(1000) NULL,
        [DecidedBy] nvarchar(256) NULL,
        [DecidedAtUtc] datetimeoffset NULL,
        [NonconformanceId] uniqueidentifier NULL,
        [CancelReason] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_InspectionLots] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InspectionLots_InspectionPlans_InspectionPlanId] FOREIGN KEY ([InspectionPlanId]) REFERENCES [quality].[InspectionPlans] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InspectionLots_Lots_MaterialLotId] FOREIGN KEY ([MaterialLotId]) REFERENCES [material].[Lots] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InspectionLots_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InspectionLots_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InspectionLots_ProductionOrders_ProductionOrderId] FOREIGN KEY ([ProductionOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InspectionLots_Suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [masterdata].[Suppliers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InspectionLots_UnitsOfMeasure_UomId] FOREIGN KEY ([UomId]) REFERENCES [masterdata].[UnitsOfMeasure] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE TABLE [quality].[InspectionCharacteristics] (
        [Id] uniqueidentifier NOT NULL,
        [InspectionPlanId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [NominalValue] decimal(18,6) NULL,
        [LowerLimit] decimal(18,6) NULL,
        [UpperLimit] decimal(18,6) NULL,
        [UomId] uniqueidentifier NULL,
        [SamplingPlanId] uniqueidentifier NULL,
        [Severity] nvarchar(50) NOT NULL,
        [IsMandatory] bit NOT NULL,
        [IsSpcRelevant] bit NOT NULL,
        [InspectionMethod] nvarchar(200) NULL,
        [Instructions] nvarchar(2000) NULL,
        CONSTRAINT [PK_InspectionCharacteristics] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InspectionCharacteristics_InspectionPlans_InspectionPlanId] FOREIGN KEY ([InspectionPlanId]) REFERENCES [quality].[InspectionPlans] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_InspectionCharacteristics_SamplingPlans_SamplingPlanId] FOREIGN KEY ([SamplingPlanId]) REFERENCES [quality].[SamplingPlans] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InspectionCharacteristics_UnitsOfMeasure_UomId] FOREIGN KEY ([UomId]) REFERENCES [masterdata].[UnitsOfMeasure] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE TABLE [quality].[SamplingPlanRows] (
        [Id] uniqueidentifier NOT NULL,
        [SamplingPlanId] uniqueidentifier NOT NULL,
        [FromLotSize] int NOT NULL,
        [ToLotSize] int NULL,
        [SampleSize] int NOT NULL,
        [AcceptanceNumber] int NOT NULL,
        CONSTRAINT [PK_SamplingPlanRows] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SamplingPlanRows_SamplingPlans_SamplingPlanId] FOREIGN KEY ([SamplingPlanId]) REFERENCES [quality].[SamplingPlans] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE TABLE [quality].[InspectionResults] (
        [Id] uniqueidentifier NOT NULL,
        [InspectionLotId] uniqueidentifier NOT NULL,
        [InspectionCharacteristicId] uniqueidentifier NULL,
        [Sequence] int NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [NominalValue] decimal(18,6) NULL,
        [LowerLimit] decimal(18,6) NULL,
        [UpperLimit] decimal(18,6) NULL,
        [UomId] uniqueidentifier NULL,
        [Severity] nvarchar(50) NOT NULL,
        [IsMandatory] bit NOT NULL,
        [IsSpcRelevant] bit NOT NULL,
        [InspectionMethod] nvarchar(200) NULL,
        [Instructions] nvarchar(2000) NULL,
        [SampleSize] int NOT NULL,
        [AcceptanceNumber] int NOT NULL,
        [InspectedCount] int NOT NULL,
        [DefectiveCount] int NOT NULL,
        [MeanValue] decimal(18,6) NULL,
        [MinimumValue] decimal(18,6) NULL,
        [MaximumValue] decimal(18,6) NULL,
        [Verdict] nvarchar(50) NULL,
        [DefectCodeId] uniqueidentifier NULL,
        [Comment] nvarchar(1000) NULL,
        [RecordedBy] nvarchar(256) NULL,
        [RecordedAtUtc] datetimeoffset NULL,
        [ResetCount] int NOT NULL,
        [LastResetReason] nvarchar(800) NULL,
        CONSTRAINT [PK_InspectionResults] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InspectionResults_DefectCodes_DefectCodeId] FOREIGN KEY ([DefectCodeId]) REFERENCES [quality].[DefectCodes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InspectionResults_InspectionLots_InspectionLotId] FOREIGN KEY ([InspectionLotId]) REFERENCES [quality].[InspectionLots] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_InspectionResults_UnitsOfMeasure_UomId] FOREIGN KEY ([UomId]) REFERENCES [masterdata].[UnitsOfMeasure] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE TABLE [quality].[Nonconformances] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(4000) NULL,
        [Source] nvarchar(50) NOT NULL,
        [Severity] nvarchar(50) NOT NULL,
        [DefectCodeId] uniqueidentifier NULL,
        [PlantId] uniqueidentifier NULL,
        [MaterialId] uniqueidentifier NULL,
        [MaterialLotId] uniqueidentifier NULL,
        [SerialUnitId] uniqueidentifier NULL,
        [ProductionOrderId] uniqueidentifier NULL,
        [OrderOperationId] uniqueidentifier NULL,
        [InspectionLotId] uniqueidentifier NULL,
        [QualityCheckpointId] uniqueidentifier NULL,
        [SupplierId] uniqueidentifier NULL,
        [CustomerId] uniqueidentifier NULL,
        [AffectedQuantity] decimal(18,6) NULL,
        [ContainmentAction] nvarchar(2000) NULL,
        [Status] nvarchar(50) NOT NULL,
        [ReportedAtUtc] datetimeoffset NOT NULL,
        [ReportedBy] nvarchar(256) NOT NULL,
        [Disposition] nvarchar(50) NULL,
        [DispositionReason] nvarchar(1000) NULL,
        [DispositionedBy] nvarchar(256) NULL,
        [DispositionedAtUtc] datetimeoffset NULL,
        [ClosingComment] nvarchar(1000) NULL,
        [ClosedBy] nvarchar(256) NULL,
        [ClosedAtUtc] datetimeoffset NULL,
        [CorrectiveActionId] uniqueidentifier NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Nonconformances] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Nonconformances_CorrectiveActions_CorrectiveActionId] FOREIGN KEY ([CorrectiveActionId]) REFERENCES [quality].[CorrectiveActions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Nonconformances_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [masterdata].[Customers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Nonconformances_DefectCodes_DefectCodeId] FOREIGN KEY ([DefectCodeId]) REFERENCES [quality].[DefectCodes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Nonconformances_InspectionLots_InspectionLotId] FOREIGN KEY ([InspectionLotId]) REFERENCES [quality].[InspectionLots] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Nonconformances_Lots_MaterialLotId] FOREIGN KEY ([MaterialLotId]) REFERENCES [material].[Lots] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Nonconformances_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Nonconformances_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Nonconformances_ProductionOrders_ProductionOrderId] FOREIGN KEY ([ProductionOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Nonconformances_SerialNumbers_SerialUnitId] FOREIGN KEY ([SerialUnitId]) REFERENCES [material].[SerialNumbers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Nonconformances_Suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [masterdata].[Suppliers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_CapaActions_CorrectiveActionId] ON [quality].[CapaActions] ([CorrectiveActionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_CorrectiveActions_PlantId] ON [quality].[CorrectiveActions] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CorrectiveActions_TenantId_Number] ON [quality].[CorrectiveActions] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_CorrectiveActions_TenantId_Status_DueDate] ON [quality].[CorrectiveActions] ([TenantId], [Status], [DueDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_DefectCodes_TenantId_Code] ON [quality].[DefectCodes] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InspectionCharacteristics_InspectionPlanId_Sequence] ON [quality].[InspectionCharacteristics] ([InspectionPlanId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionCharacteristics_SamplingPlanId] ON [quality].[InspectionCharacteristics] ([SamplingPlanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionCharacteristics_UomId] ON [quality].[InspectionCharacteristics] ([UomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionLots_InspectionPlanId] ON [quality].[InspectionLots] ([InspectionPlanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionLots_MaterialId] ON [quality].[InspectionLots] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionLots_MaterialLotId] ON [quality].[InspectionLots] ([MaterialLotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionLots_PlantId] ON [quality].[InspectionLots] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionLots_ProductionOrderId] ON [quality].[InspectionLots] ([ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionLots_SupplierId] ON [quality].[InspectionLots] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_InspectionLots_TenantId_Number] ON [quality].[InspectionLots] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionLots_TenantId_Status_InspectionType] ON [quality].[InspectionLots] ([TenantId], [Status], [InspectionType]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionLots_TenantId_SupplierId_CreatedOnUtc] ON [quality].[InspectionLots] ([TenantId], [SupplierId], [CreatedOnUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionLots_UomId] ON [quality].[InspectionLots] ([UomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionPlans_MaterialId] ON [quality].[InspectionPlans] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionPlans_PlantId] ON [quality].[InspectionPlans] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionPlans_SupplierId] ON [quality].[InspectionPlans] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_InspectionPlans_TenantId_Code_PlanVersion] ON [quality].[InspectionPlans] ([TenantId], [Code], [PlanVersion]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionPlans_TenantId_MaterialId_InspectionType_Status] ON [quality].[InspectionPlans] ([TenantId], [MaterialId], [InspectionType], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionResults_DefectCodeId] ON [quality].[InspectionResults] ([DefectCodeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionResults_InspectionCharacteristicId] ON [quality].[InspectionResults] ([InspectionCharacteristicId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InspectionResults_InspectionLotId_Sequence] ON [quality].[InspectionResults] ([InspectionLotId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_InspectionResults_UomId] ON [quality].[InspectionResults] ([UomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Measurements_InspectionCharacteristicId_RecordedAtUtc] ON [quality].[Measurements] ([InspectionCharacteristicId], [RecordedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Measurements_InspectionResultId] ON [quality].[Measurements] ([InspectionResultId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Measurements_OrderOperationId_QualityCheckpointId] ON [quality].[Measurements] ([OrderOperationId], [QualityCheckpointId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Measurements_QualityCheckpointId_RecordedAtUtc] ON [quality].[Measurements] ([QualityCheckpointId], [RecordedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Measurements_TenantId_RecordedAtUtc] ON [quality].[Measurements] ([TenantId], [RecordedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Nonconformances_CorrectiveActionId] ON [quality].[Nonconformances] ([CorrectiveActionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Nonconformances_CustomerId] ON [quality].[Nonconformances] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Nonconformances_DefectCodeId] ON [quality].[Nonconformances] ([DefectCodeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Nonconformances_InspectionLotId] ON [quality].[Nonconformances] ([InspectionLotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Nonconformances_MaterialId] ON [quality].[Nonconformances] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Nonconformances_MaterialLotId] ON [quality].[Nonconformances] ([MaterialLotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Nonconformances_PlantId] ON [quality].[Nonconformances] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Nonconformances_ProductionOrderId] ON [quality].[Nonconformances] ([ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Nonconformances_SerialUnitId] ON [quality].[Nonconformances] ([SerialUnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Nonconformances_SupplierId] ON [quality].[Nonconformances] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Nonconformances_TenantId_Number] ON [quality].[Nonconformances] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Nonconformances_TenantId_Status_Severity] ON [quality].[Nonconformances] ([TenantId], [Status], [Severity]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_Nonconformances_TenantId_SupplierId_ReportedAtUtc] ON [quality].[Nonconformances] ([TenantId], [SupplierId], [ReportedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE INDEX [IX_RootCauses_CorrectiveActionId] ON [quality].[RootCauses] ([CorrectiveActionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SamplingPlanRows_SamplingPlanId_FromLotSize] ON [quality].[SamplingPlanRows] ([SamplingPlanId], [FromLotSize]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SamplingPlans_TenantId_Code] ON [quality].[SamplingPlans] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218120106_QualityManagement'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218120106_QualityManagement', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    IF SCHEMA_ID(N'maintenance') IS NULL EXEC(N'CREATE SCHEMA [maintenance];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    IF SCHEMA_ID(N'workforce') IS NULL EXEC(N'CREATE SCHEMA [workforce];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [AssignedAtUtc] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [AssignedMachineId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [AssignedWorkCenterId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [CalibrationIntervalDays] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [IsTorqueTool] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [LastCalibratedOn] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [LastCalibrationFailed] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [LastUsedAtUtc] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [LifeLimit] decimal(18,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [LifeUnit] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [LifeWarningPercent] int NOT NULL DEFAULT 90;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [RegrindCount] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [TorqueMaximumNewtonMetres] decimal(18,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [TorqueMinimumNewtonMetres] decimal(18,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [TotalUsageCount] decimal(18,4) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD [UsageCount] decimal(18,4) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Equipment] ADD [CalibrationDueOn] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Equipment] ADD [CalibrationIntervalDays] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Equipment] ADD [DecommissionedOn] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Equipment] ADD [LastCalibratedOn] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Equipment] ADD [LastCalibrationResult] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE TABLE [maintenance].[MaintenancePlans] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [EquipmentId] uniqueidentifier NULL,
        [ToolId] uniqueidentifier NULL,
        [PlantId] uniqueidentifier NULL,
        [Type] nvarchar(50) NOT NULL,
        [Trigger] nvarchar(50) NOT NULL,
        [IntervalDays] int NULL,
        [UsageInterval] decimal(18,4) NULL,
        [UsageUnit] nvarchar(30) NULL,
        [LeadDays] int NOT NULL,
        [Priority] nvarchar(50) NOT NULL,
        [EstimatedMinutes] int NOT NULL,
        [IsActive] bit NOT NULL,
        [LastPerformedOn] date NULL,
        [MeterAtLastPerformance] decimal(18,4) NOT NULL,
        [CurrentMeterReading] decimal(18,4) NOT NULL,
        [MeterReadAtUtc] datetimeoffset NULL,
        [NextDueOn] date NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_MaintenancePlans] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MaintenancePlans_Equipment_EquipmentId] FOREIGN KEY ([EquipmentId]) REFERENCES [masterdata].[Equipment] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenancePlans_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenancePlans_Tools_ToolId] FOREIGN KEY ([ToolId]) REFERENCES [masterdata].[Tools] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE TABLE [workforce].[Skills] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Category] nvarchar(100) NULL,
        [Description] nvarchar(1000) NULL,
        [RequiresCertificate] bit NOT NULL,
        [ValidityMonths] int NULL,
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
        CONSTRAINT [PK_Skills] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE TABLE [maintenance].[ToolUsage] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [ToolId] uniqueidentifier NOT NULL,
        [Quantity] decimal(18,4) NOT NULL,
        [UsageCountAfter] decimal(18,4) NOT NULL,
        [ProductionOrderId] uniqueidentifier NULL,
        [OrderNumber] nvarchar(50) NULL,
        [OrderOperationId] uniqueidentifier NULL,
        [OperationNumber] int NULL,
        [MachineId] uniqueidentifier NULL,
        [OperatorId] uniqueidentifier NULL,
        [RecordedAtUtc] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(256) NOT NULL,
        CONSTRAINT [PK_ToolUsage] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ToolUsage_Tools_ToolId] FOREIGN KEY ([ToolId]) REFERENCES [masterdata].[Tools] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE TABLE [maintenance].[MaintenancePlanSpareParts] (
        [Id] uniqueidentifier NOT NULL,
        [MaintenancePlanId] uniqueidentifier NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [Quantity] decimal(18,4) NOT NULL,
        CONSTRAINT [PK_MaintenancePlanSpareParts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MaintenancePlanSpareParts_MaintenancePlans_MaintenancePlanId] FOREIGN KEY ([MaintenancePlanId]) REFERENCES [maintenance].[MaintenancePlans] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_MaintenancePlanSpareParts_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE TABLE [maintenance].[MaintenancePlanTasks] (
        [Id] uniqueidentifier NOT NULL,
        [MaintenancePlanId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [RequiresMeasurement] bit NOT NULL,
        [Unit] nvarchar(30) NULL,
        [LowerLimit] decimal(18,6) NULL,
        [UpperLimit] decimal(18,6) NULL,
        CONSTRAINT [PK_MaintenancePlanTasks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MaintenancePlanTasks_MaintenancePlans_MaintenancePlanId] FOREIGN KEY ([MaintenancePlanId]) REFERENCES [maintenance].[MaintenancePlans] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE TABLE [maintenance].[WorkOrders] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(30) NOT NULL,
        [EquipmentId] uniqueidentifier NULL,
        [ToolId] uniqueidentifier NULL,
        [PlantId] uniqueidentifier NULL,
        [Type] nvarchar(50) NOT NULL,
        [Priority] nvarchar(50) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [DueOn] date NULL,
        [MaintenancePlanId] uniqueidentifier NULL,
        [AndonCallId] uniqueidentifier NULL,
        [Status] nvarchar(50) NOT NULL,
        [ReportedAtUtc] datetimeoffset NOT NULL,
        [ReportedBy] nvarchar(256) NOT NULL,
        [AssignedTechnician] nvarchar(256) NULL,
        [AssignedAtUtc] datetimeoffset NULL,
        [FailureStartedAtUtc] datetimeoffset NULL,
        [StartedAtUtc] datetimeoffset NULL,
        [HoldReason] nvarchar(500) NULL,
        [CompletedAtUtc] datetimeoffset NULL,
        [CompletedBy] nvarchar(256) NULL,
        [RestoredAtUtc] datetimeoffset NULL,
        [FailureCode] nvarchar(50) NULL,
        [Cause] nvarchar(1000) NULL,
        [Remedy] nvarchar(1000) NULL,
        [CompletionNotes] nvarchar(2000) NULL,
        [ClosedAtUtc] datetimeoffset NULL,
        [ClosedBy] nvarchar(256) NULL,
        [CancelReason] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_WorkOrders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WorkOrders_AndonCalls_AndonCallId] FOREIGN KEY ([AndonCallId]) REFERENCES [automation].[AndonCalls] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_WorkOrders_Equipment_EquipmentId] FOREIGN KEY ([EquipmentId]) REFERENCES [masterdata].[Equipment] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_WorkOrders_MaintenancePlans_MaintenancePlanId] FOREIGN KEY ([MaintenancePlanId]) REFERENCES [maintenance].[MaintenancePlans] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_WorkOrders_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_WorkOrders_Tools_ToolId] FOREIGN KEY ([ToolId]) REFERENCES [masterdata].[Tools] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE TABLE [workforce].[OperatorQualifications] (
        [Id] uniqueidentifier NOT NULL,
        [OperatorId] uniqueidentifier NOT NULL,
        [SkillId] uniqueidentifier NOT NULL,
        [Level] nvarchar(50) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [QualifiedOn] date NOT NULL,
        [ValidUntil] date NULL,
        [CertificateNumber] nvarchar(100) NULL,
        [TrainingReference] nvarchar(200) NULL,
        [WorkCenterId] uniqueidentifier NULL,
        [Notes] nvarchar(1000) NULL,
        [GrantedBy] nvarchar(256) NOT NULL,
        [GrantedAtUtc] datetimeoffset NOT NULL,
        [RevokedBy] nvarchar(256) NULL,
        [RevokedAtUtc] datetimeoffset NULL,
        [RevokeReason] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_OperatorQualifications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OperatorQualifications_Operators_OperatorId] FOREIGN KEY ([OperatorId]) REFERENCES [masterdata].[Operators] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OperatorQualifications_Skills_SkillId] FOREIGN KEY ([SkillId]) REFERENCES [workforce].[Skills] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OperatorQualifications_WorkCenters_WorkCenterId] FOREIGN KEY ([WorkCenterId]) REFERENCES [organization].[WorkCenters] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE TABLE [maintenance].[CalibrationRecords] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(30) NOT NULL,
        [EquipmentId] uniqueidentifier NULL,
        [ToolId] uniqueidentifier NULL,
        [CalibratedOn] date NOT NULL,
        [PerformedBy] nvarchar(256) NOT NULL,
        [ExternalLaboratory] nvarchar(200) NULL,
        [CertificateNumber] nvarchar(100) NULL,
        [ReferenceStandard] nvarchar(200) NULL,
        [Notes] nvarchar(2000) NULL,
        [MaintenanceWorkOrderId] uniqueidentifier NULL,
        [Result] nvarchar(50) NOT NULL,
        [NextDueOn] date NULL,
        [RecordedAtUtc] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(256) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_CalibrationRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CalibrationRecords_Equipment_EquipmentId] FOREIGN KEY ([EquipmentId]) REFERENCES [masterdata].[Equipment] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CalibrationRecords_Tools_ToolId] FOREIGN KEY ([ToolId]) REFERENCES [masterdata].[Tools] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CalibrationRecords_WorkOrders_MaintenanceWorkOrderId] FOREIGN KEY ([MaintenanceWorkOrderId]) REFERENCES [maintenance].[WorkOrders] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE TABLE [maintenance].[WorkOrderLabor] (
        [Id] uniqueidentifier NOT NULL,
        [MaintenanceWorkOrderId] uniqueidentifier NOT NULL,
        [Technician] nvarchar(256) NOT NULL,
        [Minutes] int NOT NULL,
        [WorkedOn] date NOT NULL,
        [Note] nvarchar(500) NULL,
        [RecordedAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_WorkOrderLabor] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WorkOrderLabor_WorkOrders_MaintenanceWorkOrderId] FOREIGN KEY ([MaintenanceWorkOrderId]) REFERENCES [maintenance].[WorkOrders] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE TABLE [maintenance].[WorkOrderSpareParts] (
        [Id] uniqueidentifier NOT NULL,
        [MaintenanceWorkOrderId] uniqueidentifier NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [PlannedQuantity] decimal(18,4) NOT NULL,
        [UsedQuantity] decimal(18,4) NOT NULL,
        [LastLotId] uniqueidentifier NULL,
        CONSTRAINT [PK_WorkOrderSpareParts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WorkOrderSpareParts_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_WorkOrderSpareParts_WorkOrders_MaintenanceWorkOrderId] FOREIGN KEY ([MaintenanceWorkOrderId]) REFERENCES [maintenance].[WorkOrders] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE TABLE [maintenance].[WorkOrderTasks] (
        [Id] uniqueidentifier NOT NULL,
        [MaintenanceWorkOrderId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [RequiresMeasurement] bit NOT NULL,
        [Unit] nvarchar(30) NULL,
        [LowerLimit] decimal(18,6) NULL,
        [UpperLimit] decimal(18,6) NULL,
        [IsDone] bit NOT NULL,
        [MeasuredValue] decimal(18,6) NULL,
        [IsWithinLimits] bit NULL,
        [Remark] nvarchar(1000) NULL,
        [DoneAtUtc] datetimeoffset NULL,
        [DoneBy] nvarchar(256) NULL,
        CONSTRAINT [PK_WorkOrderTasks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WorkOrderTasks_WorkOrders_MaintenanceWorkOrderId] FOREIGN KEY ([MaintenanceWorkOrderId]) REFERENCES [maintenance].[WorkOrders] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE TABLE [maintenance].[CalibrationPoints] (
        [Id] uniqueidentifier NOT NULL,
        [CalibrationRecordId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [Description] nvarchar(200) NOT NULL,
        [NominalValue] decimal(18,6) NOT NULL,
        [Tolerance] decimal(18,6) NOT NULL,
        [Unit] nvarchar(30) NULL,
        [AsFoundValue] decimal(18,6) NOT NULL,
        [AsLeftValue] decimal(18,6) NULL,
        [IsAsFoundInTolerance] bit NOT NULL,
        [IsAsLeftInTolerance] bit NOT NULL,
        CONSTRAINT [PK_CalibrationPoints] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CalibrationPoints_CalibrationRecords_CalibrationRecordId] FOREIGN KEY ([CalibrationRecordId]) REFERENCES [maintenance].[CalibrationRecords] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_Tools_AssignedMachineId] ON [masterdata].[Tools] ([AssignedMachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_Tools_AssignedWorkCenterId] ON [masterdata].[Tools] ([AssignedWorkCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_Tools_TenantId_AssignedMachineId] ON [masterdata].[Tools] ([TenantId], [AssignedMachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CalibrationPoints_CalibrationRecordId_Sequence] ON [maintenance].[CalibrationPoints] ([CalibrationRecordId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_CalibrationRecords_EquipmentId] ON [maintenance].[CalibrationRecords] ([EquipmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_CalibrationRecords_MaintenanceWorkOrderId] ON [maintenance].[CalibrationRecords] ([MaintenanceWorkOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_CalibrationRecords_TenantId_EquipmentId_CalibratedOn] ON [maintenance].[CalibrationRecords] ([TenantId], [EquipmentId], [CalibratedOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CalibrationRecords_TenantId_Number] ON [maintenance].[CalibrationRecords] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_CalibrationRecords_TenantId_ToolId_CalibratedOn] ON [maintenance].[CalibrationRecords] ([TenantId], [ToolId], [CalibratedOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_CalibrationRecords_ToolId] ON [maintenance].[CalibrationRecords] ([ToolId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_MaintenancePlans_EquipmentId] ON [maintenance].[MaintenancePlans] ([EquipmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_MaintenancePlans_PlantId] ON [maintenance].[MaintenancePlans] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_MaintenancePlans_TenantId_Code] ON [maintenance].[MaintenancePlans] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_MaintenancePlans_TenantId_EquipmentId] ON [maintenance].[MaintenancePlans] ([TenantId], [EquipmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_MaintenancePlans_TenantId_IsActive_NextDueOn] ON [maintenance].[MaintenancePlans] ([TenantId], [IsActive], [NextDueOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_MaintenancePlans_TenantId_ToolId] ON [maintenance].[MaintenancePlans] ([TenantId], [ToolId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_MaintenancePlans_ToolId] ON [maintenance].[MaintenancePlans] ([ToolId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MaintenancePlanSpareParts_MaintenancePlanId_MaterialId] ON [maintenance].[MaintenancePlanSpareParts] ([MaintenancePlanId], [MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_MaintenancePlanSpareParts_MaterialId] ON [maintenance].[MaintenancePlanSpareParts] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MaintenancePlanTasks_MaintenancePlanId_Sequence] ON [maintenance].[MaintenancePlanTasks] ([MaintenancePlanId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_OperatorQualifications_OperatorId] ON [workforce].[OperatorQualifications] ([OperatorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_OperatorQualifications_SkillId] ON [workforce].[OperatorQualifications] ([SkillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_OperatorQualifications_TenantId_OperatorId_SkillId_WorkCenterId] ON [workforce].[OperatorQualifications] ([TenantId], [OperatorId], [SkillId], [WorkCenterId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_OperatorQualifications_TenantId_SkillId_ValidUntil] ON [workforce].[OperatorQualifications] ([TenantId], [SkillId], [ValidUntil]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_OperatorQualifications_WorkCenterId] ON [workforce].[OperatorQualifications] ([WorkCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Skills_TenantId_Code] ON [workforce].[Skills] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_ToolUsage_ProductionOrderId] ON [maintenance].[ToolUsage] ([ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_ToolUsage_TenantId_RecordedAtUtc] ON [maintenance].[ToolUsage] ([TenantId], [RecordedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_ToolUsage_TenantId_ToolId_RecordedAtUtc] ON [maintenance].[ToolUsage] ([TenantId], [ToolId], [RecordedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_ToolUsage_ToolId] ON [maintenance].[ToolUsage] ([ToolId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_WorkOrderLabor_MaintenanceWorkOrderId] ON [maintenance].[WorkOrderLabor] ([MaintenanceWorkOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_WorkOrderLabor_Technician_WorkedOn] ON [maintenance].[WorkOrderLabor] ([Technician], [WorkedOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_WorkOrders_AndonCallId] ON [maintenance].[WorkOrders] ([AndonCallId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_WorkOrders_EquipmentId] ON [maintenance].[WorkOrders] ([EquipmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_WorkOrders_MaintenancePlanId] ON [maintenance].[WorkOrders] ([MaintenancePlanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_WorkOrders_PlantId] ON [maintenance].[WorkOrders] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_WorkOrders_TenantId_AssignedTechnician] ON [maintenance].[WorkOrders] ([TenantId], [AssignedTechnician]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_WorkOrders_TenantId_EquipmentId_Type] ON [maintenance].[WorkOrders] ([TenantId], [EquipmentId], [Type]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_WorkOrders_TenantId_MaintenancePlanId] ON [maintenance].[WorkOrders] ([TenantId], [MaintenancePlanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_WorkOrders_TenantId_Number] ON [maintenance].[WorkOrders] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_WorkOrders_TenantId_Status_DueOn] ON [maintenance].[WorkOrders] ([TenantId], [Status], [DueOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_WorkOrders_TenantId_ToolId] ON [maintenance].[WorkOrders] ([TenantId], [ToolId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_WorkOrders_ToolId] ON [maintenance].[WorkOrders] ([ToolId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE UNIQUE INDEX [IX_WorkOrderSpareParts_MaintenanceWorkOrderId_MaterialId] ON [maintenance].[WorkOrderSpareParts] ([MaintenanceWorkOrderId], [MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE INDEX [IX_WorkOrderSpareParts_MaterialId] ON [maintenance].[WorkOrderSpareParts] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    CREATE UNIQUE INDEX [IX_WorkOrderTasks_MaintenanceWorkOrderId_Sequence] ON [maintenance].[WorkOrderTasks] ([MaintenanceWorkOrderId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD CONSTRAINT [FK_Tools_Machines_AssignedMachineId] FOREIGN KEY ([AssignedMachineId]) REFERENCES [organization].[Machines] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    ALTER TABLE [masterdata].[Tools] ADD CONSTRAINT [FK_Tools_WorkCenters_AssignedWorkCenterId] FOREIGN KEY ([AssignedWorkCenterId]) REFERENCES [organization].[WorkCenters] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218124419_MaintenanceWorkforce'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218124419_MaintenanceWorkforce', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    IF SCHEMA_ID(N'processengine') IS NULL EXEC(N'CREATE SCHEMA [processengine];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE TABLE [processengine].[BusinessRules] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [TriggerPoint] nvarchar(100) NOT NULL,
        [ConditionExpression] nvarchar(2000) NOT NULL,
        [Action] nvarchar(50) NOT NULL,
        [Message] nvarchar(500) NOT NULL,
        [ActionTarget] nvarchar(100) NULL,
        [Severity] nvarchar(50) NULL,
        [Priority] int NOT NULL,
        [PlantId] uniqueidentifier NULL,
        [Status] nvarchar(50) NOT NULL,
        [RevisionNumber] int NOT NULL,
        [LastEditedBy] nvarchar(256) NOT NULL,
        [ActivatedBy] nvarchar(256) NULL,
        [ActivatedAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_BusinessRules] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BusinessRules_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE TABLE [processengine].[ProcessDefinitions] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [Category] nvarchar(100) NULL,
        [IsTemplate] bit NOT NULL,
        [PlantId] uniqueidentifier NULL,
        [ActiveVersionNumber] int NULL,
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
        CONSTRAINT [PK_ProcessDefinitions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProcessDefinitions_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE TABLE [processengine].[RuleEvaluations] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [BusinessRuleId] uniqueidentifier NOT NULL,
        [RuleCode] nvarchar(50) NOT NULL,
        [RuleRevision] int NOT NULL,
        [TriggerPoint] nvarchar(100) NOT NULL,
        [Action] nvarchar(50) NOT NULL,
        [EntityType] nvarchar(100) NULL,
        [EntityReference] nvarchar(200) NULL,
        [Message] nvarchar(1000) NOT NULL,
        [FactsJson] nvarchar(max) NOT NULL,
        [Result] nvarchar(500) NULL,
        [EvaluatedAtUtc] datetimeoffset NOT NULL,
        [Actor] nvarchar(256) NOT NULL,
        CONSTRAINT [PK_RuleEvaluations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE TABLE [processengine].[ProcessDefinitionVersions] (
        [Id] uniqueidentifier NOT NULL,
        [ProcessDefinitionId] uniqueidentifier NOT NULL,
        [VersionNumber] int NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [GraphJson] nvarchar(max) NOT NULL,
        [ChangeNote] nvarchar(1000) NULL,
        [LastEditedBy] nvarchar(256) NOT NULL,
        [ReleasedBy] nvarchar(256) NULL,
        [ReleasedAtUtc] datetimeoffset NULL,
        [ReleaseNote] nvarchar(1000) NULL,
        [RetiredAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_ProcessDefinitionVersions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProcessDefinitionVersions_ProcessDefinitions_ProcessDefinitionId] FOREIGN KEY ([ProcessDefinitionId]) REFERENCES [processengine].[ProcessDefinitions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE TABLE [processengine].[ProcessTriggers] (
        [Id] uniqueidentifier NOT NULL,
        [ProcessDefinitionId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(50) NOT NULL,
        [IntervalMinutes] int NULL,
        [DailyAtUtc] time NULL,
        [EventName] nvarchar(100) NULL,
        [ConditionExpression] nvarchar(2000) NULL,
        [InputJson] nvarchar(4000) NULL,
        [IsActive] bit NOT NULL,
        [NextRunAtUtc] datetimeoffset NULL,
        [LastRunAtUtc] datetimeoffset NULL,
        [LastResult] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ProcessTriggers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProcessTriggers_ProcessDefinitions_ProcessDefinitionId] FOREIGN KEY ([ProcessDefinitionId]) REFERENCES [processengine].[ProcessDefinitions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE TABLE [processengine].[ProcessInstances] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [ProcessDefinitionId] uniqueidentifier NOT NULL,
        [ProcessCode] nvarchar(50) NOT NULL,
        [ProcessName] nvarchar(200) NOT NULL,
        [ProcessDefinitionVersionId] uniqueidentifier NOT NULL,
        [VersionNumber] int NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [BusinessKey] nvarchar(200) NULL,
        [PlantId] uniqueidentifier NULL,
        [ParentInstanceId] uniqueidentifier NULL,
        [ParentTaskId] uniqueidentifier NULL,
        [TriggerId] uniqueidentifier NULL,
        [VariablesJson] nvarchar(max) NOT NULL,
        [StateJson] nvarchar(max) NOT NULL,
        [StartedBy] nvarchar(256) NOT NULL,
        [StartedAtUtc] datetimeoffset NOT NULL,
        [LastActivityAtUtc] datetimeoffset NOT NULL,
        [FinishedAtUtc] datetimeoffset NULL,
        [ErrorMessage] nvarchar(2000) NULL,
        [FailedNodeId] nvarchar(50) NULL,
        [StepCount] int NOT NULL,
        [CancelledBy] nvarchar(256) NULL,
        [CancelReason] nvarchar(500) NULL,
        CONSTRAINT [PK_ProcessInstances] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProcessInstances_Plants_PlantId] FOREIGN KEY ([PlantId]) REFERENCES [organization].[Plants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProcessInstances_ProcessDefinitionVersions_ProcessDefinitionVersionId] FOREIGN KEY ([ProcessDefinitionVersionId]) REFERENCES [processengine].[ProcessDefinitionVersions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProcessInstances_ProcessDefinitions_ProcessDefinitionId] FOREIGN KEY ([ProcessDefinitionId]) REFERENCES [processengine].[ProcessDefinitions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE TABLE [processengine].[ProcessStepRecords] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [ProcessInstanceId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [NodeId] nvarchar(50) NOT NULL,
        [NodeName] nvarchar(200) NOT NULL,
        [ActivityType] nvarchar(100) NOT NULL,
        [Outcome] nvarchar(50) NOT NULL,
        [OutcomeName] nvarchar(100) NULL,
        [Message] nvarchar(2000) NULL,
        [VariablesJson] nvarchar(max) NULL,
        [Attempt] int NOT NULL,
        [StartedAtUtc] datetimeoffset NOT NULL,
        [FinishedAtUtc] datetimeoffset NOT NULL,
        [Actor] nvarchar(256) NOT NULL,
        CONSTRAINT [PK_ProcessStepRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProcessStepRecords_ProcessInstances_ProcessInstanceId] FOREIGN KEY ([ProcessInstanceId]) REFERENCES [processengine].[ProcessInstances] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE TABLE [processengine].[ProcessTasks] (
        [Id] uniqueidentifier NOT NULL,
        [ProcessInstanceId] uniqueidentifier NOT NULL,
        [InstanceNumber] nvarchar(50) NOT NULL,
        [NodeId] nvarchar(50) NOT NULL,
        [TokenId] nvarchar(50) NOT NULL,
        [Kind] nvarchar(50) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Instructions] nvarchar(2000) NULL,
        [AssignedRole] nvarchar(100) NULL,
        [InputVariable] nvarchar(100) NULL,
        [InputPattern] nvarchar(500) NULL,
        [DueAtUtc] datetimeoffset NULL,
        [EscalateAtUtc] datetimeoffset NULL,
        [EscalationRole] nvarchar(100) NULL,
        [EscalatedAtUtc] datetimeoffset NULL,
        [EventName] nvarchar(100) NULL,
        [CorrelationKey] nvarchar(200) NULL,
        [ChildInstanceId] uniqueidentifier NULL,
        [InstanceStartedBy] nvarchar(256) NOT NULL,
        [StarterMayNotComplete] bit NOT NULL,
        [Outcome] nvarchar(100) NULL,
        [ResultValue] nvarchar(2000) NULL,
        [Comment] nvarchar(2000) NULL,
        [CompletedBy] nvarchar(256) NULL,
        [CompletedAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ProcessTasks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProcessTasks_ProcessInstances_ProcessInstanceId] FOREIGN KEY ([ProcessInstanceId]) REFERENCES [processengine].[ProcessInstances] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_BusinessRules_PlantId] ON [processengine].[BusinessRules] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BusinessRules_TenantId_Code] ON [processengine].[BusinessRules] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_BusinessRules_TenantId_TriggerPoint_Status_Priority] ON [processengine].[BusinessRules] ([TenantId], [TriggerPoint], [Status], [Priority]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessDefinitions_PlantId] ON [processengine].[ProcessDefinitions] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProcessDefinitions_TenantId_Code] ON [processengine].[ProcessDefinitions] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessDefinitions_TenantId_IsTemplate] ON [processengine].[ProcessDefinitions] ([TenantId], [IsTemplate]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProcessDefinitionVersions_ProcessDefinitionId_VersionNumber] ON [processengine].[ProcessDefinitionVersions] ([ProcessDefinitionId], [VersionNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessInstances_ParentInstanceId] ON [processengine].[ProcessInstances] ([ParentInstanceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessInstances_PlantId] ON [processengine].[ProcessInstances] ([PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessInstances_ProcessDefinitionId] ON [processengine].[ProcessInstances] ([ProcessDefinitionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessInstances_ProcessDefinitionVersionId] ON [processengine].[ProcessInstances] ([ProcessDefinitionVersionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessInstances_TenantId_BusinessKey] ON [processengine].[ProcessInstances] ([TenantId], [BusinessKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProcessInstances_TenantId_Number] ON [processengine].[ProcessInstances] ([TenantId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessInstances_TenantId_ProcessDefinitionId_StartedAtUtc] ON [processengine].[ProcessInstances] ([TenantId], [ProcessDefinitionId], [StartedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessInstances_TenantId_Status_StartedAtUtc] ON [processengine].[ProcessInstances] ([TenantId], [Status], [StartedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProcessStepRecords_ProcessInstanceId_Sequence] ON [processengine].[ProcessStepRecords] ([ProcessInstanceId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessStepRecords_TenantId_FinishedAtUtc] ON [processengine].[ProcessStepRecords] ([TenantId], [FinishedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessTasks_ChildInstanceId] ON [processengine].[ProcessTasks] ([ChildInstanceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessTasks_ProcessInstanceId] ON [processengine].[ProcessTasks] ([ProcessInstanceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessTasks_TenantId_Status_AssignedRole] ON [processengine].[ProcessTasks] ([TenantId], [Status], [AssignedRole]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessTasks_TenantId_Status_EventName_CorrelationKey] ON [processengine].[ProcessTasks] ([TenantId], [Status], [EventName], [CorrelationKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessTasks_TenantId_Status_Kind_DueAtUtc] ON [processengine].[ProcessTasks] ([TenantId], [Status], [Kind], [DueAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessTriggers_ProcessDefinitionId] ON [processengine].[ProcessTriggers] ([ProcessDefinitionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessTriggers_TenantId_EventName] ON [processengine].[ProcessTriggers] ([TenantId], [EventName]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_ProcessTriggers_TenantId_Kind_IsActive_NextRunAtUtc] ON [processengine].[ProcessTriggers] ([TenantId], [Kind], [IsActive], [NextRunAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_RuleEvaluations_TenantId_EvaluatedAtUtc] ON [processengine].[RuleEvaluations] ([TenantId], [EvaluatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    CREATE INDEX [IX_RuleEvaluations_TenantId_RuleCode_EvaluatedAtUtc] ON [processengine].[RuleEvaluations] ([TenantId], [RuleCode], [EvaluatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219040446_ProcessEngine'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219040446_ProcessEngine', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    IF SCHEMA_ID(N'integration') IS NULL EXEC(N'CREATE SCHEMA [integration];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    CREATE TABLE [integration].[SystemConnections] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [SystemType] nvarchar(50) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [BaseUrl] nvarchar(500) NULL,
        [AuthMode] nvarchar(50) NOT NULL,
        [AuthHeaderName] nvarchar(100) NULL,
        [SecretName] nvarchar(100) NULL,
        [TimeoutSeconds] int NOT NULL,
        [IsActive] bit NOT NULL,
        [LastTestedAtUtc] datetimeoffset NULL,
        [LastTestSucceeded] bit NULL,
        [LastTestMessage] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_SystemConnections] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    CREATE TABLE [integration].[Flows] (
        [Id] uniqueidentifier NOT NULL,
        [ConnectionId] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Direction] nvarchar(50) NOT NULL,
        [EntityType] nvarchar(50) NOT NULL,
        [RelativeUrl] nvarchar(300) NULL,
        [HttpMethod] nvarchar(10) NOT NULL,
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
        CONSTRAINT [PK_Flows] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Flows_SystemConnections_ConnectionId] FOREIGN KEY ([ConnectionId]) REFERENCES [integration].[SystemConnections] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    CREATE TABLE [integration].[Messages] (
        [Id] uniqueidentifier NOT NULL,
        [ConnectionId] uniqueidentifier NOT NULL,
        [FlowId] uniqueidentifier NULL,
        [Direction] nvarchar(50) NOT NULL,
        [EntityType] nvarchar(50) NOT NULL,
        [EventType] nvarchar(100) NOT NULL,
        [BusinessKey] nvarchar(100) NULL,
        [IdempotencyKey] nvarchar(200) NULL,
        [Payload] nvarchar(max) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [AttemptCount] int NOT NULL,
        [ReceivedAtUtc] datetimeoffset NOT NULL,
        [NextAttemptAtUtc] datetimeoffset NULL,
        [LastAttemptAtUtc] datetimeoffset NULL,
        [CompletedAtUtc] datetimeoffset NULL,
        [ResponseStatusCode] int NULL,
        [ErrorMessage] nvarchar(2000) NULL,
        [ContentHash] nvarchar(64) NULL,
        [ResultReference] nvarchar(200) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Messages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Messages_SystemConnections_ConnectionId] FOREIGN KEY ([ConnectionId]) REFERENCES [integration].[SystemConnections] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    CREATE TABLE [integration].[FlowFields] (
        [Id] uniqueidentifier NOT NULL,
        [FlowId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [SourcePath] nvarchar(200) NOT NULL,
        [TargetField] nvarchar(200) NOT NULL,
        [Transform] nvarchar(50) NOT NULL,
        [IsRequired] bit NOT NULL,
        [DefaultValue] nvarchar(500) NULL,
        [LookupTable] nvarchar(2000) NULL,
        CONSTRAINT [PK_FlowFields] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FlowFields_Flows_FlowId] FOREIGN KEY ([FlowId]) REFERENCES [integration].[Flows] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    CREATE INDEX [IX_FlowFields_FlowId_Sequence] ON [integration].[FlowFields] ([FlowId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    CREATE INDEX [IX_Flows_ConnectionId] ON [integration].[Flows] ([ConnectionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Flows_TenantId_ConnectionId_Direction_EntityType] ON [integration].[Flows] ([TenantId], [ConnectionId], [Direction], [EntityType]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    CREATE INDEX [IX_Messages_ConnectionId] ON [integration].[Messages] ([ConnectionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    CREATE INDEX [IX_Messages_TenantId_BusinessKey] ON [integration].[Messages] ([TenantId], [BusinessKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Messages_TenantId_ConnectionId_Direction_IdempotencyKey] ON [integration].[Messages] ([TenantId], [ConnectionId], [Direction], [IdempotencyKey]) WHERE [IsDeleted] = 0 AND [IdempotencyKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    CREATE INDEX [IX_Messages_TenantId_ConnectionId_ReceivedAtUtc] ON [integration].[Messages] ([TenantId], [ConnectionId], [ReceivedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    CREATE INDEX [IX_Messages_TenantId_Status_NextAttemptAtUtc] ON [integration].[Messages] ([TenantId], [Status], [NextAttemptAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SystemConnections_TenantId_Code] ON [integration].[SystemConnections] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219051039_IntegrationHub'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219051039_IntegrationHub', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    IF SCHEMA_ID(N'pharmaceutical') IS NULL EXEC(N'CREATE SCHEMA [pharmaceutical];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    IF SCHEMA_ID(N'automotive') IS NULL EXEC(N'CREATE SCHEMA [automotive];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    IF SCHEMA_ID(N'electronics') IS NULL EXEC(N'CREATE SCHEMA [electronics];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE TABLE [pharmaceutical].[BatchReviews] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [ProductionOrderId] uniqueidentifier NOT NULL,
        [OrderNumber] nvarchar(50) NOT NULL,
        [BatchNumber] nvarchar(100) NULL,
        [Status] nvarchar(50) NOT NULL,
        [OpenedBy] nvarchar(256) NOT NULL,
        [ReviewedBy] nvarchar(256) NULL,
        [ReviewCompletedAtUtc] datetimeoffset NULL,
        [DecidedBy] nvarchar(256) NULL,
        [DecidedAtUtc] datetimeoffset NULL,
        [DecisionComment] nvarchar(1000) NULL,
        [DecisionSignatureId] uniqueidentifier NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_BatchReviews] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BatchReviews_ProductionOrders_ProductionOrderId] FOREIGN KEY ([ProductionOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE TABLE [pharmaceutical].[ElectronicSignatures] (
        [Id] uniqueidentifier NOT NULL,
        [SignerUserId] uniqueidentifier NOT NULL,
        [SignerUserName] nvarchar(256) NOT NULL,
        [Meaning] nvarchar(50) NOT NULL,
        [EntityType] nvarchar(100) NOT NULL,
        [EntityId] uniqueidentifier NOT NULL,
        [RecordDigest] nvarchar(100) NOT NULL,
        [Comment] nvarchar(1000) NULL,
        [SignedAtUtc] datetimeoffset NOT NULL,
        [PreviousSignatureHash] nvarchar(100) NULL,
        [SignatureHash] nvarchar(100) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ElectronicSignatures] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE TABLE [automotive].[FmeaStudies] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [ProductId] uniqueidentifier NULL,
        [Revision] int NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [Team] nvarchar(500) NULL,
        [Description] nvarchar(1000) NULL,
        [ReleasedBy] nvarchar(256) NULL,
        [ReleasedAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_FmeaStudies] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FmeaStudies_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [masterdata].[Products] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE TABLE [electronics].[MoistureItems] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [MaterialId] uniqueidentifier NULL,
        [MaterialLotId] uniqueidentifier NULL,
        [MoistureLevel] nvarchar(50) NOT NULL,
        [LabelFloorLifeHours] decimal(10,2) NULL,
        [BagSealedExpiryDate] date NULL,
        [StorageLocation] nvarchar(100) NULL,
        [Status] nvarchar(50) NOT NULL,
        [AccumulatedExposureHours] decimal(12,4) NOT NULL,
        [ExposureStartedAtUtc] datetimeoffset NULL,
        [LastBakedAtUtc] datetimeoffset NULL,
        [BakeCount] int NOT NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_MoistureItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MoistureItems_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE TABLE [automotive].[PpapSubmissions] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [CustomerId] uniqueidentifier NULL,
        [PartRevision] nvarchar(50) NOT NULL,
        [Level] nvarchar(50) NOT NULL,
        [Reason] nvarchar(50) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [PreparedBy] nvarchar(256) NOT NULL,
        [SubmittedBy] nvarchar(256) NULL,
        [SubmittedAtUtc] datetimeoffset NULL,
        [DecidedBy] nvarchar(256) NULL,
        [DecidedAtUtc] datetimeoffset NULL,
        [DecisionComment] nvarchar(1000) NULL,
        [InterimExpiresOn] date NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PpapSubmissions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PpapSubmissions_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [masterdata].[Products] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE TABLE [electronics].[SolderPasteJars] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [MaterialId] uniqueidentifier NULL,
        [MaterialLotId] uniqueidentifier NULL,
        [SupplierLotNumber] nvarchar(100) NULL,
        [ExpiryDate] date NOT NULL,
        [MinimumThawHours] decimal(8,2) NOT NULL,
        [MaximumOutOfRefrigeratorHours] decimal(8,2) NOT NULL,
        [MaximumUseHours] decimal(8,2) NOT NULL,
        [StorageLocation] nvarchar(100) NULL,
        [Status] nvarchar(50) NOT NULL,
        [ThawStartedAtUtc] datetimeoffset NULL,
        [OpenedAtUtc] datetimeoffset NULL,
        [OpenedBy] nvarchar(256) NULL,
        [UsedOn] nvarchar(200) NULL,
        [EndReason] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_SolderPasteJars] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SolderPasteJars_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [masterdata].[Materials] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE TABLE [pharmaceutical].[BatchReviewItems] (
        [Id] uniqueidentifier NOT NULL,
        [BatchRecordReviewId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(50) NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [ReferenceType] nvarchar(50) NULL,
        [ReferenceId] uniqueidentifier NULL,
        [Result] nvarchar(50) NOT NULL,
        [Comment] nvarchar(1000) NULL,
        [ReviewedBy] nvarchar(256) NULL,
        [ReviewedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_BatchReviewItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BatchReviewItems_BatchReviews_BatchRecordReviewId] FOREIGN KEY ([BatchRecordReviewId]) REFERENCES [pharmaceutical].[BatchReviews] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE TABLE [automotive].[FmeaLines] (
        [Id] uniqueidentifier NOT NULL,
        [FmeaStudyId] uniqueidentifier NOT NULL,
        [LineNumber] int NOT NULL,
        [ItemOrStep] nvarchar(200) NOT NULL,
        [FunctionOrRequirement] nvarchar(500) NULL,
        [FailureMode] nvarchar(500) NOT NULL,
        [Effect] nvarchar(500) NULL,
        [Cause] nvarchar(500) NULL,
        [Severity] int NOT NULL,
        [Occurrence] int NOT NULL,
        [Detection] int NOT NULL,
        [PreventionControl] nvarchar(500) NULL,
        [DetectionControl] nvarchar(500) NULL,
        [SpecialCharacteristic] nvarchar(20) NULL,
        [RecommendedAction] nvarchar(500) NULL,
        [Responsible] nvarchar(200) NULL,
        [TargetDate] date NULL,
        [ActionTaken] nvarchar(500) NULL,
        [ActionCompletedOn] date NULL,
        [NewSeverity] int NULL,
        [NewOccurrence] int NULL,
        [NewDetection] int NULL,
        CONSTRAINT [PK_FmeaLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FmeaLines_FmeaStudies_FmeaStudyId] FOREIGN KEY ([FmeaStudyId]) REFERENCES [automotive].[FmeaStudies] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE TABLE [automotive].[PpapElements] (
        [Id] uniqueidentifier NOT NULL,
        [PpapSubmissionId] uniqueidentifier NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [IsRequired] bit NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [Reference] nvarchar(500) NULL,
        [Comment] nvarchar(1000) NULL,
        [FmeaStudyId] uniqueidentifier NULL,
        CONSTRAINT [PK_PpapElements] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PpapElements_PpapSubmissions_PpapSubmissionId] FOREIGN KEY ([PpapSubmissionId]) REFERENCES [automotive].[PpapSubmissions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE INDEX [IX_BatchReviewItems_BatchRecordReviewId] ON [pharmaceutical].[BatchReviewItems] ([BatchRecordReviewId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE INDEX [IX_BatchReviews_ProductionOrderId] ON [pharmaceutical].[BatchReviews] ([ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BatchReviews_TenantId_Number] ON [pharmaceutical].[BatchReviews] ([TenantId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE INDEX [IX_BatchReviews_TenantId_ProductionOrderId] ON [pharmaceutical].[BatchReviews] ([TenantId], [ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE INDEX [IX_ElectronicSignatures_TenantId_EntityType_EntityId_SignedAtUtc] ON [pharmaceutical].[ElectronicSignatures] ([TenantId], [EntityType], [EntityId], [SignedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FmeaLines_FmeaStudyId_LineNumber] ON [automotive].[FmeaLines] ([FmeaStudyId], [LineNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE INDEX [IX_FmeaStudies_ProductId] ON [automotive].[FmeaStudies] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FmeaStudies_TenantId_Code] ON [automotive].[FmeaStudies] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE INDEX [IX_MoistureItems_MaterialId] ON [electronics].[MoistureItems] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_MoistureItems_TenantId_Code] ON [electronics].[MoistureItems] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE INDEX [IX_MoistureItems_TenantId_Status] ON [electronics].[MoistureItems] ([TenantId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PpapElements_PpapSubmissionId_Type] ON [automotive].[PpapElements] ([PpapSubmissionId], [Type]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE INDEX [IX_PpapSubmissions_ProductId] ON [automotive].[PpapSubmissions] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PpapSubmissions_TenantId_Number] ON [automotive].[PpapSubmissions] ([TenantId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE INDEX [IX_PpapSubmissions_TenantId_ProductId] ON [automotive].[PpapSubmissions] ([TenantId], [ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE INDEX [IX_SolderPasteJars_MaterialId] ON [electronics].[SolderPasteJars] ([MaterialId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SolderPasteJars_TenantId_Code] ON [electronics].[SolderPasteJars] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    CREATE INDEX [IX_SolderPasteJars_TenantId_Status] ON [electronics].[SolderPasteJars] ([TenantId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054211_IndustryPackages'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219054211_IndustryPackages', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221140508_ReportingAndAnalytics'
)
BEGIN
    IF SCHEMA_ID(N'reporting') IS NULL EXEC(N'CREATE SCHEMA [reporting];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221140508_ReportingAndAnalytics'
)
BEGIN
    CREATE TABLE [reporting].[ReportDefinitions] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [DatasetKey] nvarchar(50) NOT NULL,
        [SpecificationJson] nvarchar(max) NOT NULL,
        [IsShared] bit NOT NULL,
        [Owner] nvarchar(256) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ReportDefinitions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221140508_ReportingAndAnalytics'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ReportDefinitions_TenantId_Code] ON [reporting].[ReportDefinitions] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221140508_ReportingAndAnalytics'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261221140508_ReportingAndAnalytics', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    IF SCHEMA_ID(N'emr') IS NULL EXEC(N'CREATE SCHEMA [emr];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE TABLE [emr].[Definitions] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [KeyNames] nvarchar(500) NOT NULL,
        [Reference] nvarchar(500) NULL,
        [RetentionDays] int NULL,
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
        CONSTRAINT [PK_Definitions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE TABLE [emr].[SignatureDefinitions] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Description] nvarchar(500) NULL,
        [EnforceSequence] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_SignatureDefinitions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE TABLE [emr].[Headers] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [EmrDefinitionId] uniqueidentifier NOT NULL,
        [DefinitionCode] nvarchar(50) NOT NULL,
        [DefinitionName] nvarchar(200) NOT NULL,
        [KeyText] nvarchar(400) NOT NULL,
        [Description] nvarchar(500) NULL,
        [ProductionOrderId] uniqueidentifier NULL,
        [OrderNumber] nvarchar(50) NULL,
        [Status] nvarchar(50) NOT NULL,
        [RetentionDays] int NULL,
        [OpenedBy] nvarchar(256) NOT NULL,
        [OpenedAtUtc] datetimeoffset NOT NULL,
        [ClosedAtUtc] datetimeoffset NULL,
        [RetainUntilUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Headers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Headers_Definitions_EmrDefinitionId] FOREIGN KEY ([EmrDefinitionId]) REFERENCES [emr].[Definitions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Headers_ProductionOrders_ProductionOrderId] FOREIGN KEY ([ProductionOrderId]) REFERENCES [production].[ProductionOrders] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE TABLE [emr].[RecordDefinitions] (
        [Id] uniqueidentifier NOT NULL,
        [EmrDefinitionId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(500) NULL,
        [BreakdownCode] nvarchar(50) NOT NULL,
        [ExceptionOnly] bit NOT NULL,
        [SignatureDefinitionId] uniqueidentifier NULL,
        CONSTRAINT [PK_RecordDefinitions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RecordDefinitions_Definitions_EmrDefinitionId] FOREIGN KEY ([EmrDefinitionId]) REFERENCES [emr].[Definitions] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_RecordDefinitions_SignatureDefinitions_SignatureDefinitionId] FOREIGN KEY ([SignatureDefinitionId]) REFERENCES [emr].[SignatureDefinitions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE TABLE [emr].[SignatureStepDefinitions] (
        [Id] uniqueidentifier NOT NULL,
        [EmrSignatureDefinitionId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [SignatureClass] nvarchar(50) NOT NULL,
        [RoleName] nvarchar(100) NOT NULL,
        [SequenceNumber] int NOT NULL,
        [Timeline] nvarchar(50) NOT NULL,
        [IsBlocking] bit NOT NULL,
        [Description] nvarchar(500) NULL,
        CONSTRAINT [PK_SignatureStepDefinitions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SignatureStepDefinitions_SignatureDefinitions_EmrSignatureDefinitionId] FOREIGN KEY ([EmrSignatureDefinitionId]) REFERENCES [emr].[SignatureDefinitions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE TABLE [emr].[Annotations] (
        [Id] uniqueidentifier NOT NULL,
        [EmrHeaderId] uniqueidentifier NOT NULL,
        [EmrRecordId] uniqueidentifier NULL,
        [Kind] nvarchar(50) NOT NULL,
        [Text] nvarchar(1500) NOT NULL,
        [CreatedBy] nvarchar(256) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Annotations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Annotations_Headers_EmrHeaderId] FOREIGN KEY ([EmrHeaderId]) REFERENCES [emr].[Headers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE TABLE [emr].[Records] (
        [Id] uniqueidentifier NOT NULL,
        [EmrHeaderId] uniqueidentifier NOT NULL,
        [EmrRecordDefinitionId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [BreakdownCode] nvarchar(50) NOT NULL,
        [IsException] bit NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [EnforceSequence] bit NOT NULL,
        [CreatedBy] nvarchar(256) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Records] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Records_Headers_EmrHeaderId] FOREIGN KEY ([EmrHeaderId]) REFERENCES [emr].[Headers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE TABLE [emr].[FieldDefinitions] (
        [Id] uniqueidentifier NOT NULL,
        [EmrRecordDefinitionId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(500) NULL,
        [FieldType] nvarchar(50) NOT NULL,
        [AllowNull] bit NOT NULL,
        [AllowEdit] bit NOT NULL,
        CONSTRAINT [PK_FieldDefinitions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FieldDefinitions_RecordDefinitions_EmrRecordDefinitionId] FOREIGN KEY ([EmrRecordDefinitionId]) REFERENCES [emr].[RecordDefinitions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE TABLE [emr].[FieldValues] (
        [Id] uniqueidentifier NOT NULL,
        [EmrRecordId] uniqueidentifier NOT NULL,
        [FieldName] nvarchar(100) NOT NULL,
        [FieldType] nvarchar(50) NOT NULL,
        [AllowNull] bit NOT NULL,
        [AllowEdit] bit NOT NULL,
        [Value] nvarchar(2000) NULL,
        CONSTRAINT [PK_FieldValues] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FieldValues_Records_EmrRecordId] FOREIGN KEY ([EmrRecordId]) REFERENCES [emr].[Records] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE TABLE [emr].[Signatures] (
        [Id] uniqueidentifier NOT NULL,
        [EmrRecordId] uniqueidentifier NOT NULL,
        [StepCode] nvarchar(50) NOT NULL,
        [SignatureClass] nvarchar(50) NOT NULL,
        [RoleName] nvarchar(100) NOT NULL,
        [SequenceNumber] int NOT NULL,
        [Timeline] nvarchar(50) NOT NULL,
        [IsBlocking] bit NOT NULL,
        [IsRequested] bit NOT NULL,
        [Reason] nvarchar(500) NULL,
        [Status] nvarchar(50) NOT NULL,
        [SignerUserId] uniqueidentifier NULL,
        [SignerUserName] nvarchar(256) NULL,
        [SignedAtUtc] datetimeoffset NULL,
        [Comment] nvarchar(1000) NULL,
        [RecordDigest] nvarchar(100) NULL,
        [PreviousSignatureHash] nvarchar(100) NULL,
        [SignatureHash] nvarchar(100) NULL,
        [CancelledBy] nvarchar(256) NULL,
        [CancelledAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_Signatures] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Signatures_Records_EmrRecordId] FOREIGN KEY ([EmrRecordId]) REFERENCES [emr].[Records] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE TABLE [emr].[FieldValueChanges] (
        [Id] uniqueidentifier NOT NULL,
        [EmrFieldValueId] uniqueidentifier NOT NULL,
        [OldValue] nvarchar(2000) NULL,
        [NewValue] nvarchar(2000) NULL,
        [Reason] nvarchar(1000) NOT NULL,
        [ChangedBy] nvarchar(256) NOT NULL,
        [ChangedAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_FieldValueChanges] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FieldValueChanges_FieldValues_EmrFieldValueId] FOREIGN KEY ([EmrFieldValueId]) REFERENCES [emr].[FieldValues] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE INDEX [IX_Annotations_EmrHeaderId] ON [emr].[Annotations] ([EmrHeaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Definitions_TenantId_Code] ON [emr].[Definitions] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FieldDefinitions_EmrRecordDefinitionId_Name] ON [emr].[FieldDefinitions] ([EmrRecordDefinitionId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE INDEX [IX_FieldValueChanges_EmrFieldValueId] ON [emr].[FieldValueChanges] ([EmrFieldValueId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FieldValues_EmrRecordId_FieldName] ON [emr].[FieldValues] ([EmrRecordId], [FieldName]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE INDEX [IX_Headers_EmrDefinitionId] ON [emr].[Headers] ([EmrDefinitionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE INDEX [IX_Headers_ProductionOrderId] ON [emr].[Headers] ([ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Headers_TenantId_EmrDefinitionId_KeyText] ON [emr].[Headers] ([TenantId], [EmrDefinitionId], [KeyText]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Headers_TenantId_Number] ON [emr].[Headers] ([TenantId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE INDEX [IX_Headers_TenantId_Status] ON [emr].[Headers] ([TenantId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RecordDefinitions_EmrDefinitionId_Name] ON [emr].[RecordDefinitions] ([EmrDefinitionId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE INDEX [IX_RecordDefinitions_SignatureDefinitionId] ON [emr].[RecordDefinitions] ([SignatureDefinitionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE INDEX [IX_Records_EmrHeaderId] ON [emr].[Records] ([EmrHeaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SignatureDefinitions_TenantId_Code] ON [emr].[SignatureDefinitions] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE INDEX [IX_Signatures_EmrRecordId] ON [emr].[Signatures] ([EmrRecordId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE INDEX [IX_Signatures_RoleName_Status] ON [emr].[Signatures] ([RoleName], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SignatureStepDefinitions_EmrSignatureDefinitionId_Code] ON [emr].[SignatureStepDefinitions] ([EmrSignatureDefinitionId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223043732_ElectronicManufacturingRecords'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223043732_ElectronicManufacturingRecords', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    ALTER TABLE [machine].[Tags] ADD [PointGroup] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    CREATE TABLE [machine].[ActionExecutions] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [EdgeGatewayId] uniqueidentifier NOT NULL,
        [ActionGroupId] uniqueidentifier NOT NULL,
        [ActionId] uniqueidentifier NOT NULL,
        [ActionCode] nvarchar(50) NOT NULL,
        [GroupCode] nvarchar(50) NOT NULL,
        [Sequence] int NOT NULL,
        [Trigger] nvarchar(50) NOT NULL,
        [TriggerTagId] uniqueidentifier NULL,
        [QueueName] nvarchar(50) NULL,
        [IsPersistent] bit NOT NULL,
        [MaximumAttempts] int NOT NULL,
        [SnapshotJson] nvarchar(max) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [Attempts] int NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [NextAttemptAtUtc] datetimeoffset NOT NULL,
        [StartedAtUtc] datetimeoffset NULL,
        [CompletedAtUtc] datetimeoffset NULL,
        [Error] nvarchar(1000) NULL,
        [Result] nvarchar(500) NULL,
        CONSTRAINT [PK_ActionExecutions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    CREATE TABLE [machine].[ActionGroups] (
        [Id] uniqueidentifier NOT NULL,
        [EdgeGatewayId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Comment] nvarchar(1000) NULL,
        [IsEnabled] bit NOT NULL,
        [ExecuteOnStartup] bit NOT NULL,
        [ExecuteOnShutdown] bit NOT NULL,
        [ExecuteOnRefresh] bit NOT NULL,
        [IntervalSeconds] int NULL,
        [IntervalCondition] nvarchar(1000) NULL,
        [ExecuteOnPointChange] bit NOT NULL,
        [ChangeCondition] nvarchar(1000) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ActionGroups] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ActionGroups_EdgeGateways_EdgeGatewayId] FOREIGN KEY ([EdgeGatewayId]) REFERENCES [machine].[EdgeGateways] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    CREATE TABLE [machine].[ActionGroupPoints] (
        [Id] uniqueidentifier NOT NULL,
        [ActionGroupId] uniqueidentifier NOT NULL,
        [TagId] uniqueidentifier NOT NULL,
        [IsTrigger] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ActionGroupPoints] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ActionGroupPoints_ActionGroups_ActionGroupId] FOREIGN KEY ([ActionGroupId]) REFERENCES [machine].[ActionGroups] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ActionGroupPoints_Tags_TagId] FOREIGN KEY ([TagId]) REFERENCES [machine].[Tags] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    CREATE TABLE [machine].[ActionGroupState] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [LastIntervalCheckUtc] datetimeoffset NULL,
        [LastTriggeredAtUtc] datetimeoffset NULL,
        [LastTrigger] nvarchar(50) NULL,
        [TriggerCount] bigint NOT NULL,
        [ConditionFalseCount] bigint NOT NULL,
        [LastConditionError] nvarchar(500) NULL,
        CONSTRAINT [PK_ActionGroupState] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ActionGroupState_ActionGroups_Id] FOREIGN KEY ([Id]) REFERENCES [machine].[ActionGroups] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    CREATE TABLE [machine].[Actions] (
        [Id] uniqueidentifier NOT NULL,
        [ActionGroupId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Comment] nvarchar(1000) NULL,
        [Sequence] int NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [SynchronizationQueue] nvarchar(50) NULL,
        [IsPersistent] bit NOT NULL,
        [MaximumAttempts] int NOT NULL,
        [RetryDelaySeconds] int NOT NULL,
        [IsEnabled] bit NOT NULL,
        [ParametersJson] nvarchar(4000) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Actions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Actions_ActionGroups_ActionGroupId] FOREIGN KEY ([ActionGroupId]) REFERENCES [machine].[ActionGroups] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    CREATE INDEX [IX_ActionExecutions_ActionGroupId_CreatedAtUtc] ON [machine].[ActionExecutions] ([ActionGroupId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    CREATE INDEX [IX_ActionExecutions_Status_NextAttemptAtUtc] ON [machine].[ActionExecutions] ([Status], [NextAttemptAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    CREATE INDEX [IX_ActionExecutions_TenantId_CreatedAtUtc] ON [machine].[ActionExecutions] ([TenantId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ActionGroupPoints_ActionGroupId_TagId] ON [machine].[ActionGroupPoints] ([ActionGroupId], [TagId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    CREATE INDEX [IX_ActionGroupPoints_TagId] ON [machine].[ActionGroupPoints] ([TagId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    CREATE INDEX [IX_ActionGroups_EdgeGatewayId] ON [machine].[ActionGroups] ([EdgeGatewayId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ActionGroups_TenantId_Code] ON [machine].[ActionGroups] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Actions_ActionGroupId_Code] ON [machine].[Actions] ([ActionGroupId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223045349_MachineIntegrator'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223045349_MachineIntegrator', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223060413_Models3D'
)
BEGIN
    IF SCHEMA_ID(N'models3d') IS NULL EXEC(N'CREATE SCHEMA [models3d];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223060413_Models3D'
)
BEGIN
    CREATE TABLE [models3d].[Models] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [Revision] nvarchar(20) NOT NULL,
        [FileName] nvarchar(260) NOT NULL,
        [Format] nvarchar(50) NOT NULL,
        [SizeBytes] bigint NOT NULL,
        [ContentSha256] nvarchar(64) NOT NULL,
        [PartNames] nvarchar(max) NOT NULL,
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
        CONSTRAINT [PK_Models] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223060413_Models3D'
)
BEGIN
    CREATE TABLE [models3d].[Annotations] (
        [Id] uniqueidentifier NOT NULL,
        [Model3DId] uniqueidentifier NOT NULL,
        [StepNumber] int NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Instruction] nvarchar(2000) NULL,
        [AnchorPosition] nvarchar(100) NULL,
        [HighlightPart] nvarchar(200) NULL,
        [CameraPosition] nvarchar(100) NULL,
        [CameraTarget] nvarchar(100) NULL,
        CONSTRAINT [PK_Annotations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Annotations_Models_Model3DId] FOREIGN KEY ([Model3DId]) REFERENCES [models3d].[Models] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223060413_Models3D'
)
BEGIN
    CREATE TABLE [models3d].[Contents] (
        [Id] uniqueidentifier NOT NULL,
        [Model3DId] uniqueidentifier NOT NULL,
        [Bytes] varbinary(max) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Contents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Contents_Models_Model3DId] FOREIGN KEY ([Model3DId]) REFERENCES [models3d].[Models] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223060413_Models3D'
)
BEGIN
    CREATE TABLE [models3d].[Links] (
        [Id] uniqueidentifier NOT NULL,
        [Model3DId] uniqueidentifier NOT NULL,
        [TargetKind] nvarchar(50) NOT NULL,
        [TargetCode] nvarchar(50) NOT NULL,
        CONSTRAINT [PK_Links] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Links_Models_Model3DId] FOREIGN KEY ([Model3DId]) REFERENCES [models3d].[Models] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223060413_Models3D'
)
BEGIN
    CREATE INDEX [IX_Annotations_Model3DId_StepNumber] ON [models3d].[Annotations] ([Model3DId], [StepNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223060413_Models3D'
)
BEGIN
    CREATE INDEX [IX_Contents_Model3DId] ON [models3d].[Contents] ([Model3DId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223060413_Models3D'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Contents_TenantId_Model3DId] ON [models3d].[Contents] ([TenantId], [Model3DId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223060413_Models3D'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Links_Model3DId_TargetKind_TargetCode] ON [models3d].[Links] ([Model3DId], [TargetKind], [TargetCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223060413_Models3D'
)
BEGIN
    CREATE INDEX [IX_Links_TargetKind_TargetCode] ON [models3d].[Links] ([TargetKind], [TargetCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223060413_Models3D'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Models_TenantId_Code] ON [models3d].[Models] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223060413_Models3D'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223060413_Models3D', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    IF SCHEMA_ID(N'reasoncodes') IS NULL EXEC(N'CREATE SCHEMA [reasoncodes];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    ALTER TABLE [quality].[Nonconformances] ADD [ReasonCodeId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    ALTER TABLE [production].[Confirmations] ADD [ReworkReasonCodeId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    ALTER TABLE [production].[Confirmations] ADD [ScrapReasonCodeId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    CREATE TABLE [reasoncodes].[ReasonCodes] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [Category] nvarchar(50) NOT NULL,
        [ParentId] uniqueidentifier NULL,
        [ContextList] nvarchar(400) NOT NULL,
        [Severity] nvarchar(50) NOT NULL,
        [RequiresComment] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [RetiredAtUtc] datetimeoffset NULL,
        [QualityAction] nvarchar(50) NOT NULL,
        [QualityDefectCodeId] uniqueidentifier NULL,
        [QualityMinimumQuantity] decimal(18,4) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ReasonCodes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    CREATE TABLE [reasoncodes].[Usages] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [ReasonCodeId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [ParentCode] nvarchar(50) NULL,
        [Context] nvarchar(50) NOT NULL,
        [OccurredAtUtc] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(256) NOT NULL,
        [Comment] nvarchar(500) NULL,
        [Quantity] decimal(18,4) NULL,
        [Minutes] decimal(18,2) NULL,
        [PlantId] uniqueidentifier NULL,
        [MaterialId] uniqueidentifier NULL,
        [MaterialLotId] uniqueidentifier NULL,
        [ProductionOrderId] uniqueidentifier NULL,
        [OrderOperationId] uniqueidentifier NULL,
        [MachineId] uniqueidentifier NULL,
        [MaintenanceWorkOrderId] uniqueidentifier NULL,
        [NonconformanceId] uniqueidentifier NULL,
        [SourceType] nvarchar(50) NULL,
        [SourceId] uniqueidentifier NULL,
        CONSTRAINT [PK_Usages] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    CREATE TABLE [reasoncodes].[Translations] (
        [Id] uniqueidentifier NOT NULL,
        [ReasonCodeId] uniqueidentifier NOT NULL,
        [Culture] nvarchar(10) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        CONSTRAINT [PK_Translations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Translations_ReasonCodes_ReasonCodeId] FOREIGN KEY ([ReasonCodeId]) REFERENCES [reasoncodes].[ReasonCodes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    CREATE INDEX [IX_Nonconformances_ReasonCodeId] ON [quality].[Nonconformances] ([ReasonCodeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    CREATE INDEX [IX_Confirmations_ScrapReasonCodeId] ON [production].[Confirmations] ([ScrapReasonCodeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    CREATE INDEX [IX_ReasonCodes_Category_IsActive] ON [reasoncodes].[ReasonCodes] ([Category], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    CREATE INDEX [IX_ReasonCodes_ParentId] ON [reasoncodes].[ReasonCodes] ([ParentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ReasonCodes_TenantId_Code] ON [reasoncodes].[ReasonCodes] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Translations_ReasonCodeId_Culture] ON [reasoncodes].[Translations] ([ReasonCodeId], [Culture]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    CREATE INDEX [IX_Usages_Category_OccurredAtUtc] ON [reasoncodes].[Usages] ([Category], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    CREATE INDEX [IX_Usages_MachineId] ON [reasoncodes].[Usages] ([MachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    CREATE INDEX [IX_Usages_NonconformanceId] ON [reasoncodes].[Usages] ([NonconformanceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    CREATE INDEX [IX_Usages_ReasonCodeId_OccurredAtUtc] ON [reasoncodes].[Usages] ([ReasonCodeId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    CREATE INDEX [IX_Usages_SourceType_SourceId] ON [reasoncodes].[Usages] ([SourceType], [SourceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    CREATE INDEX [IX_Usages_TenantId_OccurredAtUtc] ON [reasoncodes].[Usages] ([TenantId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223073720_ReasonCodes'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223073720_ReasonCodes', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    IF SCHEMA_ID(N'modeldefects') IS NULL EXEC(N'CREATE SCHEMA [modeldefects];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    CREATE TABLE [modeldefects].[ComponentMappings] (
        [Id] uniqueidentifier NOT NULL,
        [Model3DId] uniqueidentifier NOT NULL,
        [PartName] nvarchar(200) NOT NULL,
        [TargetKind] nvarchar(50) NOT NULL,
        [TargetCode] nvarchar(50) NOT NULL,
        [TargetName] nvarchar(200) NULL,
        [Source] nvarchar(50) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ComponentMappings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ComponentMappings_Models_Model3DId] FOREIGN KEY ([Model3DId]) REFERENCES [models3d].[Models] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    CREATE TABLE [modeldefects].[Defects] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [Model3DId] uniqueidentifier NOT NULL,
        [PartName] nvarchar(200) NOT NULL,
        [MarkerPosition] nvarchar(100) NULL,
        [DefectCodeId] uniqueidentifier NULL,
        [DefectTypeCode] nvarchar(50) NOT NULL,
        [ReasonCode] nvarchar(50) NULL,
        [ReasonCodeId] uniqueidentifier NULL,
        [Severity] nvarchar(50) NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [Notes] nvarchar(2000) NULL,
        [OccurredAtUtc] datetimeoffset NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [ReportedBy] nvarchar(256) NOT NULL,
        [ComponentKind] nvarchar(50) NULL,
        [ComponentCode] nvarchar(50) NULL,
        [ProductionOrderId] uniqueidentifier NULL,
        [ProductionOrderNumber] nvarchar(50) NULL,
        [MaterialLotId] uniqueidentifier NULL,
        [LotNumber] nvarchar(100) NULL,
        [SerialUnitId] uniqueidentifier NULL,
        [SerialNumber] nvarchar(100) NULL,
        [InspectionLotId] uniqueidentifier NULL,
        [NonconformanceId] uniqueidentifier NULL,
        [NonconformanceNumber] nvarchar(50) NULL,
        [ResolutionComment] nvarchar(1000) NULL,
        [ResolvedBy] nvarchar(256) NULL,
        [ResolvedAtUtc] datetimeoffset NULL,
        [HasPhoto] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Defects] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Defects_DefectCodes_DefectCodeId] FOREIGN KEY ([DefectCodeId]) REFERENCES [quality].[DefectCodes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Defects_Models_Model3DId] FOREIGN KEY ([Model3DId]) REFERENCES [models3d].[Models] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Defects_Nonconformances_NonconformanceId] FOREIGN KEY ([NonconformanceId]) REFERENCES [quality].[Nonconformances] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Defects_ReasonCodes_ReasonCodeId] FOREIGN KEY ([ReasonCodeId]) REFERENCES [reasoncodes].[ReasonCodes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    CREATE TABLE [modeldefects].[DefectPhotos] (
        [Id] uniqueidentifier NOT NULL,
        [ModelDefectId] uniqueidentifier NOT NULL,
        [ContentType] nvarchar(50) NOT NULL,
        [Bytes] varbinary(max) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_DefectPhotos] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DefectPhotos_Defects_ModelDefectId] FOREIGN KEY ([ModelDefectId]) REFERENCES [modeldefects].[Defects] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    CREATE INDEX [IX_ComponentMappings_Model3DId] ON [modeldefects].[ComponentMappings] ([Model3DId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    CREATE INDEX [IX_ComponentMappings_TargetKind_TargetCode] ON [modeldefects].[ComponentMappings] ([TargetKind], [TargetCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ComponentMappings_TenantId_Model3DId_PartName_TargetKind] ON [modeldefects].[ComponentMappings] ([TenantId], [Model3DId], [PartName], [TargetKind]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    CREATE INDEX [IX_DefectPhotos_ModelDefectId] ON [modeldefects].[DefectPhotos] ([ModelDefectId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_DefectPhotos_TenantId_ModelDefectId] ON [modeldefects].[DefectPhotos] ([TenantId], [ModelDefectId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    CREATE INDEX [IX_Defects_DefectCodeId] ON [modeldefects].[Defects] ([DefectCodeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    CREATE INDEX [IX_Defects_LotNumber] ON [modeldefects].[Defects] ([LotNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    CREATE INDEX [IX_Defects_Model3DId_OccurredAtUtc] ON [modeldefects].[Defects] ([Model3DId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    CREATE INDEX [IX_Defects_Model3DId_PartName] ON [modeldefects].[Defects] ([Model3DId], [PartName]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    CREATE INDEX [IX_Defects_NonconformanceId] ON [modeldefects].[Defects] ([NonconformanceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    CREATE INDEX [IX_Defects_ProductionOrderNumber] ON [modeldefects].[Defects] ([ProductionOrderNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    CREATE INDEX [IX_Defects_ReasonCodeId] ON [modeldefects].[Defects] ([ReasonCodeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Defects_TenantId_Number] ON [modeldefects].[Defects] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223075741_ModelDefects'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223075741_ModelDefects', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    IF SCHEMA_ID(N'gpm') IS NULL EXEC(N'CREATE SCHEMA [gpm];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE TABLE [gpm].[Actions] (
        [Id] uniqueidentifier NOT NULL,
        [DeploymentPackageId] uniqueidentifier NOT NULL,
        [ProjectCode] nvarchar(50) NOT NULL,
        [BuildNumber] int NOT NULL,
        [EnvironmentId] uniqueidentifier NOT NULL,
        [EnvironmentCode] nvarchar(50) NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [OptionsJson] nvarchar(max) NOT NULL,
        [RequestedBy] nvarchar(200) NOT NULL,
        [RequestedAtUtc] datetimeoffset NOT NULL,
        [ScheduledForUtc] datetimeoffset NULL,
        [DecidedBy] nvarchar(200) NULL,
        [DecidedAtUtc] datetimeoffset NULL,
        [DecisionComment] nvarchar(1000) NULL,
        [ProcessedAtUtc] datetimeoffset NULL,
        [ErrorDescription] nvarchar(1000) NULL,
        [RelatedActionId] uniqueidentifier NULL,
        [PrimaryNotifiedAtUtc] datetimeoffset NULL,
        [PrimaryNotificationNeeded] bit NOT NULL,
        [RemoteReference] nvarchar(200) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Actions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE TABLE [gpm].[DeployedItems] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] nvarchar(50) NOT NULL,
        [ItemCode] nvarchar(50) NOT NULL,
        [ContentHash] nvarchar(100) NOT NULL,
        [ProjectCode] nvarchar(50) NOT NULL,
        [BuildNumber] int NOT NULL,
        [SourceSite] nvarchar(50) NOT NULL,
        [DeployedAtUtc] datetimeoffset NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_DeployedItems] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE TABLE [gpm].[EnvironmentBuilds] (
        [Id] uniqueidentifier NOT NULL,
        [EnvironmentId] uniqueidentifier NOT NULL,
        [ProjectCode] nvarchar(50) NOT NULL,
        [BuildNumber] int NOT NULL,
        [DeployedAtUtc] datetimeoffset NOT NULL,
        [DeployedBy] nvarchar(200) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_EnvironmentBuilds] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE TABLE [gpm].[Environments] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Kind] nvarchar(50) NOT NULL,
        [SiteName] nvarchar(100) NULL,
        [Region] nvarchar(100) NULL,
        [Address] nvarchar(500) NULL,
        [SecretName] nvarchar(100) NULL,
        [IsLocal] bit NOT NULL,
        [IsPrimary] bit NOT NULL,
        [RequiresApproval] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [LastNotificationAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Environments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE TABLE [gpm].[Packages] (
        [Id] uniqueidentifier NOT NULL,
        [ProjectCode] nvarchar(50) NOT NULL,
        [ProjectName] nvarchar(200) NOT NULL,
        [BuildNumber] int NOT NULL,
        [Method] nvarchar(50) NOT NULL,
        [Origin] nvarchar(50) NOT NULL,
        [SourceSite] nvarchar(50) NOT NULL,
        [ContentJson] nvarchar(max) NOT NULL,
        [Checksum] nvarchar(100) NOT NULL,
        [SizeBytes] int NOT NULL,
        [ItemCount] int NOT NULL,
        [CaseReference] nvarchar(100) NULL,
        [Note] nvarchar(1000) NULL,
        [PackageCreatedBy] nvarchar(200) NOT NULL,
        [PackageCreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Packages] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE TABLE [gpm].[Projects] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [FolderPath] nvarchar(300) NULL,
        [OwnerSiteCode] nvarchar(50) NOT NULL,
        [IsImported] bit NOT NULL,
        [LastBuildNumber] int NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Projects] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE TABLE [gpm].[ItemResults] (
        [Id] uniqueidentifier NOT NULL,
        [DeploymentActionId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(50) NOT NULL,
        [ItemCode] nvarchar(50) NOT NULL,
        [Outcome] nvarchar(50) NOT NULL,
        [Message] nvarchar(500) NOT NULL,
        [PreviousStateJson] nvarchar(max) NULL,
        CONSTRAINT [PK_ItemResults] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ItemResults_Actions_DeploymentActionId] FOREIGN KEY ([DeploymentActionId]) REFERENCES [gpm].[Actions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE TABLE [gpm].[PackageDependencies] (
        [Id] uniqueidentifier NOT NULL,
        [DeploymentPackageId] uniqueidentifier NOT NULL,
        [RequiredProjectCode] nvarchar(50) NOT NULL,
        [RequiredBuildNumber] int NOT NULL,
        CONSTRAINT [PK_PackageDependencies] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PackageDependencies_Packages_DeploymentPackageId] FOREIGN KEY ([DeploymentPackageId]) REFERENCES [gpm].[Packages] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE TABLE [gpm].[ProjectItems] (
        [Id] uniqueidentifier NOT NULL,
        [DeploymentProjectId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(50) NOT NULL,
        [ItemCode] nvarchar(50) NOT NULL,
        [ItemName] nvarchar(200) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [IsAutomaticDependency] bit NOT NULL,
        [LastPackagedHash] nvarchar(100) NULL,
        [LastPackagedBuild] int NULL,
        CONSTRAINT [PK_ProjectItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProjectItems_Projects_DeploymentProjectId] FOREIGN KEY ([DeploymentProjectId]) REFERENCES [gpm].[Projects] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE TABLE [gpm].[ProjectRequirements] (
        [Id] uniqueidentifier NOT NULL,
        [DeploymentProjectId] uniqueidentifier NOT NULL,
        [RequiredProjectCode] nvarchar(50) NOT NULL,
        CONSTRAINT [PK_ProjectRequirements] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProjectRequirements_Projects_DeploymentProjectId] FOREIGN KEY ([DeploymentProjectId]) REFERENCES [gpm].[Projects] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE INDEX [IX_Actions_DeploymentPackageId] ON [gpm].[Actions] ([DeploymentPackageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE INDEX [IX_Actions_TenantId_EnvironmentId_ProjectCode_RequestedAtUtc] ON [gpm].[Actions] ([TenantId], [EnvironmentId], [ProjectCode], [RequestedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE INDEX [IX_Actions_TenantId_Status_ScheduledForUtc] ON [gpm].[Actions] ([TenantId], [Status], [ScheduledForUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_DeployedItems_TenantId_Kind_ItemCode] ON [gpm].[DeployedItems] ([TenantId], [Kind], [ItemCode]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_EnvironmentBuilds_TenantId_EnvironmentId_ProjectCode] ON [gpm].[EnvironmentBuilds] ([TenantId], [EnvironmentId], [ProjectCode]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Environments_TenantId_Code] ON [gpm].[Environments] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE INDEX [IX_ItemResults_DeploymentActionId] ON [gpm].[ItemResults] ([DeploymentActionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PackageDependencies_DeploymentPackageId_RequiredProjectCode_RequiredBuildNumber] ON [gpm].[PackageDependencies] ([DeploymentPackageId], [RequiredProjectCode], [RequiredBuildNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Packages_TenantId_ProjectCode_BuildNumber_SourceSite] ON [gpm].[Packages] ([TenantId], [ProjectCode], [BuildNumber], [SourceSite]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProjectItems_DeploymentProjectId_Kind_ItemCode] ON [gpm].[ProjectItems] ([DeploymentProjectId], [Kind], [ItemCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProjectRequirements_DeploymentProjectId_RequiredProjectCode] ON [gpm].[ProjectRequirements] ([DeploymentProjectId], [RequiredProjectCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Projects_TenantId_Code] ON [gpm].[Projects] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223080534_GlobalProcessManager'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223080534_GlobalProcessManager', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223160154_OrderManagement'
)
BEGIN
    ALTER TABLE [production].[ProductionOrders] ADD [ArchivedAtUtc] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223160154_OrderManagement'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223160154_OrderManagement', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223163117_OrderSource'
)
BEGIN
    ALTER TABLE [production].[ProductionOrders] ADD [Source] nvarchar(50) NOT NULL DEFAULT N'Mes';
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223163117_OrderSource'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223163117_OrderSource', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224151907_ServiceHub'
)
BEGIN
    CREATE TABLE [gpm].[ServiceEvents] (
        [Id] uniqueidentifier NOT NULL,
        [ServiceId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [IsSuccess] bit NOT NULL,
        [Message] nvarchar(500) NOT NULL,
        [OccurredAtUtc] datetimeoffset NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ServiceEvents] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224151907_ServiceHub'
)
BEGIN
    CREATE TABLE [gpm].[Services] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Kind] nvarchar(50) NOT NULL,
        [BaseAddress] nvarchar(500) NOT NULL,
        [HealthPath] nvarchar(200) NOT NULL,
        [EnvironmentId] uniqueidentifier NULL,
        [SecretName] nvarchar(100) NULL,
        [AcceptsPackages] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [Health] nvarchar(50) NOT NULL,
        [Version] nvarchar(100) NULL,
        [LastCheckedAtUtc] datetimeoffset NULL,
        [LastHealthyAtUtc] datetimeoffset NULL,
        [LastReportAtUtc] datetimeoffset NULL,
        [ConsecutiveFailures] int NOT NULL,
        [LastError] nvarchar(500) NULL,
        [ReportedBuilds] nvarchar(4000) NULL,
        [HasReportedBuilds] bit NOT NULL,
        [LastPushAtUtc] datetimeoffset NULL,
        [LastPushResult] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Services] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224151907_ServiceHub'
)
BEGIN
    CREATE INDEX [IX_ServiceEvents_TenantId_ServiceId_OccurredAtUtc] ON [gpm].[ServiceEvents] ([TenantId], [ServiceId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224151907_ServiceHub'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Services_TenantId_Code] ON [gpm].[Services] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224151907_ServiceHub'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224151907_ServiceHub', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224153106_Rework'
)
BEGIN
    IF SCHEMA_ID(N'rework') IS NULL EXEC(N'CREATE SCHEMA [rework];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224153106_Rework'
)
BEGIN
    CREATE TABLE [rework].[Orders] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [ProblemDescription] nvarchar(1000) NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [ReasonCode] nvarchar(50) NULL,
        [ReasonCodeId] uniqueidentifier NULL,
        [ProductionOrderId] uniqueidentifier NULL,
        [ProductionOrderNumber] nvarchar(50) NULL,
        [MaterialId] uniqueidentifier NULL,
        [MaterialCode] nvarchar(50) NULL,
        [SerialUnitId] uniqueidentifier NULL,
        [SerialNumber] nvarchar(100) NULL,
        [MaterialLotId] uniqueidentifier NULL,
        [LotNumber] nvarchar(100) NULL,
        [Status] nvarchar(50) NOT NULL,
        [Disposition] nvarchar(50) NULL,
        [DispositionNotes] nvarchar(1000) NULL,
        [DecidedBy] nvarchar(256) NULL,
        [DecidedAtUtc] datetimeoffset NULL,
        [AttemptNumber] int NOT NULL,
        [MaximumAttempts] int NOT NULL,
        [ReportedBy] nvarchar(256) NOT NULL,
        [ReportedAtUtc] datetimeoffset NOT NULL,
        [ClosedAtUtc] datetimeoffset NULL,
        [ClosingNotes] nvarchar(1000) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Orders] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224153106_Rework'
)
BEGIN
    CREATE TABLE [rework].[Steps] (
        [Id] uniqueidentifier NOT NULL,
        [ReworkOrderId] uniqueidentifier NOT NULL,
        [AttemptNumber] int NOT NULL,
        [Sequence] int NOT NULL,
        [Instruction] nvarchar(500) NOT NULL,
        [CompletedAtUtc] datetimeoffset NULL,
        [CompletedBy] nvarchar(256) NULL,
        [ResultNotes] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Steps] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Steps_Orders_ReworkOrderId] FOREIGN KEY ([ReworkOrderId]) REFERENCES [rework].[Orders] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224153106_Rework'
)
BEGIN
    CREATE INDEX [IX_Orders_ProductionOrderId] ON [rework].[Orders] ([ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224153106_Rework'
)
BEGIN
    CREATE INDEX [IX_Orders_SerialUnitId] ON [rework].[Orders] ([SerialUnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224153106_Rework'
)
BEGIN
    CREATE INDEX [IX_Orders_Status] ON [rework].[Orders] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224153106_Rework'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Orders_TenantId_Number] ON [rework].[Orders] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224153106_Rework'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Steps_ReworkOrderId_AttemptNumber_Sequence] ON [rework].[Steps] ([ReworkOrderId], [AttemptNumber], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224153106_Rework'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224153106_Rework', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224154453_Kitting'
)
BEGIN
    IF SCHEMA_ID(N'kitting') IS NULL EXEC(N'CREATE SCHEMA [kitting];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224154453_Kitting'
)
BEGIN
    CREATE TABLE [kitting].[Kits] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [ProductionOrderId] uniqueidentifier NOT NULL,
        [ProductionOrderNumber] nvarchar(50) NOT NULL,
        [StagingArea] nvarchar(100) NULL,
        [RequiredByUtc] datetimeoffset NULL,
        [Status] nvarchar(50) NOT NULL,
        [IssuedAtUtc] datetimeoffset NULL,
        [CancelReason] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Kits] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224154453_Kitting'
)
BEGIN
    CREATE TABLE [kitting].[KitLines] (
        [Id] uniqueidentifier NOT NULL,
        [KitId] uniqueidentifier NOT NULL,
        [ComponentId] uniqueidentifier NOT NULL,
        [ItemNumber] int NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [MaterialCode] nvarchar(50) NOT NULL,
        [MaterialName] nvarchar(200) NOT NULL,
        [RequiredQuantity] decimal(18,4) NOT NULL,
        [UomCode] nvarchar(20) NOT NULL,
        [IsLotControlled] bit NOT NULL,
        [ShortQuantityAtCreation] decimal(18,4) NOT NULL,
        [IsBackflushed] bit NOT NULL,
        [PickedQuantity] decimal(18,4) NOT NULL,
        [FromStorageLocationId] uniqueidentifier NULL,
        [LotId] uniqueidentifier NULL,
        [LotNumber] nvarchar(100) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_KitLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_KitLines_Kits_KitId] FOREIGN KEY ([KitId]) REFERENCES [kitting].[Kits] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224154453_Kitting'
)
BEGIN
    CREATE UNIQUE INDEX [IX_KitLines_KitId_ComponentId] ON [kitting].[KitLines] ([KitId], [ComponentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224154453_Kitting'
)
BEGIN
    CREATE INDEX [IX_Kits_ProductionOrderId] ON [kitting].[Kits] ([ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224154453_Kitting'
)
BEGIN
    CREATE INDEX [IX_Kits_Status] ON [kitting].[Kits] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224154453_Kitting'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Kits_TenantId_Number] ON [kitting].[Kits] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224154453_Kitting'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224154453_Kitting', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224155924_Serialization'
)
BEGIN
    IF SCHEMA_ID(N'serialization') IS NULL EXEC(N'CREATE SCHEMA [serialization];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224155924_Serialization'
)
BEGIN
    CREATE TABLE [serialization].[DefectGranularityRules] (
        [Id] uniqueidentifier NOT NULL,
        [Scope] nvarchar(50) NOT NULL,
        [ScopeId] uniqueidentifier NOT NULL,
        [Granularity] nvarchar(50) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_DefectGranularityRules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224155924_Serialization'
)
BEGIN
    CREATE TABLE [serialization].[Schemes] (
        [Id] uniqueidentifier NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [Pattern] nvarchar(100) NOT NULL,
        [SequenceLength] int NOT NULL,
        [StartAt] int NOT NULL,
        [ResetPolicy] nvarchar(50) NOT NULL,
        [NextSequence] bigint NOT NULL,
        [PeriodKey] nvarchar(20) NULL,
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
        CONSTRAINT [PK_Schemes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224155924_Serialization'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_DefectGranularityRules_TenantId_Scope_ScopeId] ON [serialization].[DefectGranularityRules] ([TenantId], [Scope], [ScopeId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224155924_Serialization'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Schemes_TenantId_MaterialId] ON [serialization].[Schemes] ([TenantId], [MaterialId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224155924_Serialization'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224155924_Serialization', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224164250_Shipping'
)
BEGIN
    IF SCHEMA_ID(N'shipping') IS NULL EXEC(N'CREATE SCHEMA [shipping];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224164250_Shipping'
)
BEGIN
    CREATE TABLE [shipping].[PackUnits] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [Kind] nvarchar(50) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [Note] nvarchar(500) NULL,
        [ParentId] uniqueidentifier NULL,
        [ShipmentId] uniqueidentifier NULL,
        [MaterialId] uniqueidentifier NULL,
        [MaterialCode] nvarchar(50) NULL,
        [Quantity] decimal(18,4) NOT NULL,
        [ClosedAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PackUnits] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224164250_Shipping'
)
BEGIN
    CREATE TABLE [shipping].[Shipments] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [CustomerId] uniqueidentifier NULL,
        [CustomerCode] nvarchar(50) NULL,
        [Carrier] nvarchar(100) NULL,
        [Reference] nvarchar(100) NULL,
        [TrackingNumber] nvarchar(100) NULL,
        [ShippedAtUtc] datetimeoffset NULL,
        [ShippedBy] nvarchar(256) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Shipments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224164250_Shipping'
)
BEGIN
    CREATE TABLE [shipping].[PackedSerials] (
        [Id] uniqueidentifier NOT NULL,
        [PackUnitId] uniqueidentifier NOT NULL,
        [SerialUnitId] uniqueidentifier NOT NULL,
        [SerialNumber] nvarchar(50) NOT NULL,
        [MaterialCode] nvarchar(50) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PackedSerials] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PackedSerials_PackUnits_PackUnitId] FOREIGN KEY ([PackUnitId]) REFERENCES [shipping].[PackUnits] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224164250_Shipping'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PackedSerials_PackUnitId_SerialUnitId] ON [shipping].[PackedSerials] ([PackUnitId], [SerialUnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224164250_Shipping'
)
BEGIN
    CREATE INDEX [IX_PackedSerials_SerialUnitId] ON [shipping].[PackedSerials] ([SerialUnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224164250_Shipping'
)
BEGIN
    CREATE INDEX [IX_PackUnits_ParentId] ON [shipping].[PackUnits] ([ParentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224164250_Shipping'
)
BEGIN
    CREATE INDEX [IX_PackUnits_ShipmentId] ON [shipping].[PackUnits] ([ShipmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224164250_Shipping'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PackUnits_TenantId_Number] ON [shipping].[PackUnits] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224164250_Shipping'
)
BEGIN
    CREATE INDEX [IX_Shipments_Status] ON [shipping].[Shipments] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224164250_Shipping'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Shipments_TenantId_Number] ON [shipping].[Shipments] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224164250_Shipping'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224164250_Shipping', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    IF SCHEMA_ID(N'recipes') IS NULL EXEC(N'CREATE SCHEMA [recipes];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE TABLE [recipes].[Batches] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [RecipeId] uniqueidentifier NOT NULL,
        [RecipeCode] nvarchar(50) NOT NULL,
        [RecipeRevision] nvarchar(50) NOT NULL,
        [ProductMaterialCode] nvarchar(50) NOT NULL,
        [PlannedQuantity] decimal(18,4) NOT NULL,
        [ActualQuantity] decimal(18,4) NULL,
        [UomCode] nvarchar(20) NOT NULL,
        [ProductionOrderNumber] nvarchar(50) NULL,
        [ProductLotNumber] nvarchar(50) NULL,
        [Status] nvarchar(50) NOT NULL,
        [StartedAtUtc] datetimeoffset NULL,
        [FinishedAtUtc] datetimeoffset NULL,
        [DeviationCount] int NOT NULL,
        [AbortReason] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Batches] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE TABLE [recipes].[Recipes] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Revision] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [ProductMaterialId] uniqueidentifier NOT NULL,
        [ProductMaterialCode] nvarchar(50) NOT NULL,
        [BatchSize] decimal(18,4) NOT NULL,
        [UomCode] nvarchar(20) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [ReleasedAtUtc] datetimeoffset NULL,
        [ReleasedBy] nvarchar(256) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Recipes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE TABLE [recipes].[BatchIngredients] (
        [Id] uniqueidentifier NOT NULL,
        [BatchId] uniqueidentifier NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [MaterialCode] nvarchar(50) NOT NULL,
        [PlannedQuantity] decimal(18,4) NOT NULL,
        [TolerancePercent] decimal(9,4) NOT NULL,
        [ActualQuantity] decimal(18,4) NULL,
        [LotNumber] nvarchar(50) NULL,
        [DeviationNote] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_BatchIngredients] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BatchIngredients_Batches_BatchId] FOREIGN KEY ([BatchId]) REFERENCES [recipes].[Batches] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE TABLE [recipes].[BatchPhases] (
        [Id] uniqueidentifier NOT NULL,
        [BatchId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Instruction] nvarchar(1000) NULL,
        [Status] nvarchar(50) NOT NULL,
        [StartedAtUtc] datetimeoffset NULL,
        [StartedBy] nvarchar(256) NULL,
        [CompletedAtUtc] datetimeoffset NULL,
        [CompletedBy] nvarchar(256) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_BatchPhases] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BatchPhases_Batches_BatchId] FOREIGN KEY ([BatchId]) REFERENCES [recipes].[Batches] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE TABLE [recipes].[RecipeIngredients] (
        [Id] uniqueidentifier NOT NULL,
        [RecipeId] uniqueidentifier NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [MaterialCode] nvarchar(50) NOT NULL,
        [QuantityPerBatch] decimal(18,4) NOT NULL,
        [TolerancePercent] decimal(9,4) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_RecipeIngredients] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RecipeIngredients_Recipes_RecipeId] FOREIGN KEY ([RecipeId]) REFERENCES [recipes].[Recipes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE TABLE [recipes].[RecipePhases] (
        [Id] uniqueidentifier NOT NULL,
        [RecipeId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Instruction] nvarchar(1000) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_RecipePhases] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RecipePhases_Recipes_RecipeId] FOREIGN KEY ([RecipeId]) REFERENCES [recipes].[Recipes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE TABLE [recipes].[BatchValues] (
        [Id] uniqueidentifier NOT NULL,
        [PhaseId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Unit] nvarchar(20) NULL,
        [Target] decimal(18,4) NULL,
        [Minimum] decimal(18,4) NULL,
        [Maximum] decimal(18,4) NULL,
        [IsCritical] bit NOT NULL,
        [ActualValue] decimal(18,4) NULL,
        [InSpecification] bit NULL,
        [DeviationNote] nvarchar(500) NULL,
        [RecordedBy] nvarchar(256) NULL,
        [RecordedAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_BatchValues] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BatchValues_BatchPhases_PhaseId] FOREIGN KEY ([PhaseId]) REFERENCES [recipes].[BatchPhases] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE TABLE [recipes].[RecipeParameters] (
        [Id] uniqueidentifier NOT NULL,
        [PhaseId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Unit] nvarchar(20) NULL,
        [Target] decimal(18,4) NULL,
        [Minimum] decimal(18,4) NULL,
        [Maximum] decimal(18,4) NULL,
        [IsCritical] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_RecipeParameters] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RecipeParameters_RecipePhases_PhaseId] FOREIGN KEY ([PhaseId]) REFERENCES [recipes].[RecipePhases] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE INDEX [IX_Batches_Status] ON [recipes].[Batches] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Batches_TenantId_Number] ON [recipes].[Batches] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE INDEX [IX_BatchIngredients_BatchId] ON [recipes].[BatchIngredients] ([BatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BatchPhases_BatchId_Sequence] ON [recipes].[BatchPhases] ([BatchId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE INDEX [IX_BatchValues_PhaseId] ON [recipes].[BatchValues] ([PhaseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE INDEX [IX_RecipeIngredients_RecipeId] ON [recipes].[RecipeIngredients] ([RecipeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE INDEX [IX_RecipeParameters_PhaseId] ON [recipes].[RecipeParameters] ([PhaseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RecipePhases_RecipeId_Sequence] ON [recipes].[RecipePhases] ([RecipeId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Recipes_TenantId_Code_Revision] ON [recipes].[Recipes] ([TenantId], [Code], [Revision]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224165231_Recipes'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224165231_Recipes', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225113314_Energy'
)
BEGIN
    IF SCHEMA_ID(N'energy') IS NULL EXEC(N'CREATE SCHEMA [energy];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225113314_Energy'
)
BEGIN
    CREATE TABLE [energy].[EmissionFactors] (
        [Id] uniqueidentifier NOT NULL,
        [EnergyType] nvarchar(50) NOT NULL,
        [UomCode] nvarchar(20) NOT NULL,
        [KilogramsCo2PerUnit] decimal(18,6) NOT NULL,
        [ValidFromUtc] datetimeoffset NOT NULL,
        [Source] nvarchar(200) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_EmissionFactors] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225113314_Energy'
)
BEGIN
    CREATE TABLE [energy].[EnergyMeters] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [EnergyType] nvarchar(50) NOT NULL,
        [UomCode] nvarchar(20) NOT NULL,
        [EquipmentCode] nvarchar(50) NULL,
        [ProductionLineCode] nvarchar(50) NULL,
        [IsActive] bit NOT NULL,
        [LastReadingValue] decimal(18,4) NULL,
        [LastReadingAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_EnergyMeters] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225113314_Energy'
)
BEGIN
    CREATE TABLE [energy].[EnergyReadings] (
        [Id] uniqueidentifier NOT NULL,
        [MeterId] uniqueidentifier NOT NULL,
        [ReadingAtUtc] datetimeoffset NOT NULL,
        [ReadingValue] decimal(18,4) NOT NULL,
        [Consumption] decimal(18,4) NOT NULL,
        [MeterWasReplaced] bit NOT NULL,
        [ProductionOrderNumber] nvarchar(50) NULL,
        [RecordedBy] nvarchar(256) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_EnergyReadings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_EnergyReadings_EnergyMeters_MeterId] FOREIGN KEY ([MeterId]) REFERENCES [energy].[EnergyMeters] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225113314_Energy'
)
BEGIN
    CREATE INDEX [IX_EmissionFactors_EnergyType_UomCode_ValidFromUtc] ON [energy].[EmissionFactors] ([EnergyType], [UomCode], [ValidFromUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225113314_Energy'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_EnergyMeters_TenantId_Code] ON [energy].[EnergyMeters] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225113314_Energy'
)
BEGIN
    CREATE INDEX [IX_EnergyReadings_MeterId_ReadingAtUtc] ON [energy].[EnergyReadings] ([MeterId], [ReadingAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225113314_Energy'
)
BEGIN
    CREATE INDEX [IX_EnergyReadings_ProductionOrderNumber] ON [energy].[EnergyReadings] ([ProductionOrderNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225113314_Energy'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225113314_Energy', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225113955_SupplierQuality'
)
BEGIN
    IF SCHEMA_ID(N'supplierquality') IS NULL EXEC(N'CREATE SCHEMA [supplierquality];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225113955_SupplierQuality'
)
BEGIN
    CREATE TABLE [supplierquality].[SupplierCorrectiveActions] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [SupplierId] uniqueidentifier NOT NULL,
        [SupplierCode] nvarchar(50) NOT NULL,
        [NonconformanceId] uniqueidentifier NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [Status] nvarchar(50) NOT NULL,
        [RequestedAtUtc] datetimeoffset NOT NULL,
        [RequestedBy] nvarchar(256) NOT NULL,
        [DueAtUtc] datetimeoffset NOT NULL,
        [RootCause] nvarchar(2000) NULL,
        [SupplierAction] nvarchar(2000) NULL,
        [ResponseReceivedAtUtc] datetimeoffset NULL,
        [WasEffective] bit NULL,
        [ClosingComment] nvarchar(1000) NULL,
        [ClosedBy] nvarchar(256) NULL,
        [ClosedAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_SupplierCorrectiveActions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225113955_SupplierQuality'
)
BEGIN
    CREATE INDEX [IX_SupplierCorrectiveActions_SupplierId_Status] ON [supplierquality].[SupplierCorrectiveActions] ([SupplierId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225113955_SupplierQuality'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SupplierCorrectiveActions_TenantId_Number] ON [supplierquality].[SupplierCorrectiveActions] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225113955_SupplierQuality'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225113955_SupplierQuality', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225114750_DocumentControl'
)
BEGIN
    IF SCHEMA_ID(N'documents') IS NULL EXEC(N'CREATE SCHEMA [documents];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225114750_DocumentControl'
)
BEGIN
    CREATE TABLE [documents].[ControlledDocuments] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [OwnerName] nvarchar(256) NOT NULL,
        [RequiresAcknowledgement] bit NOT NULL,
        [ReviewIntervalMonths] int NULL,
        [IsObsolete] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ControlledDocuments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225114750_DocumentControl'
)
BEGIN
    CREATE TABLE [documents].[DocumentAcknowledgements] (
        [Id] uniqueidentifier NOT NULL,
        [DocumentId] uniqueidentifier NOT NULL,
        [RevisionId] uniqueidentifier NOT NULL,
        [RevisionNumber] int NOT NULL,
        [UserName] nvarchar(256) NOT NULL,
        [AcknowledgedAtUtc] datetimeoffset NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_DocumentAcknowledgements] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225114750_DocumentControl'
)
BEGIN
    CREATE TABLE [documents].[DocumentRevisions] (
        [Id] uniqueidentifier NOT NULL,
        [DocumentId] uniqueidentifier NOT NULL,
        [Number] int NOT NULL,
        [ContentReference] nvarchar(500) NOT NULL,
        [ChangeSummary] nvarchar(1000) NOT NULL,
        [Author] nvarchar(256) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [ApprovedBy] nvarchar(256) NULL,
        [EffectiveFromUtc] datetimeoffset NULL,
        [RejectionReason] nvarchar(1000) NULL,
        [ObsoleteReason] nvarchar(500) NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_DocumentRevisions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DocumentRevisions_ControlledDocuments_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [documents].[ControlledDocuments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225114750_DocumentControl'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ControlledDocuments_TenantId_Code] ON [documents].[ControlledDocuments] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225114750_DocumentControl'
)
BEGIN
    CREATE INDEX [IX_DocumentAcknowledgements_DocumentId] ON [documents].[DocumentAcknowledgements] ([DocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225114750_DocumentControl'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_DocumentAcknowledgements_RevisionId_UserName] ON [documents].[DocumentAcknowledgements] ([RevisionId], [UserName]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225114750_DocumentControl'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_DocumentRevisions_DocumentId_Number] ON [documents].[DocumentRevisions] ([DocumentId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225114750_DocumentControl'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225114750_DocumentControl', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225120559_CustomItemsAndProjects'
)
BEGIN
    IF SCHEMA_ID(N'custom') IS NULL EXEC(N'CREATE SCHEMA [custom];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225120559_CustomItemsAndProjects'
)
BEGIN
    CREATE TABLE [custom].[CustomDefinitions] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] nvarchar(50) NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [Status] nvarchar(50) NOT NULL,
        [IsActive] bit NOT NULL,
        [DraftJson] nvarchar(max) NOT NULL,
        [PublishedJson] nvarchar(max) NULL,
        [DraftRevision] int NOT NULL,
        [PublishedRevision] int NOT NULL,
        [LastEditedBy] nvarchar(256) NOT NULL,
        [PublishedBy] nvarchar(256) NULL,
        [PublishedAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_CustomDefinitions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225120559_CustomItemsAndProjects'
)
BEGIN
    CREATE TABLE [custom].[CustomProjectEnablements] (
        [Id] uniqueidentifier NOT NULL,
        [ProjectCode] nvarchar(50) NOT NULL,
        [PlantId] uniqueidentifier NULL,
        [EnabledBy] nvarchar(256) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_CustomProjectEnablements] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225120559_CustomItemsAndProjects'
)
BEGIN
    CREATE TABLE [custom].[CustomTableRows] (
        [Id] uniqueidentifier NOT NULL,
        [CustomTableId] uniqueidentifier NOT NULL,
        [DataJson] nvarchar(max) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_CustomTableRows] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CustomTableRows_CustomDefinitions_CustomTableId] FOREIGN KEY ([CustomTableId]) REFERENCES [custom].[CustomDefinitions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225120559_CustomItemsAndProjects'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CustomDefinitions_TenantId_Kind_Code] ON [custom].[CustomDefinitions] ([TenantId], [Kind], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225120559_CustomItemsAndProjects'
)
BEGIN
    CREATE INDEX [IX_CustomProjectEnablements_TenantId_ProjectCode_PlantId] ON [custom].[CustomProjectEnablements] ([TenantId], [ProjectCode], [PlantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225120559_CustomItemsAndProjects'
)
BEGIN
    CREATE INDEX [IX_CustomTableRows_CustomTableId] ON [custom].[CustomTableRows] ([CustomTableId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225120559_CustomItemsAndProjects'
)
BEGIN
    CREATE INDEX [IX_CustomTableRows_TenantId_CustomTableId_CreatedAtUtc] ON [custom].[CustomTableRows] ([TenantId], [CustomTableId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225120559_CustomItemsAndProjects'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225120559_CustomItemsAndProjects', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225145640_OrganizationAccessAndWorkingContext'
)
BEGIN
    CREATE TABLE [security].[OrganizationAccessGrants] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [SubjectKind] nvarchar(50) NOT NULL,
        [SubjectId] uniqueidentifier NOT NULL,
        [Level] nvarchar(50) NOT NULL,
        [UnitId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_OrganizationAccessGrants] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225145640_OrganizationAccessAndWorkingContext'
)
BEGIN
    CREATE TABLE [security].[UserWorkingContexts] (
        [Id] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NULL,
        [PlantId] uniqueidentifier NULL,
        [FactoryId] uniqueidentifier NULL,
        CONSTRAINT [PK_UserWorkingContexts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225145640_OrganizationAccessAndWorkingContext'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OrganizationAccessGrants_SubjectKind_SubjectId_UnitId] ON [security].[OrganizationAccessGrants] ([SubjectKind], [SubjectId], [UnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225145640_OrganizationAccessAndWorkingContext'
)
BEGIN
    CREATE INDEX [IX_OrganizationAccessGrants_TenantId_SubjectKind_SubjectId] ON [security].[OrganizationAccessGrants] ([TenantId], [SubjectKind], [SubjectId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225145640_OrganizationAccessAndWorkingContext'
)
BEGIN
    CREATE UNIQUE INDEX [IX_UserWorkingContexts_TenantId_UserId] ON [security].[UserWorkingContexts] ([TenantId], [UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225145640_OrganizationAccessAndWorkingContext'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225145640_OrganizationAccessAndWorkingContext', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    IF SCHEMA_ID(N'wms') IS NULL EXEC(N'CREATE SCHEMA [wms];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE TABLE [wms].[CountSessions] (
        [Id] uniqueidentifier NOT NULL,
        [SessionNumber] nvarchar(50) NOT NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [WarehouseId] uniqueidentifier NULL,
        [StorageLocationId] uniqueidentifier NULL,
        [IsBlind] bit NOT NULL,
        [TolerancePercent] decimal(9,4) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [PostedAtUtc] datetimeoffset NULL,
        [PostedBy] nvarchar(256) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_CountSessions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE TABLE [wms].[InboundDeliveries] (
        [Id] uniqueidentifier NOT NULL,
        [DeliveryNumber] nvarchar(50) NOT NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [ReceivingLocationId] uniqueidentifier NOT NULL,
        [SupplierName] nvarchar(200) NULL,
        [ReferenceNumber] nvarchar(100) NULL,
        [ExpectedOnUtc] datetimeoffset NULL,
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
        CONSTRAINT [PK_InboundDeliveries] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE TABLE [wms].[PickLists] (
        [Id] uniqueidentifier NOT NULL,
        [PickListNumber] nvarchar(50) NOT NULL,
        [PlantId] uniqueidentifier NOT NULL,
        [DestinationLocationId] uniqueidentifier NOT NULL,
        [ProductionOrderId] uniqueidentifier NULL,
        [OrderNumber] nvarchar(50) NULL,
        [Status] nvarchar(50) NOT NULL,
        [ShortQuantity] decimal(18,6) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PickLists] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE TABLE [wms].[PutawayRules] (
        [Id] uniqueidentifier NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [StorageLocationId] uniqueidentifier NOT NULL,
        [Priority] int NOT NULL,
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
        CONSTRAINT [PK_PutawayRules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE TABLE [wms].[ReplenishmentRules] (
        [Id] uniqueidentifier NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [TargetLocationId] uniqueidentifier NOT NULL,
        [MinimumQuantity] decimal(18,6) NOT NULL,
        [MaximumQuantity] decimal(18,6) NOT NULL,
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
        CONSTRAINT [PK_ReplenishmentRules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE TABLE [wms].[WarehouseTasks] (
        [Id] uniqueidentifier NOT NULL,
        [TaskNumber] nvarchar(50) NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [LotId] uniqueidentifier NULL,
        [Quantity] decimal(18,6) NOT NULL,
        [FromLocationId] uniqueidentifier NOT NULL,
        [ToLocationId] uniqueidentifier NOT NULL,
        [Priority] int NOT NULL,
        [SourceReference] nvarchar(100) NULL,
        [PickListId] uniqueidentifier NULL,
        [InboundDeliveryId] uniqueidentifier NULL,
        [AssignedTo] nvarchar(256) NULL,
        [CompletedAtUtc] datetimeoffset NULL,
        [CompletedBy] nvarchar(256) NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_WarehouseTasks] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE TABLE [wms].[CountLines] (
        [Id] uniqueidentifier NOT NULL,
        [SessionId] uniqueidentifier NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [LotId] uniqueidentifier NULL,
        [StorageLocationId] uniqueidentifier NOT NULL,
        [BookQuantity] decimal(18,6) NOT NULL,
        [CountedQuantity] decimal(18,6) NULL,
        [CountedBy] nvarchar(256) NULL,
        [CountedAtUtc] datetimeoffset NULL,
        [CountAttempts] int NOT NULL,
        [IsPosted] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_CountLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CountLines_CountSessions_SessionId] FOREIGN KEY ([SessionId]) REFERENCES [wms].[CountSessions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE TABLE [wms].[InboundDeliveryLines] (
        [Id] uniqueidentifier NOT NULL,
        [DeliveryId] uniqueidentifier NOT NULL,
        [LineNumber] int NOT NULL,
        [MaterialId] uniqueidentifier NOT NULL,
        [ExpectedQuantity] decimal(18,6) NOT NULL,
        [ReceivedQuantity] decimal(18,6) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_InboundDeliveryLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InboundDeliveryLines_InboundDeliveries_DeliveryId] FOREIGN KEY ([DeliveryId]) REFERENCES [wms].[InboundDeliveries] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE INDEX [IX_CountLines_SessionId] ON [wms].[CountLines] ([SessionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CountSessions_TenantId_SessionNumber] ON [wms].[CountSessions] ([TenantId], [SessionNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE INDEX [IX_InboundDeliveries_Status] ON [wms].[InboundDeliveries] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_InboundDeliveries_TenantId_DeliveryNumber] ON [wms].[InboundDeliveries] ([TenantId], [DeliveryNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE INDEX [IX_InboundDeliveryLines_DeliveryId] ON [wms].[InboundDeliveryLines] ([DeliveryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE INDEX [IX_PickLists_ProductionOrderId] ON [wms].[PickLists] ([ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PickLists_TenantId_PickListNumber] ON [wms].[PickLists] ([TenantId], [PickListNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE INDEX [IX_PutawayRules_MaterialId_Priority] ON [wms].[PutawayRules] ([MaterialId], [Priority]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE INDEX [IX_ReplenishmentRules_MaterialId_TargetLocationId] ON [wms].[ReplenishmentRules] ([MaterialId], [TargetLocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE INDEX [IX_WarehouseTasks_PickListId] ON [wms].[WarehouseTasks] ([PickListId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    CREATE INDEX [IX_WarehouseTasks_Status_Type] ON [wms].[WarehouseTasks] ([Status], [Type]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_WarehouseTasks_TenantId_TaskNumber] ON [wms].[WarehouseTasks] ([TenantId], [TaskNumber]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226124519_WarehouseManagement'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261226124519_WarehouseManagement', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226131420_GatewayIntegratorMode'
)
BEGIN
    ALTER TABLE [machine].[EdgeGateways] ADD [IntegratorMode] nvarchar(50) NOT NULL DEFAULT N'Server';
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226131420_GatewayIntegratorMode'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261226131420_GatewayIntegratorMode', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    IF SCHEMA_ID(N'shop') IS NULL EXEC(N'CREATE SCHEMA [shop];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    CREATE TABLE [shop].[ActivityCodes] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [IsProductive] bit NOT NULL,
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
        CONSTRAINT [PK_ActivityCodes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    CREATE TABLE [shop].[AttendanceRecords] (
        [Id] uniqueidentifier NOT NULL,
        [UserName] nvarchar(256) NOT NULL,
        [PlantId] uniqueidentifier NULL,
        [ActivityCodeId] uniqueidentifier NULL,
        [ProductionOrderNumber] nvarchar(50) NULL,
        [ClockInUtc] datetimeoffset NOT NULL,
        [ClockOutUtc] datetimeoffset NULL,
        [Status] nvarchar(50) NOT NULL,
        [ApprovedBy] nvarchar(256) NULL,
        [CorrectionReason] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AttendanceRecords] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    CREATE TABLE [shop].[LabelPrinters] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Language] nvarchar(50) NOT NULL,
        [Host] nvarchar(200) NULL,
        [Port] int NULL,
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
        CONSTRAINT [PK_LabelPrinters] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    CREATE TABLE [shop].[LabelPrintJobs] (
        [Id] uniqueidentifier NOT NULL,
        [TemplateId] uniqueidentifier NOT NULL,
        [PrinterId] uniqueidentifier NOT NULL,
        [SubjectKey] nvarchar(200) NOT NULL,
        [Content] nvarchar(max) NOT NULL,
        [Copies] int NOT NULL,
        [RequestedBy] nvarchar(256) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [Error] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_LabelPrintJobs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    CREATE TABLE [shop].[LabelTemplates] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Subject] nvarchar(50) NOT NULL,
        [Language] nvarchar(50) NOT NULL,
        [Body] nvarchar(max) NOT NULL,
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
        CONSTRAINT [PK_LabelTemplates] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    CREATE TABLE [shop].[ShopIssues] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [Category] nvarchar(50) NOT NULL,
        [Severity] nvarchar(50) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [ReportedBy] nvarchar(256) NOT NULL,
        [AssignedTo] nvarchar(256) NULL,
        [PlantId] uniqueidentifier NULL,
        [ProductionOrderNumber] nvarchar(50) NULL,
        [EquipmentCode] nvarchar(50) NULL,
        [ReportedAtUtc] datetimeoffset NOT NULL,
        [DueUtc] datetimeoffset NOT NULL,
        [ResolvedAtUtc] datetimeoffset NULL,
        [Resolution] nvarchar(2000) NULL,
        [EscalationLevel] int NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ShopIssues] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    CREATE TABLE [shop].[IssueComments] (
        [Id] uniqueidentifier NOT NULL,
        [IssueId] uniqueidentifier NOT NULL,
        [Author] nvarchar(256) NOT NULL,
        [Text] nvarchar(2000) NOT NULL,
        [AtUtc] datetimeoffset NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_IssueComments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_IssueComments_ShopIssues_IssueId] FOREIGN KEY ([IssueId]) REFERENCES [shop].[ShopIssues] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ActivityCodes_TenantId_Code] ON [shop].[ActivityCodes] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    CREATE INDEX [IX_AttendanceRecords_ClockInUtc] ON [shop].[AttendanceRecords] ([ClockInUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    CREATE INDEX [IX_AttendanceRecords_UserName_Status] ON [shop].[AttendanceRecords] ([UserName], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    CREATE INDEX [IX_IssueComments_IssueId] ON [shop].[IssueComments] ([IssueId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_LabelPrinters_TenantId_Code] ON [shop].[LabelPrinters] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    CREATE INDEX [IX_LabelPrintJobs_CreatedAtUtc] ON [shop].[LabelPrintJobs] ([CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_LabelTemplates_TenantId_Code] ON [shop].[LabelTemplates] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    CREATE INDEX [IX_ShopIssues_Status_Severity] ON [shop].[ShopIssues] ([Status], [Severity]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ShopIssues_TenantId_Number] ON [shop].[ShopIssues] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226133032_ShopSupport'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261226133032_ShopSupport', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226135250_Dispensing'
)
BEGIN
    IF SCHEMA_ID(N'dispensing') IS NULL EXEC(N'CREATE SCHEMA [dispensing];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226135250_Dispensing'
)
BEGIN
    CREATE TABLE [dispensing].[DispensingRecords] (
        [Id] uniqueidentifier NOT NULL,
        [BatchId] uniqueidentifier NOT NULL,
        [BatchNumber] nvarchar(50) NOT NULL,
        [BatchIngredientId] uniqueidentifier NOT NULL,
        [MaterialCode] nvarchar(50) NOT NULL,
        [ScaleId] uniqueidentifier NOT NULL,
        [ScaleCode] nvarchar(50) NOT NULL,
        [LotNumber] nvarchar(50) NOT NULL,
        [TareWeight] decimal(18,4) NOT NULL,
        [GrossWeight] decimal(18,4) NOT NULL,
        [NetQuantity] decimal(18,4) NOT NULL,
        [WeighedBy] nvarchar(256) NOT NULL,
        [WeighedAtUtc] datetimeoffset NOT NULL,
        [VerifiedBy] nvarchar(256) NULL,
        [VerifiedAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_DispensingRecords] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226135250_Dispensing'
)
BEGIN
    CREATE TABLE [dispensing].[WeighingScales] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [UnitCode] nvarchar(20) NOT NULL,
        [Capacity] decimal(18,4) NOT NULL,
        [Resolution] decimal(18,6) NOT NULL,
        [CalibrationIntervalDays] int NOT NULL,
        [LastCalibratedAtUtc] datetimeoffset NULL,
        [LastCalibratedBy] nvarchar(256) NULL,
        [Location] nvarchar(200) NULL,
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
        CONSTRAINT [PK_WeighingScales] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226135250_Dispensing'
)
BEGIN
    CREATE INDEX [IX_DispensingRecords_BatchId] ON [dispensing].[DispensingRecords] ([BatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226135250_Dispensing'
)
BEGIN
    CREATE INDEX [IX_DispensingRecords_BatchIngredientId] ON [dispensing].[DispensingRecords] ([BatchIngredientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226135250_Dispensing'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_WeighingScales_TenantId_Code] ON [dispensing].[WeighingScales] ([TenantId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226135250_Dispensing'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261226135250_Dispensing', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226140425_Containment'
)
BEGIN
    IF SCHEMA_ID(N'ops') IS NULL EXEC(N'CREATE SCHEMA [ops];');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226140425_Containment'
)
BEGIN
    CREATE TABLE [ops].[ContainmentActions] (
        [Id] uniqueidentifier NOT NULL,
        [CaseId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(50) NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [AssignedTo] nvarchar(256) NULL,
        [DueAtUtc] datetimeoffset NULL,
        [CompletedBy] nvarchar(256) NULL,
        [CompletedAtUtc] datetimeoffset NULL,
        [ResultNote] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ContainmentActions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226140425_Containment'
)
BEGIN
    CREATE TABLE [ops].[ContainmentCases] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Reason] nvarchar(1000) NOT NULL,
        [MaterialCode] nvarchar(50) NULL,
        [LotNumber] nvarchar(50) NULL,
        [ProductionOrderNumber] nvarchar(50) NULL,
        [Status] nvarchar(50) NOT NULL,
        [OpenedBy] nvarchar(256) NOT NULL,
        [OpenedAtUtc] datetimeoffset NOT NULL,
        [ClosedBy] nvarchar(256) NULL,
        [ClosedAtUtc] datetimeoffset NULL,
        [ClosingNote] nvarchar(1000) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ContainmentCases] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226140425_Containment'
)
BEGIN
    CREATE INDEX [IX_ContainmentActions_CaseId] ON [ops].[ContainmentActions] ([CaseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226140425_Containment'
)
BEGIN
    CREATE INDEX [IX_ContainmentCases_Status] ON [ops].[ContainmentCases] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226140425_Containment'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ContainmentCases_TenantId_Number] ON [ops].[ContainmentCases] ([TenantId], [Number]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226140425_Containment'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261226140425_Containment', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226144128_ShopFloorCompletion'
)
BEGIN
    ALTER TABLE [dispensing].[WeighingScales] ADD [BaudRate] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226144128_ShopFloorCompletion'
)
BEGIN
    ALTER TABLE [dispensing].[WeighingScales] ADD [ConnectionAddress] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226144128_ShopFloorCompletion'
)
BEGIN
    ALTER TABLE [dispensing].[WeighingScales] ADD [ConnectionPort] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226144128_ShopFloorCompletion'
)
BEGIN
    ALTER TABLE [dispensing].[WeighingScales] ADD [ConnectionType] nvarchar(50) NOT NULL DEFAULT N'Manual';
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226144128_ShopFloorCompletion'
)
BEGIN
    ALTER TABLE [dispensing].[WeighingScales] ADD [Protocol] nvarchar(50) NOT NULL DEFAULT N'Sics';
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226144128_ShopFloorCompletion'
)
BEGIN
    ALTER TABLE [production].[OrderOperations] ADD [DocumentCode] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226144128_ShopFloorCompletion'
)
BEGIN
    ALTER TABLE [routing].[Operations] ADD [DocumentCode] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226144128_ShopFloorCompletion'
)
BEGIN
    CREATE TABLE [production].[OfflineActions] (
        [Id] uniqueidentifier NOT NULL,
        [ClientActionId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [OperationId] uniqueidentifier NOT NULL,
        [Actor] nvarchar(256) NOT NULL,
        [OccurredAtUtc] datetimeoffset NOT NULL,
        [ProcessedAtUtc] datetimeoffset NOT NULL,
        [Applied] bit NOT NULL,
        [Message] nvarchar(1000) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_OfflineActions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226144128_ShopFloorCompletion'
)
BEGIN
    CREATE TABLE [reporting].[ReportSchedules] (
        [Id] uniqueidentifier NOT NULL,
        [ReportDefinitionId] uniqueidentifier NOT NULL,
        [Frequency] nvarchar(50) NOT NULL,
        [HourUtc] int NOT NULL,
        [DayOfWeek] nvarchar(50) NULL,
        [DayOfMonth] int NULL,
        [Recipients] nvarchar(1000) NOT NULL,
        [IsActive] bit NOT NULL,
        [Owner] nvarchar(256) NOT NULL,
        [NextRunAtUtc] datetimeoffset NOT NULL,
        [LastRunAtUtc] datetimeoffset NULL,
        [LastRunSucceeded] bit NULL,
        [LastError] nvarchar(1000) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(256) NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAtUtc] datetimeoffset NULL,
        [DeletedBy] nvarchar(256) NULL,
        [Version] uniqueidentifier NOT NULL,
        [TenantId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ReportSchedules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226144128_ShopFloorCompletion'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OfflineActions_TenantId_ClientActionId] ON [production].[OfflineActions] ([TenantId], [ClientActionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226144128_ShopFloorCompletion'
)
BEGIN
    CREATE INDEX [IX_ReportSchedules_NextRunAtUtc] ON [reporting].[ReportSchedules] ([NextRunAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226144128_ShopFloorCompletion'
)
BEGIN
    CREATE INDEX [IX_ReportSchedules_ReportDefinitionId] ON [reporting].[ReportSchedules] ([ReportDefinitionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [configuration].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226144128_ShopFloorCompletion'
)
BEGIN
    INSERT INTO [configuration].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261226144128_ShopFloorCompletion', N'10.0.16');
END;

COMMIT;
GO

