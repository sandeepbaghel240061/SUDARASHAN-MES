using MES.Domain.Energy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- energy schema (meters, readings, emission factors) -------------------------------------------

internal sealed class EnergyMeterConfiguration : IEntityTypeConfiguration<EnergyMeter>
{
    public void Configure(EntityTypeBuilder<EnergyMeter> builder)
    {
        builder.ToTable("EnergyMeters", Schemas.Energy);
        Cfg.Auditable(builder);
        builder.Property(meter => meter.Code).HasMaxLength(50).IsRequired();
        builder.Property(meter => meter.Name).HasMaxLength(200).IsRequired();
        builder.Property(meter => meter.EnergyType).HasConversion<string>().HasMaxLength(20);
        builder.Property(meter => meter.UomCode).HasMaxLength(20).IsRequired();
        builder.Property(meter => meter.EquipmentCode).HasMaxLength(50);
        builder.Property(meter => meter.ProductionLineCode).HasMaxLength(50);
        builder.Property(meter => meter.LastReadingValue).HasPrecision(18, 4);
        builder.HasIndex("TenantId", nameof(EnergyMeter.Code)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class EnergyReadingConfiguration : IEntityTypeConfiguration<EnergyReading>
{
    public void Configure(EntityTypeBuilder<EnergyReading> builder)
    {
        builder.ToTable("EnergyReadings", Schemas.Energy);
        Cfg.Auditable(builder);
        builder.Property(reading => reading.ReadingValue).HasPrecision(18, 4);
        builder.Property(reading => reading.Consumption).HasPrecision(18, 4);
        builder.Property(reading => reading.ProductionOrderNumber).HasMaxLength(50);
        builder.Property(reading => reading.RecordedBy).HasMaxLength(256);
        builder.HasOne<EnergyMeter>().WithMany().HasForeignKey(reading => reading.MeterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(reading => new { reading.MeterId, reading.ReadingAtUtc });
        builder.HasIndex(reading => reading.ProductionOrderNumber);
    }
}

internal sealed class EmissionFactorConfiguration : IEntityTypeConfiguration<EmissionFactor>
{
    public void Configure(EntityTypeBuilder<EmissionFactor> builder)
    {
        builder.ToTable("EmissionFactors", Schemas.Energy);
        Cfg.Auditable(builder);
        builder.Property(factor => factor.EnergyType).HasConversion<string>().HasMaxLength(20);
        builder.Property(factor => factor.UomCode).HasMaxLength(20).IsRequired();
        builder.Property(factor => factor.KilogramsCo2PerUnit).HasPrecision(18, 6);
        builder.Property(factor => factor.Source).HasMaxLength(200);
        builder.HasIndex(factor => new { factor.EnergyType, factor.UomCode, factor.ValidFromUtc });
    }
}
