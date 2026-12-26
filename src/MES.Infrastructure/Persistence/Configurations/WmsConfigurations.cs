using MES.Domain.Wms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- wms schema (deliveries, warehouse tasks, pick lists, rules, cycle counts) --------------------------------

internal sealed class InboundDeliveryConfiguration : IEntityTypeConfiguration<InboundDelivery>
{
    public void Configure(EntityTypeBuilder<InboundDelivery> builder)
    {
        builder.ToTable("InboundDeliveries", Schemas.Wms);
        Cfg.Auditable(builder);
        builder.Property(delivery => delivery.DeliveryNumber).HasMaxLength(50).IsRequired();
        builder.Property(delivery => delivery.SupplierName).HasMaxLength(200);
        builder.Property(delivery => delivery.ReferenceNumber).HasMaxLength(100);
        builder.Property(delivery => delivery.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex("TenantId", nameof(InboundDelivery.DeliveryNumber)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(delivery => delivery.Status);
    }
}

internal sealed class InboundDeliveryLineConfiguration : IEntityTypeConfiguration<InboundDeliveryLine>
{
    public void Configure(EntityTypeBuilder<InboundDeliveryLine> builder)
    {
        builder.ToTable("InboundDeliveryLines", Schemas.Wms);
        Cfg.Auditable(builder);
        builder.Property(line => line.ExpectedQuantity).HasPrecision(18, 6);
        builder.Property(line => line.ReceivedQuantity).HasPrecision(18, 6);
        builder.HasOne<InboundDelivery>().WithMany().HasForeignKey(line => line.DeliveryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(line => line.DeliveryId);
    }
}

internal sealed class WarehouseTaskConfiguration : IEntityTypeConfiguration<WarehouseTask>
{
    public void Configure(EntityTypeBuilder<WarehouseTask> builder)
    {
        builder.ToTable("WarehouseTasks", Schemas.Wms);
        Cfg.Auditable(builder);
        builder.Property(task => task.TaskNumber).HasMaxLength(50).IsRequired();
        builder.Property(task => task.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(task => task.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(task => task.Quantity).HasPrecision(18, 6);
        builder.Property(task => task.SourceReference).HasMaxLength(100);
        builder.Property(task => task.AssignedTo).HasMaxLength(256);
        builder.Property(task => task.CompletedBy).HasMaxLength(256);
        builder.Property(task => task.Notes).HasMaxLength(500);
        builder.HasIndex("TenantId", nameof(WarehouseTask.TaskNumber)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(task => new { task.Status, task.Type });
        builder.HasIndex(task => task.PickListId);
    }
}

internal sealed class PickListConfiguration : IEntityTypeConfiguration<PickList>
{
    public void Configure(EntityTypeBuilder<PickList> builder)
    {
        builder.ToTable("PickLists", Schemas.Wms);
        Cfg.Auditable(builder);
        builder.Property(list => list.PickListNumber).HasMaxLength(50).IsRequired();
        builder.Property(list => list.OrderNumber).HasMaxLength(50);
        builder.Property(list => list.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(list => list.ShortQuantity).HasPrecision(18, 6);
        builder.HasIndex("TenantId", nameof(PickList.PickListNumber)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(list => list.ProductionOrderId);
    }
}

internal sealed class PutawayRuleConfiguration : IEntityTypeConfiguration<PutawayRule>
{
    public void Configure(EntityTypeBuilder<PutawayRule> builder)
    {
        builder.ToTable("PutawayRules", Schemas.Wms);
        Cfg.Auditable(builder);
        builder.HasIndex(rule => new { rule.MaterialId, rule.Priority });
    }
}

internal sealed class ReplenishmentRuleConfiguration : IEntityTypeConfiguration<ReplenishmentRule>
{
    public void Configure(EntityTypeBuilder<ReplenishmentRule> builder)
    {
        builder.ToTable("ReplenishmentRules", Schemas.Wms);
        Cfg.Auditable(builder);
        builder.Property(rule => rule.MinimumQuantity).HasPrecision(18, 6);
        builder.Property(rule => rule.MaximumQuantity).HasPrecision(18, 6);
        builder.HasIndex(rule => new { rule.MaterialId, rule.TargetLocationId });
    }
}

internal sealed class CountSessionConfiguration : IEntityTypeConfiguration<CountSession>
{
    public void Configure(EntityTypeBuilder<CountSession> builder)
    {
        builder.ToTable("CountSessions", Schemas.Wms);
        Cfg.Auditable(builder);
        builder.Property(session => session.SessionNumber).HasMaxLength(50).IsRequired();
        builder.Property(session => session.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(session => session.TolerancePercent).HasPrecision(9, 4);
        builder.Property(session => session.PostedBy).HasMaxLength(256);
        builder.HasIndex("TenantId", nameof(CountSession.SessionNumber)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class CountLineConfiguration : IEntityTypeConfiguration<CountLine>
{
    public void Configure(EntityTypeBuilder<CountLine> builder)
    {
        builder.ToTable("CountLines", Schemas.Wms);
        Cfg.Auditable(builder);
        builder.Property(line => line.BookQuantity).HasPrecision(18, 6);
        builder.Property(line => line.CountedQuantity).HasPrecision(18, 6);
        builder.Property(line => line.CountedBy).HasMaxLength(256);
        builder.HasOne<CountSession>().WithMany().HasForeignKey(line => line.SessionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(line => line.SessionId);
    }
}
