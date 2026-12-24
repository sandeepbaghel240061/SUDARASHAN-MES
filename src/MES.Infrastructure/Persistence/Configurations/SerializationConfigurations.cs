using MES.Domain.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- serialization schema (serial number schemes, defect granularity) ----------------------------

internal sealed class SerialNumberSchemeConfiguration : IEntityTypeConfiguration<SerialNumberScheme>
{
    public void Configure(EntityTypeBuilder<SerialNumberScheme> builder)
    {
        builder.ToTable("Schemes", Schemas.Serialization);
        Cfg.Auditable(builder);
        builder.Property(scheme => scheme.Pattern).HasMaxLength(100).IsRequired();
        builder.Property(scheme => scheme.ResetPolicy).HasConversion<string>().HasMaxLength(20);
        builder.Property(scheme => scheme.PeriodKey).HasMaxLength(20);
        builder.HasIndex("TenantId", nameof(SerialNumberScheme.MaterialId)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class DefectGranularityRuleConfiguration : IEntityTypeConfiguration<DefectGranularityRule>
{
    public void Configure(EntityTypeBuilder<DefectGranularityRule> builder)
    {
        builder.ToTable("DefectGranularityRules", Schemas.Serialization);
        Cfg.Auditable(builder);
        builder.Property(rule => rule.Scope).HasConversion<string>().HasMaxLength(20);
        builder.Property(rule => rule.Granularity).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex("TenantId", nameof(DefectGranularityRule.Scope), nameof(DefectGranularityRule.ScopeId)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}
