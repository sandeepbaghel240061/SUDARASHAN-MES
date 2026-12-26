using MES.Domain.Dispensing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- dispensing schema (scales and weighings) ------------------------------------------------------

internal sealed class WeighingScaleConfiguration : IEntityTypeConfiguration<WeighingScale>
{
    public void Configure(EntityTypeBuilder<WeighingScale> builder)
    {
        builder.ToTable("WeighingScales", Schemas.Dispensing);
        Cfg.Auditable(builder);
        builder.Property(scale => scale.Code).HasMaxLength(50).IsRequired();
        builder.Property(scale => scale.Name).HasMaxLength(200).IsRequired();
        builder.Property(scale => scale.UnitCode).HasMaxLength(20).IsRequired();
        builder.Property(scale => scale.Capacity).HasPrecision(18, 4);
        builder.Property(scale => scale.Resolution).HasPrecision(18, 6);
        builder.Property(scale => scale.LastCalibratedBy).HasMaxLength(256);
        builder.Property(scale => scale.Location).HasMaxLength(200);
        builder.Property(scale => scale.ConnectionAddress).HasMaxLength(200);
        builder.HasIndex("TenantId", nameof(WeighingScale.Code)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class DispensingRecordConfiguration : IEntityTypeConfiguration<DispensingRecord>
{
    public void Configure(EntityTypeBuilder<DispensingRecord> builder)
    {
        builder.ToTable("DispensingRecords", Schemas.Dispensing);
        Cfg.Auditable(builder);
        builder.Property(record => record.BatchNumber).HasMaxLength(50).IsRequired();
        builder.Property(record => record.MaterialCode).HasMaxLength(50).IsRequired();
        builder.Property(record => record.ScaleCode).HasMaxLength(50).IsRequired();
        builder.Property(record => record.LotNumber).HasMaxLength(50).IsRequired();
        builder.Property(record => record.TareWeight).HasPrecision(18, 4);
        builder.Property(record => record.GrossWeight).HasPrecision(18, 4);
        builder.Property(record => record.NetQuantity).HasPrecision(18, 4);
        builder.Property(record => record.WeighedBy).HasMaxLength(256).IsRequired();
        builder.Property(record => record.VerifiedBy).HasMaxLength(256);
        builder.HasIndex(record => record.BatchId);
        builder.HasIndex(record => record.BatchIngredientId);
    }
}
