using MES.Domain.Reporting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- reporting schema ---------------------------------------------------------------------------

internal sealed class ReportDefinitionConfiguration : IEntityTypeConfiguration<ReportDefinition>
{
    public void Configure(EntityTypeBuilder<ReportDefinition> builder)
    {
        Cfg.Coded(builder, "ReportDefinitions", Schemas.Reporting);
        builder.Property(report => report.Name).HasMaxLength(200).IsRequired();
        builder.Property(report => report.Description).HasMaxLength(1000);
        builder.Property(report => report.DatasetKey).HasMaxLength(50).IsRequired();
        builder.Property(report => report.SpecificationJson).HasMaxLength(8000).IsRequired();
        builder.Property(report => report.Owner).HasMaxLength(256).IsRequired();
    }
}

internal sealed class ReportScheduleConfiguration : IEntityTypeConfiguration<ReportSchedule>
{
    public void Configure(EntityTypeBuilder<ReportSchedule> builder)
    {
        builder.ToTable("ReportSchedules", Schemas.Reporting);
        Cfg.Auditable(builder);
        builder.Property(schedule => schedule.Recipients).HasMaxLength(1000).IsRequired();
        builder.Property(schedule => schedule.Owner).HasMaxLength(256).IsRequired();
        builder.Property(schedule => schedule.LastError).HasMaxLength(1000);
        builder.HasIndex(schedule => schedule.ReportDefinitionId);
        builder.HasIndex(schedule => schedule.NextRunAtUtc);
    }
}
