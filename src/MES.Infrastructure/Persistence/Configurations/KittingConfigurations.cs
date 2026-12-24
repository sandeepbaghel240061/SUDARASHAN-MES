using MES.Domain.Kitting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- kitting schema (kits staged for production orders) -------------------------------------------

internal sealed class KitConfiguration : IEntityTypeConfiguration<Kit>
{
    public void Configure(EntityTypeBuilder<Kit> builder)
    {
        builder.ToTable("Kits", Schemas.Kitting);
        Cfg.Auditable(builder);
        builder.Property(kit => kit.Number).HasMaxLength(50).IsRequired();
        builder.Property(kit => kit.ProductionOrderNumber).HasMaxLength(50).IsRequired();
        builder.Property(kit => kit.StagingArea).HasMaxLength(100);
        builder.Property(kit => kit.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(kit => kit.CancelReason).HasMaxLength(500);
        builder.HasMany(kit => kit.Lines).WithOne().HasForeignKey(line => line.KitId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(kit => kit.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(kit => kit.IsComplete);
        builder.Ignore(kit => kit.IsOpen);
        builder.HasIndex("TenantId", nameof(Kit.Number)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(kit => kit.ProductionOrderId);
        builder.HasIndex(kit => kit.Status);
    }
}

internal sealed class KitLineConfiguration : IEntityTypeConfiguration<KitLine>
{
    public void Configure(EntityTypeBuilder<KitLine> builder)
    {
        builder.ToTable("KitLines", Schemas.Kitting);
        Cfg.Auditable(builder);
        builder.Property(line => line.MaterialCode).HasMaxLength(50).IsRequired();
        builder.Property(line => line.MaterialName).HasMaxLength(200).IsRequired();
        builder.Property(line => line.UomCode).HasMaxLength(20).IsRequired();
        builder.Property(line => line.RequiredQuantity).HasPrecision(18, 4);
        builder.Property(line => line.PickedQuantity).HasPrecision(18, 4);
        builder.Property(line => line.ShortQuantityAtCreation).HasPrecision(18, 4);
        builder.Property(line => line.LotNumber).HasMaxLength(100);
        builder.Ignore(line => line.RemainingQuantity);
        builder.HasIndex(line => new { line.KitId, line.ComponentId }).IsUnique();
    }
}
