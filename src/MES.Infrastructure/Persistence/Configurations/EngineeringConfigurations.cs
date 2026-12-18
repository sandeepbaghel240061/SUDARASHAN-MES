using MES.Domain.Engineering;
using MES.Domain.MasterData;
using MES.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

internal static class RevisionCfg
{
    public static void Columns<T>(EntityTypeBuilder<T> b) where T : ControlledRevision
    {
        b.Property(x => x.RevisionCode).HasMaxLength(50);
        b.Property(x => x.ChangeDescription).HasMaxLength(1000);
        b.Property(x => x.ReviewComment).HasMaxLength(1000);
        b.Property(x => x.SubmittedBy).HasMaxLength(256);
        b.Property(x => x.ApprovedBy).HasMaxLength(256);
        b.Property(x => x.CreatedBy).HasMaxLength(256);
        b.Property(x => x.ModifiedBy).HasMaxLength(256);
        b.Ignore(x => x.IsEditable);
        b.HasOne<ChangeOrder>().WithMany().HasForeignKey(x => x.ChangeOrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.ChangeOrderId);
    }
}

// ---- bom schema -------------------------------------------------------------------------------

internal sealed class BomConfiguration : IEntityTypeConfiguration<Bom>
{
    public void Configure(EntityTypeBuilder<Bom> b)
    {
        b.ToTable("Boms", Schemas.Bom);
        Cfg.Auditable(b);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.BaseQuantity).HasPrecision(18, 6);
        b.Property(x => x.YieldPercent).HasPrecision(7, 3);
        b.Ignore(x => x.OpenRevision);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Plant>().WithMany().HasForeignKey(x => x.PlantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.BaseUomId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Bom>().WithMany().HasForeignKey(x => x.DerivedFromBomId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Revisions).WithOne().HasForeignKey(x => x.BomId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Revisions).UsePropertyAccessMode(PropertyAccessMode.Field);
        // One BOM per product, usage, plant, variant and alternative (NULL scopes compare equal).
        b.HasIndex(x => new { x.TenantId, x.ProductId, x.Usage, x.PlantId, x.ProductVariantId, x.Alternative })
            .IsUnique().HasFilter(Schemas.NotDeletedFilterToken).AreNullsDistinct(false);
    }
}

internal sealed class BomRevisionConfiguration : IEntityTypeConfiguration<BomRevision>
{
    public void Configure(EntityTypeBuilder<BomRevision> b)
    {
        b.ToTable("BomRevisions", Schemas.Bom);
        RevisionCfg.Columns(b);
        b.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.BomRevisionId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.BomId, x.RevisionCode }).IsUnique();
        b.HasIndex(x => new { x.BomId, x.Status });
    }
}

internal sealed class BomItemConfiguration : IEntityTypeConfiguration<BomItem>
{
    public void Configure(EntityTypeBuilder<BomItem> b)
    {
        b.ToTable("BomItems", Schemas.Bom);
        b.Property(x => x.Quantity).HasPrecision(18, 6);
        b.Property(x => x.ScrapPercent).HasPrecision(7, 3);
        b.Property(x => x.UsageProbabilityPercent).HasPrecision(7, 3);
        b.Property(x => x.AlternateGroup).HasMaxLength(50);
        b.Property(x => x.ReferenceDesignators).HasMaxLength(2000);
        b.Property(x => x.VariantCondition).HasMaxLength(500);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.Ignore(x => x.IsPrimary);
        b.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.UomId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Substitutes).WithOne().HasForeignKey(x => x.BomItemId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Substitutes).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.BomRevisionId, x.ItemNumber }).IsUnique();
        // Where-used analysis looks components up by material.
        b.HasIndex(x => x.MaterialId);
    }
}

internal sealed class BomItemSubstituteConfiguration : IEntityTypeConfiguration<BomItemSubstitute>
{
    public void Configure(EntityTypeBuilder<BomItemSubstitute> b)
    {
        b.ToTable("BomItemSubstitutes", Schemas.Bom);
        b.Property(x => x.QuantityFactor).HasPrecision(18, 6);
        b.Property(x => x.Reason).HasMaxLength(500);
        b.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.BomItemId, x.MaterialId }).IsUnique();
        b.HasIndex(x => x.MaterialId);
    }
}

// ---- routing schema ---------------------------------------------------------------------------

