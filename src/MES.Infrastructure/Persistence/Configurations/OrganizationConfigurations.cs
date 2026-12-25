using MES.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

internal static class OrgConfig
{
    /// <summary>Columns shared by every organization unit.</summary>
    public static void Common<T>(EntityTypeBuilder<T> builder, string table) where T : OrganizationUnit
    {
        builder.ToTable(table, Schemas.Organization);
        builder.HasKey(entity => entity.Id);
        builder.Property(entity => entity.Code).HasMaxLength(50).IsRequired();
        builder.Property(entity => entity.Name).HasMaxLength(200).IsRequired();
        builder.Property(entity => entity.Description).HasMaxLength(1000);
        builder.Property(entity => entity.CreatedBy).HasMaxLength(256);
        builder.Property(entity => entity.ModifiedBy).HasMaxLength(256);
        builder.Property(entity => entity.DeletedBy).HasMaxLength(256);
        builder.Ignore(entity => entity.Level);
        builder.Ignore(entity => entity.ParentId);
        builder.HasIndex(entity => entity.TenantId);
    }
}

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("Tenants", Schemas.Organization);
        builder.Property(tenant => tenant.Code).HasMaxLength(50);
        builder.Property(tenant => tenant.Name).HasMaxLength(200);
        builder.Property(tenant => tenant.CreatedBy).HasMaxLength(256);
        builder.Property(tenant => tenant.ModifiedBy).HasMaxLength(256);
        builder.Property(tenant => tenant.DeletedBy).HasMaxLength(256);
        builder.HasIndex(tenant => tenant.Code).IsUnique();
    }
}

internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        OrgConfig.Common(builder, "Companies");
        builder.Property(company => company.LegalName).HasMaxLength(200);
        builder.Property(company => company.CountryCode).HasMaxLength(2);
        builder.Property(company => company.CurrencyCode).HasMaxLength(3);
        builder.Property(company => company.TimeZoneId).HasMaxLength(64);
        builder.Property(company => company.DefaultCulture).HasMaxLength(10);
        builder
            .HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(company => company.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(company => new { company.TenantId, company.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class BusinessUnitConfiguration : IEntityTypeConfiguration<BusinessUnit>
{
    public void Configure(EntityTypeBuilder<BusinessUnit> builder)
    {
        OrgConfig.Common(builder, "BusinessUnits");
        builder
            .HasOne<Company>()
            .WithMany()
            .HasForeignKey(businessUnit => businessUnit.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(businessUnit => new { businessUnit.CompanyId, businessUnit.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class PlantConfiguration : IEntityTypeConfiguration<Plant>
{
    public void Configure(EntityTypeBuilder<Plant> builder)
    {
        OrgConfig.Common(builder, "Plants");
        builder.Property(plant => plant.TimeZoneId).HasMaxLength(64);
        builder.Property(plant => plant.CurrencyCode).HasMaxLength(3);
        builder.Property(plant => plant.Address).HasMaxLength(300);
        builder.Property(plant => plant.City).HasMaxLength(100);
        builder.Property(plant => plant.CountryCode).HasMaxLength(2);
        builder
            .HasOne<Company>()
            .WithMany()
            .HasForeignKey(plant => plant.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<BusinessUnit>()
            .WithMany()
            .HasForeignKey(plant => plant.BusinessUnitId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(plant => new { plant.CompanyId, plant.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class FactoryConfiguration : IEntityTypeConfiguration<Factory>
{
    public void Configure(EntityTypeBuilder<Factory> builder)
    {
        OrgConfig.Common(builder, "Factories");
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(factory => factory.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(factory => new { factory.PlantId, factory.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        OrgConfig.Common(builder, "Departments");
        builder.Property(department => department.CostCenter).HasMaxLength(50);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(department => department.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(department => new { department.PlantId, department.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class ProductionAreaConfiguration : IEntityTypeConfiguration<ProductionArea>
{
    public void Configure(EntityTypeBuilder<ProductionArea> builder)
    {
        OrgConfig.Common(builder, "ProductionAreas");
        builder
            .HasOne<Factory>()
            .WithMany()
            .HasForeignKey(productionArea => productionArea.FactoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(productionArea => new { productionArea.FactoryId, productionArea.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class ProductionLineConfiguration : IEntityTypeConfiguration<ProductionLine>
{
    public void Configure(EntityTypeBuilder<ProductionLine> builder)
    {
        OrgConfig.Common(builder, "ProductionLines");
        builder.Property(productionLine => productionLine.TaktTimeSeconds).HasPrecision(12, 3);
        builder
            .HasOne<ProductionArea>()
            .WithMany()
            .HasForeignKey(productionLine => productionLine.ProductionAreaId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(productionLine => new { productionLine.ProductionAreaId, productionLine.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class WorkCenterConfiguration : IEntityTypeConfiguration<WorkCenter>
{
    public void Configure(EntityTypeBuilder<WorkCenter> builder)
    {
        OrgConfig.Common(builder, "WorkCenters");
        builder.Property(workCenter => workCenter.CostCenter).HasMaxLength(50);
        builder.Property(workCenter => workCenter.CapacityPerHour).HasPrecision(12, 3);
        builder
            .HasOne<ProductionLine>()
            .WithMany()
            .HasForeignKey(workCenter => workCenter.ProductionLineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(workCenter => new { workCenter.ProductionLineId, workCenter.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class WorkstationConfiguration : IEntityTypeConfiguration<Workstation>
{
    public void Configure(EntityTypeBuilder<Workstation> builder)
    {
        OrgConfig.Common(builder, "Workstations");
        builder
            .HasOne<WorkCenter>()
            .WithMany()
            .HasForeignKey(workstation => workstation.WorkCenterId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(workstation => new { workstation.WorkCenterId, workstation.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class MachineConfiguration : IEntityTypeConfiguration<Machine>
{
    public void Configure(EntityTypeBuilder<Machine> builder)
    {
        OrgConfig.Common(builder, "Machines");
        builder.Property(machine => machine.MachineType).HasMaxLength(100);
        builder.Property(machine => machine.Manufacturer).HasMaxLength(100);
        builder.Property(machine => machine.Model).HasMaxLength(100);
        builder.Property(machine => machine.SerialNumber).HasMaxLength(100);
        builder
            .HasOne<WorkCenter>()
            .WithMany()
            .HasForeignKey(machine => machine.WorkCenterId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Workstation>()
            .WithMany()
            .HasForeignKey(machine => machine.WorkstationId)
            .OnDelete(DeleteBehavior.Restrict);
        // Machine codes are referenced by integrations, so they are unique across the tenant.
        builder
            .HasIndex(machine => new { machine.TenantId, machine.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        OrgConfig.Common(builder, "Warehouses");
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(warehouse => warehouse.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(warehouse => new { warehouse.PlantId, warehouse.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class StorageLocationConfiguration : IEntityTypeConfiguration<StorageLocation>
{
    public void Configure(EntityTypeBuilder<StorageLocation> builder)
    {
        OrgConfig.Common(builder, "StorageLocations");
        builder
            .HasOne<Warehouse>()
            .WithMany()
            .HasForeignKey(storageLocation => storageLocation.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<StorageLocation>()
            .WithMany()
            .HasForeignKey(storageLocation => storageLocation.ParentLocationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(storageLocation => new { storageLocation.WarehouseId, storageLocation.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class OrganizationAccessGrantConfiguration : IEntityTypeConfiguration<OrganizationAccessGrant>
{
    public void Configure(EntityTypeBuilder<OrganizationAccessGrant> builder)
    {
        builder.ToTable("OrganizationAccessGrants", Schemas.Security);
        builder.HasKey(grant => grant.Id);
        builder.HasIndex(grant => new { grant.TenantId, grant.SubjectKind, grant.SubjectId });
        builder.HasIndex(grant => new { grant.SubjectKind, grant.SubjectId, grant.UnitId }).IsUnique();
    }
}

internal sealed class UserWorkingContextConfiguration : IEntityTypeConfiguration<UserWorkingContext>
{
    public void Configure(EntityTypeBuilder<UserWorkingContext> builder)
    {
        builder.ToTable("UserWorkingContexts", Schemas.Security);
        builder.HasKey(context => context.Id);
        builder.HasIndex(context => new { context.TenantId, context.UserId }).IsUnique();
    }
}
