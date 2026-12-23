using MES.Domain.Inventory;
using MES.Domain.MasterData;
using MES.Domain.Organization;
using MES.Domain.Production;
using MES.Domain.Quality;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- quality schema ---------------------------------------------------------------------------

internal sealed class DefectCodeConfiguration : IEntityTypeConfiguration<DefectCode>
{
    public void Configure(EntityTypeBuilder<DefectCode> builder)
    {
        Cfg.Coded(builder, "DefectCodes", Schemas.Quality);
        builder.Property(defectCode => defectCode.Name).HasMaxLength(200).IsRequired();
        builder.Property(defectCode => defectCode.Category).HasMaxLength(100);
        builder.Property(defectCode => defectCode.Description).HasMaxLength(1000);
    }
}

internal sealed class SamplingPlanConfiguration : IEntityTypeConfiguration<SamplingPlan>
{
    public void Configure(EntityTypeBuilder<SamplingPlan> builder)
    {
        Cfg.Coded(builder, "SamplingPlans", Schemas.Quality);
        builder.Property(samplingPlan => samplingPlan.Name).HasMaxLength(200).IsRequired();
        builder.Property(samplingPlan => samplingPlan.SamplePercent).HasPrecision(7, 3);
        builder.Property(samplingPlan => samplingPlan.Description).HasMaxLength(1000);
        builder
            .HasMany(samplingPlan => samplingPlan.Rows)
            .WithOne()
            .HasForeignKey(row => row.SamplingPlanId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(samplingPlan => samplingPlan.Rows).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class SamplingPlanRowConfiguration : IEntityTypeConfiguration<SamplingPlanRow>
{
    public void Configure(EntityTypeBuilder<SamplingPlanRow> builder)
    {
        builder.ToTable("SamplingPlanRows", Schemas.Quality);
        builder.HasIndex(row => new { row.SamplingPlanId, row.FromLotSize }).IsUnique();
    }
}

internal sealed class InspectionPlanConfiguration : IEntityTypeConfiguration<InspectionPlan>
{
    public void Configure(EntityTypeBuilder<InspectionPlan> builder)
    {
        builder.ToTable("InspectionPlans", Schemas.Quality);
        Cfg.Auditable(builder);
        builder.Property(inspectionPlan => inspectionPlan.Code).HasMaxLength(50).IsRequired();
        builder.Property(inspectionPlan => inspectionPlan.Name).HasMaxLength(200).IsRequired();
        builder.Property(inspectionPlan => inspectionPlan.Description).HasMaxLength(2000);
        builder.Property(inspectionPlan => inspectionPlan.LastEditedBy).HasMaxLength(256).IsRequired();
        builder.Property(inspectionPlan => inspectionPlan.ReleasedBy).HasMaxLength(256);
        builder
            .HasIndex(inspectionPlan => new { inspectionPlan.TenantId, inspectionPlan.Code, inspectionPlan.PlanVersion })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(inspectionPlan => new
        {
            inspectionPlan.TenantId,
            inspectionPlan.MaterialId,
            inspectionPlan.InspectionType,
            inspectionPlan.Status
        });
        builder
            .HasOne<Material>()
            .WithMany()
            .HasForeignKey(inspectionPlan => inspectionPlan.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Supplier>()
            .WithMany()
            .HasForeignKey(inspectionPlan => inspectionPlan.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(inspectionPlan => inspectionPlan.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(inspectionPlan => inspectionPlan.Characteristics)
            .WithOne()
            .HasForeignKey(characteristic => characteristic.InspectionPlanId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(inspectionPlan => inspectionPlan.Characteristics)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class InspectionCharacteristicConfiguration : IEntityTypeConfiguration<InspectionCharacteristic>
{
    public void Configure(EntityTypeBuilder<InspectionCharacteristic> builder)
    {
        builder.ToTable("InspectionCharacteristics", Schemas.Quality);
        builder.Property(characteristic => characteristic.Name).HasMaxLength(200).IsRequired();
        builder.Property(characteristic => characteristic.NominalValue).HasPrecision(18, 6);
        builder.Property(characteristic => characteristic.LowerLimit).HasPrecision(18, 6);
        builder.Property(characteristic => characteristic.UpperLimit).HasPrecision(18, 6);
        builder.Property(characteristic => characteristic.InspectionMethod).HasMaxLength(200);
        builder.Property(characteristic => characteristic.Instructions).HasMaxLength(2000);
        builder.HasIndex(characteristic => new { characteristic.InspectionPlanId, characteristic.Sequence }).IsUnique();
        builder
            .HasOne<UnitOfMeasure>()
            .WithMany()
            .HasForeignKey(characteristic => characteristic.UomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<SamplingPlan>()
            .WithMany()
            .HasForeignKey(characteristic => characteristic.SamplingPlanId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class InspectionLotConfiguration : IEntityTypeConfiguration<InspectionLot>
{
    public void Configure(EntityTypeBuilder<InspectionLot> builder)
    {
        builder.ToTable("InspectionLots", Schemas.Quality);
        Cfg.Auditable(builder);
        builder.Property(inspectionLot => inspectionLot.Number).HasMaxLength(50).IsRequired();
        builder.Property(inspectionLot => inspectionLot.LotQuantity).HasPrecision(18, 6);
        builder.Property(inspectionLot => inspectionLot.Reference).HasMaxLength(100);
        builder.Property(inspectionLot => inspectionLot.PlanCode).HasMaxLength(50);
        builder.Property(inspectionLot => inspectionLot.CreatedByName).HasMaxLength(256).IsRequired();
        builder.Property(inspectionLot => inspectionLot.DecisionReason).HasMaxLength(1000);
        builder.Property(inspectionLot => inspectionLot.DecidedBy).HasMaxLength(256);
        builder.Property(inspectionLot => inspectionLot.CancelReason).HasMaxLength(500);
        builder.Ignore(inspectionLot => inspectionLot.IsFinished);
        builder
            .HasIndex(inspectionLot => new { inspectionLot.TenantId, inspectionLot.Number })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(inspectionLot => new { inspectionLot.TenantId, inspectionLot.Status, inspectionLot.InspectionType });
        builder.HasIndex(inspectionLot => inspectionLot.MaterialLotId);
        builder.HasIndex(inspectionLot => inspectionLot.ProductionOrderId);
        builder.HasIndex(inspectionLot => new { inspectionLot.TenantId, inspectionLot.SupplierId, inspectionLot.CreatedOnUtc });
        builder
            .HasOne<Material>()
            .WithMany()
            .HasForeignKey(inspectionLot => inspectionLot.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(inspectionLot => inspectionLot.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<MaterialLot>()
            .WithMany()
            .HasForeignKey(inspectionLot => inspectionLot.MaterialLotId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductionOrder>()
            .WithMany()
            .HasForeignKey(inspectionLot => inspectionLot.ProductionOrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Supplier>()
            .WithMany()
            .HasForeignKey(inspectionLot => inspectionLot.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<UnitOfMeasure>()
            .WithMany()
            .HasForeignKey(inspectionLot => inspectionLot.UomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<InspectionPlan>()
            .WithMany()
            .HasForeignKey(inspectionLot => inspectionLot.InspectionPlanId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(inspectionLot => inspectionLot.Results)
            .WithOne()
            .HasForeignKey(result => result.InspectionLotId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(inspectionLot => inspectionLot.Results).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class InspectionResultConfiguration : IEntityTypeConfiguration<InspectionResult>
{
    public void Configure(EntityTypeBuilder<InspectionResult> builder)
    {
        builder.ToTable("InspectionResults", Schemas.Quality);
        builder.Property(result => result.Name).HasMaxLength(200).IsRequired();
        builder.Property(result => result.NominalValue).HasPrecision(18, 6);
        builder.Property(result => result.LowerLimit).HasPrecision(18, 6);
        builder.Property(result => result.UpperLimit).HasPrecision(18, 6);
        builder.Property(result => result.MeanValue).HasPrecision(18, 6);
        builder.Property(result => result.MinimumValue).HasPrecision(18, 6);
        builder.Property(result => result.MaximumValue).HasPrecision(18, 6);
        builder.Property(result => result.InspectionMethod).HasMaxLength(200);
        builder.Property(result => result.Instructions).HasMaxLength(2000);
        builder.Property(result => result.Comment).HasMaxLength(1000);
        builder.Property(result => result.RecordedBy).HasMaxLength(256);
        builder.Property(result => result.LastResetReason).HasMaxLength(800);
        builder.HasIndex(result => new { result.InspectionLotId, result.Sequence }).IsUnique();
        builder.HasIndex(result => result.InspectionCharacteristicId);
        builder
            .HasOne<DefectCode>()
            .WithMany()
            .HasForeignKey(result => result.DefectCodeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<UnitOfMeasure>()
            .WithMany()
            .HasForeignKey(result => result.UomId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class QualityMeasurementConfiguration : IEntityTypeConfiguration<QualityMeasurement>
{
    public void Configure(EntityTypeBuilder<QualityMeasurement> builder)
    {
        // No foreign keys: measurements are moved to the historical database (ODS) after the live retention
        // period, like the stock movement ledger, and must not hold the master rows they point to.
        builder.ToTable("Measurements", Schemas.Quality);
        builder.Property(measurement => measurement.CharacteristicName).HasMaxLength(200).IsRequired();
        builder.Property(measurement => measurement.LowerLimit).HasPrecision(18, 6);
        builder.Property(measurement => measurement.UpperLimit).HasPrecision(18, 6);
        builder.Property(measurement => measurement.Value).HasPrecision(18, 6);
        builder.Property(measurement => measurement.SerialNumber).HasMaxLength(50);
        builder.Property(measurement => measurement.Comment).HasMaxLength(500);
        builder.Property(measurement => measurement.RecordedBy).HasMaxLength(256).IsRequired();
        builder.HasIndex(measurement => new { measurement.TenantId, measurement.RecordedAtUtc });
        builder.HasIndex(measurement => new { measurement.InspectionCharacteristicId, measurement.RecordedAtUtc });
        builder.HasIndex(measurement => new { measurement.QualityCheckpointId, measurement.RecordedAtUtc });
        builder.HasIndex(measurement => measurement.InspectionResultId);
        builder.HasIndex(measurement => new { measurement.OrderOperationId, measurement.QualityCheckpointId });
    }
}

internal sealed class NonconformanceConfiguration : IEntityTypeConfiguration<Nonconformance>
{
    public void Configure(EntityTypeBuilder<Nonconformance> builder)
    {
        builder.ToTable("Nonconformances", Schemas.Quality);
        Cfg.Auditable(builder);
        builder.Property(nonconformance => nonconformance.Number).HasMaxLength(50).IsRequired();
        builder.Property(nonconformance => nonconformance.Title).HasMaxLength(200).IsRequired();
        builder.Property(nonconformance => nonconformance.Description).HasMaxLength(4000);
        builder.Property(nonconformance => nonconformance.AffectedQuantity).HasPrecision(18, 6);
        builder.Property(nonconformance => nonconformance.ContainmentAction).HasMaxLength(2000);
        builder.Property(nonconformance => nonconformance.ReportedBy).HasMaxLength(256).IsRequired();
        builder.Property(nonconformance => nonconformance.DispositionReason).HasMaxLength(1000);
        builder.Property(nonconformance => nonconformance.DispositionedBy).HasMaxLength(256);
        builder.Property(nonconformance => nonconformance.ClosingComment).HasMaxLength(1000);
        builder.Property(nonconformance => nonconformance.ClosedBy).HasMaxLength(256);
        builder.Ignore(nonconformance => nonconformance.IsFinished);
        builder.Ignore(nonconformance => nonconformance.RequiresCorrectiveAction);
        builder
            .HasIndex(nonconformance => new { nonconformance.TenantId, nonconformance.Number })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(nonconformance => new { nonconformance.TenantId, nonconformance.Status, nonconformance.Severity });
        builder.HasIndex(nonconformance => nonconformance.MaterialLotId);
        builder.HasIndex(nonconformance => nonconformance.ReasonCodeId);
        builder.HasIndex(nonconformance => nonconformance.ProductionOrderId);
        builder.HasIndex(nonconformance => nonconformance.InspectionLotId);
        builder.HasIndex(nonconformance => nonconformance.CorrectiveActionId);
        builder.HasIndex(nonconformance => new { nonconformance.TenantId, nonconformance.SupplierId, nonconformance.ReportedAtUtc });
        builder
            .HasOne<DefectCode>()
            .WithMany()
            .HasForeignKey(nonconformance => nonconformance.DefectCodeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(nonconformance => nonconformance.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Material>()
            .WithMany()
            .HasForeignKey(nonconformance => nonconformance.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<MaterialLot>()
            .WithMany()
            .HasForeignKey(nonconformance => nonconformance.MaterialLotId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<SerialUnit>()
            .WithMany()
            .HasForeignKey(nonconformance => nonconformance.SerialUnitId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductionOrder>()
            .WithMany()
            .HasForeignKey(nonconformance => nonconformance.ProductionOrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<InspectionLot>()
            .WithMany()
            .HasForeignKey(nonconformance => nonconformance.InspectionLotId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Supplier>()
            .WithMany()
            .HasForeignKey(nonconformance => nonconformance.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Customer>()
            .WithMany()
            .HasForeignKey(nonconformance => nonconformance.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<CorrectiveAction>()
            .WithMany()
            .HasForeignKey(nonconformance => nonconformance.CorrectiveActionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CorrectiveActionConfiguration : IEntityTypeConfiguration<CorrectiveAction>
{
    public void Configure(EntityTypeBuilder<CorrectiveAction> builder)
    {
        builder.ToTable("CorrectiveActions", Schemas.Quality);
        Cfg.Auditable(builder);
        builder.Property(correctiveAction => correctiveAction.Number).HasMaxLength(50).IsRequired();
        builder.Property(correctiveAction => correctiveAction.Title).HasMaxLength(200).IsRequired();
        builder.Property(correctiveAction => correctiveAction.Source).HasMaxLength(500);
        builder.Property(correctiveAction => correctiveAction.Owner).HasMaxLength(256).IsRequired();
        builder.Property(correctiveAction => correctiveAction.OpenedBy).HasMaxLength(256).IsRequired();
        builder.Property(correctiveAction => correctiveAction.TeamMembers).HasMaxLength(1000);
        builder.Property(correctiveAction => correctiveAction.ProblemStatement).HasMaxLength(4000);
        builder.Property(correctiveAction => correctiveAction.ContainmentSummary).HasMaxLength(2000);
        builder.Property(correctiveAction => correctiveAction.RootCauseSummary).HasMaxLength(2000);
        builder.Property(correctiveAction => correctiveAction.PreventRecurrence).HasMaxLength(2000);
        builder.Property(correctiveAction => correctiveAction.EffectivenessEvidence).HasMaxLength(4000);
        builder.Property(correctiveAction => correctiveAction.VerifiedBy).HasMaxLength(256);
        builder.Property(correctiveAction => correctiveAction.CancelReason).HasMaxLength(1000);
        builder.Ignore(correctiveAction => correctiveAction.IsFinished);
        builder
            .HasIndex(correctiveAction => new { correctiveAction.TenantId, correctiveAction.Number })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(correctiveAction => new { correctiveAction.TenantId, correctiveAction.Status, correctiveAction.DueDate });
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(correctiveAction => correctiveAction.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(correctiveAction => correctiveAction.Actions)
            .WithOne()
            .HasForeignKey(action => action.CorrectiveActionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasMany(correctiveAction => correctiveAction.RootCauses)
            .WithOne()
            .HasForeignKey(rootCause => rootCause.CorrectiveActionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(correctiveAction => correctiveAction.Actions).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(correctiveAction => correctiveAction.RootCauses).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class CapaActionConfiguration : IEntityTypeConfiguration<CapaAction>
{
    public void Configure(EntityTypeBuilder<CapaAction> builder)
    {
        builder.ToTable("CapaActions", Schemas.Quality);
        builder.Property(action => action.Description).HasMaxLength(1000).IsRequired();
        builder.Property(action => action.Responsible).HasMaxLength(256).IsRequired();
        builder.Property(action => action.Result).HasMaxLength(1000);
        builder.Property(action => action.CompletedBy).HasMaxLength(256);
        builder.HasIndex(action => action.CorrectiveActionId);
    }
}

internal sealed class RootCauseConfiguration : IEntityTypeConfiguration<RootCause>
{
    public void Configure(EntityTypeBuilder<RootCause> builder)
    {
        builder.ToTable("RootCauses", Schemas.Quality);
        builder.Property(rootCause => rootCause.Description).HasMaxLength(1000).IsRequired();
        builder.Property(rootCause => rootCause.WhyChain).HasMaxLength(2000);
        builder.HasIndex(rootCause => rootCause.CorrectiveActionId);
    }
}
