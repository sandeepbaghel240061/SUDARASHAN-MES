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
    public void Configure(EntityTypeBuilder<ProductionOrder> builder)
    {
        builder.ToTable("ProductionOrders", Schemas.Production);
        Cfg.Auditable(builder);
        builder.Property(productionOrder => productionOrder.Number).HasMaxLength(50).IsRequired();
        builder.Property(productionOrder => productionOrder.BatchNumber).HasMaxLength(50);
        builder.Property(productionOrder => productionOrder.Source).HasMaxLength(10).HasDefaultValue(OrderSource.Mes).HasSentinel((OrderSource)0);
        builder.Property(productionOrder => productionOrder.ExternalReference).HasMaxLength(100);
        builder.Property(productionOrder => productionOrder.Notes).HasMaxLength(2000);
        builder.Property(productionOrder => productionOrder.StatusReason).HasMaxLength(500);
        builder.Property(productionOrder => productionOrder.Quantity).HasPrecision(18, 6);
        builder.Property(productionOrder => productionOrder.GoodQuantity).HasPrecision(18, 6);
        builder.Property(productionOrder => productionOrder.ScrapQuantity).HasPrecision(18, 6);
        builder.Property(productionOrder => productionOrder.ReworkQuantity).HasPrecision(18, 6);
        builder.Property(productionOrder => productionOrder.ReworkOrderedQuantity).HasPrecision(18, 6);
        builder.Property(productionOrder => productionOrder.OverDeliveryTolerancePercent).HasPrecision(7, 3);
        builder.Ignore(productionOrder => productionOrder.IsWholeUnits);
        builder.Ignore(productionOrder => productionOrder.IsTerminal);
        builder.Ignore(productionOrder => productionOrder.OpenQuantity);
        builder.Ignore(productionOrder => productionOrder.ReworkOpenQuantity);
        builder.Ignore(productionOrder => productionOrder.ProgressPercent);

        builder
            .HasOne<Product>()
            .WithMany()
            .HasForeignKey(productionOrder => productionOrder.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductVariant>()
            .WithMany()
            .HasForeignKey(productionOrder => productionOrder.ProductVariantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(productionOrder => productionOrder.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductionLine>()
            .WithMany()
            .HasForeignKey(productionOrder => productionOrder.ProductionLineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Bom>()
            .WithMany()
            .HasForeignKey(productionOrder => productionOrder.BomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<BomRevision>()
            .WithMany()
            .HasForeignKey(productionOrder => productionOrder.BomRevisionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Routing>()
            .WithMany()
            .HasForeignKey(productionOrder => productionOrder.RoutingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<RoutingRevision>()
            .WithMany()
            .HasForeignKey(productionOrder => productionOrder.RoutingRevisionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<UnitOfMeasure>()
            .WithMany()
            .HasForeignKey(productionOrder => productionOrder.UomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Customer>()
            .WithMany()
            .HasForeignKey(productionOrder => productionOrder.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductionOrder>()
            .WithMany()
            .HasForeignKey(productionOrder => productionOrder.ParentOrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductionOrder>()
            .WithMany()
            .HasForeignKey(productionOrder => productionOrder.MergedIntoOrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductionOrder>()
            .WithMany()
            .HasForeignKey(productionOrder => productionOrder.ReworkOfOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasMany(productionOrder => productionOrder.Operations)
            .WithOne()
            .HasForeignKey(orderOperation => orderOperation.ProductionOrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasMany(productionOrder => productionOrder.Components)
            .WithOne()
            .HasForeignKey(orderComponent => orderComponent.ProductionOrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasMany(productionOrder => productionOrder.Confirmations)
            .WithOne()
            .HasForeignKey(productionConfirmation => productionConfirmation.ProductionOrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasMany(productionOrder => productionOrder.Events)
            .WithOne()
            .HasForeignKey(orderEvent => orderEvent.ProductionOrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(productionOrder => productionOrder.Operations)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder
            .Navigation(productionOrder => productionOrder.Components)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder
            .Navigation(productionOrder => productionOrder.Confirmations)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(productionOrder => productionOrder.Events).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder
            .HasIndex(productionOrder => new { productionOrder.TenantId, productionOrder.Number })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(productionOrder => new
        {
            productionOrder.TenantId,
            productionOrder.Status,
            productionOrder.PlantId
        });
        builder.HasIndex(productionOrder => new { productionOrder.TenantId, productionOrder.ProductId });
        builder.HasIndex(productionOrder => new { productionOrder.TenantId, productionOrder.DueDate });
    }
}

internal sealed class OrderOperationConfiguration : IEntityTypeConfiguration<OrderOperation>
{
    public void Configure(EntityTypeBuilder<OrderOperation> builder)
    {
        builder.ToTable("OrderOperations", Schemas.Production);
        builder.Property(orderOperation => orderOperation.Name).HasMaxLength(200).IsRequired();
        builder.Property(orderOperation => orderOperation.Description).HasMaxLength(2000);
        builder.Property(orderOperation => orderOperation.SkillCode).HasMaxLength(50);
        builder.Property(orderOperation => orderOperation.DocumentCode).HasMaxLength(100);
        builder.Property(orderOperation => orderOperation.WorkInstructions).HasMaxLength(4000);
        builder.Property(orderOperation => orderOperation.PredecessorNumbers).HasMaxLength(500).IsRequired();
        foreach (var propertyName in new[]
        {
            nameof(OrderOperation.SetupTimeSeconds),
            nameof(OrderOperation.CycleTimeSeconds),
            nameof(OrderOperation.TeardownTimeSeconds),
            nameof(OrderOperation.BaseQuantity),
            nameof(OrderOperation.GoodQuantity),
            nameof(OrderOperation.ScrapQuantity),
            nameof(OrderOperation.ReworkQuantity)
        })
        {
            builder.Property(propertyName).HasPrecision(18, 6);
        }
        builder.Property(orderOperation => orderOperation.LaborCount).HasPrecision(9, 3);
        builder.Ignore(orderOperation => orderOperation.Predecessors);
        builder.Ignore(orderOperation => orderOperation.ProcessedQuantity);
        builder.Ignore(orderOperation => orderOperation.CycleTimePerUnitSeconds);
        builder
            .HasOne<WorkCenter>()
            .WithMany()
            .HasForeignKey(orderOperation => orderOperation.WorkCenterId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Machine>()
            .WithMany()
            .HasForeignKey(orderOperation => orderOperation.MachineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Machine>()
            .WithMany()
            .HasForeignKey(orderOperation => orderOperation.AssignedMachineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ManufacturingResource>()
            .WithMany()
            .HasForeignKey(orderOperation => orderOperation.ResourceId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Operator>()
            .WithMany()
            .HasForeignKey(orderOperation => orderOperation.AssignedOperatorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(orderOperation => new { orderOperation.ProductionOrderId, orderOperation.OperationNumber })
            .IsUnique();
        // Dispatch lists read operations by work center and status.
        builder.HasIndex(orderOperation => new { orderOperation.WorkCenterId, orderOperation.Status });
    }
}

internal sealed class OrderComponentConfiguration : IEntityTypeConfiguration<OrderComponent>
{
    public void Configure(EntityTypeBuilder<OrderComponent> builder)
    {
        builder.ToTable("OrderComponents", Schemas.Production);
        builder.Property(orderComponent => orderComponent.RequiredQuantity).HasPrecision(18, 6);
        builder.Property(orderComponent => orderComponent.ConsumedQuantity).HasPrecision(18, 6);
        builder.Property(orderComponent => orderComponent.QuantityPerUnit).HasPrecision(24, 10);
        builder.Ignore(orderComponent => orderComponent.OpenQuantity);
        builder
            .HasOne<Material>()
            .WithMany()
            .HasForeignKey(orderComponent => orderComponent.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<UnitOfMeasure>()
            .WithMany()
            .HasForeignKey(orderComponent => orderComponent.UomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(orderComponent => orderComponent.ProductionOrderId);
        builder.HasIndex(orderComponent => orderComponent.MaterialId);
    }
}

internal sealed class ProductionConfirmationConfiguration : IEntityTypeConfiguration<ProductionConfirmation>
{
    public void Configure(EntityTypeBuilder<ProductionConfirmation> builder)
    {
        builder.ToTable("Confirmations", Schemas.Production);
        builder.Property(productionConfirmation => productionConfirmation.GoodQuantity).HasPrecision(18, 6);
        builder.Property(productionConfirmation => productionConfirmation.ScrapQuantity).HasPrecision(18, 6);
        builder.Property(productionConfirmation => productionConfirmation.ReworkQuantity).HasPrecision(18, 6);
        builder.Property(productionConfirmation => productionConfirmation.LaborMinutes).HasPrecision(12, 3);
        builder.Property(productionConfirmation => productionConfirmation.ScrapReason).HasMaxLength(200);
        builder.Property(productionConfirmation => productionConfirmation.Comment).HasMaxLength(1000);
        builder.HasIndex(productionConfirmation => productionConfirmation.ScrapReasonCodeId);
        builder.Property(productionConfirmation => productionConfirmation.ConfirmedBy).HasMaxLength(256).IsRequired();
        builder.Ignore(productionConfirmation => productionConfirmation.IsReversal);
        builder
            .HasOne<OrderOperation>()
            .WithMany()
            .HasForeignKey(productionConfirmation => productionConfirmation.OperationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<WorkCenter>()
            .WithMany()
            .HasForeignKey(productionConfirmation => productionConfirmation.WorkCenterId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Operator>()
            .WithMany()
            .HasForeignKey(productionConfirmation => productionConfirmation.OperatorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Machine>()
            .WithMany()
            .HasForeignKey(productionConfirmation => productionConfirmation.MachineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductionConfirmation>()
            .WithMany()
            .HasForeignKey(productionConfirmation => productionConfirmation.ReversalOfId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(productionConfirmation => productionConfirmation.ProductionOrderId);
        // Production history and shift reports read confirmations by time and work center.
        builder.HasIndex(productionConfirmation => new
        {
            productionConfirmation.ConfirmedAtUtc,
            productionConfirmation.WorkCenterId
        });
    }
}

internal sealed class OrderEventConfiguration : IEntityTypeConfiguration<OrderEvent>
{
    public void Configure(EntityTypeBuilder<OrderEvent> builder)
    {
        builder.ToTable("OrderEvents", Schemas.Production);
        builder.Property(orderEvent => orderEvent.Actor).HasMaxLength(256).IsRequired();
        builder.Property(orderEvent => orderEvent.Message).HasMaxLength(1000).IsRequired();
        builder.HasIndex(orderEvent => new { orderEvent.ProductionOrderId, orderEvent.OccurredAtUtc });
        builder.HasIndex(orderEvent => orderEvent.OccurredAtUtc);
    }
}

internal sealed class OfflineActionRecordConfiguration : IEntityTypeConfiguration<OfflineActionRecord>
{
    public void Configure(EntityTypeBuilder<OfflineActionRecord> builder)
    {
        builder.ToTable("OfflineActions", Schemas.Production);
        Cfg.Auditable(builder);
        builder.Property(record => record.Kind).HasMaxLength(30).IsRequired();
        builder.Property(record => record.Actor).HasMaxLength(256).IsRequired();
        builder.Property(record => record.Message).HasMaxLength(1000);
        builder.HasIndex("TenantId", nameof(OfflineActionRecord.ClientActionId)).IsUnique();
    }
}
