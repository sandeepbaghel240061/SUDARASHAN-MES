using MES.Domain.ReasonCodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- reasoncodes schema (shared reason catalog and the events recorded with it) ---------------------

internal sealed class ReasonCodeConfiguration : IEntityTypeConfiguration<ReasonCode>
{
    public void Configure(EntityTypeBuilder<ReasonCode> builder)
    {
        Cfg.Coded(builder, "ReasonCodes", Schemas.ReasonCodes);
        builder.Property(reasonCode => reasonCode.Name).HasMaxLength(200).IsRequired();
        builder.Property(reasonCode => reasonCode.Description).HasMaxLength(1000);
        builder.Property(reasonCode => reasonCode.Category).HasConversion<string>().HasMaxLength(30);
        builder.Property(reasonCode => reasonCode.ContextList).HasMaxLength(400).IsRequired();
        builder.Property(reasonCode => reasonCode.Severity).HasConversion<string>().HasMaxLength(20);
        builder.Property(reasonCode => reasonCode.QualityAction).HasConversion<string>().HasMaxLength(40);
        builder.Property(reasonCode => reasonCode.QualityMinimumQuantity).HasPrecision(18, 4);
        builder.Ignore(reasonCode => reasonCode.Contexts);
        builder.HasIndex(reasonCode => reasonCode.ParentId);
        builder.HasIndex(reasonCode => new { reasonCode.Category, reasonCode.IsActive });
        builder.HasMany(reasonCode => reasonCode.Translations)
            .WithOne()
            .HasForeignKey(translation => translation.ReasonCodeId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(reasonCode => reasonCode.Translations).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ReasonCodeTranslationConfiguration : IEntityTypeConfiguration<ReasonCodeTranslation>
{
    public void Configure(EntityTypeBuilder<ReasonCodeTranslation> builder)
    {
        builder.ToTable("Translations", Schemas.ReasonCodes);
        builder.Property(translation => translation.Culture).HasMaxLength(10).IsRequired();
        builder.Property(translation => translation.Name).HasMaxLength(200).IsRequired();
        builder.Property(translation => translation.Description).HasMaxLength(1000);
        builder.HasIndex(translation => new { translation.ReasonCodeId, translation.Culture }).IsUnique();
    }
}

internal sealed class ReasonCodeUsageConfiguration : IEntityTypeConfiguration<ReasonCodeUsage>
{
    public void Configure(EntityTypeBuilder<ReasonCodeUsage> builder)
    {
        builder.ToTable("Usages", Schemas.ReasonCodes);
        builder.Property(usage => usage.Code).HasMaxLength(50).IsRequired();
        builder.Property(usage => usage.Name).HasMaxLength(200).IsRequired();
        builder.Property(usage => usage.Category).HasConversion<string>().HasMaxLength(30);
        builder.Property(usage => usage.ParentCode).HasMaxLength(50);
        builder.Property(usage => usage.Context).HasConversion<string>().HasMaxLength(30);
        builder.Property(usage => usage.RecordedBy).HasMaxLength(256).IsRequired();
        builder.Property(usage => usage.Comment).HasMaxLength(500);
        builder.Property(usage => usage.Quantity).HasPrecision(18, 4);
        builder.Property(usage => usage.Minutes).HasPrecision(18, 2);
        builder.Property(usage => usage.SourceType).HasMaxLength(50);
        builder.HasIndex(usage => new { usage.TenantId, usage.OccurredAtUtc });
        builder.HasIndex(usage => new { usage.ReasonCodeId, usage.OccurredAtUtc });
        builder.HasIndex(usage => new { usage.Category, usage.OccurredAtUtc });
        builder.HasIndex(usage => usage.MachineId);
        builder.HasIndex(usage => usage.NonconformanceId);
        builder.HasIndex(usage => new { usage.SourceType, usage.SourceId });
    }
}
