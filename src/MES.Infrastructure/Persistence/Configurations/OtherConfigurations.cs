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
    public static void Auditable<T>(EntityTypeBuilder<T> b) where T : AuditableEntity
    {
        b.Property(x => x.CreatedBy).HasMaxLength(256);
        b.Property(x => x.ModifiedBy).HasMaxLength(256);
        b.Property(x => x.DeletedBy).HasMaxLength(256);
    }

    public static void Coded<T>(EntityTypeBuilder<T> b, string table, string schema) where T : TenantEntity
    {
        b.ToTable(table, schema);
        Auditable(b);
        b.Property<string>("Code").HasMaxLength(50).IsRequired();
        b.HasIndex("TenantId", "Code").IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

// ---- configuration schema ---------------------------------------------------------------------

internal sealed class ConfigurationParameterConfiguration : IEntityTypeConfiguration<ConfigurationParameter>
{
    public void Configure(EntityTypeBuilder<ConfigurationParameter> b)
    {
        b.ToTable("Parameters", Schemas.Configuration);
        Cfg.Auditable(b);
        b.Property(x => x.Key).HasMaxLength(150).IsRequired();
        b.Property(x => x.Value).HasMaxLength(4000).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        // NULL scope ids (global parameters) must also be unique: NULLS NOT DISTINCT on PostgreSQL,
        // native behaviour on SQL Server.
        b.HasIndex(x => new { x.TenantId, x.Key, x.Scope, x.ScopeId }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken)
            .AreNullsDistinct(false);
    }
}

internal sealed class ShiftConfiguration : IEntityTypeConfiguration<ShiftDefinition>
{
    public void Configure(EntityTypeBuilder<ShiftDefinition> b)
    {
        b.ToTable("Shifts", Schemas.Configuration);
        Cfg.Auditable(b);
        b.Property(x => x.Code).HasMaxLength(50);
        b.Property(x => x.Name).HasMaxLength(100);
        b.Ignore(x => x.CrossesMidnight);
        b.Ignore(x => x.Duration);
        b.Ignore(x => x.NetWorkingTime);
        b.HasOne<Plant>().WithMany().HasForeignKey(x => x.PlantId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.PlantId, x.Code }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class CalendarConfiguration : IEntityTypeConfiguration<ProductionCalendar>
{
    public void Configure(EntityTypeBuilder<ProductionCalendar> b)
    {
        b.ToTable("Calendars", Schemas.Configuration);
        Cfg.Auditable(b);
        b.Property(x => x.Code).HasMaxLength(50);
        b.Property(x => x.Name).HasMaxLength(100);
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasOne<Plant>().WithMany().HasForeignKey(x => x.PlantId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Exceptions).WithOne().HasForeignKey(x => x.CalendarId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Exceptions).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.PlantId, x.Code }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class CalendarExceptionConfiguration : IEntityTypeConfiguration<CalendarException>
{
    public void Configure(EntityTypeBuilder<CalendarException> b)
    {
        b.ToTable("CalendarExceptions", Schemas.Configuration);
        b.Property(x => x.Reason).HasMaxLength(200);
        b.HasIndex(x => new { x.CalendarId, x.Date }).IsUnique();
    }
}

// ---- master data schema -----------------------------------------------------------------------

internal sealed class UomConfiguration : IEntityTypeConfiguration<UnitOfMeasure>
{
    public void Configure(EntityTypeBuilder<UnitOfMeasure> b)
    {
        Cfg.Coded(b, "UnitsOfMeasure", Schemas.MasterData);
        b.Property(x => x.Name).HasMaxLength(100);
    }
}

internal sealed class UomConversionConfiguration : IEntityTypeConfiguration<UomConversion>
{
    public void Configure(EntityTypeBuilder<UomConversion> b)
    {
        b.ToTable("UomConversions", Schemas.MasterData);
        Cfg.Auditable(b);
        b.Property(x => x.Factor).HasPrecision(28, 10);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.FromUomId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.ToUomId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.FromUomId, x.ToUomId }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class ProductFamilyConfiguration : IEntityTypeConfiguration<ProductFamily>
{
    public void Configure(EntityTypeBuilder<ProductFamily> b)
    {
        Cfg.Coded(b, "ProductFamilies", Schemas.MasterData);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(1000);
    }
}

internal sealed class MaterialConfiguration : IEntityTypeConfiguration<Material>
{
    public void Configure(EntityTypeBuilder<Material> b)
    {
        Cfg.Coded(b, "Materials", Schemas.MasterData);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.ErpReference).HasMaxLength(50);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.BaseUomId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductFamily>().WithMany().HasForeignKey(x => x.ProductFamilyId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.TenantId, x.Type, x.Status });
    }
}

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        Cfg.Coded(b, "Products", Schemas.MasterData);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Ignore(x => x.ReleasedRevision);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.BaseUomId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductFamily>().WithMany().HasForeignKey(x => x.ProductFamilyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Revisions).WithOne().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Variants).WithOne().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Revisions).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.Variants).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ProductRevisionConfiguration : IEntityTypeConfiguration<ProductRevision>
{
    public void Configure(EntityTypeBuilder<ProductRevision> b)
    {
        b.ToTable("ProductRevisions", Schemas.MasterData);
        b.Property(x => x.RevisionCode).HasMaxLength(50);
        b.Property(x => x.ChangeDescription).HasMaxLength(1000);
        b.Property(x => x.ReviewComment).HasMaxLength(1000);
        b.Property(x => x.SubmittedBy).HasMaxLength(256);
        b.Property(x => x.ApprovedBy).HasMaxLength(256);
        b.Property(x => x.CreatedBy).HasMaxLength(256);
        b.Property(x => x.ModifiedBy).HasMaxLength(256);
        b.HasIndex(x => new { x.ProductId, x.RevisionCode }).IsUnique();
    }
}

