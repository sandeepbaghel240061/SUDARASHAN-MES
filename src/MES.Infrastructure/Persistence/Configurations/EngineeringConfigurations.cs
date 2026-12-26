using MES.Domain.Engineering;
using MES.Domain.MasterData;
using MES.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

internal static class RevisionCfg
{
    public static void Columns<T>(EntityTypeBuilder<T> builder) where T : ControlledRevision
    {
        builder.Property(entity => entity.RevisionCode).HasMaxLength(50);
        builder.Property(entity => entity.ChangeDescription).HasMaxLength(1000);
        builder.Property(entity => entity.ReviewComment).HasMaxLength(1000);
        builder.Property(entity => entity.SubmittedBy).HasMaxLength(256);
        builder.Property(entity => entity.ApprovedBy).HasMaxLength(256);
        builder.Property(entity => entity.CreatedBy).HasMaxLength(256);
        builder.Property(entity => entity.ModifiedBy).HasMaxLength(256);
        builder.Ignore(entity => entity.IsEditable);
        builder
            .HasOne<ChangeOrder>()
            .WithMany()
            .HasForeignKey(entity => entity.ChangeOrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(entity => entity.ChangeOrderId);
    }
}

// ---- bom schema -------------------------------------------------------------------------------

internal sealed class BomConfiguration : IEntityTypeConfiguration<Bom>
{
    public void Configure(EntityTypeBuilder<Bom> builder)
    {
        builder.ToTable("Boms", Schemas.Bom);
        Cfg.Auditable(builder);
        builder.Property(bom => bom.Name).HasMaxLength(200);
        builder.Property(bom => bom.Description).HasMaxLength(1000);
        builder.Property(bom => bom.BaseQuantity).HasPrecision(18, 6);
        builder.Property(bom => bom.YieldPercent).HasPrecision(7, 3);
        builder.Ignore(bom => bom.OpenRevision);
        builder
            .HasOne<Product>()
            .WithMany()
            .HasForeignKey(bom => bom.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(bom => bom.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductVariant>()
            .WithMany()
            .HasForeignKey(bom => bom.ProductVariantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<UnitOfMeasure>()
            .WithMany()
            .HasForeignKey(bom => bom.BaseUomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Bom>()
            .WithMany()
            .HasForeignKey(bom => bom.DerivedFromBomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(bom => bom.Revisions)
            .WithOne()
            .HasForeignKey(bomRevision => bomRevision.BomId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(bom => bom.Revisions).UsePropertyAccessMode(PropertyAccessMode.Field);
        // One BOM per product, usage, plant, variant and alternative (NULL scopes compare equal).
        builder
            .HasIndex(bom => new
            {
                bom.TenantId,
                bom.ProductId,
                bom.Usage,
                bom.PlantId,
                bom.ProductVariantId,
                bom.Alternative
            })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken)
            .AreNullsDistinct(false);
    }
}

internal sealed class BomRevisionConfiguration : IEntityTypeConfiguration<BomRevision>
{
    public void Configure(EntityTypeBuilder<BomRevision> builder)
    {
        builder.ToTable("BomRevisions", Schemas.Bom);
        RevisionCfg.Columns(builder);
        builder
            .HasMany(bomRevision => bomRevision.Items)
            .WithOne()
            .HasForeignKey(bomItem => bomItem.BomRevisionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(bomRevision => bomRevision.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(bomRevision => new { bomRevision.BomId, bomRevision.RevisionCode }).IsUnique();
        builder.HasIndex(bomRevision => new { bomRevision.BomId, bomRevision.Status });
    }
}

internal sealed class BomItemConfiguration : IEntityTypeConfiguration<BomItem>
{
    public void Configure(EntityTypeBuilder<BomItem> builder)
    {
        builder.ToTable("BomItems", Schemas.Bom);
        builder.Property(bomItem => bomItem.Quantity).HasPrecision(18, 6);
        builder.Property(bomItem => bomItem.ScrapPercent).HasPrecision(7, 3);
        builder.Property(bomItem => bomItem.UsageProbabilityPercent).HasPrecision(7, 3);
        builder.Property(bomItem => bomItem.AlternateGroup).HasMaxLength(50);
        builder.Property(bomItem => bomItem.ReferenceDesignators).HasMaxLength(2000);
        builder.Property(bomItem => bomItem.VariantCondition).HasMaxLength(500);
        builder.Property(bomItem => bomItem.Notes).HasMaxLength(1000);
        builder.Ignore(bomItem => bomItem.IsPrimary);
        builder
            .HasOne<Material>()
            .WithMany()
            .HasForeignKey(bomItem => bomItem.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<UnitOfMeasure>()
            .WithMany()
            .HasForeignKey(bomItem => bomItem.UomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(bomItem => bomItem.Substitutes)
            .WithOne()
            .HasForeignKey(bomItemSubstitute => bomItemSubstitute.BomItemId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(bomItem => bomItem.Substitutes).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(bomItem => new { bomItem.BomRevisionId, bomItem.ItemNumber }).IsUnique();
        // Where-used analysis looks components up by material.
        builder.HasIndex(bomItem => bomItem.MaterialId);
    }
}

internal sealed class BomItemSubstituteConfiguration : IEntityTypeConfiguration<BomItemSubstitute>
{
    public void Configure(EntityTypeBuilder<BomItemSubstitute> builder)
    {
        builder.ToTable("BomItemSubstitutes", Schemas.Bom);
        builder.Property(bomItemSubstitute => bomItemSubstitute.QuantityFactor).HasPrecision(18, 6);
        builder.Property(bomItemSubstitute => bomItemSubstitute.Reason).HasMaxLength(500);
        builder
            .HasOne<Material>()
            .WithMany()
            .HasForeignKey(bomItemSubstitute => bomItemSubstitute.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(bomItemSubstitute => new { bomItemSubstitute.BomItemId, bomItemSubstitute.MaterialId })
            .IsUnique();
        builder.HasIndex(bomItemSubstitute => bomItemSubstitute.MaterialId);
    }
}

// ---- routing schema ---------------------------------------------------------------------------

internal sealed class RoutingConfiguration : IEntityTypeConfiguration<Routing>
{
    public void Configure(EntityTypeBuilder<Routing> builder)
    {
        Cfg.Coded(builder, "Routings", Schemas.Routing);
        builder.Property(routing => routing.Name).HasMaxLength(200);
        builder.Property(routing => routing.Description).HasMaxLength(1000);
        builder.Property(routing => routing.MinLotSize).HasPrecision(18, 6);
        builder.Property(routing => routing.MaxLotSize).HasPrecision(18, 6);
        builder.Ignore(routing => routing.Scope);
        builder
            .HasOne<Product>()
            .WithMany()
            .HasForeignKey(routing => routing.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(routing => routing.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductionLine>()
            .WithMany()
            .HasForeignKey(routing => routing.ProductionLineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<WorkCenter>()
            .WithMany()
            .HasForeignKey(routing => routing.WorkCenterId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductVariant>()
            .WithMany()
            .HasForeignKey(routing => routing.ProductVariantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(routing => routing.Revisions)
            .WithOne()
            .HasForeignKey(routingRevision => routingRevision.RoutingId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(routing => routing.Revisions).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(routing => new { routing.TenantId, routing.ProductId, routing.Type });
    }
}

internal sealed class RoutingRevisionConfiguration : IEntityTypeConfiguration<RoutingRevision>
{
    public void Configure(EntityTypeBuilder<RoutingRevision> builder)
    {
        builder.ToTable("RoutingRevisions", Schemas.Routing);
        RevisionCfg.Columns(builder);
        builder
            .HasMany(routingRevision => routingRevision.Operations)
            .WithOne()
            .HasForeignKey(routingOperation => routingOperation.RoutingRevisionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasMany(routingRevision => routingRevision.Links)
            .WithOne()
            .HasForeignKey(operationLink => operationLink.RoutingRevisionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(routingRevision => routingRevision.Operations)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(routingRevision => routingRevision.Links).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(routingRevision => new { routingRevision.RoutingId, routingRevision.RevisionCode }).IsUnique();
    }
}

internal sealed class RoutingOperationConfiguration : IEntityTypeConfiguration<RoutingOperation>
{
    public void Configure(EntityTypeBuilder<RoutingOperation> builder)
    {
        builder.ToTable("Operations", Schemas.Routing);
        builder.Property(routingOperation => routingOperation.Name).HasMaxLength(200);
        builder.Property(routingOperation => routingOperation.Description).HasMaxLength(2000);
        builder.Property(routingOperation => routingOperation.SkillCode).HasMaxLength(50);
        builder.Property(routingOperation => routingOperation.DocumentCode).HasMaxLength(100);
        builder.Property(routingOperation => routingOperation.WorkInstructions).HasMaxLength(4000);
        foreach (var propertyName in new[]
        {
            nameof(RoutingOperation.SetupTimeSeconds),
            nameof(RoutingOperation.CycleTimeSeconds),
            nameof(RoutingOperation.TeardownTimeSeconds),
            nameof(RoutingOperation.TaktTimeSeconds)
        })
        {
            builder.Property(propertyName).HasPrecision(12, 3);
        }
        builder.Property(routingOperation => routingOperation.BaseQuantity).HasPrecision(18, 6);
        builder.Property(routingOperation => routingOperation.LaborCount).HasPrecision(7, 2);
        builder.Ignore(routingOperation => routingOperation.CycleTimePerUnitSeconds);
        builder
            .HasOne<OperationDefinition>()
            .WithMany()
            .HasForeignKey(routingOperation => routingOperation.OperationDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<WorkCenter>()
            .WithMany()
            .HasForeignKey(routingOperation => routingOperation.WorkCenterId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Machine>()
            .WithMany()
            .HasForeignKey(routingOperation => routingOperation.MachineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ManufacturingResource>()
            .WithMany()
            .HasForeignKey(routingOperation => routingOperation.ResourceId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(routingOperation => routingOperation.Tools)
            .WithOne()
            .HasForeignKey(operationToolRequirement => operationToolRequirement.RoutingOperationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasMany(routingOperation => routingOperation.Checkpoints)
            .WithOne()
            .HasForeignKey(qualityCheckpoint => qualityCheckpoint.RoutingOperationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(routingOperation => routingOperation.Tools).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder
            .Navigation(routingOperation => routingOperation.Checkpoints)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder
            .HasIndex(routingOperation => new { routingOperation.RoutingRevisionId, routingOperation.OperationNumber })
            .IsUnique();
    }
}

internal sealed class OperationLinkConfiguration : IEntityTypeConfiguration<OperationLink>
{
    public void Configure(EntityTypeBuilder<OperationLink> builder)
    {
        builder.ToTable("OperationLinks", Schemas.Routing);
        builder
            .HasIndex(operationLink => new
            {
                operationLink.RoutingRevisionId,
                operationLink.PredecessorNumber,
                operationLink.SuccessorNumber
            })
            .IsUnique();
    }
}

internal sealed class OperationToolConfiguration : IEntityTypeConfiguration<OperationToolRequirement>
{
    public void Configure(EntityTypeBuilder<OperationToolRequirement> builder)
    {
        builder.ToTable("OperationTools", Schemas.Routing);
        builder.Property(operationToolRequirement => operationToolRequirement.ToolType).HasMaxLength(100);
        builder.Property(operationToolRequirement => operationToolRequirement.Notes).HasMaxLength(500);
        builder.Property(operationToolRequirement => operationToolRequirement.Quantity).HasPrecision(18, 6);
        builder
            .HasOne<Tool>()
            .WithMany()
            .HasForeignKey(operationToolRequirement => operationToolRequirement.ToolId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class QualityCheckpointConfiguration : IEntityTypeConfiguration<QualityCheckpoint>
{
    public void Configure(EntityTypeBuilder<QualityCheckpoint> builder)
    {
        builder.ToTable("QualityCheckpoints", Schemas.Routing);
        builder.Property(qualityCheckpoint => qualityCheckpoint.Characteristic).HasMaxLength(200);
        builder.Property(qualityCheckpoint => qualityCheckpoint.SamplingRule).HasMaxLength(200);
        builder.Property(qualityCheckpoint => qualityCheckpoint.Instructions).HasMaxLength(1000);
        builder.Property(qualityCheckpoint => qualityCheckpoint.NominalValue).HasPrecision(18, 6);
        builder.Property(qualityCheckpoint => qualityCheckpoint.LowerLimit).HasPrecision(18, 6);
        builder.Property(qualityCheckpoint => qualityCheckpoint.UpperLimit).HasPrecision(18, 6);
        builder
            .HasOne<UnitOfMeasure>()
            .WithMany()
            .HasForeignKey(qualityCheckpoint => qualityCheckpoint.UomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(qualityCheckpoint => new { qualityCheckpoint.RoutingOperationId, qualityCheckpoint.Sequence })
            .IsUnique();
    }
}

// ---- engineering schema -----------------------------------------------------------------------

internal sealed class ChangeOrderConfiguration : IEntityTypeConfiguration<ChangeOrder>
{
    public void Configure(EntityTypeBuilder<ChangeOrder> builder)
    {
        builder.ToTable("ChangeOrders", Schemas.Engineering);
        Cfg.Auditable(builder);
        builder.Property(changeOrder => changeOrder.Number).HasMaxLength(50);
        builder.Property(changeOrder => changeOrder.Title).HasMaxLength(200);
        builder.Property(changeOrder => changeOrder.Description).HasMaxLength(4000);
        builder.Property(changeOrder => changeOrder.ImpactAssessment).HasMaxLength(4000);
        builder.Property(changeOrder => changeOrder.RequestedBy).HasMaxLength(256);
        builder.Property(changeOrder => changeOrder.SubmittedBy).HasMaxLength(256);
        builder.Property(changeOrder => changeOrder.ClosedBy).HasMaxLength(256);
        builder.Property(changeOrder => changeOrder.ClosingComment).HasMaxLength(1000);
        builder.Property(changeOrder => changeOrder.ImplementedBy).HasMaxLength(256);
        builder.Property(changeOrder => changeOrder.NoticeNumber).HasMaxLength(50);
        builder.Property(changeOrder => changeOrder.NoticeText).HasMaxLength(4000);
        builder.Ignore(changeOrder => changeOrder.CurrentStep);
        builder
            .HasMany(changeOrder => changeOrder.Items)
            .WithOne()
            .HasForeignKey(changeOrderItem => changeOrderItem.ChangeOrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasMany(changeOrder => changeOrder.Approvals)
            .WithOne()
            .HasForeignKey(changeOrderApproval => changeOrderApproval.ChangeOrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(changeOrder => changeOrder.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(changeOrder => changeOrder.Approvals).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder
            .HasIndex(changeOrder => new { changeOrder.TenantId, changeOrder.Number })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder
            .HasIndex(changeOrder => new { changeOrder.TenantId, changeOrder.NoticeNumber })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedNotNullFilterToken(nameof(ChangeOrder.NoticeNumber)));
        builder.HasIndex(changeOrder => new { changeOrder.TenantId, changeOrder.Status });
    }
}

internal sealed class ChangeOrderItemConfiguration : IEntityTypeConfiguration<ChangeOrderItem>
{
    public void Configure(EntityTypeBuilder<ChangeOrderItem> builder)
    {
        builder.ToTable("ChangeOrderItems", Schemas.Engineering);
        builder.Property(changeOrderItem => changeOrderItem.Label).HasMaxLength(300);
        builder.Property(changeOrderItem => changeOrderItem.Description).HasMaxLength(1000);
        builder
            .HasIndex(changeOrderItem => new { changeOrderItem.ChangeOrderId, changeOrderItem.RevisionId })
            .IsUnique();
        builder.HasIndex(changeOrderItem => changeOrderItem.RevisionId);
    }
}

internal sealed class ChangeOrderApprovalConfiguration : IEntityTypeConfiguration<ChangeOrderApproval>
{
    public void Configure(EntityTypeBuilder<ChangeOrderApproval> builder)
    {
        builder.ToTable("ChangeOrderApprovals", Schemas.Engineering);
        builder.Property(changeOrderApproval => changeOrderApproval.StepName).HasMaxLength(100);
        builder.Property(changeOrderApproval => changeOrderApproval.DecidedBy).HasMaxLength(256);
        builder.Property(changeOrderApproval => changeOrderApproval.Comment).HasMaxLength(1000);
        builder.HasIndex(changeOrderApproval => new
        {
            changeOrderApproval.ChangeOrderId,
            changeOrderApproval.Sequence
        });
    }
}

// ---- equipment and resource masters (masterdata schema) ----------------------------------------

internal sealed class EquipmentConfiguration : IEntityTypeConfiguration<Equipment>
{
    public void Configure(EntityTypeBuilder<Equipment> builder)
    {
        Cfg.Coded(builder, "Equipment", Schemas.MasterData);
        builder.Property(equipment => equipment.Name).HasMaxLength(200);
        builder.Property(equipment => equipment.Description).HasMaxLength(1000);
        builder.Property(equipment => equipment.Manufacturer).HasMaxLength(100);
        builder.Property(equipment => equipment.Model).HasMaxLength(100);
        builder.Property(equipment => equipment.SerialNumber).HasMaxLength(100);
        builder.Property(equipment => equipment.AssetNumber).HasMaxLength(50);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(equipment => equipment.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Equipment>()
            .WithMany()
            .HasForeignKey(equipment => equipment.ParentEquipmentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<WorkCenter>()
            .WithMany()
            .HasForeignKey(equipment => equipment.WorkCenterId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Machine>()
            .WithMany()
            .HasForeignKey(equipment => equipment.MachineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(equipment => equipment.Properties)
            .WithOne()
            .HasForeignKey(equipmentProperty => equipmentProperty.EquipmentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(equipment => equipment.Properties).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(equipment => equipment.ParentEquipmentId);
    }
}

internal sealed class EquipmentPropertyConfiguration : IEntityTypeConfiguration<EquipmentProperty>
{
    public void Configure(EntityTypeBuilder<EquipmentProperty> builder)
    {
        builder.ToTable("EquipmentProperties", Schemas.MasterData);
        builder.Property(equipmentProperty => equipmentProperty.Name).HasMaxLength(100);
        builder.Property(equipmentProperty => equipmentProperty.Value).HasMaxLength(500);
        builder.Property(equipmentProperty => equipmentProperty.Unit).HasMaxLength(20);
        builder.HasIndex(equipmentProperty => new { equipmentProperty.EquipmentId, equipmentProperty.Name }).IsUnique();
    }
}

internal sealed class ResourceConfiguration : IEntityTypeConfiguration<ManufacturingResource>
{
    public void Configure(EntityTypeBuilder<ManufacturingResource> builder)
    {
        Cfg.Coded(builder, "Resources", Schemas.MasterData);
        builder.Property(manufacturingResource => manufacturingResource.Name).HasMaxLength(200);
        builder.Property(manufacturingResource => manufacturingResource.Description).HasMaxLength(1000);
        builder.Property(manufacturingResource => manufacturingResource.HoursPerDay).HasPrecision(5, 2);
        builder.Property(manufacturingResource => manufacturingResource.EfficiencyPercent).HasPrecision(7, 3);
        builder.Property(manufacturingResource => manufacturingResource.CostRatePerHour).HasPrecision(18, 4);
        builder.Property(manufacturingResource => manufacturingResource.CurrencyCode).HasMaxLength(3);
        builder.Ignore(manufacturingResource => manufacturingResource.CapacityHoursPerDay);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(manufacturingResource => manufacturingResource.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<WorkCenter>()
            .WithMany()
            .HasForeignKey(manufacturingResource => manufacturingResource.WorkCenterId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Equipment>()
            .WithMany()
            .HasForeignKey(manufacturingResource => manufacturingResource.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
