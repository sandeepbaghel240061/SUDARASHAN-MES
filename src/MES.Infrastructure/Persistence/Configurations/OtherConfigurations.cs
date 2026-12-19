using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Configuration;
using MES.Domain.MasterData;
using MES.Domain.Organization;
using MES.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

internal static class Cfg
{
    public static void Auditable<T>(EntityTypeBuilder<T> builder) where T : AuditableEntity
    {
        builder.Property(entity => entity.CreatedBy).HasMaxLength(256);
        builder.Property(entity => entity.ModifiedBy).HasMaxLength(256);
        builder.Property(entity => entity.DeletedBy).HasMaxLength(256);
    }

    public static void Coded<T>(EntityTypeBuilder<T> builder, string table, string schema) where T : TenantEntity
    {
        builder.ToTable(table, schema);
        Auditable(builder);
        builder.Property<string>("Code").HasMaxLength(50).IsRequired();
        builder.HasIndex("TenantId", "Code").IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

// ---- configuration schema ---------------------------------------------------------------------

internal sealed class ConfigurationParameterConfiguration : IEntityTypeConfiguration<ConfigurationParameter>
{
    public void Configure(EntityTypeBuilder<ConfigurationParameter> builder)
    {
        builder.ToTable("Parameters", Schemas.Configuration);
        Cfg.Auditable(builder);
        builder.Property(configurationParameter => configurationParameter.Key).HasMaxLength(150).IsRequired();
        builder.Property(configurationParameter => configurationParameter.Value).HasMaxLength(4000).IsRequired();
        builder.Property(configurationParameter => configurationParameter.Description).HasMaxLength(500);
        // NULL scope ids (global parameters) must also be unique: NULLS NOT DISTINCT on PostgreSQL,
        // native behaviour on SQL Server.
        builder
            .HasIndex(configurationParameter => new
            {
                configurationParameter.TenantId,
                configurationParameter.Key,
                configurationParameter.Scope,
                configurationParameter.ScopeId
            })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken)
            .AreNullsDistinct(false);
    }
}

internal sealed class ShiftConfiguration : IEntityTypeConfiguration<ShiftDefinition>
{
    public void Configure(EntityTypeBuilder<ShiftDefinition> builder)
    {
        builder.ToTable("Shifts", Schemas.Configuration);
        Cfg.Auditable(builder);
        builder.Property(shiftDefinition => shiftDefinition.Code).HasMaxLength(50);
        builder.Property(shiftDefinition => shiftDefinition.Name).HasMaxLength(100);
        builder.Ignore(shiftDefinition => shiftDefinition.CrossesMidnight);
        builder.Ignore(shiftDefinition => shiftDefinition.Duration);
        builder.Ignore(shiftDefinition => shiftDefinition.NetWorkingTime);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(shiftDefinition => shiftDefinition.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(shiftDefinition => new { shiftDefinition.PlantId, shiftDefinition.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class CalendarConfiguration : IEntityTypeConfiguration<ProductionCalendar>
{
    public void Configure(EntityTypeBuilder<ProductionCalendar> builder)
    {
        builder.ToTable("Calendars", Schemas.Configuration);
        Cfg.Auditable(builder);
        builder.Property(productionCalendar => productionCalendar.Code).HasMaxLength(50);
        builder.Property(productionCalendar => productionCalendar.Name).HasMaxLength(100);
        builder.Property(productionCalendar => productionCalendar.Description).HasMaxLength(500);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(productionCalendar => productionCalendar.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(productionCalendar => productionCalendar.Exceptions)
            .WithOne()
            .HasForeignKey(calendarException => calendarException.CalendarId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(productionCalendar => productionCalendar.Exceptions)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder
            .HasIndex(productionCalendar => new { productionCalendar.PlantId, productionCalendar.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class CalendarExceptionConfiguration : IEntityTypeConfiguration<CalendarException>
{
    public void Configure(EntityTypeBuilder<CalendarException> builder)
    {
        builder.ToTable("CalendarExceptions", Schemas.Configuration);
        builder.Property(calendarException => calendarException.Reason).HasMaxLength(200);
        builder.HasIndex(calendarException => new { calendarException.CalendarId, calendarException.Date }).IsUnique();
    }
}

// ---- master data schema -----------------------------------------------------------------------

internal sealed class UomConfiguration : IEntityTypeConfiguration<UnitOfMeasure>
{
    public void Configure(EntityTypeBuilder<UnitOfMeasure> builder)
    {
        Cfg.Coded(builder, "UnitsOfMeasure", Schemas.MasterData);
        builder.Property(unitOfMeasure => unitOfMeasure.Name).HasMaxLength(100);
    }
}

internal sealed class UomConversionConfiguration : IEntityTypeConfiguration<UomConversion>
{
    public void Configure(EntityTypeBuilder<UomConversion> builder)
    {
        builder.ToTable("UomConversions", Schemas.MasterData);
        Cfg.Auditable(builder);
        builder.Property(uomConversion => uomConversion.Factor).HasPrecision(28, 10);
        builder
            .HasOne<UnitOfMeasure>()
            .WithMany()
            .HasForeignKey(uomConversion => uomConversion.FromUomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<UnitOfMeasure>()
            .WithMany()
            .HasForeignKey(uomConversion => uomConversion.ToUomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(uomConversion => new { uomConversion.FromUomId, uomConversion.ToUomId })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class ProductFamilyConfiguration : IEntityTypeConfiguration<ProductFamily>
{
    public void Configure(EntityTypeBuilder<ProductFamily> builder)
    {
        Cfg.Coded(builder, "ProductFamilies", Schemas.MasterData);
        builder.Property(productFamily => productFamily.Name).HasMaxLength(200);
        builder.Property(productFamily => productFamily.Description).HasMaxLength(1000);
    }
}

internal sealed class MaterialConfiguration : IEntityTypeConfiguration<Material>
{
    public void Configure(EntityTypeBuilder<Material> builder)
    {
        Cfg.Coded(builder, "Materials", Schemas.MasterData);
        builder.Property(material => material.Name).HasMaxLength(200);
        builder.Property(material => material.Description).HasMaxLength(1000);
        builder.Property(material => material.ErpReference).HasMaxLength(50);
        builder
            .HasOne<UnitOfMeasure>()
            .WithMany()
            .HasForeignKey(material => material.BaseUomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductFamily>()
            .WithMany()
            .HasForeignKey(material => material.ProductFamilyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(material => new { material.TenantId, material.Type, material.Status });
    }
}

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        Cfg.Coded(builder, "Products", Schemas.MasterData);
        builder.Property(product => product.Name).HasMaxLength(200);
        builder.Property(product => product.Description).HasMaxLength(1000);
        builder.Ignore(product => product.ReleasedRevision);
        builder
            .HasOne<UnitOfMeasure>()
            .WithMany()
            .HasForeignKey(product => product.BaseUomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductFamily>()
            .WithMany()
            .HasForeignKey(product => product.ProductFamilyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Material>()
            .WithMany()
            .HasForeignKey(product => product.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(product => product.Revisions)
            .WithOne()
            .HasForeignKey(productRevision => productRevision.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasMany(product => product.Variants)
            .WithOne()
            .HasForeignKey(productVariant => productVariant.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(product => product.Revisions).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(product => product.Variants).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ProductRevisionConfiguration : IEntityTypeConfiguration<ProductRevision>
{
    public void Configure(EntityTypeBuilder<ProductRevision> builder)
    {
        builder.ToTable("ProductRevisions", Schemas.MasterData);
        builder.Property(productRevision => productRevision.RevisionCode).HasMaxLength(50);
        builder.Property(productRevision => productRevision.ChangeDescription).HasMaxLength(1000);
        builder.Property(productRevision => productRevision.ReviewComment).HasMaxLength(1000);
        builder.Property(productRevision => productRevision.SubmittedBy).HasMaxLength(256);
        builder.Property(productRevision => productRevision.ApprovedBy).HasMaxLength(256);
        builder.Property(productRevision => productRevision.CreatedBy).HasMaxLength(256);
        builder.Property(productRevision => productRevision.ModifiedBy).HasMaxLength(256);
        builder.HasIndex(productRevision => new { productRevision.ProductId, productRevision.RevisionCode }).IsUnique();
    }
}

internal sealed class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.ToTable("ProductVariants", Schemas.MasterData);
        builder.Property(productVariant => productVariant.Code).HasMaxLength(50);
        builder.Property(productVariant => productVariant.Name).HasMaxLength(200);
        builder.Property(productVariant => productVariant.Description).HasMaxLength(1000);
        builder.Property(productVariant => productVariant.Attributes).HasMaxLength(1000);
        builder.HasIndex(productVariant => new { productVariant.ProductId, productVariant.Code }).IsUnique();
    }
}

internal sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder) => PartnerColumns(builder, "Suppliers");

    internal static void PartnerColumns<T>(EntityTypeBuilder<T> builder, string table) where T : BusinessPartner
    {
        Cfg.Coded(builder, table, Schemas.MasterData);
        builder.Property(entity => entity.Name).HasMaxLength(200);
        builder.Property(entity => entity.ContactName).HasMaxLength(150);
        builder.Property(entity => entity.Email).HasMaxLength(256);
        builder.Property(entity => entity.Phone).HasMaxLength(50);
        builder.Property(entity => entity.CountryCode).HasMaxLength(2);
        builder.Property(entity => entity.ErpReference).HasMaxLength(50);
    }
}

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        SupplierConfiguration.PartnerColumns(builder, "Customers");
    }
}

internal sealed class OperatorConfiguration : IEntityTypeConfiguration<Operator>
{
    public void Configure(EntityTypeBuilder<Operator> builder)
    {
        builder.ToTable("Operators", Schemas.MasterData);
        Cfg.Auditable(builder);
        builder.Property(@operator => @operator.EmployeeNumber).HasMaxLength(50);
        builder.Property(@operator => @operator.FirstName).HasMaxLength(100);
        builder.Property(@operator => @operator.LastName).HasMaxLength(100);
        builder.Property(@operator => @operator.BadgeId).HasMaxLength(50);
        builder.Ignore(@operator => @operator.FullName);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(@operator => @operator.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(@operator => new { @operator.TenantId, @operator.EmployeeNumber })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(@operator => new { @operator.TenantId, @operator.BadgeId });
    }
}

internal sealed class ToolConfiguration : IEntityTypeConfiguration<Tool>
{
    public void Configure(EntityTypeBuilder<Tool> builder)
    {
        Cfg.Coded(builder, "Tools", Schemas.MasterData);
        builder.Property(tool => tool.Name).HasMaxLength(200);
        builder.Property(tool => tool.ToolType).HasMaxLength(100);
        builder.Property(tool => tool.SerialNumber).HasMaxLength(100);
        builder.Property(tool => tool.LifeUnit).HasMaxLength(30);
        builder.Property(tool => tool.LifeWarningPercent).HasDefaultValue(90);
        builder.Property(tool => tool.TorqueMinimumNewtonMetres).HasPrecision(18, 4);
        builder.Property(tool => tool.TorqueMaximumNewtonMetres).HasPrecision(18, 4);
        builder
            .HasOne<Machine>()
            .WithMany()
            .HasForeignKey(tool => tool.AssignedMachineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<WorkCenter>()
            .WithMany()
            .HasForeignKey(tool => tool.AssignedWorkCenterId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(tool => new { tool.TenantId, tool.AssignedMachineId });
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(tool => tool.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class OperationConfiguration : IEntityTypeConfiguration<OperationDefinition>
{
    public void Configure(EntityTypeBuilder<OperationDefinition> builder)
    {
        Cfg.Coded(builder, "Operations", Schemas.MasterData);
        builder.Property(operationDefinition => operationDefinition.Name).HasMaxLength(200);
        builder.Property(operationDefinition => operationDefinition.Description).HasMaxLength(1000);
        builder.Property(operationDefinition => operationDefinition.SetupTimeSeconds).HasPrecision(12, 3);
        builder.Property(operationDefinition => operationDefinition.CycleTimeSeconds).HasPrecision(12, 3);
        builder
            .HasOne<WorkCenter>()
            .WithMany()
            .HasForeignKey(operationDefinition => operationDefinition.DefaultWorkCenterId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

// ---- security and audit schemas ---------------------------------------------------------------

internal sealed class LoginAttemptConfiguration : IEntityTypeConfiguration<LoginAttempt>
{
    public void Configure(EntityTypeBuilder<LoginAttempt> builder)
    {
        builder.ToTable("LoginAttempts", Schemas.Security);
        builder.Property(loginAttempt => loginAttempt.UserName).HasMaxLength(256);
        builder.Property(loginAttempt => loginAttempt.IpAddress).HasMaxLength(64);
        builder.Property(loginAttempt => loginAttempt.UserAgent).HasMaxLength(512);
        builder.HasIndex(loginAttempt => new { loginAttempt.TenantId, loginAttempt.OccurredAtUtc });
        builder.HasIndex(loginAttempt => loginAttempt.UserId);
    }
}

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("UserSessions", Schemas.Security);
        builder.Property(userSession => userSession.IpAddress).HasMaxLength(64);
        builder.Property(userSession => userSession.UserAgent).HasMaxLength(512);
        builder.Property(userSession => userSession.RevokedBy).HasMaxLength(256);
        builder.Property(userSession => userSession.RevocationReason).HasMaxLength(200);
        builder.Property(userSession => userSession.RefreshTokenHash).HasMaxLength(128);
        builder.HasIndex(userSession => userSession.UserId);
        builder.HasIndex(userSession => userSession.RefreshTokenHash);
        builder.HasIndex(userSession => new { userSession.TenantId, userSession.ExpiresAtUtc });
    }
}

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("AuditEntries", Schemas.Audit);
        builder.Property(auditEntry => auditEntry.UserId).HasMaxLength(64);
        builder.Property(auditEntry => auditEntry.UserName).HasMaxLength(256);
        builder.Property(auditEntry => auditEntry.EntityType).HasMaxLength(100);
        builder.Property(auditEntry => auditEntry.EntityId).HasMaxLength(200);
        builder.Property(auditEntry => auditEntry.Reason).HasMaxLength(1000);
        builder.Property(auditEntry => auditEntry.CorrelationId).HasMaxLength(100);
        builder.HasIndex(auditEntry => new { auditEntry.TenantId, auditEntry.OccurredAtUtc });
        builder.HasIndex(auditEntry => new { auditEntry.EntityType, auditEntry.EntityId });
    }
}
