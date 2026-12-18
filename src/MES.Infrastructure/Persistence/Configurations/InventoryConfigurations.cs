using MES.Domain.Inventory;
using MES.Domain.MasterData;
using MES.Domain.Organization;
using MES.Domain.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- material schema: lots and serial numbers --------------------------------------------------

internal sealed class MaterialLotConfiguration : IEntityTypeConfiguration<MaterialLot>
{
    public void Configure(EntityTypeBuilder<MaterialLot> builder)
    {
        builder.ToTable("Lots", Schemas.Material);
        Cfg.Auditable(builder);
        builder.Property(lot => lot.LotNumber).HasMaxLength(50).IsRequired();
        builder.Property(lot => lot.StatusReason).HasMaxLength(500);
        builder.Property(lot => lot.StatusChangedBy).HasMaxLength(256).IsRequired();
        builder.Property(lot => lot.SupplierLotNumber).HasMaxLength(100);
        builder.Property(lot => lot.ReceiptReference).HasMaxLength(100);
        builder.Property(lot => lot.Notes).HasMaxLength(1000);
        builder.Property(lot => lot.ReceivedQuantity).HasPrecision(18, 6);
        builder
            .HasIndex(lot => new { lot.TenantId, lot.MaterialId, lot.LotNumber })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(lot => new { lot.TenantId, lot.LotNumber });
        builder.HasIndex(lot => lot.ProductionOrderId);
        builder.HasIndex(lot => new { lot.TenantId, lot.Status, lot.ExpiresOn });
        builder
            .HasOne<Material>()
            .WithMany()
            .HasForeignKey(lot => lot.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Supplier>()
            .WithMany()
            .HasForeignKey(lot => lot.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductionOrder>()
            .WithMany()
            .HasForeignKey(lot => lot.ProductionOrderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SerialUnitConfiguration : IEntityTypeConfiguration<SerialUnit>
{
    public void Configure(EntityTypeBuilder<SerialUnit> builder)
    {
        builder.ToTable("SerialNumbers", Schemas.Material);
        Cfg.Auditable(builder);
        builder.Property(serialUnit => serialUnit.SerialNumber).HasMaxLength(50).IsRequired();
        builder.Property(serialUnit => serialUnit.StatusReason).HasMaxLength(500);
        builder
            .HasIndex(serialUnit => new { serialUnit.TenantId, serialUnit.MaterialId, serialUnit.SerialNumber })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(serialUnit => new { serialUnit.TenantId, serialUnit.SerialNumber });
        builder.HasIndex(serialUnit => serialUnit.LotId);
        builder.HasIndex(serialUnit => serialUnit.ProducedByOrderId);
        builder.HasIndex(serialUnit => serialUnit.ConsumedByOrderId);
        builder.HasIndex(serialUnit => serialUnit.StorageLocationId);
        builder
            .HasOne<Material>()
            .WithMany()
            .HasForeignKey(serialUnit => serialUnit.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<MaterialLot>()
            .WithMany()
            .HasForeignKey(serialUnit => serialUnit.LotId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<StorageLocation>()
            .WithMany()
            .HasForeignKey(serialUnit => serialUnit.StorageLocationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductionOrder>()
            .WithMany()
            .HasForeignKey(serialUnit => serialUnit.ProducedByOrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductionOrder>()
            .WithMany()
            .HasForeignKey(serialUnit => serialUnit.ConsumedByOrderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

// ---- warehouse schema: stock balances and the movement ledger -----------------------------------

internal sealed class StockBalanceConfiguration : IEntityTypeConfiguration<StockBalance>
{
    public void Configure(EntityTypeBuilder<StockBalance> builder)
    {
        builder.ToTable("StockBalances", Schemas.Warehouse);
        builder.Property(stockBalance => stockBalance.Quantity).HasPrecision(18, 6);
        // One balance per material, lot and location; "no lot" is a value of its own (NULLS NOT DISTINCT on
        // PostgreSQL; no filter on SQL Server, whose unique indexes treat NULLs as equal).
        builder
            .HasIndex(stockBalance => new
            {
                stockBalance.TenantId,
                stockBalance.MaterialId,
                stockBalance.LotId,
                stockBalance.StorageLocationId
            })
            .IsUnique()
            .HasFilter(null)
            .AreNullsDistinct(false);
        builder.HasIndex(stockBalance => new { stockBalance.TenantId, stockBalance.PlantId, stockBalance.MaterialId });
        builder.HasIndex(stockBalance => stockBalance.StorageLocationId);
        builder.HasIndex(stockBalance => stockBalance.LotId);
        builder
            .HasOne<Material>()
            .WithMany()
            .HasForeignKey(stockBalance => stockBalance.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<MaterialLot>()
            .WithMany()
            .HasForeignKey(stockBalance => stockBalance.LotId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<StorageLocation>()
            .WithMany()
            .HasForeignKey(stockBalance => stockBalance.StorageLocationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Warehouse>()
            .WithMany()
            .HasForeignKey(stockBalance => stockBalance.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(stockBalance => stockBalance.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class InventoryMovementConfiguration : IEntityTypeConfiguration<InventoryMovement>
{
    public void Configure(EntityTypeBuilder<InventoryMovement> builder)
    {
        // Rows leave this table for the historical database (ODS) after the live retention period, so the ledger
        // has no foreign keys that would stop them from being removed.
        builder.ToTable("Movements", Schemas.Warehouse);
        builder.Property(movement => movement.Quantity).HasPrecision(18, 6);
        builder.Property(movement => movement.Reason).HasMaxLength(500);
        builder.Property(movement => movement.Reference).HasMaxLength(100);
        builder.Property(movement => movement.PostedBy).HasMaxLength(256).IsRequired();
        builder.HasIndex(movement => new { movement.TenantId, movement.PostedAtUtc });
        builder.HasIndex(movement => new { movement.MaterialId, movement.PostedAtUtc });
        builder.HasIndex(movement => movement.LotId);
        builder.HasIndex(movement => movement.SerialUnitId);
        builder.HasIndex(movement => movement.ProductionOrderId);
    }
}

// ---- traceability schema: genealogy -------------------------------------------------------------

internal sealed class GenealogyLinkConfiguration : IEntityTypeConfiguration<GenealogyLink>
{
    public void Configure(EntityTypeBuilder<GenealogyLink> builder)
    {
        builder.ToTable("GenealogyLinks", Schemas.Traceability);
        builder.Property(genealogyLink => genealogyLink.Quantity).HasPrecision(18, 6);
        builder
            .HasIndex(genealogyLink => new
            {
                genealogyLink.TenantId,
                genealogyLink.ProductionOrderId,
                genealogyLink.OrderComponentId,
                genealogyLink.LotId,
                genealogyLink.SerialUnitId
            })
            .IsUnique()
            .HasFilter(null)
            .AreNullsDistinct(false);
        builder.HasIndex(genealogyLink => genealogyLink.LotId);
        builder.HasIndex(genealogyLink => genealogyLink.SerialUnitId);
        builder.HasIndex(genealogyLink => new { genealogyLink.TenantId, genealogyLink.MaterialId });
        builder
            .HasOne<ProductionOrder>()
            .WithMany()
            .HasForeignKey(genealogyLink => genealogyLink.ProductionOrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Material>()
            .WithMany()
            .HasForeignKey(genealogyLink => genealogyLink.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<MaterialLot>()
            .WithMany()
            .HasForeignKey(genealogyLink => genealogyLink.LotId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<SerialUnit>()
            .WithMany()
            .HasForeignKey(genealogyLink => genealogyLink.SerialUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
