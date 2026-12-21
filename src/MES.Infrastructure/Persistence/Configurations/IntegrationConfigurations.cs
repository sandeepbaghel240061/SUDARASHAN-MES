using MES.Domain.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- integration schema -------------------------------------------------------------------------

internal sealed class IntegrationConnectionConfiguration : IEntityTypeConfiguration<IntegrationConnection>
{
    public void Configure(EntityTypeBuilder<IntegrationConnection> builder)
    {
        Cfg.Coded(builder, "SystemConnections", Schemas.Integration);
        builder.Property(connection => connection.Name).HasMaxLength(200).IsRequired();
        builder.Property(connection => connection.Description).HasMaxLength(1000);
        builder.Property(connection => connection.BaseUrl).HasMaxLength(500);
        builder.Property(connection => connection.AuthHeaderName).HasMaxLength(100);
        builder.Property(connection => connection.SecretName).HasMaxLength(100);
        builder.Property(connection => connection.LastTestMessage).HasMaxLength(500);
        builder.Property(connection => connection.SystemType).HasConversion<string>().HasMaxLength(20);
        builder.Property(connection => connection.AuthMode).HasConversion<string>().HasMaxLength(20);
    }
}

internal sealed class IntegrationFlowConfiguration : IEntityTypeConfiguration<IntegrationFlow>
{
    public void Configure(EntityTypeBuilder<IntegrationFlow> builder)
    {
        builder.ToTable("Flows", Schemas.Integration);
        Cfg.Auditable(builder);
        builder.Property(flow => flow.Name).HasMaxLength(200).IsRequired();
        builder.Property(flow => flow.RelativeUrl).HasMaxLength(300);
        builder.Property(flow => flow.HttpMethod).HasMaxLength(10).IsRequired();
        builder.Property(flow => flow.Direction).HasConversion<string>().HasMaxLength(20);
        builder.Property(flow => flow.EntityType).HasConversion<string>().HasMaxLength(50);
        // One flow per connection, direction and kind of data: the flow IS the subscription.
        builder
            .HasIndex(flow => new { flow.TenantId, flow.ConnectionId, flow.Direction, flow.EntityType })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder
            .HasOne<IntegrationConnection>()
            .WithMany()
            .HasForeignKey(flow => flow.ConnectionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(flow => flow.Fields)
            .WithOne()
            .HasForeignKey(field => field.FlowId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(flow => flow.Fields).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class IntegrationFlowFieldConfiguration : IEntityTypeConfiguration<IntegrationFlowField>
{
    public void Configure(EntityTypeBuilder<IntegrationFlowField> builder)
    {
        builder.ToTable("FlowFields", Schemas.Integration);
        builder.Property(field => field.SourcePath).HasMaxLength(200).IsRequired();
        builder.Property(field => field.TargetField).HasMaxLength(200).IsRequired();
        builder.Property(field => field.DefaultValue).HasMaxLength(500);
        builder.Property(field => field.LookupTable).HasMaxLength(2000);
        builder.Property(field => field.Transform).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(field => new { field.FlowId, field.Sequence });
    }
}

internal sealed class IntegrationMessageConfiguration : IEntityTypeConfiguration<IntegrationMessage>
{
    public void Configure(EntityTypeBuilder<IntegrationMessage> builder)
    {
        builder.ToTable("Messages", Schemas.Integration);
        Cfg.Auditable(builder);
        builder.Property(message => message.EventType).HasMaxLength(100).IsRequired();
        builder.Property(message => message.BusinessKey).HasMaxLength(100);
        builder.Property(message => message.IdempotencyKey).HasMaxLength(200);
        builder.Property(message => message.Payload).IsRequired();
        builder.Property(message => message.ErrorMessage).HasMaxLength(2000);
        builder.Property(message => message.ResultReference).HasMaxLength(200);
        builder.Property(message => message.ContentHash).HasMaxLength(64);
        builder.Property(message => message.Direction).HasConversion<string>().HasMaxLength(20);
        builder.Property(message => message.EntityType).HasConversion<string>().HasMaxLength(50);
        builder.Property(message => message.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(message => new { message.TenantId, message.Status, message.NextAttemptAtUtc });
        builder.HasIndex(message => new { message.TenantId, message.ConnectionId, message.ReceivedAtUtc });
        builder.HasIndex(message => new { message.TenantId, message.BusinessKey });
        // The same inbound message id from the same connection is processed once.
        builder
            .HasIndex(message => new { message.TenantId, message.ConnectionId, message.Direction, message.IdempotencyKey })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedNotNullFilterToken("IdempotencyKey"));
        builder
            .HasOne<IntegrationConnection>()
            .WithMany()
            .HasForeignKey(message => message.ConnectionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
