using MES.Domain.Engineering;
using MES.Domain.MasterData;
using MES.Domain.Organization;
using MES.Domain.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- production schema ------------------------------------------------------------------------

internal sealed class ProductionOrderConfiguration : IEntityTypeConfiguration<ProductionOrder>
{
    public void Configure(EntityTypeBuilder<ProductionOrder> b)
    {
        b.ToTable("ProductionOrders", Schemas.Production);
        Cfg.Auditable(b);
        b.Property(x => x.Number).HasMaxLength(50).IsRequired();
        b.Property(x => x.BatchNumber).HasMaxLength(50);
        b.Property(x => x.ExternalReference).HasMaxLength(100);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.StatusReason).HasMaxLength(500);
        b.Property(x => x.Quantity).HasPrecision(18, 6);
        b.Property(x => x.GoodQuantity).HasPrecision(18, 6);
        b.Property(x => x.ScrapQuantity).HasPrecision(18, 6);
        b.Property(x => x.ReworkQuantity).HasPrecision(18, 6);
        b.Property(x => x.ReworkOrderedQuantity).HasPrecision(18, 6);
        b.Property(x => x.OverDeliveryTolerancePercent).HasPrecision(7, 3);
        b.Ignore(x => x.IsWholeUnits);
        b.Ignore(x => x.IsTerminal);
        b.Ignore(x => x.OpenQuantity);
        b.Ignore(x => x.ReworkOpenQuantity);
        b.Ignore(x => x.ProgressPercent);

        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Plant>().WithMany().HasForeignKey(x => x.PlantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductionLine>().WithMany().HasForeignKey(x => x.ProductionLineId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Bom>().WithMany().HasForeignKey(x => x.BomId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<BomRevision>().WithMany().HasForeignKey(x => x.BomRevisionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Routing>().WithMany().HasForeignKey(x => x.RoutingId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<RoutingRevision>().WithMany().HasForeignKey(x => x.RoutingRevisionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.UomId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductionOrder>().WithMany().HasForeignKey(x => x.ParentOrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductionOrder>().WithMany().HasForeignKey(x => x.MergedIntoOrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductionOrder>().WithMany().HasForeignKey(x => x.ReworkOfOrderId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Operations).WithOne().HasForeignKey(x => x.ProductionOrderId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Components).WithOne().HasForeignKey(x => x.ProductionOrderId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Confirmations).WithOne().HasForeignKey(x => x.ProductionOrderId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Events).WithOne().HasForeignKey(x => x.ProductionOrderId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Operations).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.Components).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.Confirmations).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.Events).UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        b.HasIndex(x => new { x.TenantId, x.Status, x.PlantId });
        b.HasIndex(x => new { x.TenantId, x.ProductId });
        b.HasIndex(x => new { x.TenantId, x.DueDate });
    }
}

internal sealed class OrderOperationConfiguration : IEntityTypeConfiguration<OrderOperation>
{
    public void Configure(EntityTypeBuilder<OrderOperation> b)
    {
        b.ToTable("OrderOperations", Schemas.Production);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.SkillCode).HasMaxLength(50);
        b.Property(x => x.WorkInstructions).HasMaxLength(4000);
        b.Property(x => x.PredecessorNumbers).HasMaxLength(500).IsRequired();
        foreach (var p in new[] { nameof(OrderOperation.SetupTimeSeconds), nameof(OrderOperation.CycleTimeSeconds), nameof(OrderOperation.TeardownTimeSeconds),
                     nameof(OrderOperation.BaseQuantity), nameof(OrderOperation.GoodQuantity), nameof(OrderOperation.ScrapQuantity), nameof(OrderOperation.ReworkQuantity) })
            b.Property(p).HasPrecision(18, 6);
        b.Property(x => x.LaborCount).HasPrecision(9, 3);
        b.Ignore(x => x.Predecessors);
        b.Ignore(x => x.ProcessedQuantity);
        b.Ignore(x => x.CycleTimePerUnitSeconds);
        b.HasOne<WorkCenter>().WithMany().HasForeignKey(x => x.WorkCenterId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Machine>().WithMany().HasForeignKey(x => x.MachineId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Machine>().WithMany().HasForeignKey(x => x.AssignedMachineId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ManufacturingResource>().WithMany().HasForeignKey(x => x.ResourceId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Operator>().WithMany().HasForeignKey(x => x.AssignedOperatorId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ProductionOrderId, x.OperationNumber }).IsUnique();
        // Dispatch lists read operations by work center and status.
        b.HasIndex(x => new { x.WorkCenterId, x.Status });
    }
}

internal sealed class OrderComponentConfiguration : IEntityTypeConfiguration<OrderComponent>
{
    public void Configure(EntityTypeBuilder<OrderComponent> b)
    {
        b.ToTable("OrderComponents", Schemas.Production);
        b.Property(x => x.RequiredQuantity).HasPrecision(18, 6);
        b.Property(x => x.ConsumedQuantity).HasPrecision(18, 6);
        b.Property(x => x.QuantityPerUnit).HasPrecision(24, 10);
        b.Ignore(x => x.OpenQuantity);
        b.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.UomId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.ProductionOrderId);
        b.HasIndex(x => x.MaterialId);
    }
}

internal sealed class ProductionConfirmationConfiguration : IEntityTypeConfiguration<ProductionConfirmation>
{
    public void Configure(EntityTypeBuilder<ProductionConfirmation> b)
    {
        b.ToTable("Confirmations", Schemas.Production);
        b.Property(x => x.GoodQuantity).HasPrecision(18, 6);
        b.Property(x => x.ScrapQuantity).HasPrecision(18, 6);
        b.Property(x => x.ReworkQuantity).HasPrecision(18, 6);
        b.Property(x => x.LaborMinutes).HasPrecision(12, 3);
        b.Property(x => x.ScrapReason).HasMaxLength(200);
        b.Property(x => x.Comment).HasMaxLength(1000);
        b.Property(x => x.ConfirmedBy).HasMaxLength(256).IsRequired();
        b.Ignore(x => x.IsReversal);
        b.HasOne<OrderOperation>().WithMany().HasForeignKey(x => x.OperationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<WorkCenter>().WithMany().HasForeignKey(x => x.WorkCenterId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Operator>().WithMany().HasForeignKey(x => x.OperatorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Machine>().WithMany().HasForeignKey(x => x.MachineId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductionConfirmation>().WithMany().HasForeignKey(x => x.ReversalOfId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.ProductionOrderId);
        // Production history and shift reports read confirmations by time and work center.
        b.HasIndex(x => new { x.ConfirmedAtUtc, x.WorkCenterId });
    }
}

internal sealed class OrderEventConfiguration : IEntityTypeConfiguration<OrderEvent>
{
    public void Configure(EntityTypeBuilder<OrderEvent> b)
    {
        b.ToTable("OrderEvents", Schemas.Production);
        b.Property(x => x.Actor).HasMaxLength(256).IsRequired();
        b.Property(x => x.Message).HasMaxLength(1000).IsRequired();
        b.HasIndex(x => new { x.ProductionOrderId, x.OccurredAtUtc });
        b.HasIndex(x => x.OccurredAtUtc);
    }
}
