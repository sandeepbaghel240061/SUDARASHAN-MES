using MES.Domain.Rework;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- rework schema (rework and repair orders) -----------------------------------------------------

internal sealed class ReworkOrderConfiguration : IEntityTypeConfiguration<ReworkOrder>
{
    public void Configure(EntityTypeBuilder<ReworkOrder> builder)
    {
        builder.ToTable("Orders", Schemas.Rework);
        Cfg.Auditable(builder);
        builder.Property(order => order.Number).HasMaxLength(50).IsRequired();
        builder.Property(order => order.ProblemDescription).HasMaxLength(1000).IsRequired();
        builder.Property(order => order.Quantity).HasPrecision(18, 3);
        builder.Property(order => order.ReasonCode).HasMaxLength(50);
        builder.Property(order => order.ProductionOrderNumber).HasMaxLength(50);
        builder.Property(order => order.MaterialCode).HasMaxLength(50);
        builder.Property(order => order.SerialNumber).HasMaxLength(100);
        builder.Property(order => order.LotNumber).HasMaxLength(100);
        builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(order => order.Disposition).HasConversion<string>().HasMaxLength(30);
        builder.Property(order => order.DispositionNotes).HasMaxLength(1000);
        builder.Property(order => order.DecidedBy).HasMaxLength(256);
        builder.Property(order => order.ReportedBy).HasMaxLength(256).IsRequired();
        builder.Property(order => order.ClosingNotes).HasMaxLength(1000);
        builder.HasMany(order => order.Steps).WithOne().HasForeignKey(step => step.ReworkOrderId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(order => order.Steps).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex("TenantId", nameof(ReworkOrder.Number)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(order => order.Status);
        builder.HasIndex(order => order.ProductionOrderId);
        builder.HasIndex(order => order.SerialUnitId);
    }
}

internal sealed class ReworkStepConfiguration : IEntityTypeConfiguration<ReworkStep>
{
    public void Configure(EntityTypeBuilder<ReworkStep> builder)
    {
        builder.ToTable("Steps", Schemas.Rework);
        Cfg.Auditable(builder);
        builder.Property(step => step.Instruction).HasMaxLength(500).IsRequired();
        builder.Property(step => step.CompletedBy).HasMaxLength(256);
        builder.Property(step => step.ResultNotes).HasMaxLength(500);
        builder.Ignore(step => step.IsDone);
        builder.HasIndex(step => new { step.ReworkOrderId, step.AttemptNumber, step.Sequence }).IsUnique();
    }
}
