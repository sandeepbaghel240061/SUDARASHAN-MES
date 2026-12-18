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
