using MES.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

internal static class OrgConfig
{
    /// <summary>Columns shared by every organization unit.</summary>
    public static void Common<T>(EntityTypeBuilder<T> b, string table) where T : OrganizationUnit
    {
        b.ToTable(table, Schemas.Organization);
        b.HasKey(x => x.Id);
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.CreatedBy).HasMaxLength(256);
        b.Property(x => x.ModifiedBy).HasMaxLength(256);
        b.Property(x => x.DeletedBy).HasMaxLength(256);
        b.Ignore(x => x.Level);
        b.Ignore(x => x.ParentId);
        b.HasIndex(x => x.TenantId);
    }
}

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> b)
    {
        b.ToTable("Tenants", Schemas.Organization);
        b.Property(x => x.Code).HasMaxLength(50);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.CreatedBy).HasMaxLength(256);
        b.Property(x => x.ModifiedBy).HasMaxLength(256);
        b.Property(x => x.DeletedBy).HasMaxLength(256);
        b.HasIndex(x => x.Code).IsUnique();
    }
}

internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> b)
    {
        OrgConfig.Common(b, "Companies");
        b.Property(x => x.LegalName).HasMaxLength(200);
        b.Property(x => x.CountryCode).HasMaxLength(2);
        b.Property(x => x.CurrencyCode).HasMaxLength(3);
        b.Property(x => x.TimeZoneId).HasMaxLength(64);
        b.Property(x => x.DefaultCulture).HasMaxLength(10);
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class BusinessUnitConfiguration : IEntityTypeConfiguration<BusinessUnit>
{
    public void Configure(EntityTypeBuilder<BusinessUnit> b)
    {
        OrgConfig.Common(b, "BusinessUnits");
        b.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class PlantConfiguration : IEntityTypeConfiguration<Plant>
{
    public void Configure(EntityTypeBuilder<Plant> b)
    {
        OrgConfig.Common(b, "Plants");
        b.Property(x => x.TimeZoneId).HasMaxLength(64);
        b.Property(x => x.CurrencyCode).HasMaxLength(3);
        b.Property(x => x.Address).HasMaxLength(300);
        b.Property(x => x.City).HasMaxLength(100);
        b.Property(x => x.CountryCode).HasMaxLength(2);
        b.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<BusinessUnit>().WithMany().HasForeignKey(x => x.BusinessUnitId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class FactoryConfiguration : IEntityTypeConfiguration<Factory>
{
    public void Configure(EntityTypeBuilder<Factory> b)
    {
        OrgConfig.Common(b, "Factories");
        b.HasOne<Plant>().WithMany().HasForeignKey(x => x.PlantId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.PlantId, x.Code }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> b)
    {
        OrgConfig.Common(b, "Departments");
        b.Property(x => x.CostCenter).HasMaxLength(50);
        b.HasOne<Plant>().WithMany().HasForeignKey(x => x.PlantId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.PlantId, x.Code }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class ProductionAreaConfiguration : IEntityTypeConfiguration<ProductionArea>
{
    public void Configure(EntityTypeBuilder<ProductionArea> b)
    {
        OrgConfig.Common(b, "ProductionAreas");
        b.HasOne<Factory>().WithMany().HasForeignKey(x => x.FactoryId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.FactoryId, x.Code }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class ProductionLineConfiguration : IEntityTypeConfiguration<ProductionLine>
{
    public void Configure(EntityTypeBuilder<ProductionLine> b)
    {
        OrgConfig.Common(b, "ProductionLines");
        b.Property(x => x.TaktTimeSeconds).HasPrecision(12, 3);
        b.HasOne<ProductionArea>().WithMany().HasForeignKey(x => x.ProductionAreaId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ProductionAreaId, x.Code }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class WorkCenterConfiguration : IEntityTypeConfiguration<WorkCenter>
{
    public void Configure(EntityTypeBuilder<WorkCenter> b)
    {
        OrgConfig.Common(b, "WorkCenters");
        b.Property(x => x.CostCenter).HasMaxLength(50);
        b.Property(x => x.CapacityPerHour).HasPrecision(12, 3);
        b.HasOne<ProductionLine>().WithMany().HasForeignKey(x => x.ProductionLineId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ProductionLineId, x.Code }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class WorkstationConfiguration : IEntityTypeConfiguration<Workstation>
{
    public void Configure(EntityTypeBuilder<Workstation> b)
    {
        OrgConfig.Common(b, "Workstations");
        b.HasOne<WorkCenter>().WithMany().HasForeignKey(x => x.WorkCenterId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.WorkCenterId, x.Code }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class MachineConfiguration : IEntityTypeConfiguration<Machine>
{
    public void Configure(EntityTypeBuilder<Machine> b)
    {
        OrgConfig.Common(b, "Machines");
        b.Property(x => x.MachineType).HasMaxLength(100);
        b.Property(x => x.Manufacturer).HasMaxLength(100);
        b.Property(x => x.Model).HasMaxLength(100);
        b.Property(x => x.SerialNumber).HasMaxLength(100);
        b.HasOne<WorkCenter>().WithMany().HasForeignKey(x => x.WorkCenterId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Workstation>().WithMany().HasForeignKey(x => x.WorkstationId).OnDelete(DeleteBehavior.Restrict);
        // Machine codes are referenced by integrations, so they are unique across the tenant.
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> b)
    {
        OrgConfig.Common(b, "Warehouses");
        b.HasOne<Plant>().WithMany().HasForeignKey(x => x.PlantId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.PlantId, x.Code }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class StorageLocationConfiguration : IEntityTypeConfiguration<StorageLocation>
{
    public void Configure(EntityTypeBuilder<StorageLocation> b)
    {
        OrgConfig.Common(b, "StorageLocations");
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<StorageLocation>().WithMany().HasForeignKey(x => x.ParentLocationId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.WarehouseId, x.Code }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}
