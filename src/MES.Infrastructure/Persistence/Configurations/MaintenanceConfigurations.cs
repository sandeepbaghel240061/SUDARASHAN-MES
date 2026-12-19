using MES.Domain.Engineering;
using MES.Domain.Machines;
using MES.Domain.Maintenance;
using MES.Domain.MasterData;
using MES.Domain.Organization;
using MES.Domain.Production;
using MES.Domain.Workforce;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- maintenance schema -------------------------------------------------------------------------

internal sealed class MaintenancePlanConfiguration : IEntityTypeConfiguration<MaintenancePlan>
{
    public void Configure(EntityTypeBuilder<MaintenancePlan> builder)
    {
        Cfg.Coded(builder, "MaintenancePlans", Schemas.Maintenance);
        builder.Property(plan => plan.Name).HasMaxLength(200).IsRequired();
        builder.Property(plan => plan.Description).HasMaxLength(2000);
        builder.Property(plan => plan.UsageUnit).HasMaxLength(30);
        builder.HasIndex(plan => new { plan.TenantId, plan.EquipmentId });
        builder.HasIndex(plan => new { plan.TenantId, plan.ToolId });
        builder.HasIndex(plan => new { plan.TenantId, plan.IsActive, plan.NextDueOn });
        builder
            .HasOne<Equipment>()
            .WithMany()
            .HasForeignKey(plan => plan.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Tool>()
            .WithMany()
            .HasForeignKey(plan => plan.ToolId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(plan => plan.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(plan => plan.Tasks)
            .WithOne()
            .HasForeignKey(task => task.MaintenancePlanId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(plan => plan.Tasks).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder
            .HasMany(plan => plan.SpareParts)
            .WithOne()
            .HasForeignKey(sparePart => sparePart.MaintenancePlanId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(plan => plan.SpareParts).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class MaintenancePlanTaskConfiguration : IEntityTypeConfiguration<MaintenancePlanTask>
{
    public void Configure(EntityTypeBuilder<MaintenancePlanTask> builder)
    {
        builder.ToTable("MaintenancePlanTasks", Schemas.Maintenance);
        builder.Property(task => task.Description).HasMaxLength(500).IsRequired();
        builder.Property(task => task.Unit).HasMaxLength(30);
        builder.Property(task => task.LowerLimit).HasPrecision(18, 6);
        builder.Property(task => task.UpperLimit).HasPrecision(18, 6);
        builder.HasIndex(task => new { task.MaintenancePlanId, task.Sequence }).IsUnique();
    }
}

internal sealed class MaintenancePlanSparePartConfiguration : IEntityTypeConfiguration<MaintenancePlanSparePart>
{
    public void Configure(EntityTypeBuilder<MaintenancePlanSparePart> builder)
    {
        builder.ToTable("MaintenancePlanSpareParts", Schemas.Maintenance);
        builder.HasIndex(sparePart => new { sparePart.MaintenancePlanId, sparePart.MaterialId }).IsUnique();
        builder
            .HasOne<Material>()
            .WithMany()
            .HasForeignKey(sparePart => sparePart.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class MaintenanceWorkOrderConfiguration : IEntityTypeConfiguration<MaintenanceWorkOrder>
{
    public void Configure(EntityTypeBuilder<MaintenanceWorkOrder> builder)
    {
        builder.ToTable("WorkOrders", Schemas.Maintenance);
        Cfg.Auditable(builder);
        builder.Property(workOrder => workOrder.Number).HasMaxLength(30).IsRequired();
        builder.Property(workOrder => workOrder.Title).HasMaxLength(200).IsRequired();
        builder.Property(workOrder => workOrder.Description).HasMaxLength(2000);
        builder.Property(workOrder => workOrder.ReportedBy).HasMaxLength(256).IsRequired();
        builder.Property(workOrder => workOrder.AssignedTechnician).HasMaxLength(256);
        builder.Property(workOrder => workOrder.HoldReason).HasMaxLength(500);
        builder.Property(workOrder => workOrder.CompletedBy).HasMaxLength(256);
        builder.Property(workOrder => workOrder.FailureCode).HasMaxLength(50);
        builder.Property(workOrder => workOrder.Cause).HasMaxLength(1000);
        builder.Property(workOrder => workOrder.Remedy).HasMaxLength(1000);
        builder.Property(workOrder => workOrder.CompletionNotes).HasMaxLength(2000);
        builder.Property(workOrder => workOrder.ClosedBy).HasMaxLength(256);
        builder.Property(workOrder => workOrder.CancelReason).HasMaxLength(500);
        builder
            .HasIndex(workOrder => new { workOrder.TenantId, workOrder.Number })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(workOrder => new { workOrder.TenantId, workOrder.Status, workOrder.DueOn });
        builder.HasIndex(workOrder => new { workOrder.TenantId, workOrder.EquipmentId, workOrder.Type });
        builder.HasIndex(workOrder => new { workOrder.TenantId, workOrder.ToolId });
        builder.HasIndex(workOrder => new { workOrder.TenantId, workOrder.MaintenancePlanId });
        builder.HasIndex(workOrder => new { workOrder.TenantId, workOrder.AssignedTechnician });
        builder
            .HasOne<Equipment>()
            .WithMany()
            .HasForeignKey(workOrder => workOrder.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Tool>()
            .WithMany()
            .HasForeignKey(workOrder => workOrder.ToolId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(workOrder => workOrder.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<MaintenancePlan>()
            .WithMany()
            .HasForeignKey(workOrder => workOrder.MaintenancePlanId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AndonCall>()
            .WithMany()
            .HasForeignKey(workOrder => workOrder.AndonCallId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(workOrder => workOrder.Tasks)
            .WithOne()
            .HasForeignKey(task => task.MaintenanceWorkOrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(workOrder => workOrder.Tasks).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder
            .HasMany(workOrder => workOrder.SpareParts)
            .WithOne()
            .HasForeignKey(sparePart => sparePart.MaintenanceWorkOrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(workOrder => workOrder.SpareParts).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder
            .HasMany(workOrder => workOrder.LaborEntries)
            .WithOne()
            .HasForeignKey(laborEntry => laborEntry.MaintenanceWorkOrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(workOrder => workOrder.LaborEntries).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class MaintenanceWorkOrderTaskConfiguration : IEntityTypeConfiguration<MaintenanceWorkOrderTask>
{
    public void Configure(EntityTypeBuilder<MaintenanceWorkOrderTask> builder)
    {
        builder.ToTable("WorkOrderTasks", Schemas.Maintenance);
        builder.Property(task => task.Description).HasMaxLength(500).IsRequired();
        builder.Property(task => task.Unit).HasMaxLength(30);
        builder.Property(task => task.LowerLimit).HasPrecision(18, 6);
        builder.Property(task => task.UpperLimit).HasPrecision(18, 6);
        builder.Property(task => task.MeasuredValue).HasPrecision(18, 6);
        builder.Property(task => task.Remark).HasMaxLength(1000);
        builder.Property(task => task.DoneBy).HasMaxLength(256);
        builder.HasIndex(task => new { task.MaintenanceWorkOrderId, task.Sequence }).IsUnique();
    }
}

internal sealed class MaintenanceSparePartUseConfiguration : IEntityTypeConfiguration<MaintenanceSparePartUse>
{
    public void Configure(EntityTypeBuilder<MaintenanceSparePartUse> builder)
    {
        builder.ToTable("WorkOrderSpareParts", Schemas.Maintenance);
        builder.HasIndex(sparePart => new { sparePart.MaintenanceWorkOrderId, sparePart.MaterialId }).IsUnique();
        builder
            .HasOne<Material>()
            .WithMany()
            .HasForeignKey(sparePart => sparePart.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class MaintenanceLaborEntryConfiguration : IEntityTypeConfiguration<MaintenanceLaborEntry>
{
    public void Configure(EntityTypeBuilder<MaintenanceLaborEntry> builder)
    {
        builder.ToTable("WorkOrderLabor", Schemas.Maintenance);
        builder.Property(laborEntry => laborEntry.Technician).HasMaxLength(256).IsRequired();
        builder.Property(laborEntry => laborEntry.Note).HasMaxLength(500);
        builder.HasIndex(laborEntry => new { laborEntry.Technician, laborEntry.WorkedOn });
    }
}

internal sealed class CalibrationRecordConfiguration : IEntityTypeConfiguration<CalibrationRecord>
{
    public void Configure(EntityTypeBuilder<CalibrationRecord> builder)
    {
        builder.ToTable("CalibrationRecords", Schemas.Maintenance);
        Cfg.Auditable(builder);
        builder.Property(record => record.Number).HasMaxLength(30).IsRequired();
        builder.Property(record => record.PerformedBy).HasMaxLength(256).IsRequired();
        builder.Property(record => record.ExternalLaboratory).HasMaxLength(200);
        builder.Property(record => record.CertificateNumber).HasMaxLength(100);
        builder.Property(record => record.ReferenceStandard).HasMaxLength(200);
        builder.Property(record => record.Notes).HasMaxLength(2000);
        builder.Property(record => record.RecordedBy).HasMaxLength(256).IsRequired();
        builder
            .HasIndex(record => new { record.TenantId, record.Number })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(record => new { record.TenantId, record.EquipmentId, record.CalibratedOn });
        builder.HasIndex(record => new { record.TenantId, record.ToolId, record.CalibratedOn });
        builder
            .HasOne<Equipment>()
            .WithMany()
            .HasForeignKey(record => record.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Tool>()
            .WithMany()
            .HasForeignKey(record => record.ToolId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<MaintenanceWorkOrder>()
            .WithMany()
            .HasForeignKey(record => record.MaintenanceWorkOrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(record => record.Points)
            .WithOne()
            .HasForeignKey(point => point.CalibrationRecordId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(record => record.Points).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class CalibrationPointConfiguration : IEntityTypeConfiguration<CalibrationPoint>
{
    public void Configure(EntityTypeBuilder<CalibrationPoint> builder)
    {
        builder.ToTable("CalibrationPoints", Schemas.Maintenance);
        builder.Property(point => point.Description).HasMaxLength(200).IsRequired();
        builder.Property(point => point.Unit).HasMaxLength(30);
        builder.Property(point => point.NominalValue).HasPrecision(18, 6);
        builder.Property(point => point.Tolerance).HasPrecision(18, 6);
        builder.Property(point => point.AsFoundValue).HasPrecision(18, 6);
        builder.Property(point => point.AsLeftValue).HasPrecision(18, 6);
        builder.HasIndex(point => new { point.CalibrationRecordId, point.Sequence }).IsUnique();
    }
}

internal sealed class ToolUsageRecordConfiguration : IEntityTypeConfiguration<ToolUsageRecord>
{
    public void Configure(EntityTypeBuilder<ToolUsageRecord> builder)
    {
        builder.ToTable("ToolUsage", Schemas.Maintenance);
        builder.Property(record => record.OrderNumber).HasMaxLength(50);
        builder.Property(record => record.RecordedBy).HasMaxLength(256).IsRequired();
        builder.HasIndex(record => new { record.TenantId, record.ToolId, record.RecordedAtUtc });
        builder.HasIndex(record => new { record.TenantId, record.RecordedAtUtc });
        builder.HasIndex(record => record.ProductionOrderId);
        builder
            .HasOne<Tool>()
            .WithMany()
            .HasForeignKey(record => record.ToolId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

// ---- workforce schema ---------------------------------------------------------------------------

internal sealed class SkillConfiguration : IEntityTypeConfiguration<Skill>
{
    public void Configure(EntityTypeBuilder<Skill> builder)
    {
        Cfg.Coded(builder, "Skills", Schemas.Workforce);
        builder.Property(skill => skill.Name).HasMaxLength(200).IsRequired();
        builder.Property(skill => skill.Category).HasMaxLength(100);
        builder.Property(skill => skill.Description).HasMaxLength(1000);
    }
}

internal sealed class OperatorQualificationConfiguration : IEntityTypeConfiguration<OperatorQualification>
{
    public void Configure(EntityTypeBuilder<OperatorQualification> builder)
    {
        builder.ToTable("OperatorQualifications", Schemas.Workforce);
        Cfg.Auditable(builder);
        builder.Property(qualification => qualification.CertificateNumber).HasMaxLength(100);
        builder.Property(qualification => qualification.TrainingReference).HasMaxLength(200);
        builder.Property(qualification => qualification.Notes).HasMaxLength(1000);
        builder.Property(qualification => qualification.GrantedBy).HasMaxLength(256).IsRequired();
        builder.Property(qualification => qualification.RevokedBy).HasMaxLength(256);
        builder.Property(qualification => qualification.RevokeReason).HasMaxLength(500);
        // One qualification per operator, skill and work center scope (NULL scope = every work center).
        builder
            .HasIndex(qualification => new
            {
                qualification.TenantId,
                qualification.OperatorId,
                qualification.SkillId,
                qualification.WorkCenterId
            })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken)
            .AreNullsDistinct(false);
        builder.HasIndex(qualification => new { qualification.TenantId, qualification.SkillId, qualification.ValidUntil });
        builder
            .HasOne<Operator>()
            .WithMany()
            .HasForeignKey(qualification => qualification.OperatorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Skill>()
            .WithMany()
            .HasForeignKey(qualification => qualification.SkillId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<WorkCenter>()
            .WithMany()
            .HasForeignKey(qualification => qualification.WorkCenterId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
