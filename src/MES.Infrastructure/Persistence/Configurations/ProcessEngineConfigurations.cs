using MES.Domain.Organization;
using MES.Domain.ProcessEngine;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- processengine schema: process builder, workflow engine and rule engine ----------------------

internal sealed class ProcessDefinitionConfiguration : IEntityTypeConfiguration<ProcessDefinition>
{
    public void Configure(EntityTypeBuilder<ProcessDefinition> builder)
    {
        Cfg.Coded(builder, "ProcessDefinitions", Schemas.ProcessEngine);
        builder.Property(definition => definition.Name).HasMaxLength(200).IsRequired();
        builder.Property(definition => definition.Description).HasMaxLength(2000);
        builder.Property(definition => definition.Category).HasMaxLength(100);
        builder.HasIndex(definition => new { definition.TenantId, definition.IsTemplate });
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(definition => definition.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(definition => definition.Versions)
            .WithOne()
            .HasForeignKey(version => version.ProcessDefinitionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(definition => definition.Versions).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(definition => definition.ActiveVersion);
        builder.Ignore(definition => definition.Draft);
    }
}

internal sealed class ProcessDefinitionVersionConfiguration : IEntityTypeConfiguration<ProcessDefinitionVersion>
{
    public void Configure(EntityTypeBuilder<ProcessDefinitionVersion> builder)
    {
        builder.ToTable("ProcessDefinitionVersions", Schemas.ProcessEngine);
        // The design JSON has no fixed upper size (text on PostgreSQL, nvarchar(max) on SQL Server).
        builder.Property(version => version.GraphJson).IsRequired();
        builder.Property(version => version.ChangeNote).HasMaxLength(1000);
        builder.Property(version => version.ReleaseNote).HasMaxLength(1000);
        builder.Property(version => version.LastEditedBy).HasMaxLength(256).IsRequired();
        builder.Property(version => version.ReleasedBy).HasMaxLength(256);
        builder.HasIndex(version => new { version.ProcessDefinitionId, version.VersionNumber }).IsUnique();
    }
}

internal sealed class ProcessTriggerConfiguration : IEntityTypeConfiguration<ProcessTrigger>
{
    public void Configure(EntityTypeBuilder<ProcessTrigger> builder)
    {
        builder.ToTable("ProcessTriggers", Schemas.ProcessEngine);
        Cfg.Auditable(builder);
        builder.Property(trigger => trigger.EventName).HasMaxLength(100);
        builder.Property(trigger => trigger.ConditionExpression).HasMaxLength(2000);
        builder.Property(trigger => trigger.InputJson).HasMaxLength(4000);
        builder.Property(trigger => trigger.LastResult).HasMaxLength(500);
        builder.HasIndex(trigger => new { trigger.TenantId, trigger.Kind, trigger.IsActive, trigger.NextRunAtUtc });
        builder.HasIndex(trigger => new { trigger.TenantId, trigger.EventName });
        builder
            .HasOne<ProcessDefinition>()
            .WithMany()
            .HasForeignKey(trigger => trigger.ProcessDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ProcessInstanceConfiguration : IEntityTypeConfiguration<ProcessInstance>
{
    public void Configure(EntityTypeBuilder<ProcessInstance> builder)
    {
        builder.ToTable("ProcessInstances", Schemas.ProcessEngine);
        builder.Property(instance => instance.Number).HasMaxLength(50).IsRequired();
        builder.Property(instance => instance.ProcessCode).HasMaxLength(50).IsRequired();
        builder.Property(instance => instance.ProcessName).HasMaxLength(200).IsRequired();
        builder.Property(instance => instance.BusinessKey).HasMaxLength(200);
        builder.Property(instance => instance.VariablesJson).IsRequired();
        builder.Property(instance => instance.StateJson).IsRequired();
        builder.Property(instance => instance.StartedBy).HasMaxLength(256).IsRequired();
        builder.Property(instance => instance.ErrorMessage).HasMaxLength(2000);
        builder.Property(instance => instance.FailedNodeId).HasMaxLength(50);
        builder.Property(instance => instance.CancelledBy).HasMaxLength(256);
        builder.Property(instance => instance.CancelReason).HasMaxLength(500);
        builder.HasIndex(instance => new { instance.TenantId, instance.Number }).IsUnique();
        builder.HasIndex(instance => new { instance.TenantId, instance.Status, instance.StartedAtUtc });
        builder.HasIndex(instance => new { instance.TenantId, instance.ProcessDefinitionId, instance.StartedAtUtc });
        builder.HasIndex(instance => new { instance.TenantId, instance.BusinessKey });
        builder.HasIndex(instance => instance.ParentInstanceId);
        builder
            .HasOne<ProcessDefinition>()
            .WithMany()
            .HasForeignKey(instance => instance.ProcessDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ProcessDefinitionVersion>()
            .WithMany()
            .HasForeignKey(instance => instance.ProcessDefinitionVersionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(instance => instance.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ProcessStepRecordConfiguration : IEntityTypeConfiguration<ProcessStepRecord>
{
    public void Configure(EntityTypeBuilder<ProcessStepRecord> builder)
    {
        builder.ToTable("ProcessStepRecords", Schemas.ProcessEngine);
        builder.Property(step => step.NodeId).HasMaxLength(50).IsRequired();
        builder.Property(step => step.NodeName).HasMaxLength(200).IsRequired();
        builder.Property(step => step.ActivityType).HasMaxLength(100).IsRequired();
        builder.Property(step => step.OutcomeName).HasMaxLength(100);
        builder.Property(step => step.Message).HasMaxLength(2000);
        builder.Property(step => step.Actor).HasMaxLength(256).IsRequired();
        builder.HasIndex(step => new { step.ProcessInstanceId, step.Sequence }).IsUnique();
        builder.HasIndex(step => new { step.TenantId, step.FinishedAtUtc });
        builder
            .HasOne<ProcessInstance>()
            .WithMany()
            .HasForeignKey(step => step.ProcessInstanceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ProcessTaskConfiguration : IEntityTypeConfiguration<ProcessTask>
{
    public void Configure(EntityTypeBuilder<ProcessTask> builder)
    {
        builder.ToTable("ProcessTasks", Schemas.ProcessEngine);
        Cfg.Auditable(builder);
        builder.Property(task => task.InstanceNumber).HasMaxLength(50).IsRequired();
        builder.Property(task => task.NodeId).HasMaxLength(50).IsRequired();
        builder.Property(task => task.TokenId).HasMaxLength(50).IsRequired();
        builder.Property(task => task.Title).HasMaxLength(200).IsRequired();
        builder.Property(task => task.Instructions).HasMaxLength(2000);
        builder.Property(task => task.AssignedRole).HasMaxLength(100);
        builder.Property(task => task.InputVariable).HasMaxLength(100);
        builder.Property(task => task.InputPattern).HasMaxLength(500);
        builder.Property(task => task.EscalationRole).HasMaxLength(100);
        builder.Property(task => task.EventName).HasMaxLength(100);
        builder.Property(task => task.CorrelationKey).HasMaxLength(200);
        builder.Property(task => task.InstanceStartedBy).HasMaxLength(256).IsRequired();
        builder.Property(task => task.Outcome).HasMaxLength(100);
        builder.Property(task => task.ResultValue).HasMaxLength(2000);
        builder.Property(task => task.Comment).HasMaxLength(2000);
        builder.Property(task => task.CompletedBy).HasMaxLength(256);
        builder.HasIndex(task => new { task.TenantId, task.Status, task.Kind, task.DueAtUtc });
        builder.HasIndex(task => new { task.TenantId, task.Status, task.AssignedRole });
        builder.HasIndex(task => new { task.TenantId, task.Status, task.EventName, task.CorrelationKey });
        builder.HasIndex(task => task.ProcessInstanceId);
        builder.HasIndex(task => task.ChildInstanceId);
        builder
            .HasOne<ProcessInstance>()
            .WithMany()
            .HasForeignKey(task => task.ProcessInstanceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BusinessRuleConfiguration : IEntityTypeConfiguration<BusinessRule>
{
    public void Configure(EntityTypeBuilder<BusinessRule> builder)
    {
        Cfg.Coded(builder, "BusinessRules", Schemas.ProcessEngine);
        builder.Property(rule => rule.Name).HasMaxLength(200).IsRequired();
        builder.Property(rule => rule.Description).HasMaxLength(2000);
        builder.Property(rule => rule.TriggerPoint).HasMaxLength(100).IsRequired();
        builder.Property(rule => rule.ConditionExpression).HasMaxLength(2000).IsRequired();
        builder.Property(rule => rule.Message).HasMaxLength(500).IsRequired();
        builder.Property(rule => rule.ActionTarget).HasMaxLength(100);
        builder.Property(rule => rule.LastEditedBy).HasMaxLength(256).IsRequired();
        builder.Property(rule => rule.ActivatedBy).HasMaxLength(256);
        builder.HasIndex(rule => new { rule.TenantId, rule.TriggerPoint, rule.Status, rule.Priority });
        builder
            .HasOne<Plant>()
            .WithMany()
            .HasForeignKey(rule => rule.PlantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class RuleEvaluationRecordConfiguration : IEntityTypeConfiguration<RuleEvaluationRecord>
{
    public void Configure(EntityTypeBuilder<RuleEvaluationRecord> builder)
    {
        builder.ToTable("RuleEvaluations", Schemas.ProcessEngine);
        builder.Property(evaluation => evaluation.RuleCode).HasMaxLength(50).IsRequired();
        builder.Property(evaluation => evaluation.TriggerPoint).HasMaxLength(100).IsRequired();
        builder.Property(evaluation => evaluation.EntityType).HasMaxLength(100);
        builder.Property(evaluation => evaluation.EntityReference).HasMaxLength(200);
        builder.Property(evaluation => evaluation.Message).HasMaxLength(1000).IsRequired();
        builder.Property(evaluation => evaluation.FactsJson).HasMaxLength(8000).IsRequired();
        builder.Property(evaluation => evaluation.Result).HasMaxLength(500);
        builder.Property(evaluation => evaluation.Actor).HasMaxLength(256).IsRequired();
        builder.HasIndex(evaluation => new { evaluation.TenantId, evaluation.EvaluatedAtUtc });
        builder.HasIndex(evaluation => new { evaluation.TenantId, evaluation.RuleCode, evaluation.EvaluatedAtUtc });
        // No foreign key to the rule: evaluations outlive rule changes and move to the historical database.
    }
}
