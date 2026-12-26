using MES.Domain.Machines;
using MES.Domain.Notifications;
using MES.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Machine = MES.Domain.Organization.Machine;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- machine schema: configuration --------------------------------------------------------------

internal sealed class EdgeGatewayConfiguration : IEntityTypeConfiguration<EdgeGateway>
{
    public void Configure(EntityTypeBuilder<EdgeGateway> builder)
    {
        Cfg.Coded(builder, "EdgeGateways", Schemas.Machine);
        builder.Property(edgeGateway => edgeGateway.Name).HasMaxLength(200).IsRequired();
        builder.Property(edgeGateway => edgeGateway.Description).HasMaxLength(1000);
        builder.Property(edgeGateway => edgeGateway.KeyHash).HasMaxLength(128);
        builder.Property(edgeGateway => edgeGateway.IntegratorMode).HasMaxLength(20);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(edgeGateway => edgeGateway.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class MachineConnectionConfiguration : IEntityTypeConfiguration<MachineConnection>
{
    public void Configure(EntityTypeBuilder<MachineConnection> builder)
    {
        Cfg.Coded(builder, "Connections", Schemas.Machine);
        builder.Property(machineConnection => machineConnection.Name).HasMaxLength(200).IsRequired();
        builder.Property(machineConnection => machineConnection.Endpoint).HasMaxLength(300).IsRequired();
        builder.Property(machineConnection => machineConnection.OptionsJson).HasMaxLength(4000);
        builder
            .HasOne<Machine>()
            .WithMany()
            .HasForeignKey(machineConnection => machineConnection.MachineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<EdgeGateway>()
            .WithMany()
            .HasForeignKey(machineConnection => machineConnection.EdgeGatewayId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(machineConnection => machineConnection.MachineId);
        builder.HasIndex(machineConnection => machineConnection.EdgeGatewayId);

        builder
            .HasMany(machineConnection => machineConnection.Tags)
            .WithOne()
            .HasForeignKey(machineTag => machineTag.ConnectionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasMany(machineConnection => machineConnection.AlarmRules)
            .WithOne()
            .HasForeignKey(alarmRule => alarmRule.ConnectionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasMany(machineConnection => machineConnection.Handshakes)
            .WithOne()
            .HasForeignKey(handshakeRule => handshakeRule.ConnectionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(machineConnection => machineConnection.Tags)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder
            .Navigation(machineConnection => machineConnection.AlarmRules)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder
            .Navigation(machineConnection => machineConnection.Handshakes)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class MachineTagConfiguration : IEntityTypeConfiguration<MachineTag>
{
    public void Configure(EntityTypeBuilder<MachineTag> builder)
    {
        builder.ToTable("Tags", Schemas.Machine);
        Cfg.Auditable(builder);
        builder.Property(machineTag => machineTag.Code).HasMaxLength(50).IsRequired();
        builder.Property(machineTag => machineTag.Name).HasMaxLength(200).IsRequired();
        builder.Property(machineTag => machineTag.Address).HasMaxLength(300).IsRequired();
        builder.Property(machineTag => machineTag.EngineeringUnit).HasMaxLength(20);
        builder.Property(machineTag => machineTag.PointGroup).HasMaxLength(50);
        builder.Property(machineTag => machineTag.ScaleFactor).HasPrecision(18, 6);
        builder.Property(machineTag => machineTag.Offset).HasPrecision(18, 6);
        builder.Property(machineTag => machineTag.Deadband).HasPrecision(18, 6);
        builder.Ignore(machineTag => machineTag.IsReadable);
        builder.Ignore(machineTag => machineTag.IsWritable);
        builder
            .HasIndex(machineTag => new { machineTag.ConnectionId, machineTag.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class AlarmRuleConfiguration : IEntityTypeConfiguration<AlarmRule>
{
    public void Configure(EntityTypeBuilder<AlarmRule> builder)
    {
        builder.ToTable("AlarmRules", Schemas.Machine);
        Cfg.Auditable(builder);
        builder.Property(alarmRule => alarmRule.Code).HasMaxLength(50).IsRequired();
        builder.Property(alarmRule => alarmRule.Threshold).HasMaxLength(100).IsRequired();
        builder.Property(alarmRule => alarmRule.Message).HasMaxLength(500).IsRequired();
        builder
            .HasOne<MachineTag>()
            .WithMany()
            .HasForeignKey(alarmRule => alarmRule.TagId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(alarmRule => new { alarmRule.ConnectionId, alarmRule.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class HandshakeRuleConfiguration : IEntityTypeConfiguration<HandshakeRule>
{
    public void Configure(EntityTypeBuilder<HandshakeRule> builder)
    {
        builder.ToTable("Handshakes", Schemas.Machine);
        Cfg.Auditable(builder);
        builder.Property(handshakeRule => handshakeRule.Code).HasMaxLength(50).IsRequired();
        builder.Property(handshakeRule => handshakeRule.TriggerValue).HasMaxLength(100).IsRequired();
        builder.Property(handshakeRule => handshakeRule.SuccessValue).HasMaxLength(100).IsRequired();
        builder.Property(handshakeRule => handshakeRule.FailureValue).HasMaxLength(100).IsRequired();
        builder
            .HasOne<MachineTag>()
            .WithMany()
            .HasForeignKey(handshakeRule => handshakeRule.TriggerTagId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<MachineTag>()
            .WithMany()
            .HasForeignKey(handshakeRule => handshakeRule.AcknowledgeTagId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(handshakeRule => new { handshakeRule.ConnectionId, handshakeRule.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

// ---- machine schema: runtime (high volume, not copied into the audit trail) --------------------

internal sealed class EdgeGatewayStatusConfiguration : IEntityTypeConfiguration<EdgeGatewayStatus>
{
    public void Configure(EntityTypeBuilder<EdgeGatewayStatus> builder)
    {
        builder.ToTable("GatewayStatus", Schemas.Machine);
        builder.Property(edgeGatewayStatus => edgeGatewayStatus.AgentVersion).HasMaxLength(50);
        builder.Property(edgeGatewayStatus => edgeGatewayStatus.HostName).HasMaxLength(200);
        builder
            .HasOne<EdgeGateway>()
            .WithOne()
            .HasForeignKey<EdgeGatewayStatus>(edgeGatewayStatus => edgeGatewayStatus.Id)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ConnectionStatusConfiguration : IEntityTypeConfiguration<ConnectionStatus>
{
    public void Configure(EntityTypeBuilder<ConnectionStatus> builder)
    {
        builder.ToTable("ConnectionStatus", Schemas.Machine);
        builder.Property(connectionStatus => connectionStatus.LastError).HasMaxLength(1000);
        builder
            .HasOne<MachineConnection>()
            .WithOne()
            .HasForeignKey<ConnectionStatus>(connectionStatus => connectionStatus.Id)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(connectionStatus => connectionStatus.MachineId);
    }
}

internal sealed class TagSnapshotConfiguration : IEntityTypeConfiguration<TagSnapshot>
{
    public void Configure(EntityTypeBuilder<TagSnapshot> builder)
    {
        builder.ToTable("TagValues", Schemas.Machine);
        builder.Property(tagSnapshot => tagSnapshot.Value).HasMaxLength(1000);
        builder.Property(tagSnapshot => tagSnapshot.NumericValue).HasPrecision(28, 8);
        builder
            .HasOne<MachineTag>()
            .WithOne()
            .HasForeignKey<TagSnapshot>(tagSnapshot => tagSnapshot.Id)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(tagSnapshot => tagSnapshot.ConnectionId);
        builder.HasIndex(tagSnapshot => tagSnapshot.MachineId);
    }
}

internal sealed class TagSampleConfiguration : IEntityTypeConfiguration<TagSample>
{
    public void Configure(EntityTypeBuilder<TagSample> builder)
    {
        builder.ToTable("TagHistory", Schemas.Machine);
        builder.Property(tagSample => tagSample.Value).HasMaxLength(1000).IsRequired();
        builder.Property(tagSample => tagSample.NumericValue).HasPrecision(28, 8);
        builder.HasIndex(tagSample => new { tagSample.TagId, tagSample.TimestampUtc });
        builder.HasIndex(tagSample => new { tagSample.TenantId, tagSample.TimestampUtc });
    }
}

internal sealed class MachineStatusConfiguration : IEntityTypeConfiguration<MachineStatus>
{
    public void Configure(EntityTypeBuilder<MachineStatus> builder)
    {
        builder.ToTable("MachineStatus", Schemas.Machine);
        builder.Property(machineStatus => machineStatus.LastCycleTimeSeconds).HasPrecision(18, 4);
        builder
            .HasOne<Machine>()
            .WithOne()
            .HasForeignKey<MachineStatus>(machineStatus => machineStatus.Id)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class MachineStateRecordConfiguration : IEntityTypeConfiguration<MachineStateRecord>
{
    public void Configure(EntityTypeBuilder<MachineStateRecord> builder)
    {
        builder.ToTable("StateHistory", Schemas.Machine);
        builder
            .HasOne<Machine>()
            .WithMany()
            .HasForeignKey(machineStateRecord => machineStateRecord.MachineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(machineStateRecord => new { machineStateRecord.MachineId, machineStateRecord.StartUtc });
    }
}

internal sealed class MachineAlarmConfiguration : IEntityTypeConfiguration<MachineAlarm>
{
    public void Configure(EntityTypeBuilder<MachineAlarm> builder)
    {
        builder.ToTable("Alarms", Schemas.Machine);
        builder.Property(machineAlarm => machineAlarm.Code).HasMaxLength(50).IsRequired();
        builder.Property(machineAlarm => machineAlarm.Message).HasMaxLength(500).IsRequired();
        builder.Property(machineAlarm => machineAlarm.TriggerValue).HasMaxLength(100).IsRequired();
        builder.Property(machineAlarm => machineAlarm.AcknowledgedBy).HasMaxLength(256);
        builder.Ignore(machineAlarm => machineAlarm.IsActive);
        builder
            .HasOne<AlarmRule>()
            .WithMany()
            .HasForeignKey(machineAlarm => machineAlarm.AlarmRuleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Machine>()
            .WithMany()
            .HasForeignKey(machineAlarm => machineAlarm.MachineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(machineAlarm => new { machineAlarm.MachineId, machineAlarm.RaisedAtUtc });
        builder.HasIndex(machineAlarm => new { machineAlarm.AlarmRuleId, machineAlarm.ClearedAtUtc });
    }
}

internal sealed class MachineEventConfiguration : IEntityTypeConfiguration<MachineEvent>
{
    public void Configure(EntityTypeBuilder<MachineEvent> builder)
    {
        builder.ToTable("Events", Schemas.Machine);
        builder.Property(machineEvent => machineEvent.Message).HasMaxLength(1000).IsRequired();
        builder.HasIndex(machineEvent => new { machineEvent.MachineId, machineEvent.OccurredAtUtc });
        builder.HasIndex(machineEvent => new { machineEvent.TenantId, machineEvent.OccurredAtUtc });
    }
}

internal sealed class TagWriteCommandConfiguration : IEntityTypeConfiguration<TagWriteCommand>
{
    public void Configure(EntityTypeBuilder<TagWriteCommand> builder)
    {
        builder.ToTable("WriteCommands", Schemas.Machine);
        builder.Property(tagWriteCommand => tagWriteCommand.Value).HasMaxLength(1000).IsRequired();
        builder.Property(tagWriteCommand => tagWriteCommand.Reason).HasMaxLength(500).IsRequired();
        builder.Property(tagWriteCommand => tagWriteCommand.RequestedBy).HasMaxLength(256).IsRequired();
        builder.Property(tagWriteCommand => tagWriteCommand.Error).HasMaxLength(1000);
        builder.Ignore(tagWriteCommand => tagWriteCommand.IsOpen);
        builder
            .HasOne<MachineTag>()
            .WithMany()
            .HasForeignKey(tagWriteCommand => tagWriteCommand.TagId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(tagWriteCommand => new { tagWriteCommand.EdgeGatewayId, tagWriteCommand.Status });
        builder.HasIndex(tagWriteCommand => new { tagWriteCommand.MachineId, tagWriteCommand.RequestedAtUtc });
    }
}

internal sealed class EdgeBatchReceiptConfiguration : IEntityTypeConfiguration<EdgeBatchReceipt>
{
    public void Configure(EntityTypeBuilder<EdgeBatchReceipt> builder)
    {
        builder.ToTable("GatewayBatches", Schemas.Machine);
        builder.HasIndex(edgeBatchReceipt => new { edgeBatchReceipt.EdgeGatewayId, edgeBatchReceipt.BatchId }).IsUnique();
        builder.HasIndex(edgeBatchReceipt => edgeBatchReceipt.ReceivedAtUtc);
    }
}

// ---- automation schema: Andon ------------------------------------------------------------------

internal sealed class AndonCallConfiguration : IEntityTypeConfiguration<AndonCall>
{
    public void Configure(EntityTypeBuilder<AndonCall> builder)
    {
        builder.ToTable("AndonCalls", Schemas.Automation);
        Cfg.Auditable(builder);
        builder.Property(andonCall => andonCall.Number).HasMaxLength(30).IsRequired();
        builder.Property(andonCall => andonCall.Message).HasMaxLength(500).IsRequired();
        builder.Property(andonCall => andonCall.RaisedBy).HasMaxLength(256).IsRequired();
        builder.Property(andonCall => andonCall.AcknowledgedBy).HasMaxLength(256);
        builder.Property(andonCall => andonCall.ResolvedBy).HasMaxLength(256);
        builder.Property(andonCall => andonCall.Resolution).HasMaxLength(1000);
        builder.Ignore(andonCall => andonCall.IsOpen);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(andonCall => andonCall.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProductionLine>()
            .WithMany()
            .HasForeignKey(andonCall => andonCall.ProductionLineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<WorkCenter>()
            .WithMany()
            .HasForeignKey(andonCall => andonCall.WorkCenterId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Machine>()
            .WithMany()
            .HasForeignKey(andonCall => andonCall.MachineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(andonCall => new { andonCall.TenantId, andonCall.Number })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(andonCall => new { andonCall.TenantId, andonCall.Status });
        builder.HasIndex(andonCall => new { andonCall.PlantId, andonCall.RaisedAtUtc });
    }
}

internal sealed class AndonEscalationRuleConfiguration : IEntityTypeConfiguration<AndonEscalationRule>
{
    public void Configure(EntityTypeBuilder<AndonEscalationRule> builder)
    {
        builder.ToTable("AndonEscalationRules", Schemas.Automation);
        Cfg.Auditable(builder);
        builder.Property(andonEscalationRule => andonEscalationRule.RoleName).HasMaxLength(256).IsRequired();
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(andonEscalationRule => andonEscalationRule.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(andonEscalationRule => new
        {
            andonEscalationRule.TenantId,
            andonEscalationRule.Category,
            andonEscalationRule.Level
        });
    }
}

// ---- notification schema -----------------------------------------------------------------------

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<UserNotification>
{
    public void Configure(EntityTypeBuilder<UserNotification> builder)
    {
        builder.ToTable("Notifications", Schemas.Notification);
        builder.Property(notification => notification.Title).HasMaxLength(200).IsRequired();
        builder.Property(notification => notification.Message).HasMaxLength(2000).IsRequired();
        builder.Property(notification => notification.Link).HasMaxLength(500);
        builder.Property(notification => notification.SourceType).HasMaxLength(50).IsRequired();
        builder.Property(notification => notification.EmailError).HasMaxLength(500);
        builder.Ignore(notification => notification.IsWaitingForEmail);
        builder.HasIndex(notification => new { notification.EmailRequested, notification.EmailSentAtUtc });
        builder.HasIndex(notification => new { notification.UserId, notification.ReadAtUtc, notification.CreatedAtUtc });
    }
}

// ---- machine schema: action groups (Machine Integrator) ----------------------------------------

internal sealed class ActionGroupConfiguration : IEntityTypeConfiguration<ActionGroup>
{
    public void Configure(EntityTypeBuilder<ActionGroup> builder)
    {
        Cfg.Coded(builder, "ActionGroups", Schemas.Machine);
        builder.Property(actionGroup => actionGroup.Name).HasMaxLength(200).IsRequired();
        builder.Property(actionGroup => actionGroup.Comment).HasMaxLength(1000);
        builder.Property(actionGroup => actionGroup.IntervalCondition).HasMaxLength(1000);
        builder.Property(actionGroup => actionGroup.ChangeCondition).HasMaxLength(1000);
        builder.Ignore(actionGroup => actionGroup.HasAnyTrigger);
        builder
            .HasOne<EdgeGateway>()
            .WithMany()
            .HasForeignKey(actionGroup => actionGroup.EdgeGatewayId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(actionGroup => actionGroup.EdgeGatewayId);
        builder
            .HasMany(actionGroup => actionGroup.Points)
            .WithOne()
            .HasForeignKey(actionGroupPoint => actionGroupPoint.ActionGroupId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasMany(actionGroup => actionGroup.Actions)
            .WithOne()
            .HasForeignKey(actionDefinition => actionDefinition.ActionGroupId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(actionGroup => actionGroup.Points).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(actionGroup => actionGroup.Actions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ActionGroupPointConfiguration : IEntityTypeConfiguration<ActionGroupPoint>
{
    public void Configure(EntityTypeBuilder<ActionGroupPoint> builder)
    {
        builder.ToTable("ActionGroupPoints", Schemas.Machine);
        Cfg.Auditable(builder);
        builder
            .HasOne<MachineTag>()
            .WithMany()
            .HasForeignKey(actionGroupPoint => actionGroupPoint.TagId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasIndex(actionGroupPoint => new { actionGroupPoint.ActionGroupId, actionGroupPoint.TagId })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(actionGroupPoint => actionGroupPoint.TagId);
    }
}

internal sealed class ActionDefinitionConfiguration : IEntityTypeConfiguration<ActionDefinition>
{
    public void Configure(EntityTypeBuilder<ActionDefinition> builder)
    {
        builder.ToTable("Actions", Schemas.Machine);
        Cfg.Auditable(builder);
        builder.Property(actionDefinition => actionDefinition.Code).HasMaxLength(50).IsRequired();
        builder.Property(actionDefinition => actionDefinition.Name).HasMaxLength(200).IsRequired();
        builder.Property(actionDefinition => actionDefinition.Comment).HasMaxLength(1000);
        builder.Property(actionDefinition => actionDefinition.SynchronizationQueue).HasMaxLength(50);
        builder.Property(actionDefinition => actionDefinition.ParametersJson).HasMaxLength(4000).IsRequired();
        builder
            .HasIndex(actionDefinition => new { actionDefinition.ActionGroupId, actionDefinition.Code })
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class ActionExecutionConfiguration : IEntityTypeConfiguration<ActionExecution>
{
    public void Configure(EntityTypeBuilder<ActionExecution> builder)
    {
        builder.ToTable("ActionExecutions", Schemas.Machine);
        builder.Property(actionExecution => actionExecution.ActionCode).HasMaxLength(50).IsRequired();
        builder.Property(actionExecution => actionExecution.GroupCode).HasMaxLength(50).IsRequired();
        builder.Property(actionExecution => actionExecution.QueueName).HasMaxLength(50);
        builder.Property(actionExecution => actionExecution.SnapshotJson).IsRequired();
        builder.Property(actionExecution => actionExecution.Error).HasMaxLength(1000);
        builder.Property(actionExecution => actionExecution.Result).HasMaxLength(500);
        builder.Ignore(actionExecution => actionExecution.IsFinished);
        // The processor looks for due work by status and time; the monitor lists by group and creation time.
        builder.HasIndex(actionExecution => new { actionExecution.Status, actionExecution.NextAttemptAtUtc });
        builder.HasIndex(actionExecution => new { actionExecution.ActionGroupId, actionExecution.CreatedAtUtc });
        builder.HasIndex(actionExecution => new { actionExecution.TenantId, actionExecution.CreatedAtUtc });
    }
}

internal sealed class ActionGroupStateConfiguration : IEntityTypeConfiguration<ActionGroupState>
{
    public void Configure(EntityTypeBuilder<ActionGroupState> builder)
    {
        builder.ToTable("ActionGroupState", Schemas.Machine);
        builder.Property(actionGroupState => actionGroupState.LastConditionError).HasMaxLength(500);
        builder
            .HasOne<ActionGroup>()
            .WithOne()
            .HasForeignKey<ActionGroupState>(actionGroupState => actionGroupState.Id)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
