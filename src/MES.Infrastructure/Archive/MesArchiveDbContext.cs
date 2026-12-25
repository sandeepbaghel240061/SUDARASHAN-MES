using MES.Infrastructure.Persistence;
using MES.Application.Abstractions;
using MES.Domain.ReasonCodes;
using Microsoft.EntityFrameworkCore;

namespace MES.Infrastructure.Archive;

/// <summary>Archived tag value (historical database).</summary>
public class TagHistoryRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid TagId { get; set; }
    public Guid MachineId { get; set; }
    public string Value { get; set; } = "";
    public decimal? NumericValue { get; set; }
    public string Quality { get; set; } = "";
    public DateTimeOffset TimestampUtc { get; set; }
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

public class StateHistoryRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid MachineId { get; set; }
    public string State { get; set; } = "";
    public DateTimeOffset StartUtc { get; set; }
    public DateTimeOffset EndUtc { get; set; }
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

public class MachineEventRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid MachineId { get; set; }
    public Guid? ConnectionId { get; set; }
    public string Kind { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTimeOffset OccurredAtUtc { get; set; }
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

public class MachineAlarmRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid MachineId { get; set; }
    public Guid AlarmRuleId { get; set; }
    public string Code { get; set; } = "";
    public string Message { get; set; } = "";
    public string Severity { get; set; } = "";
    public string TriggerValue { get; set; } = "";
    public DateTimeOffset RaisedAtUtc { get; set; }
    public DateTimeOffset ClearedAtUtc { get; set; }
    public DateTimeOffset? AcknowledgedAtUtc { get; set; }
    public string? AcknowledgedBy { get; set; }
    public Guid? AndonCallId { get; set; }
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

/// <summary>Archived stock movement (historical database).</summary>
public class InventoryMovementRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Type { get; set; } = "";
    public Guid PlantId { get; set; }
    public Guid MaterialId { get; set; }
    public Guid? LotId { get; set; }
    public Guid? SerialUnitId { get; set; }
    public Guid? FromLocationId { get; set; }
    public Guid? ToLocationId { get; set; }
    public decimal Quantity { get; set; }
    public Guid UomId { get; set; }
    public Guid? ProductionOrderId { get; set; }
    public Guid? OrderComponentId { get; set; }
    public int? OperationNumber { get; set; }
    public string? Reason { get; set; }
    public string? Reference { get; set; }
    public DateTimeOffset PostedAtUtc { get; set; }
    public string PostedBy { get; set; } = "";
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

/// <summary>Archived quality measurement (historical database), the raw data of SPC history.</summary>
public class QualityMeasurementRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Source { get; set; } = "";
    public Guid? MaterialId { get; set; }
    public Guid? PlantId { get; set; }
    public Guid? InspectionLotId { get; set; }
    public Guid? InspectionResultId { get; set; }
    public Guid? InspectionCharacteristicId { get; set; }
    public Guid? ProductionOrderId { get; set; }
    public Guid? OrderOperationId { get; set; }
    public Guid? QualityCheckpointId { get; set; }
    public Guid? MachineId { get; set; }
    public string CharacteristicName { get; set; } = "";
    public decimal? LowerLimit { get; set; }
    public decimal? UpperLimit { get; set; }
    public int SampleNumber { get; set; }
    public decimal? Value { get; set; }
    public bool IsConforming { get; set; }
    public string? SerialNumber { get; set; }
    public Guid? DefectCodeId { get; set; }
    public string? Comment { get; set; }
    public bool IsValid { get; set; }
    public DateTimeOffset RecordedAtUtc { get; set; }
    public string RecordedBy { get; set; } = "";
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

/// <summary>Archived recorded reason (historical database), the history of the cross-module Pareto analysis.</summary>
public class ReasonUsageRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ReasonCodeId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string? ParentCode { get; set; }
    public string Context { get; set; } = "";
    public DateTimeOffset OccurredAtUtc { get; set; }
    public string RecordedBy { get; set; } = "";
    public string? Comment { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? Minutes { get; set; }
    public Guid? PlantId { get; set; }
    public Guid? MaterialId { get; set; }
    public Guid? MaterialLotId { get; set; }
    public Guid? ProductionOrderId { get; set; }
    public Guid? OrderOperationId { get; set; }
    public Guid? MachineId { get; set; }
    public Guid? MaintenanceWorkOrderId { get; set; }
    public Guid? NonconformanceId { get; set; }
    public string? SourceType { get; set; }
    public Guid? SourceId { get; set; }
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

public class ToolUsageHistoryRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ToolId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UsageCountAfter { get; set; }
    public Guid? ProductionOrderId { get; set; }
    public string? OrderNumber { get; set; }
    public Guid? OrderOperationId { get; set; }
    public int? OperationNumber { get; set; }
    public Guid? MachineId { get; set; }
    public Guid? OperatorId { get; set; }
    public DateTimeOffset RecordedAtUtc { get; set; }
    public string RecordedBy { get; set; } = "";
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

public class CustomRowHistoryRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid CustomTableId { get; set; }
    public string TableCode { get; set; } = "";
    public string DataJson { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

public class ProcessStepHistoryRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ProcessInstanceId { get; set; }
    public string InstanceNumber { get; set; } = "";
    public string ProcessCode { get; set; } = "";
    public int Sequence { get; set; }
    public string NodeId { get; set; } = "";
    public string NodeName { get; set; } = "";
    public string ActivityType { get; set; } = "";
    public string Outcome { get; set; } = "";
    public string? OutcomeName { get; set; }
    public string? Message { get; set; }
    public int Attempt { get; set; }
    public DateTimeOffset StartedAtUtc { get; set; }
    public DateTimeOffset FinishedAtUtc { get; set; }
    public string Actor { get; set; } = "";
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

public class RuleEvaluationHistoryRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid BusinessRuleId { get; set; }
    public string RuleCode { get; set; } = "";
    public int RuleRevision { get; set; }
    public string TriggerPoint { get; set; } = "";
    public string Action { get; set; } = "";
    public string? EntityType { get; set; }
    public string? EntityReference { get; set; }
    public string Message { get; set; } = "";
    public string FactsJson { get; set; } = "";
    public string? Result { get; set; }
    public DateTimeOffset EvaluatedAtUtc { get; set; }
    public string Actor { get; set; } = "";
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

public class IntegrationMessageHistoryRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ConnectionId { get; set; }
    public string ConnectionCode { get; set; } = "";
    public string Direction { get; set; } = "";
    public string EntityType { get; set; } = "";
    public string EventType { get; set; } = "";
    public string? BusinessKey { get; set; }
    public string? IdempotencyKey { get; set; }
    public string Payload { get; set; } = "";
    public string Status { get; set; } = "";
    public int AttemptCount { get; set; }
    public DateTimeOffset ReceivedAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public int? ResponseStatusCode { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ResultReference { get; set; }
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

public class ActionExecutionHistoryRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid EdgeGatewayId { get; set; }
    public Guid ActionGroupId { get; set; }
    public string GroupCode { get; set; } = "";
    public string ActionCode { get; set; } = "";
    public string Trigger { get; set; } = "";
    public string Status { get; set; } = "";
    public int Attempts { get; set; }
    public string SnapshotJson { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public string? Error { get; set; }
    public string? Result { get; set; }
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

/// <summary>A finished production order with its full snapshot (historical database).</summary>
public class ProductionOrderHistoryRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Number { get; set; } = "";
    public string Type { get; set; } = "";
    public string Status { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string PlantCode { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal GoodQuantity { get; set; }
    public decimal ScrapQuantity { get; set; }
    public string? ExternalReference { get; set; }
    public string? BatchNumber { get; set; }
    public int Priority { get; set; }
    public DateTimeOffset? DueDate { get; set; }
    public DateTimeOffset? ActualStart { get; set; }
    public DateTimeOffset? ActualEnd { get; set; }
    public DateTimeOffset FinishedAtUtc { get; set; }
    public string SnapshotJson { get; set; } = "";
    public DateTimeOffset ArchivedAtUtc { get; set; }
}

/// <summary>
/// The historical database (ODS). It holds only archived history, written by the archiving job and read by history
/// queries; it is never the system of record for live data. Rows keep the ids they had in the production database.
/// </summary>
public class MesArchiveDbContext(DbContextOptions<MesArchiveDbContext> options) : DbContext(options)
{
    public const string Schema = "archive";

    public DbSet<TagHistoryRecord> TagHistory => Set<TagHistoryRecord>();
    public DbSet<StateHistoryRecord> StateHistory => Set<StateHistoryRecord>();
    public DbSet<MachineEventRecord> MachineEvents => Set<MachineEventRecord>();
    public DbSet<MachineAlarmRecord> MachineAlarms => Set<MachineAlarmRecord>();
    public DbSet<InventoryMovementRecord> InventoryMovements => Set<InventoryMovementRecord>();
    public DbSet<QualityMeasurementRecord> QualityMeasurements => Set<QualityMeasurementRecord>();
    public DbSet<ReasonUsageRecord> ReasonUsages => Set<ReasonUsageRecord>();
    public DbSet<ToolUsageHistoryRecord> ToolUsage => Set<ToolUsageHistoryRecord>();
    public DbSet<ProcessStepHistoryRecord> ProcessSteps => Set<ProcessStepHistoryRecord>();
    public DbSet<CustomRowHistoryRecord> CustomRows => Set<CustomRowHistoryRecord>();
    public DbSet<RuleEvaluationHistoryRecord> RuleEvaluations => Set<RuleEvaluationHistoryRecord>();
    public DbSet<IntegrationMessageHistoryRecord> IntegrationMessages => Set<IntegrationMessageHistoryRecord>();
    public DbSet<ActionExecutionHistoryRecord> ActionExecutions => Set<ActionExecutionHistoryRecord>();
    public DbSet<ProductionOrderHistoryRecord> ProductionOrders => Set<ProductionOrderHistoryRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<TagHistoryRecord>(entity =>
        {
            entity.ToTable("TagHistory");
            entity.Property(record => record.Id).ValueGeneratedNever();
            entity.Property(record => record.Value).HasMaxLength(1000).IsRequired();
            entity.Property(record => record.NumericValue).HasPrecision(28, 8);
            entity.Property(record => record.Quality).HasMaxLength(20).IsRequired();
            entity.HasIndex(record => new { record.TagId, record.TimestampUtc });
            entity.HasIndex(record => new { record.TenantId, record.TimestampUtc });
        });

        modelBuilder.Entity<StateHistoryRecord>(entity =>
        {
            entity.ToTable("StateHistory");
            entity.Property(record => record.Id).ValueGeneratedNever();
            entity.Property(record => record.State).HasMaxLength(20).IsRequired();
            entity.HasIndex(record => new { record.MachineId, record.StartUtc });
        });

        modelBuilder.Entity<MachineEventRecord>(entity =>
        {
            entity.ToTable("MachineEvents");
            entity.Property(record => record.Id).ValueGeneratedNever();
            entity.Property(record => record.Kind).HasMaxLength(20).IsRequired();
            entity.Property(record => record.Message).HasMaxLength(1000).IsRequired();
            entity.HasIndex(record => new { record.MachineId, record.OccurredAtUtc });
        });

        modelBuilder.Entity<MachineAlarmRecord>(entity =>
        {
            entity.ToTable("MachineAlarms");
            entity.Property(record => record.Id).ValueGeneratedNever();
            entity.Property(record => record.Code).HasMaxLength(50).IsRequired();
            entity.Property(record => record.Message).HasMaxLength(500).IsRequired();
            entity.Property(record => record.Severity).HasMaxLength(20).IsRequired();
            entity.Property(record => record.TriggerValue).HasMaxLength(100).IsRequired();
            entity.Property(record => record.AcknowledgedBy).HasMaxLength(256);
            entity.HasIndex(record => new { record.MachineId, record.RaisedAtUtc });
        });

        modelBuilder.Entity<InventoryMovementRecord>(entity =>
        {
            entity.ToTable("InventoryMovements");
            entity.Property(record => record.Id).ValueGeneratedNever();
            entity.Property(record => record.Type).HasMaxLength(50).IsRequired();
            entity.Property(record => record.Quantity).HasPrecision(18, 6);
            entity.Property(record => record.Reason).HasMaxLength(500);
            entity.Property(record => record.Reference).HasMaxLength(100);
            entity.Property(record => record.PostedBy).HasMaxLength(256).IsRequired();
            entity.HasIndex(record => new { record.TenantId, record.PostedAtUtc });
            entity.HasIndex(record => new { record.MaterialId, record.PostedAtUtc });
            entity.HasIndex(record => record.LotId);
            entity.HasIndex(record => record.ProductionOrderId);
        });

        modelBuilder.Entity<QualityMeasurementRecord>(entity =>
        {
            entity.ToTable("QualityMeasurements");
            entity.Property(record => record.Id).ValueGeneratedNever();
            entity.Property(record => record.Source).HasMaxLength(50).IsRequired();
            entity.Property(record => record.CharacteristicName).HasMaxLength(200).IsRequired();
            entity.Property(record => record.LowerLimit).HasPrecision(18, 6);
            entity.Property(record => record.UpperLimit).HasPrecision(18, 6);
            entity.Property(record => record.Value).HasPrecision(18, 6);
            entity.Property(record => record.SerialNumber).HasMaxLength(50);
            entity.Property(record => record.Comment).HasMaxLength(500);
            entity.Property(record => record.RecordedBy).HasMaxLength(256).IsRequired();
            entity.HasIndex(record => new { record.TenantId, record.RecordedAtUtc });
            entity.HasIndex(record => new { record.InspectionCharacteristicId, record.RecordedAtUtc });
            entity.HasIndex(record => new { record.QualityCheckpointId, record.RecordedAtUtc });
            entity.HasIndex(record => record.InspectionLotId);
            entity.HasIndex(record => record.OrderOperationId);
        });

        modelBuilder.Entity<ReasonUsageRecord>(entity =>
        {
            entity.ToTable("ReasonUsages");
            entity.Property(record => record.Id).ValueGeneratedNever();
            entity.Property(record => record.Code).HasMaxLength(50).IsRequired();
            entity.Property(record => record.Name).HasMaxLength(200).IsRequired();
            entity.Property(record => record.Category).HasMaxLength(30).IsRequired();
            entity.Property(record => record.ParentCode).HasMaxLength(50);
            entity.Property(record => record.Context).HasMaxLength(30).IsRequired();
            entity.Property(record => record.RecordedBy).HasMaxLength(256).IsRequired();
            entity.Property(record => record.Comment).HasMaxLength(500);
            entity.Property(record => record.Quantity).HasPrecision(18, 4);
            entity.Property(record => record.Minutes).HasPrecision(18, 2);
            entity.Property(record => record.SourceType).HasMaxLength(50);
            entity.HasIndex(record => new { record.TenantId, record.OccurredAtUtc });
            entity.HasIndex(record => new { record.Category, record.OccurredAtUtc });
            entity.HasIndex(record => record.MachineId);
        });

        modelBuilder.Entity<ToolUsageHistoryRecord>(entity =>
        {
            entity.ToTable("ToolUsage");
            entity.Property(record => record.Id).ValueGeneratedNever();
            entity.Property(record => record.Quantity).HasPrecision(18, 4);
            entity.Property(record => record.UsageCountAfter).HasPrecision(18, 4);
            entity.Property(record => record.OrderNumber).HasMaxLength(50);
            entity.Property(record => record.RecordedBy).HasMaxLength(256).IsRequired();
            entity.HasIndex(record => new { record.TenantId, record.ToolId, record.RecordedAtUtc });
            entity.HasIndex(record => record.ProductionOrderId);
        });

        modelBuilder.Entity<CustomRowHistoryRecord>(entity =>
        {
            entity.ToTable("CustomRows");
            entity.Property(record => record.Id).ValueGeneratedNever();
            entity.Property(record => record.TableCode).HasMaxLength(50).IsRequired();
            entity.Property(record => record.DataJson).IsRequired();
            entity.Property(record => record.CreatedBy).HasMaxLength(256);
            entity.HasIndex(record => new { record.TenantId, record.TableCode, record.CreatedAtUtc });
        });

        modelBuilder.Entity<ProcessStepHistoryRecord>(entity =>
        {
            entity.ToTable("ProcessSteps");
            entity.Property(record => record.Id).ValueGeneratedNever();
            entity.Property(record => record.InstanceNumber).HasMaxLength(50).IsRequired();
            entity.Property(record => record.ProcessCode).HasMaxLength(50).IsRequired();
            entity.Property(record => record.NodeId).HasMaxLength(50).IsRequired();
            entity.Property(record => record.NodeName).HasMaxLength(200).IsRequired();
            entity.Property(record => record.ActivityType).HasMaxLength(100).IsRequired();
            entity.Property(record => record.Outcome).HasMaxLength(20).IsRequired();
            entity.Property(record => record.OutcomeName).HasMaxLength(100);
            entity.Property(record => record.Message).HasMaxLength(2000);
            entity.Property(record => record.Actor).HasMaxLength(256).IsRequired();
            entity.HasIndex(record => new { record.TenantId, record.ProcessInstanceId, record.Sequence });
            entity.HasIndex(record => new { record.TenantId, record.ProcessCode, record.FinishedAtUtc });
        });

        modelBuilder.Entity<IntegrationMessageHistoryRecord>(entity =>
        {
            entity.ToTable("IntegrationMessages");
            entity.Property(record => record.Id).ValueGeneratedNever();
            entity.Property(record => record.ConnectionCode).HasMaxLength(50).IsRequired();
            entity.Property(record => record.Direction).HasMaxLength(20).IsRequired();
            entity.Property(record => record.EntityType).HasMaxLength(50).IsRequired();
            entity.Property(record => record.EventType).HasMaxLength(100).IsRequired();
            entity.Property(record => record.BusinessKey).HasMaxLength(100);
            entity.Property(record => record.IdempotencyKey).HasMaxLength(200);
            entity.Property(record => record.Status).HasMaxLength(20).IsRequired();
            entity.Property(record => record.ErrorMessage).HasMaxLength(2000);
            entity.Property(record => record.ResultReference).HasMaxLength(200);
            entity.HasIndex(record => new { record.TenantId, record.BusinessKey, record.ReceivedAtUtc });
            entity.HasIndex(record => new { record.TenantId, record.ConnectionId, record.ReceivedAtUtc });
        });

        modelBuilder.Entity<ActionExecutionHistoryRecord>(entity =>
        {
            entity.ToTable("ActionExecutions");
            entity.Property(record => record.Id).ValueGeneratedNever();
            entity.Property(record => record.GroupCode).HasMaxLength(50).IsRequired();
            entity.Property(record => record.ActionCode).HasMaxLength(50).IsRequired();
            entity.Property(record => record.Trigger).HasMaxLength(20).IsRequired();
            entity.Property(record => record.Status).HasMaxLength(20).IsRequired();
            entity.Property(record => record.Error).HasMaxLength(1000);
            entity.Property(record => record.Result).HasMaxLength(500);
            entity.HasIndex(record => new { record.TenantId, record.ActionGroupId, record.CreatedAtUtc });
            entity.HasIndex(record => new { record.TenantId, record.CreatedAtUtc });
        });

        modelBuilder.Entity<ProductionOrderHistoryRecord>(entity =>
        {
            entity.ToTable("ProductionOrders");
            entity.Property(record => record.Id).ValueGeneratedNever();
            entity.Property(record => record.Number).HasMaxLength(50).IsRequired();
            entity.Property(record => record.Type).HasMaxLength(20).IsRequired();
            entity.Property(record => record.Status).HasMaxLength(20).IsRequired();
            entity.Property(record => record.ProductCode).HasMaxLength(50).IsRequired();
            entity.Property(record => record.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(record => record.PlantCode).HasMaxLength(50).IsRequired();
            entity.Property(record => record.Quantity).HasPrecision(18, 6);
            entity.Property(record => record.GoodQuantity).HasPrecision(18, 6);
            entity.Property(record => record.ScrapQuantity).HasPrecision(18, 6);
            entity.Property(record => record.ExternalReference).HasMaxLength(100);
            entity.Property(record => record.BatchNumber).HasMaxLength(50);
            entity.HasIndex(record => new { record.TenantId, record.Number });
            entity.HasIndex(record => new { record.TenantId, record.FinishedAtUtc });
            entity.HasIndex(record => new { record.TenantId, record.ExternalReference });
        });

        modelBuilder.Entity<RuleEvaluationHistoryRecord>(entity =>
        {
            entity.ToTable("RuleEvaluations");
            entity.Property(record => record.Id).ValueGeneratedNever();
            entity.Property(record => record.RuleCode).HasMaxLength(50).IsRequired();
            entity.Property(record => record.TriggerPoint).HasMaxLength(100).IsRequired();
            entity.Property(record => record.Action).HasMaxLength(50).IsRequired();
            entity.Property(record => record.EntityType).HasMaxLength(100);
            entity.Property(record => record.EntityReference).HasMaxLength(200);
            entity.Property(record => record.Message).HasMaxLength(1000).IsRequired();
            entity.Property(record => record.FactsJson).HasMaxLength(8000).IsRequired();
            entity.Property(record => record.Result).HasMaxLength(500);
            entity.Property(record => record.Actor).HasMaxLength(256).IsRequired();
            entity.HasIndex(record => new { record.TenantId, record.EvaluatedAtUtc });
            entity.HasIndex(record => new { record.TenantId, record.RuleCode, record.EvaluatedAtUtc });
        });

        if (Database.ProviderName?.Contains("Oracle", StringComparison.Ordinal) == true)
        {
            OracleModelAdjustments.Apply(modelBuilder);
        }
    }
}

/// <summary>Archive over <see cref="MesArchiveDbContext"/> when the "MesArchive" connection string is set.</summary>
internal sealed class MachineHistoryArchive(MesArchiveDbContext archiveDbContext) : IMachineHistoryArchive
{
    public bool IsConfigured => true;

    public async Task<IReadOnlyList<ArchivedStatePeriod>> StatePeriodsAsync(
        Guid tenantId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        int maximumRows,
        CancellationToken cancellationToken = default)
    {
        var records = archiveDbContext.StateHistory
            .AsNoTracking()
            .Where(record => record.TenantId == tenantId);
        if (fromUtc is { } fromValue)
        {
            records = records.Where(record => record.StartUtc >= fromValue);
        }
        if (toUtc is { } toValue)
        {
            records = records.Where(record => record.StartUtc <= toValue);
        }
        var archivedRecords = await records
            .OrderByDescending(record => record.StartUtc)
            .Take(Math.Max(1, maximumRows))
            .ToListAsync(cancellationToken);
        return archivedRecords
            .Select(record => new ArchivedStatePeriod(
                record.Id, record.TenantId, record.MachineId, record.State, record.StartUtc, record.EndUtc))
            .ToList();
    }

    public async Task ArchiveAsync(
        IReadOnlyList<ArchivedTagSample> tagSamples,
        IReadOnlyList<ArchivedStatePeriod> statePeriods,
        IReadOnlyList<ArchivedMachineEvent> machineEvents,
        IReadOnlyList<ArchivedMachineAlarm> machineAlarms,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        var tagSampleIds = tagSamples.Select(sample => sample.Id).ToList();
        var existingTagSampleIds = await archiveDbContext.TagHistory
            .Where(record => tagSampleIds.Contains(record.Id))
            .Select(record => record.Id)
            .ToListAsync(cancellationToken);
        var existingTagSamples = existingTagSampleIds.ToHashSet();
        foreach (var sample in tagSamples)
        {
            if (existingTagSamples.Contains(sample.Id))
            {
                continue;
            }
            archiveDbContext.TagHistory.Add(new TagHistoryRecord
            {
                Id = sample.Id,
                TenantId = sample.TenantId,
                TagId = sample.TagId,
                MachineId = sample.MachineId,
                Value = sample.Value,
                NumericValue = sample.NumericValue,
                Quality = sample.Quality,
                TimestampUtc = sample.TimestampUtc,
                ArchivedAtUtc = now,
            });
        }

        var statePeriodIds = statePeriods.Select(period => period.Id).ToList();
        var existingStatePeriodIds = (await archiveDbContext.StateHistory
            .Where(record => statePeriodIds.Contains(record.Id))
            .Select(record => record.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        foreach (var period in statePeriods)
        {
            if (existingStatePeriodIds.Contains(period.Id))
            {
                continue;
            }
            archiveDbContext.StateHistory.Add(new StateHistoryRecord
            {
                Id = period.Id,
                TenantId = period.TenantId,
                MachineId = period.MachineId,
                State = period.State,
                StartUtc = period.StartUtc,
                EndUtc = period.EndUtc,
                ArchivedAtUtc = now,
            });
        }

        var eventIds = machineEvents.Select(machineEvent => machineEvent.Id).ToList();
        var existingEventIds = (await archiveDbContext.MachineEvents
            .Where(record => eventIds.Contains(record.Id))
            .Select(record => record.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        foreach (var machineEvent in machineEvents)
        {
            if (existingEventIds.Contains(machineEvent.Id))
            {
                continue;
            }
            archiveDbContext.MachineEvents.Add(new MachineEventRecord
            {
                Id = machineEvent.Id,
                TenantId = machineEvent.TenantId,
                MachineId = machineEvent.MachineId,
                ConnectionId = machineEvent.ConnectionId,
                Kind = machineEvent.Kind,
                Message = machineEvent.Message,
                OccurredAtUtc = machineEvent.OccurredAtUtc,
                ArchivedAtUtc = now,
            });
        }

        var alarmIds = machineAlarms.Select(alarm => alarm.Id).ToList();
        var existingAlarmIds = (await archiveDbContext.MachineAlarms
            .Where(record => alarmIds.Contains(record.Id))
            .Select(record => record.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        foreach (var alarm in machineAlarms)
        {
            if (existingAlarmIds.Contains(alarm.Id))
            {
                continue;
            }
            archiveDbContext.MachineAlarms.Add(new MachineAlarmRecord
            {
                Id = alarm.Id,
                TenantId = alarm.TenantId,
                MachineId = alarm.MachineId,
                AlarmRuleId = alarm.AlarmRuleId,
                Code = alarm.Code,
                Message = alarm.Message,
                Severity = alarm.Severity,
                TriggerValue = alarm.TriggerValue,
                RaisedAtUtc = alarm.RaisedAtUtc,
                ClearedAtUtc = alarm.ClearedAtUtc,
                AcknowledgedAtUtc = alarm.AcknowledgedAtUtc,
                AcknowledgedBy = alarm.AcknowledgedBy,
                AndonCallId = alarm.AndonCallId,
                ArchivedAtUtc = now,
            });
        }

        await archiveDbContext.SaveChangesAsync(cancellationToken);
        archiveDbContext.ChangeTracker.Clear();
    }

    public async Task<IReadOnlyList<ArchivedTagSample>> TagHistoryAsync(
        Guid tenantId,
        Guid tagId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        int maximumPoints,
        CancellationToken cancellationToken = default)
    {
        var records = await archiveDbContext.TagHistory
            .AsNoTracking()
            .Where(record => record.TenantId == tenantId
                && record.TagId == tagId
                && record.TimestampUtc >= fromUtc
                && record.TimestampUtc <= toUtc)
            .OrderByDescending(record => record.TimestampUtc)
            .Take(maximumPoints)
            .ToListAsync(cancellationToken);
        var samples = new List<ArchivedTagSample>();
        foreach (var record in records)
        {
            samples.Add(new ArchivedTagSample(
                record.Id,
                record.TenantId,
                record.TagId,
                record.MachineId,
                record.Value,
                record.NumericValue,
                record.Quality,
                record.TimestampUtc));
        }
        return samples;
    }

    public async Task<IReadOnlyList<ArchivedMachineAlarm>> AlarmsAsync(
        Guid tenantId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        int maximumRows,
        CancellationToken cancellationToken = default)
    {
        var records = archiveDbContext.MachineAlarms
            .AsNoTracking()
            .Where(record => record.TenantId == tenantId);
        if (fromUtc is { } fromValue)
        {
            records = records.Where(record => record.RaisedAtUtc >= fromValue);
        }
        if (toUtc is { } toValue)
        {
            records = records.Where(record => record.RaisedAtUtc <= toValue);
        }
        var archivedRecords = await records
            .OrderByDescending(record => record.RaisedAtUtc)
            .Take(Math.Max(1, maximumRows))
            .ToListAsync(cancellationToken);
        var alarms = new List<ArchivedMachineAlarm>();
        foreach (var record in archivedRecords)
        {
            alarms.Add(new ArchivedMachineAlarm(
                record.Id,
                record.TenantId,
                record.MachineId,
                record.AlarmRuleId,
                record.Code,
                record.Message,
                record.Severity,
                record.TriggerValue,
                record.RaisedAtUtc,
                record.ClearedAtUtc,
                record.AcknowledgedAtUtc,
                record.AcknowledgedBy,
                record.AndonCallId));
        }
        return alarms;
    }
}

/// <summary>Stock movement archive over <see cref="MesArchiveDbContext"/> when the "MesArchive" connection string is set.</summary>
internal sealed class InventoryHistoryArchive(MesArchiveDbContext archiveDbContext) : IInventoryHistoryArchive
{
    public bool IsConfigured => true;

    public async Task ArchiveAsync(
        IReadOnlyList<ArchivedInventoryMovement> movements,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var movementIds = movements.Select(movement => movement.Id).ToList();
        var alreadyArchivedIds = (await archiveDbContext.InventoryMovements
            .Where(record => movementIds.Contains(record.Id))
            .Select(record => record.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        foreach (var movement in movements)
        {
            if (alreadyArchivedIds.Contains(movement.Id))
            {
                continue;
            }
            archiveDbContext.InventoryMovements.Add(new InventoryMovementRecord
            {
                Id = movement.Id,
                TenantId = movement.TenantId,
                Type = movement.Type,
                PlantId = movement.PlantId,
                MaterialId = movement.MaterialId,
                LotId = movement.LotId,
                SerialUnitId = movement.SerialUnitId,
                FromLocationId = movement.FromLocationId,
                ToLocationId = movement.ToLocationId,
                Quantity = movement.Quantity,
                UomId = movement.UomId,
                ProductionOrderId = movement.ProductionOrderId,
                OrderComponentId = movement.OrderComponentId,
                OperationNumber = movement.OperationNumber,
                Reason = movement.Reason,
                Reference = movement.Reference,
                PostedAtUtc = movement.PostedAtUtc,
                PostedBy = movement.PostedBy,
                ArchivedAtUtc = now,
            });
        }
        await archiveDbContext.SaveChangesAsync(cancellationToken);
        archiveDbContext.ChangeTracker.Clear();
    }

    public async Task<IReadOnlyList<ArchivedInventoryMovement>> MovementsAsync(
        InventoryMovementQuery query,
        CancellationToken cancellationToken = default)
    {
        var records = archiveDbContext.InventoryMovements
            .AsNoTracking()
            .Where(record => record.TenantId == query.TenantId);
        if (query.MaterialId is { } materialId)
        {
            records = records.Where(record => record.MaterialId == materialId);
        }
        if (query.LotId is { } lotId)
        {
            records = records.Where(record => record.LotId == lotId);
        }
        if (query.SerialUnitId is { } serialUnitId)
        {
            records = records.Where(record => record.SerialUnitId == serialUnitId);
        }
        if (query.StorageLocationId is { } storageLocationId)
        {
            records = records.Where(record => record.FromLocationId == storageLocationId
                || record.ToLocationId == storageLocationId);
        }
        if (query.ProductionOrderId is { } productionOrderId)
        {
            records = records.Where(record => record.ProductionOrderId == productionOrderId);
        }
        if (query.FromUtc is { } fromUtc)
        {
            records = records.Where(record => record.PostedAtUtc >= fromUtc);
        }
        if (query.ToUtc is { } toUtc)
        {
            records = records.Where(record => record.PostedAtUtc <= toUtc);
        }
        var page = await records
            .OrderByDescending(record => record.PostedAtUtc)
            .Take(query.MaximumRows)
            .ToListAsync(cancellationToken);
        var movements = new List<ArchivedInventoryMovement>();
        foreach (var record in page)
        {
            movements.Add(new ArchivedInventoryMovement(
                record.Id,
                record.TenantId,
                record.Type,
                record.PlantId,
                record.MaterialId,
                record.LotId,
                record.SerialUnitId,
                record.FromLocationId,
                record.ToLocationId,
                record.Quantity,
                record.UomId,
                record.ProductionOrderId,
                record.OrderComponentId,
                record.OperationNumber,
                record.Reason,
                record.Reference,
                record.PostedAtUtc,
                record.PostedBy));
        }
        return movements;
    }
}

/// <summary>Used when no historical database is configured: the live database keeps every stock movement.</summary>
internal sealed class NoInventoryHistoryArchive : IInventoryHistoryArchive
{
    public bool IsConfigured => false;

    public Task ArchiveAsync(
        IReadOnlyList<ArchivedInventoryMovement> movements,
        CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("No historical database is configured (connection string MesArchive).");
    }

    public Task<IReadOnlyList<ArchivedInventoryMovement>> MovementsAsync(
        InventoryMovementQuery query,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ArchivedInventoryMovement>>([]);
    }
}

/// <summary>Used when no historical database is configured.</summary>
internal sealed class NoMachineHistoryArchive : IMachineHistoryArchive
{
    public bool IsConfigured => false;

    public Task ArchiveAsync(
        IReadOnlyList<ArchivedTagSample> tagSamples,
        IReadOnlyList<ArchivedStatePeriod> statePeriods,
        IReadOnlyList<ArchivedMachineEvent> machineEvents,
        IReadOnlyList<ArchivedMachineAlarm> machineAlarms,
        CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("No historical database is configured (connection string MesArchive).");
    }

    public Task<IReadOnlyList<ArchivedTagSample>> TagHistoryAsync(
        Guid tenantId,
        Guid tagId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        int maximumPoints,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ArchivedTagSample>>([]);
    }

    public Task<IReadOnlyList<ArchivedStatePeriod>> StatePeriodsAsync(
        Guid tenantId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        int maximumRows,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ArchivedStatePeriod>>([]);
    }

    public Task<IReadOnlyList<ArchivedMachineAlarm>> AlarmsAsync(
        Guid tenantId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        int maximumRows,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ArchivedMachineAlarm>>([]);
    }
}

/// <summary>Quality measurement archive over <see cref="MesArchiveDbContext"/> when the "MesArchive" connection string is set.</summary>
internal sealed class QualityHistoryArchive(MesArchiveDbContext archiveDbContext) : IQualityHistoryArchive
{
    public bool IsConfigured => true;

    public async Task ArchiveAsync(
        IReadOnlyList<ArchivedQualityMeasurement> measurements,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var measurementIds = measurements.Select(measurement => measurement.Id).ToList();
        var alreadyArchivedIds = (await archiveDbContext.QualityMeasurements
            .Where(record => measurementIds.Contains(record.Id))
            .Select(record => record.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        foreach (var measurement in measurements)
        {
            if (alreadyArchivedIds.Contains(measurement.Id))
            {
                continue;
            }
            archiveDbContext.QualityMeasurements.Add(new QualityMeasurementRecord
            {
                Id = measurement.Id,
                TenantId = measurement.TenantId,
                Source = measurement.Source,
                MaterialId = measurement.MaterialId,
                PlantId = measurement.PlantId,
                InspectionLotId = measurement.InspectionLotId,
                InspectionResultId = measurement.InspectionResultId,
                InspectionCharacteristicId = measurement.InspectionCharacteristicId,
                ProductionOrderId = measurement.ProductionOrderId,
                OrderOperationId = measurement.OrderOperationId,
                QualityCheckpointId = measurement.QualityCheckpointId,
                MachineId = measurement.MachineId,
                CharacteristicName = measurement.CharacteristicName,
                LowerLimit = measurement.LowerLimit,
                UpperLimit = measurement.UpperLimit,
                SampleNumber = measurement.SampleNumber,
                Value = measurement.Value,
                IsConforming = measurement.IsConforming,
                SerialNumber = measurement.SerialNumber,
                DefectCodeId = measurement.DefectCodeId,
                Comment = measurement.Comment,
                IsValid = measurement.IsValid,
                RecordedAtUtc = measurement.RecordedAtUtc,
                RecordedBy = measurement.RecordedBy,
                ArchivedAtUtc = now,
            });
        }
        await archiveDbContext.SaveChangesAsync(cancellationToken);
        archiveDbContext.ChangeTracker.Clear();
    }

    public async Task<IReadOnlyList<ArchivedQualityMeasurement>> MeasurementsAsync(
        QualityMeasurementQuery query,
        CancellationToken cancellationToken = default)
    {
        var records = archiveDbContext.QualityMeasurements
            .AsNoTracking()
            .Where(record => record.TenantId == query.TenantId);
        if (query.InspectionCharacteristicId is { } inspectionCharacteristicId)
        {
            records = records.Where(record => record.InspectionCharacteristicId == inspectionCharacteristicId);
        }
        if (query.QualityCheckpointId is { } qualityCheckpointId)
        {
            records = records.Where(record => record.QualityCheckpointId == qualityCheckpointId);
        }
        if (query.InspectionLotId is { } inspectionLotId)
        {
            records = records.Where(record => record.InspectionLotId == inspectionLotId);
        }
        if (query.OrderOperationId is { } orderOperationId)
        {
            records = records.Where(record => record.OrderOperationId == orderOperationId);
        }
        if (query.FromUtc is { } fromUtc)
        {
            records = records.Where(record => record.RecordedAtUtc >= fromUtc);
        }
        if (query.ToUtc is { } toUtc)
        {
            records = records.Where(record => record.RecordedAtUtc <= toUtc);
        }
        if (query.ValidOnly)
        {
            records = records.Where(record => record.IsValid);
        }
        var page = await records
            .OrderByDescending(record => record.RecordedAtUtc)
            .Take(query.MaximumRows)
            .ToListAsync(cancellationToken);
        var measurements = new List<ArchivedQualityMeasurement>();
        foreach (var record in page)
        {
            measurements.Add(new ArchivedQualityMeasurement(
                record.Id,
                record.TenantId,
                record.Source,
                record.MaterialId,
                record.PlantId,
                record.InspectionLotId,
                record.InspectionResultId,
                record.InspectionCharacteristicId,
                record.ProductionOrderId,
                record.OrderOperationId,
                record.QualityCheckpointId,
                record.MachineId,
                record.CharacteristicName,
                record.LowerLimit,
                record.UpperLimit,
                record.SampleNumber,
                record.Value,
                record.IsConforming,
                record.SerialNumber,
                record.DefectCodeId,
                record.Comment,
                record.IsValid,
                record.RecordedAtUtc,
                record.RecordedBy));
        }
        return measurements;
    }
}

/// <summary>Reason usage archive over <see cref="MesArchiveDbContext"/> when the "MesArchive" connection string is set.</summary>
internal sealed class ReasonCodeHistoryArchive(MesArchiveDbContext archiveDbContext) : IReasonCodeHistoryArchive
{
    public bool IsConfigured => true;

    public async Task ArchiveAsync(IReadOnlyList<ArchivedReasonUsage> usages, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var usageIds = usages.Select(usage => usage.Id).ToList();
        var alreadyArchivedIds = (await archiveDbContext.ReasonUsages
            .Where(record => usageIds.Contains(record.Id))
            .Select(record => record.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        foreach (var usage in usages)
        {
            if (alreadyArchivedIds.Contains(usage.Id))
            {
                continue;
            }
            archiveDbContext.ReasonUsages.Add(new ReasonUsageRecord
            {
                Id = usage.Id,
                TenantId = usage.TenantId,
                ReasonCodeId = usage.ReasonCodeId,
                Code = usage.Code,
                Name = usage.Name,
                Category = usage.Category,
                ParentCode = usage.ParentCode,
                Context = usage.Context,
                OccurredAtUtc = usage.OccurredAtUtc,
                RecordedBy = usage.RecordedBy,
                Comment = usage.Comment,
                Quantity = usage.Quantity,
                Minutes = usage.Minutes,
                PlantId = usage.PlantId,
                MaterialId = usage.MaterialId,
                MaterialLotId = usage.MaterialLotId,
                ProductionOrderId = usage.ProductionOrderId,
                OrderOperationId = usage.OrderOperationId,
                MachineId = usage.MachineId,
                MaintenanceWorkOrderId = usage.MaintenanceWorkOrderId,
                NonconformanceId = usage.NonconformanceId,
                SourceType = usage.SourceType,
                SourceId = usage.SourceId,
                ArchivedAtUtc = now,
            });
        }
        await archiveDbContext.SaveChangesAsync(cancellationToken);
        archiveDbContext.ChangeTracker.Clear();
    }

    public async Task<IReadOnlyList<ArchivedReasonUsage>> UsagesAsync(
        ReasonUsageHistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        var records = archiveDbContext.ReasonUsages.AsNoTracking().Where(record => record.TenantId == query.TenantId);
        if (query.FromUtc is { } fromUtc)
        {
            records = records.Where(record => record.OccurredAtUtc >= fromUtc);
        }
        if (query.ToUtc is { } toUtc)
        {
            records = records.Where(record => record.OccurredAtUtc < toUtc);
        }
        if (query.Category is { } category)
        {
            var categoryText = category.ToString();
            records = records.Where(record => record.Category == categoryText);
        }
        if (query.Context is { } context)
        {
            var contextText = context.ToString();
            records = records.Where(record => record.Context == contextText);
        }
        if (query.PlantId is { } plantId)
        {
            records = records.Where(record => record.PlantId == plantId);
        }
        if (query.MachineId is { } machineId)
        {
            records = records.Where(record => record.MachineId == machineId);
        }
        if (query.MaterialId is { } materialId)
        {
            records = records.Where(record => record.MaterialId == materialId);
        }
        var found = await records
            .OrderByDescending(record => record.OccurredAtUtc)
            .Take(Math.Max(1, query.MaximumRows))
            .ToListAsync(cancellationToken);
        return found.Select(record => new ArchivedReasonUsage(
            record.Id,
            record.TenantId,
            record.ReasonCodeId,
            record.Code,
            record.Name,
            record.Category,
            record.ParentCode,
            record.Context,
            record.OccurredAtUtc,
            record.RecordedBy,
            record.Comment,
            record.Quantity,
            record.Minutes,
            record.PlantId,
            record.MaterialId,
            record.MaterialLotId,
            record.ProductionOrderId,
            record.OrderOperationId,
            record.MachineId,
            record.MaintenanceWorkOrderId,
            record.NonconformanceId,
            record.SourceType,
            record.SourceId)).ToList();
    }
}

/// <summary>Used when no historical database is configured: the live database keeps every quality measurement.</summary>
internal sealed class NoQualityHistoryArchive : IQualityHistoryArchive
{
    public bool IsConfigured => false;

    public Task ArchiveAsync(
        IReadOnlyList<ArchivedQualityMeasurement> measurements,
        CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("No historical database is configured (connection string MesArchive).");
    }

    public Task<IReadOnlyList<ArchivedQualityMeasurement>> MeasurementsAsync(
        QualityMeasurementQuery query,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ArchivedQualityMeasurement>>([]);
    }
}

internal sealed class ToolUsageArchive(MesArchiveDbContext archiveDbContext) : IToolUsageArchive
{
    public bool IsConfigured => true;

    public async Task ArchiveAsync(
        IReadOnlyList<ArchivedToolUsage> usageRecords,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var usageRecordIds = usageRecords.Select(usageRecord => usageRecord.Id).ToList();
        var alreadyArchivedIds = (await archiveDbContext.ToolUsage
            .Where(record => usageRecordIds.Contains(record.Id))
            .Select(record => record.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        foreach (var usageRecord in usageRecords)
        {
            if (alreadyArchivedIds.Contains(usageRecord.Id))
            {
                continue;
            }
            archiveDbContext.ToolUsage.Add(new ToolUsageHistoryRecord
            {
                Id = usageRecord.Id,
                TenantId = usageRecord.TenantId,
                ToolId = usageRecord.ToolId,
                Quantity = usageRecord.Quantity,
                UsageCountAfter = usageRecord.UsageCountAfter,
                ProductionOrderId = usageRecord.ProductionOrderId,
                OrderNumber = usageRecord.OrderNumber,
                OrderOperationId = usageRecord.OrderOperationId,
                OperationNumber = usageRecord.OperationNumber,
                MachineId = usageRecord.MachineId,
                OperatorId = usageRecord.OperatorId,
                RecordedAtUtc = usageRecord.RecordedAtUtc,
                RecordedBy = usageRecord.RecordedBy,
                ArchivedAtUtc = now,
            });
        }
        await archiveDbContext.SaveChangesAsync(cancellationToken);
        archiveDbContext.ChangeTracker.Clear();
    }

    public async Task<IReadOnlyList<ArchivedToolUsage>> UsageAsync(
        Guid tenantId,
        Guid toolId,
        int maximumRows,
        CancellationToken cancellationToken = default)
    {
        var records = await archiveDbContext.ToolUsage
            .AsNoTracking()
            .Where(record => record.TenantId == tenantId && record.ToolId == toolId)
            .OrderByDescending(record => record.RecordedAtUtc)
            .Take(maximumRows)
            .ToListAsync(cancellationToken);
        var usageRecords = new List<ArchivedToolUsage>();
        foreach (var record in records)
        {
            usageRecords.Add(new ArchivedToolUsage(
                record.Id,
                record.TenantId,
                record.ToolId,
                record.Quantity,
                record.UsageCountAfter,
                record.ProductionOrderId,
                record.OrderNumber,
                record.OrderOperationId,
                record.OperationNumber,
                record.MachineId,
                record.OperatorId,
                record.RecordedAtUtc,
                record.RecordedBy));
        }
        return usageRecords;
    }
}

/// <summary>Used when no historical database is configured: the live database keeps all tool usage.</summary>
internal sealed class NoToolUsageArchive : IToolUsageArchive
{
    public bool IsConfigured => false;

    public Task ArchiveAsync(
        IReadOnlyList<ArchivedToolUsage> usageRecords,
        CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("No historical database is configured (connection string MesArchive).");
    }

    public Task<IReadOnlyList<ArchivedToolUsage>> UsageAsync(
        Guid tenantId,
        Guid toolId,
        int maximumRows,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ArchivedToolUsage>>([]);
    }
}

/// <summary>Process step history and rule evaluations in the historical database (ODS).</summary>
internal sealed class ProcessHistoryArchive(MesArchiveDbContext archiveDbContext) : IProcessHistoryArchive
{
    public bool IsConfigured => true;

    public async Task ArchiveStepsAsync(IReadOnlyList<ArchivedProcessStep> steps, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var stepIds = steps.Select(step => step.Id).ToList();
        var alreadyArchivedIds = (await archiveDbContext.ProcessSteps
            .Where(record => stepIds.Contains(record.Id))
            .Select(record => record.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        foreach (var step in steps)
        {
            if (alreadyArchivedIds.Contains(step.Id))
            {
                continue;
            }
            archiveDbContext.ProcessSteps.Add(new ProcessStepHistoryRecord
            {
                Id = step.Id,
                TenantId = step.TenantId,
                ProcessInstanceId = step.ProcessInstanceId,
                InstanceNumber = step.InstanceNumber,
                ProcessCode = step.ProcessCode,
                Sequence = step.Sequence,
                NodeId = step.NodeId,
                NodeName = step.NodeName,
                ActivityType = step.ActivityType,
                Outcome = step.Outcome,
                OutcomeName = step.OutcomeName,
                Message = step.Message,
                Attempt = step.Attempt,
                StartedAtUtc = step.StartedAtUtc,
                FinishedAtUtc = step.FinishedAtUtc,
                Actor = step.Actor,
                ArchivedAtUtc = now,
            });
        }
        await archiveDbContext.SaveChangesAsync(cancellationToken);
        archiveDbContext.ChangeTracker.Clear();
    }

    public async Task ArchiveRuleEvaluationsAsync(
        IReadOnlyList<ArchivedRuleEvaluation> evaluations,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var evaluationIds = evaluations.Select(evaluation => evaluation.Id).ToList();
        var alreadyArchivedIds = (await archiveDbContext.RuleEvaluations
            .Where(record => evaluationIds.Contains(record.Id))
            .Select(record => record.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        foreach (var evaluation in evaluations)
        {
            if (alreadyArchivedIds.Contains(evaluation.Id))
            {
                continue;
            }
            archiveDbContext.RuleEvaluations.Add(new RuleEvaluationHistoryRecord
            {
                Id = evaluation.Id,
                TenantId = evaluation.TenantId,
                BusinessRuleId = evaluation.BusinessRuleId,
                RuleCode = evaluation.RuleCode,
                RuleRevision = evaluation.RuleRevision,
                TriggerPoint = evaluation.TriggerPoint,
                Action = evaluation.Action,
                EntityType = evaluation.EntityType,
                EntityReference = evaluation.EntityReference,
                Message = evaluation.Message,
                FactsJson = evaluation.FactsJson,
                Result = evaluation.Result,
                EvaluatedAtUtc = evaluation.EvaluatedAtUtc,
                Actor = evaluation.Actor,
                ArchivedAtUtc = now,
            });
        }
        await archiveDbContext.SaveChangesAsync(cancellationToken);
        archiveDbContext.ChangeTracker.Clear();
    }

    public async Task<IReadOnlyList<ArchivedProcessStep>> StepsAsync(
        Guid tenantId,
        Guid processInstanceId,
        CancellationToken cancellationToken = default)
    {
        var records = await archiveDbContext.ProcessSteps
            .AsNoTracking()
            .Where(record => record.TenantId == tenantId && record.ProcessInstanceId == processInstanceId)
            .OrderBy(record => record.Sequence)
            .ToListAsync(cancellationToken);
        var steps = new List<ArchivedProcessStep>();
        foreach (var record in records)
        {
            steps.Add(new ArchivedProcessStep(
                record.Id,
                record.TenantId,
                record.ProcessInstanceId,
                record.InstanceNumber,
                record.ProcessCode,
                record.Sequence,
                record.NodeId,
                record.NodeName,
                record.ActivityType,
                record.Outcome,
                record.OutcomeName,
                record.Message,
                record.Attempt,
                record.StartedAtUtc,
                record.FinishedAtUtc,
                record.Actor));
        }
        return steps;
    }

    public async Task<IReadOnlyList<ArchivedRuleEvaluation>> RuleEvaluationsAsync(
        Guid tenantId,
        string? ruleCode,
        DateTimeOffset? fromUtc,
        int maximumRows,
        CancellationToken cancellationToken = default)
    {
        var query = archiveDbContext.RuleEvaluations
            .AsNoTracking()
            .Where(record => record.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(ruleCode))
        {
            query = query.Where(record => record.RuleCode == ruleCode);
        }
        if (fromUtc is { } from)
        {
            query = query.Where(record => record.EvaluatedAtUtc >= from);
        }
        var records = await query
            .OrderByDescending(record => record.EvaluatedAtUtc)
            .Take(maximumRows)
            .ToListAsync(cancellationToken);
        var evaluations = new List<ArchivedRuleEvaluation>();
        foreach (var record in records)
        {
            evaluations.Add(new ArchivedRuleEvaluation(
                record.Id,
                record.TenantId,
                record.BusinessRuleId,
                record.RuleCode,
                record.RuleRevision,
                record.TriggerPoint,
                record.Action,
                record.EntityType,
                record.EntityReference,
                record.Message,
                record.FactsJson,
                record.Result,
                record.EvaluatedAtUtc,
                record.Actor));
        }
        return evaluations;
    }
}

/// <summary>Used when no historical database is configured: the live database keeps all process and rule history.</summary>
internal sealed class NoProcessHistoryArchive : IProcessHistoryArchive
{
    public bool IsConfigured => false;

    public Task ArchiveStepsAsync(IReadOnlyList<ArchivedProcessStep> steps, CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("No historical database is configured (connection string MesArchive).");
    }

    public Task ArchiveRuleEvaluationsAsync(
        IReadOnlyList<ArchivedRuleEvaluation> evaluations,
        CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("No historical database is configured (connection string MesArchive).");
    }

    public Task<IReadOnlyList<ArchivedProcessStep>> StepsAsync(
        Guid tenantId,
        Guid processInstanceId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ArchivedProcessStep>>([]);
    }

    public Task<IReadOnlyList<ArchivedRuleEvaluation>> RuleEvaluationsAsync(
        Guid tenantId,
        string? ruleCode,
        DateTimeOffset? fromUtc,
        int maximumRows,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ArchivedRuleEvaluation>>([]);
    }
}

/// <summary>Finished integration messages in the historical database (ODS).</summary>
internal sealed class IntegrationHistoryArchive(MesArchiveDbContext archiveDbContext) : IIntegrationHistoryArchive
{
    public bool IsConfigured => true;

    public async Task ArchiveAsync(
        IReadOnlyList<ArchivedIntegrationMessage> messages,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var messageIds = messages.Select(message => message.Id).ToList();
        var alreadyArchivedIds = (await archiveDbContext.IntegrationMessages
            .Where(record => messageIds.Contains(record.Id))
            .Select(record => record.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        foreach (var message in messages)
        {
            if (alreadyArchivedIds.Contains(message.Id))
            {
                continue;
            }
            archiveDbContext.IntegrationMessages.Add(new IntegrationMessageHistoryRecord
            {
                Id = message.Id,
                TenantId = message.TenantId,
                ConnectionId = message.ConnectionId,
                ConnectionCode = message.ConnectionCode,
                Direction = message.Direction,
                EntityType = message.EntityType,
                EventType = message.EventType,
                BusinessKey = message.BusinessKey,
                IdempotencyKey = message.IdempotencyKey,
                Payload = message.Payload,
                Status = message.Status,
                AttemptCount = message.AttemptCount,
                ReceivedAtUtc = message.ReceivedAtUtc,
                CompletedAtUtc = message.CompletedAtUtc,
                ResponseStatusCode = message.ResponseStatusCode,
                ErrorMessage = message.ErrorMessage,
                ResultReference = message.ResultReference,
                ArchivedAtUtc = now,
            });
        }
        await archiveDbContext.SaveChangesAsync(cancellationToken);
        archiveDbContext.ChangeTracker.Clear();
    }

    public async Task<IReadOnlyList<ArchivedIntegrationMessage>> MessagesAsync(
        Guid tenantId,
        string? businessKey,
        int maximumRows,
        CancellationToken cancellationToken = default)
    {
        var query = archiveDbContext.IntegrationMessages
            .AsNoTracking()
            .Where(record => record.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(businessKey))
        {
            query = query.Where(record => record.BusinessKey == businessKey);
        }
        var records = await query
            .OrderByDescending(record => record.ReceivedAtUtc)
            .Take(maximumRows)
            .ToListAsync(cancellationToken);
        var messages = new List<ArchivedIntegrationMessage>();
        foreach (var record in records)
        {
            messages.Add(new ArchivedIntegrationMessage(
                record.Id,
                record.TenantId,
                record.ConnectionId,
                record.ConnectionCode,
                record.Direction,
                record.EntityType,
                record.EventType,
                record.BusinessKey,
                record.IdempotencyKey,
                record.Payload,
                record.Status,
                record.AttemptCount,
                record.ReceivedAtUtc,
                record.CompletedAtUtc,
                record.ResponseStatusCode,
                record.ErrorMessage,
                record.ResultReference));
        }
        return messages;
    }
}

/// <summary>Used when no historical database is configured: the live database keeps all integration messages.</summary>
internal sealed class NoIntegrationHistoryArchive : IIntegrationHistoryArchive
{
    public bool IsConfigured => false;

    public Task ArchiveAsync(
        IReadOnlyList<ArchivedIntegrationMessage> messages,
        CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("No historical database is configured (connection string MesArchive).");
    }

    public Task<IReadOnlyList<ArchivedIntegrationMessage>> MessagesAsync(
        Guid tenantId,
        string? businessKey,
        int maximumRows,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ArchivedIntegrationMessage>>([]);
    }
}

/// <summary>Archive of finished Machine Integrator action runs over <see cref="MesArchiveDbContext"/>.</summary>
internal sealed class ActionExecutionArchive(MesArchiveDbContext archiveDbContext) : IActionExecutionArchive
{
    public bool IsConfigured => true;

    public async Task ArchiveAsync(
        IReadOnlyList<ArchivedActionExecution> executions,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var executionIds = executions.Select(execution => execution.Id).ToList();
        var alreadyArchivedIds = (await archiveDbContext.ActionExecutions
            .Where(record => executionIds.Contains(record.Id))
            .Select(record => record.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        foreach (var execution in executions)
        {
            if (alreadyArchivedIds.Contains(execution.Id))
            {
                continue;
            }
            archiveDbContext.ActionExecutions.Add(new ActionExecutionHistoryRecord
            {
                Id = execution.Id,
                TenantId = execution.TenantId,
                EdgeGatewayId = execution.EdgeGatewayId,
                ActionGroupId = execution.ActionGroupId,
                GroupCode = execution.GroupCode,
                ActionCode = execution.ActionCode,
                Trigger = execution.Trigger,
                Status = execution.Status,
                Attempts = execution.Attempts,
                SnapshotJson = execution.SnapshotJson,
                CreatedAtUtc = execution.CreatedAtUtc,
                CompletedAtUtc = execution.CompletedAtUtc,
                Error = execution.Error,
                Result = execution.Result,
                ArchivedAtUtc = now,
            });
        }
        await archiveDbContext.SaveChangesAsync(cancellationToken);
        archiveDbContext.ChangeTracker.Clear();
    }
}

/// <summary>Used when no historical database is configured.</summary>
internal sealed class NoActionExecutionArchive : IActionExecutionArchive
{
    public bool IsConfigured => false;

    public Task ArchiveAsync(
        IReadOnlyList<ArchivedActionExecution> executions,
        CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("No historical database is configured (connection string MesArchive).");
    }
}

/// <summary>Used when no historical database is configured.</summary>
internal sealed class NoReasonCodeHistoryArchive : IReasonCodeHistoryArchive
{
    public bool IsConfigured => false;

    public Task ArchiveAsync(IReadOnlyList<ArchivedReasonUsage> usages, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ArchivedReasonUsage>> UsagesAsync(
        ReasonUsageHistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ArchivedReasonUsage>>([]);
    }
}

/// <summary>Finished production orders in the historical database (ODS).</summary>
internal sealed class ProductionOrderArchive(MesArchiveDbContext archiveDbContext) : IProductionOrderArchive
{
    public bool IsConfigured => true;

    public async Task ArchiveAsync(ArchivedProductionOrder order, CancellationToken cancellationToken = default)
    {
        var record = await archiveDbContext.ProductionOrders
            .FirstOrDefaultAsync(existingRecord => existingRecord.Id == order.Id, cancellationToken);
        if (record is null)
        {
            record = new ProductionOrderHistoryRecord { Id = order.Id };
            archiveDbContext.ProductionOrders.Add(record);
        }
        record.TenantId = order.TenantId;
        record.Number = order.Number;
        record.Type = order.Type;
        record.Status = order.Status;
        record.ProductCode = order.ProductCode;
        record.ProductName = order.ProductName;
        record.PlantCode = order.PlantCode;
        record.Quantity = order.Quantity;
        record.GoodQuantity = order.GoodQuantity;
        record.ScrapQuantity = order.ScrapQuantity;
        record.ExternalReference = order.ExternalReference;
        record.BatchNumber = order.BatchNumber;
        record.Priority = order.Priority;
        record.DueDate = order.DueDate;
        record.ActualStart = order.ActualStart;
        record.ActualEnd = order.ActualEnd;
        record.FinishedAtUtc = order.FinishedAtUtc;
        record.SnapshotJson = order.SnapshotJson;
        record.ArchivedAtUtc = DateTimeOffset.UtcNow;
        await archiveDbContext.SaveChangesAsync(cancellationToken);
        archiveDbContext.ChangeTracker.Clear();
    }

    public async Task<ArchivedProductionOrder?> GetAsync(
        Guid tenantId,
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        var record = await archiveDbContext.ProductionOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(
                existingRecord => existingRecord.TenantId == tenantId && existingRecord.Id == orderId,
                cancellationToken);
        return record is null ? null : ToArchivedOrder(record);
    }

    public async Task<ArchivedProductionOrderPage> ListAsync(
        ArchivedProductionOrderQuery query,
        CancellationToken cancellationToken = default)
    {
        var records = archiveDbContext.ProductionOrders
            .AsNoTracking()
            .Where(record => record.TenantId == query.TenantId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var searchText = query.Search.Trim().ToUpperInvariant();
            records = records.Where(record => record.Number.ToUpper().Contains(searchText)
                || record.ProductCode.ToUpper().Contains(searchText)
                || (record.ExternalReference != null && record.ExternalReference.ToUpper().Contains(searchText))
                || (record.BatchNumber != null && record.BatchNumber.ToUpper().Contains(searchText)));
        }
        if (query.FinishedFromUtc is { } finishedFrom)
        {
            records = records.Where(record => record.FinishedAtUtc >= finishedFrom);
        }
        if (query.FinishedToUtc is { } finishedTo)
        {
            records = records.Where(record => record.FinishedAtUtc <= finishedTo);
        }
        var total = await records.CountAsync(cancellationToken);
        var pageRecords = await records
            .OrderByDescending(record => record.FinishedAtUtc)
            .ThenBy(record => record.Number)
            .Skip(query.Skip)
            .Take(query.Take)
            .ToListAsync(cancellationToken);
        return new ArchivedProductionOrderPage(pageRecords.Select(ToArchivedOrder).ToList(), total);
    }

    private static ArchivedProductionOrder ToArchivedOrder(ProductionOrderHistoryRecord record)
    {
        return new ArchivedProductionOrder(
            record.Id,
            record.TenantId,
            record.Number,
            record.Type,
            record.Status,
            record.ProductCode,
            record.ProductName,
            record.PlantCode,
            record.Quantity,
            record.GoodQuantity,
            record.ScrapQuantity,
            record.ExternalReference,
            record.BatchNumber,
            record.Priority,
            record.DueDate,
            record.ActualStart,
            record.ActualEnd,
            record.FinishedAtUtc,
            record.SnapshotJson);
    }
}

/// <summary>Used when no historical database is configured: finished orders are not archived.</summary>
internal sealed class NoProductionOrderArchive : IProductionOrderArchive
{
    public bool IsConfigured => false;

    public Task ArchiveAsync(ArchivedProductionOrder order, CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("No historical database is configured (connection string MesArchive).");
    }

    public Task<ArchivedProductionOrder?> GetAsync(
        Guid tenantId,
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<ArchivedProductionOrder?>(null);
    }

    public Task<ArchivedProductionOrderPage> ListAsync(
        ArchivedProductionOrderQuery query,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new ArchivedProductionOrderPage([], 0));
    }
}

/// <summary>Old rows of custom tables in the historical database (ODS).</summary>
internal sealed class CustomDataArchive(MesArchiveDbContext archiveDbContext) : ICustomDataArchive
{
    public bool IsConfigured => true;

    public async Task ArchiveRowsAsync(IReadOnlyList<ArchivedCustomRow> rows, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var rowIds = rows.Select(row => row.Id).ToList();
        var alreadyArchivedIds = (await archiveDbContext.CustomRows
            .Where(record => rowIds.Contains(record.Id))
            .Select(record => record.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        foreach (var row in rows.Where(row => !alreadyArchivedIds.Contains(row.Id)))
        {
            archiveDbContext.CustomRows.Add(new CustomRowHistoryRecord
            {
                Id = row.Id,
                TenantId = row.TenantId,
                CustomTableId = row.CustomTableId,
                TableCode = row.TableCode,
                DataJson = row.DataJson,
                CreatedAtUtc = row.CreatedAtUtc,
                CreatedBy = row.CreatedBy,
                ArchivedAtUtc = now,
            });
        }
        await archiveDbContext.SaveChangesAsync(cancellationToken);
        archiveDbContext.ChangeTracker.Clear();
    }

    public async Task<IReadOnlyList<ArchivedCustomRow>> RowsAsync(
        Guid tenantId,
        string tableCode,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        var records = await archiveDbContext.CustomRows
            .AsNoTracking()
            .Where(record => record.TenantId == tenantId && record.TableCode == tableCode)
            .OrderByDescending(record => record.CreatedAtUtc)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records
            .Select(record => new ArchivedCustomRow(
                record.Id,
                record.TenantId,
                record.CustomTableId,
                record.TableCode,
                record.DataJson,
                record.CreatedAtUtc,
                record.CreatedBy))
            .ToList();
    }
}

/// <summary>Used when no historical database is configured: custom table rows cannot be archived.</summary>
internal sealed class NoCustomDataArchive : ICustomDataArchive
{
    public bool IsConfigured => false;

    public Task ArchiveRowsAsync(IReadOnlyList<ArchivedCustomRow> rows, CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("No historical database is configured (connection string MesArchive).");
    }

    public Task<IReadOnlyList<ArchivedCustomRow>> RowsAsync(
        Guid tenantId,
        string tableCode,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ArchivedCustomRow>>([]);
    }
}