internal sealed class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> b)
    {
        b.ToTable("ProductVariants", Schemas.MasterData);
        b.Property(x => x.Code).HasMaxLength(50);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.Attributes).HasMaxLength(1000);
        b.HasIndex(x => new { x.ProductId, x.Code }).IsUnique();
    }
}

internal sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> b) => PartnerColumns(b, "Suppliers");

    internal static void PartnerColumns<T>(EntityTypeBuilder<T> b, string table) where T : BusinessPartner
    {
        Cfg.Coded(b, table, Schemas.MasterData);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.ContactName).HasMaxLength(150);
        b.Property(x => x.Email).HasMaxLength(256);
        b.Property(x => x.Phone).HasMaxLength(50);
        b.Property(x => x.CountryCode).HasMaxLength(2);
        b.Property(x => x.ErpReference).HasMaxLength(50);
    }
}

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b) => SupplierConfiguration.PartnerColumns(b, "Customers");
}

internal sealed class OperatorConfiguration : IEntityTypeConfiguration<Operator>
{
    public void Configure(EntityTypeBuilder<Operator> b)
    {
        b.ToTable("Operators", Schemas.MasterData);
        Cfg.Auditable(b);
        b.Property(x => x.EmployeeNumber).HasMaxLength(50);
        b.Property(x => x.FirstName).HasMaxLength(100);
        b.Property(x => x.LastName).HasMaxLength(100);
        b.Property(x => x.BadgeId).HasMaxLength(50);
        b.Ignore(x => x.FullName);
        b.HasOne<Plant>().WithMany().HasForeignKey(x => x.PlantId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.TenantId, x.EmployeeNumber }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        b.HasIndex(x => new { x.TenantId, x.BadgeId });
    }
}

internal sealed class ToolConfiguration : IEntityTypeConfiguration<Tool>
{
    public void Configure(EntityTypeBuilder<Tool> b)
    {
        Cfg.Coded(b, "Tools", Schemas.MasterData);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.ToolType).HasMaxLength(100);
        b.Property(x => x.SerialNumber).HasMaxLength(100);
        b.HasOne<Plant>().WithMany().HasForeignKey(x => x.PlantId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class OperationConfiguration : IEntityTypeConfiguration<OperationDefinition>
{
    public void Configure(EntityTypeBuilder<OperationDefinition> b)
    {
        Cfg.Coded(b, "Operations", Schemas.MasterData);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.SetupTimeSeconds).HasPrecision(12, 3);
        b.Property(x => x.CycleTimeSeconds).HasPrecision(12, 3);
        b.HasOne<WorkCenter>().WithMany().HasForeignKey(x => x.DefaultWorkCenterId).OnDelete(DeleteBehavior.Restrict);
    }
}

// ---- security and audit schemas ---------------------------------------------------------------

internal sealed class LoginAttemptConfiguration : IEntityTypeConfiguration<LoginAttempt>
{
    public void Configure(EntityTypeBuilder<LoginAttempt> b)
    {
        b.ToTable("LoginAttempts", Schemas.Security);
        b.Property(x => x.UserName).HasMaxLength(256);
        b.Property(x => x.IpAddress).HasMaxLength(64);
        b.Property(x => x.UserAgent).HasMaxLength(512);
        b.HasIndex(x => new { x.TenantId, x.OccurredAtUtc });
        b.HasIndex(x => x.UserId);
    }
}

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> b)
    {
        b.ToTable("UserSessions", Schemas.Security);
        b.Property(x => x.IpAddress).HasMaxLength(64);
        b.Property(x => x.UserAgent).HasMaxLength(512);
        b.Property(x => x.RevokedBy).HasMaxLength(256);
        b.Property(x => x.RevocationReason).HasMaxLength(200);
        b.Property(x => x.RefreshTokenHash).HasMaxLength(128);
        b.HasIndex(x => x.UserId);
        b.HasIndex(x => x.RefreshTokenHash);
        b.HasIndex(x => new { x.TenantId, x.ExpiresAtUtc });
    }
}

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> b)
    {
        b.ToTable("AuditEntries", Schemas.Audit);
        b.Property(x => x.UserId).HasMaxLength(64);
        b.Property(x => x.UserName).HasMaxLength(256);
        b.Property(x => x.EntityType).HasMaxLength(100);
        b.Property(x => x.EntityId).HasMaxLength(200);
        b.Property(x => x.Reason).HasMaxLength(1000);
        b.Property(x => x.CorrelationId).HasMaxLength(100);
        b.HasIndex(x => new { x.TenantId, x.OccurredAtUtc });
        b.HasIndex(x => new { x.EntityType, x.EntityId });
    }
}