internal sealed class RoutingConfiguration : IEntityTypeConfiguration<Routing>
{
    public void Configure(EntityTypeBuilder<Routing> b)
    {
        Cfg.Coded(b, "Routings", Schemas.Routing);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.MinLotSize).HasPrecision(18, 6);
        b.Property(x => x.MaxLotSize).HasPrecision(18, 6);
        b.Ignore(x => x.Scope);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Plant>().WithMany().HasForeignKey(x => x.PlantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductionLine>().WithMany().HasForeignKey(x => x.ProductionLineId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<WorkCenter>().WithMany().HasForeignKey(x => x.WorkCenterId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Revisions).WithOne().HasForeignKey(x => x.RoutingId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Revisions).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.TenantId, x.ProductId, x.Type });
    }
}

internal sealed class RoutingRevisionConfiguration : IEntityTypeConfiguration<RoutingRevision>
{
    public void Configure(EntityTypeBuilder<RoutingRevision> b)
    {
        b.ToTable("RoutingRevisions", Schemas.Routing);
        RevisionCfg.Columns(b);
        b.HasMany(x => x.Operations).WithOne().HasForeignKey(x => x.RoutingRevisionId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Links).WithOne().HasForeignKey(x => x.RoutingRevisionId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Operations).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.Links).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.RoutingId, x.RevisionCode }).IsUnique();
    }
}

internal sealed class RoutingOperationConfiguration : IEntityTypeConfiguration<RoutingOperation>
{
    public void Configure(EntityTypeBuilder<RoutingOperation> b)
    {
        b.ToTable("Operations", Schemas.Routing);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.SkillCode).HasMaxLength(50);
        b.Property(x => x.WorkInstructions).HasMaxLength(4000);
        foreach (var p in new[] { nameof(RoutingOperation.SetupTimeSeconds), nameof(RoutingOperation.CycleTimeSeconds), nameof(RoutingOperation.TeardownTimeSeconds), nameof(RoutingOperation.TaktTimeSeconds) })
            b.Property(p).HasPrecision(12, 3);
        b.Property(x => x.BaseQuantity).HasPrecision(18, 6);
        b.Property(x => x.LaborCount).HasPrecision(7, 2);
        b.Ignore(x => x.CycleTimePerUnitSeconds);
        b.HasOne<OperationDefinition>().WithMany().HasForeignKey(x => x.OperationDefinitionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<WorkCenter>().WithMany().HasForeignKey(x => x.WorkCenterId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Machine>().WithMany().HasForeignKey(x => x.MachineId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ManufacturingResource>().WithMany().HasForeignKey(x => x.ResourceId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Tools).WithOne().HasForeignKey(x => x.RoutingOperationId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Checkpoints).WithOne().HasForeignKey(x => x.RoutingOperationId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Tools).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.Checkpoints).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.RoutingRevisionId, x.OperationNumber }).IsUnique();
    }
}

internal sealed class OperationLinkConfiguration : IEntityTypeConfiguration<OperationLink>
{
    public void Configure(EntityTypeBuilder<OperationLink> b)
    {
        b.ToTable("OperationLinks", Schemas.Routing);
        b.HasIndex(x => new { x.RoutingRevisionId, x.PredecessorNumber, x.SuccessorNumber }).IsUnique();
    }
}

internal sealed class OperationToolConfiguration : IEntityTypeConfiguration<OperationToolRequirement>
{
    public void Configure(EntityTypeBuilder<OperationToolRequirement> b)
    {
        b.ToTable("OperationTools", Schemas.Routing);
        b.Property(x => x.ToolType).HasMaxLength(100);
        b.Property(x => x.Notes).HasMaxLength(500);
        b.Property(x => x.Quantity).HasPrecision(18, 6);
        b.HasOne<Tool>().WithMany().HasForeignKey(x => x.ToolId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class QualityCheckpointConfiguration : IEntityTypeConfiguration<QualityCheckpoint>
{
    public void Configure(EntityTypeBuilder<QualityCheckpoint> b)
    {
        b.ToTable("QualityCheckpoints", Schemas.Routing);
        b.Property(x => x.Characteristic).HasMaxLength(200);
        b.Property(x => x.SamplingRule).HasMaxLength(200);
        b.Property(x => x.Instructions).HasMaxLength(1000);
        b.Property(x => x.NominalValue).HasPrecision(18, 6);
        b.Property(x => x.LowerLimit).HasPrecision(18, 6);
        b.Property(x => x.UpperLimit).HasPrecision(18, 6);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.UomId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.RoutingOperationId, x.Sequence }).IsUnique();
    }
}

// ---- engineering schema -----------------------------------------------------------------------

internal sealed class ChangeOrderConfiguration : IEntityTypeConfiguration<ChangeOrder>
{
    public void Configure(EntityTypeBuilder<ChangeOrder> b)
    {
        b.ToTable("ChangeOrders", Schemas.Engineering);
        Cfg.Auditable(b);
        b.Property(x => x.Number).HasMaxLength(50);
        b.Property(x => x.Title).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(4000);
        b.Property(x => x.ImpactAssessment).HasMaxLength(4000);
        b.Property(x => x.RequestedBy).HasMaxLength(256);
        b.Property(x => x.SubmittedBy).HasMaxLength(256);
        b.Property(x => x.ClosedBy).HasMaxLength(256);
        b.Property(x => x.ClosingComment).HasMaxLength(1000);
        b.Property(x => x.ImplementedBy).HasMaxLength(256);
        b.Property(x => x.NoticeNumber).HasMaxLength(50);
        b.Property(x => x.NoticeText).HasMaxLength(4000);
        b.Ignore(x => x.CurrentStep);
        b.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.ChangeOrderId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Approvals).WithOne().HasForeignKey(x => x.ChangeOrderId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.Approvals).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        b.HasIndex(x => new { x.TenantId, x.NoticeNumber }).IsUnique().HasFilter(Schemas.NotDeletedNotNullFilterToken(nameof(ChangeOrder.NoticeNumber)));
        b.HasIndex(x => new { x.TenantId, x.Status });
    }
}

