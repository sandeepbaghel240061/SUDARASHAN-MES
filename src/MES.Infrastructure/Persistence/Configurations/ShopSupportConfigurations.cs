using MES.Domain.ShopSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- shop schema (time and labor, label printing, issues) -----------------------------------------

internal sealed class ActivityCodeConfiguration : IEntityTypeConfiguration<ActivityCode>
{
    public void Configure(EntityTypeBuilder<ActivityCode> builder)
    {
        builder.ToTable("ActivityCodes", Schemas.Shop);
        Cfg.Auditable(builder);
        builder.Property(code => code.Code).HasMaxLength(50).IsRequired();
        builder.Property(code => code.Name).HasMaxLength(200).IsRequired();
        builder.HasIndex("TenantId", nameof(ActivityCode.Code)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("AttendanceRecords", Schemas.Shop);
        Cfg.Auditable(builder);
        builder.Property(record => record.UserName).HasMaxLength(256).IsRequired();
        builder.Property(record => record.ProductionOrderNumber).HasMaxLength(50);
        builder.Property(record => record.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(record => record.ApprovedBy).HasMaxLength(256);
        builder.Property(record => record.CorrectionReason).HasMaxLength(500);
        builder.HasIndex(record => new { record.UserName, record.Status });
        builder.HasIndex(record => record.ClockInUtc);
    }
}

internal sealed class LabelPrinterConfiguration : IEntityTypeConfiguration<LabelPrinter>
{
    public void Configure(EntityTypeBuilder<LabelPrinter> builder)
    {
        builder.ToTable("LabelPrinters", Schemas.Shop);
        Cfg.Auditable(builder);
        builder.Property(printer => printer.Code).HasMaxLength(50).IsRequired();
        builder.Property(printer => printer.Name).HasMaxLength(200).IsRequired();
        builder.Property(printer => printer.Language).HasConversion<string>().HasMaxLength(10);
        builder.Property(printer => printer.Host).HasMaxLength(200);
        builder.HasIndex("TenantId", nameof(LabelPrinter.Code)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class LabelTemplateConfiguration : IEntityTypeConfiguration<LabelTemplate>
{
    public void Configure(EntityTypeBuilder<LabelTemplate> builder)
    {
        builder.ToTable("LabelTemplates", Schemas.Shop);
        Cfg.Auditable(builder);
        builder.Property(template => template.Code).HasMaxLength(50).IsRequired();
        builder.Property(template => template.Name).HasMaxLength(200).IsRequired();
        builder.Property(template => template.Subject).HasConversion<string>().HasMaxLength(20);
        builder.Property(template => template.Language).HasConversion<string>().HasMaxLength(10);
        builder.Property(template => template.Body).HasMaxLength(8000).IsRequired();
        builder.HasIndex("TenantId", nameof(LabelTemplate.Code)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class LabelPrintJobConfiguration : IEntityTypeConfiguration<LabelPrintJob>
{
    public void Configure(EntityTypeBuilder<LabelPrintJob> builder)
    {
        builder.ToTable("LabelPrintJobs", Schemas.Shop);
        Cfg.Auditable(builder);
        builder.Property(job => job.SubjectKey).HasMaxLength(200).IsRequired();
        builder.Property(job => job.Content).HasMaxLength(8000).IsRequired();
        builder.Property(job => job.RequestedBy).HasMaxLength(256).IsRequired();
        builder.Property(job => job.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(job => job.Error).HasMaxLength(500);
        builder.HasIndex(job => job.CreatedAtUtc);
    }
}

internal sealed class ShopIssueConfiguration : IEntityTypeConfiguration<ShopIssue>
{
    public void Configure(EntityTypeBuilder<ShopIssue> builder)
    {
        builder.ToTable("ShopIssues", Schemas.Shop);
        Cfg.Auditable(builder);
        builder.Property(issue => issue.Number).HasMaxLength(50).IsRequired();
        builder.Property(issue => issue.Title).HasMaxLength(200).IsRequired();
        builder.Property(issue => issue.Description).HasMaxLength(2000);
        builder.Property(issue => issue.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(issue => issue.Severity).HasConversion<string>().HasMaxLength(20);
        builder.Property(issue => issue.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(issue => issue.ReportedBy).HasMaxLength(256).IsRequired();
        builder.Property(issue => issue.AssignedTo).HasMaxLength(256);
        builder.Property(issue => issue.ProductionOrderNumber).HasMaxLength(50);
        builder.Property(issue => issue.EquipmentCode).HasMaxLength(50);
        builder.Property(issue => issue.Resolution).HasMaxLength(2000);
        builder.HasIndex("TenantId", nameof(ShopIssue.Number)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(issue => new { issue.Status, issue.Severity });
    }
}

internal sealed class IssueCommentConfiguration : IEntityTypeConfiguration<IssueComment>
{
    public void Configure(EntityTypeBuilder<IssueComment> builder)
    {
        builder.ToTable("IssueComments", Schemas.Shop);
        Cfg.Auditable(builder);
        builder.Property(comment => comment.Author).HasMaxLength(256).IsRequired();
        builder.Property(comment => comment.Text).HasMaxLength(2000).IsRequired();
        builder.HasOne<ShopIssue>().WithMany().HasForeignKey(comment => comment.IssueId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(comment => comment.IssueId);
    }
}
