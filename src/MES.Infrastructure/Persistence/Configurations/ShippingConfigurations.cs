using MES.Domain.Shipping;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- shipping schema (handling units, shipments) --------------------------------------------------

internal sealed class PackUnitConfiguration : IEntityTypeConfiguration<PackUnit>
{
    public void Configure(EntityTypeBuilder<PackUnit> builder)
    {
        builder.ToTable("PackUnits", Schemas.Shipping);
        Cfg.Auditable(builder);
        builder.Property(unit => unit.Number).HasMaxLength(50).IsRequired();
        builder.Property(unit => unit.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(unit => unit.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(unit => unit.Note).HasMaxLength(500);
        builder.Property(unit => unit.MaterialCode).HasMaxLength(50);
        builder.Property(unit => unit.Quantity).HasPrecision(18, 4);
        builder.Ignore(unit => unit.IsOpen);
        builder.HasMany(unit => unit.Serials).WithOne().HasForeignKey(packed => packed.PackUnitId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(unit => unit.Serials).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex("TenantId", nameof(PackUnit.Number)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(unit => unit.ParentId);
        builder.HasIndex(unit => unit.ShipmentId);
    }
}

internal sealed class PackedSerialConfiguration : IEntityTypeConfiguration<PackedSerial>
{
    public void Configure(EntityTypeBuilder<PackedSerial> builder)
    {
        builder.ToTable("PackedSerials", Schemas.Shipping);
        Cfg.Auditable(builder);
        builder.Property(packed => packed.SerialNumber).HasMaxLength(50).IsRequired();
        builder.Property(packed => packed.MaterialCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(packed => packed.SerialUnitId);
        builder.HasIndex(packed => new { packed.PackUnitId, packed.SerialUnitId }).IsUnique();
    }
}

internal sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.ToTable("Shipments", Schemas.Shipping);
        Cfg.Auditable(builder);
        builder.Property(shipment => shipment.Number).HasMaxLength(50).IsRequired();
        builder.Property(shipment => shipment.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(shipment => shipment.CustomerCode).HasMaxLength(50);
        builder.Property(shipment => shipment.Carrier).HasMaxLength(100);
        builder.Property(shipment => shipment.Reference).HasMaxLength(100);
        builder.Property(shipment => shipment.TrackingNumber).HasMaxLength(100);
        builder.Property(shipment => shipment.ShippedBy).HasMaxLength(256);
        builder.Ignore(shipment => shipment.IsPlanned);
        builder.HasIndex("TenantId", nameof(Shipment.Number)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(shipment => shipment.Status);
    }
}