internal sealed class ChangeOrderItemConfiguration : IEntityTypeConfiguration<ChangeOrderItem>
{
    public void Configure(EntityTypeBuilder<ChangeOrderItem> b)
    {
        b.ToTable("ChangeOrderItems", Schemas.Engineering);
        b.Property(x => x.Label).HasMaxLength(300);
        b.Property(x => x.Description).HasMaxLength(1000);
        b.HasIndex(x => new { x.ChangeOrderId, x.RevisionId }).IsUnique();
        b.HasIndex(x => x.RevisionId);
    }
}

internal sealed class ChangeOrderApprovalConfiguration : IEntityTypeConfiguration<ChangeOrderApproval>
{
    public void Configure(EntityTypeBuilder<ChangeOrderApproval> b)
    {
        b.ToTable("ChangeOrderApprovals", Schemas.Engineering);
        b.Property(x => x.StepName).HasMaxLength(100);
        b.Property(x => x.DecidedBy).HasMaxLength(256);
        b.Property(x => x.Comment).HasMaxLength(1000);
        b.HasIndex(x => new { x.ChangeOrderId, x.Sequence });
    }
}

// ---- equipment and resource masters (masterdata schema) ----------------------------------------

internal sealed class EquipmentConfiguration : IEntityTypeConfiguration<Equipment>
{
    public void Configure(EntityTypeBuilder<Equipment> b)
    {
        Cfg.Coded(b, "Equipment", Schemas.MasterData);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.Manufacturer).HasMaxLength(100);
        b.Property(x => x.Model).HasMaxLength(100);
        b.Property(x => x.SerialNumber).HasMaxLength(100);
        b.Property(x => x.AssetNumber).HasMaxLength(50);
        b.HasOne<Plant>().WithMany().HasForeignKey(x => x.PlantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Equipment>().WithMany().HasForeignKey(x => x.ParentEquipmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<WorkCenter>().WithMany().HasForeignKey(x => x.WorkCenterId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Machine>().WithMany().HasForeignKey(x => x.MachineId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Properties).WithOne().HasForeignKey(x => x.EquipmentId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Properties).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => x.ParentEquipmentId);
    }
}

internal sealed class EquipmentPropertyConfiguration : IEntityTypeConfiguration<EquipmentProperty>
{
    public void Configure(EntityTypeBuilder<EquipmentProperty> b)
    {
        b.ToTable("EquipmentProperties", Schemas.MasterData);
        b.Property(x => x.Name).HasMaxLength(100);
        b.Property(x => x.Value).HasMaxLength(500);
        b.Property(x => x.Unit).HasMaxLength(20);
        b.HasIndex(x => new { x.EquipmentId, x.Name }).IsUnique();
    }
}

internal sealed class ResourceConfiguration : IEntityTypeConfiguration<ManufacturingResource>
{
    public void Configure(EntityTypeBuilder<ManufacturingResource> b)
    {
        Cfg.Coded(b, "Resources", Schemas.MasterData);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.HoursPerDay).HasPrecision(5, 2);
        b.Property(x => x.EfficiencyPercent).HasPrecision(7, 3);
        b.Property(x => x.CostRatePerHour).HasPrecision(18, 4);
        b.Property(x => x.CurrencyCode).HasMaxLength(3);
        b.Ignore(x => x.CapacityHoursPerDay);
        b.HasOne<Plant>().WithMany().HasForeignKey(x => x.PlantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<WorkCenter>().WithMany().HasForeignKey(x => x.WorkCenterId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Equipment>().WithMany().HasForeignKey(x => x.EquipmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
