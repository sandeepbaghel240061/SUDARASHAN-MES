using MES.Domain.Containment;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- ops schema (containment cases) ---------------------------------------------------------------

internal sealed class ContainmentCaseConfiguration : IEntityTypeConfiguration<ContainmentCase>
{
    public void Configure(EntityTypeBuilder<ContainmentCase> builder)
    {
        builder.ToTable("ContainmentCases", Schemas.Operations);
        Cfg.Auditable(builder);
        builder.Property(containment => containment.Number).HasMaxLength(50).IsRequired();
        builder.Property(containment => containment.Title).HasMaxLength(200).IsRequired();
        builder.Property(containment => containment.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(containment => containment.MaterialCode).HasMaxLength(50);
        builder.Property(containment => containment.LotNumber).HasMaxLength(50);
        builder.Property(containment => containment.ProductionOrderNumber).HasMaxLength(50);
        builder.Property(containment => containment.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(containment => containment.OpenedBy).HasMaxLength(256).IsRequired();
        builder.Property(containment => containment.ClosedBy).HasMaxLength(256);
        builder.Property(containment => containment.ClosingNote).HasMaxLength(1000);
        builder.Ignore(containment => containment.Actions);
        builder.HasIndex("TenantId", nameof(ContainmentCase.Number)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(containment => containment.Status);
    }
}

internal sealed class ContainmentActionConfiguration : IEntityTypeConfiguration<ContainmentAction>
{
    public void Configure(EntityTypeBuilder<ContainmentAction> builder)
    {
        builder.ToTable("ContainmentActions", Schemas.Operations);
        Cfg.Auditable(builder);
        builder.Property(action => action.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(action => action.Description).HasMaxLength(500).IsRequired();
        builder.Property(action => action.AssignedTo).HasMaxLength(256);
        builder.Property(action => action.CompletedBy).HasMaxLength(256);
        builder.Property(action => action.ResultNote).HasMaxLength(500);
        builder.Ignore(action => action.IsDone);
        builder.HasIndex(action => action.CaseId);
    }
}
