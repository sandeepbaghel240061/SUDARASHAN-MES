using MES.Application.Abstractions;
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
    public DbSet<ToolUsageHistoryRecord> ToolUsage => Set<ToolUsageHistoryRecord>();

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
    }
}

/// <summary>Archive over <see cref="MesArchiveDbContext"/> when the "MesArchive" connection string is set.</summary>
internal sealed class MachineHistoryArchive(MesArchiveDbContext archiveDbContext) : IMachineHistoryArchive
{
    public bool IsConfigured => true;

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
