using MES.Infrastructure.Archive;
using Microsoft.EntityFrameworkCore;

namespace MES.ReportingClient.Services;

/// <summary>Position after which the next page starts (keyset paging: no OFFSET, so page 500 is as fast as page 1).</summary>
internal sealed record ReportCursor(DateTimeOffset At, Guid Id);

/// <summary>
/// One report over a table of the historical database. Every query filters on the tenant and a time range (the
/// first columns of the ODS indexes), reads without change tracking and projects only the shown columns.
/// </summary>
internal interface IOdsDataset
{
    string Key { get; }
    string Title { get; }
    string Description { get; }
    string SummaryGroupName { get; }

    /// <summary>True when the ODS has no index on tenant and time for this table, so a machine must be chosen.</summary>
    bool RequiresMachine { get; }

    IReadOnlyList<ReportColumn> Columns { get; }

    Task<List<ReportRow>> LoadAsync(
        MesArchiveDbContext archiveDatabase, Guid tenantId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
        ReportCursor? cursor, Guid? machineId, int rowCount, CancellationToken cancellationToken);

    Task<List<ReportSummaryGroup>> SummarizeAsync(
        MesArchiveDbContext archiveDatabase, Guid tenantId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
        Guid? machineId, CancellationToken cancellationToken);
}

internal sealed class StockMovementDataset : IOdsDataset
{
    public string Key => "stock-movements";
    public string Title => "Stock movements";
    public string Description => "Receipts, issues, transfers and adjustments (ids of material, lot and location as in the live database).";
    public string SummaryGroupName => "Movement type";
    public bool RequiresMachine => false;

    public IReadOnlyList<ReportColumn> Columns { get; } =
    [
        new("postedAt", "Posted"), new("type", "Type"), new("materialId", "Material id"), new("lotId", "Lot id"),
        new("fromLocationId", "From location id"), new("toLocationId", "To location id"), new("quantity", "Quantity"),
        new("reason", "Reason"), new("reference", "Reference"), new("postedBy", "Posted by"),
    ];

    public async Task<List<ReportRow>> LoadAsync(
        MesArchiveDbContext archiveDatabase, Guid tenantId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
        ReportCursor? cursor, Guid? machineId, int rowCount, CancellationToken cancellationToken)
    {
        var movements = archiveDatabase.InventoryMovements.AsNoTracking()
            .Where(movement => movement.TenantId == tenantId && movement.PostedAtUtc >= fromUtc && movement.PostedAtUtc <= toUtc);
        if (cursor is not null)
        {
            movements = movements.Where(movement =>
                movement.PostedAtUtc < cursor.At || (movement.PostedAtUtc == cursor.At && movement.Id.CompareTo(cursor.Id) < 0));
        }

        var loadedRows = await movements
            .OrderByDescending(movement => movement.PostedAtUtc).ThenByDescending(movement => movement.Id)
            .Take(rowCount)
            .Select(movement => new
            {
                movement.PostedAtUtc, movement.Id, movement.Type, movement.MaterialId, movement.LotId,
                movement.FromLocationId, movement.ToLocationId, movement.Quantity, movement.Reason,
                movement.Reference, movement.PostedBy,
            })
            .ToListAsync(cancellationToken);

        return loadedRows
            .Select(row => new ReportRow(row.PostedAtUtc, row.Id, new object?[]
            {
                row.PostedAtUtc, row.Type, row.MaterialId, row.LotId, row.FromLocationId, row.ToLocationId,
                row.Quantity, row.Reason, row.Reference, row.PostedBy,
            }))
            .ToList();
    }

    public async Task<List<ReportSummaryGroup>> SummarizeAsync(
        MesArchiveDbContext archiveDatabase, Guid tenantId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
        Guid? machineId, CancellationToken cancellationToken)
    {
        // The counting happens inside the database; only a few group rows travel back.
        var groups = await archiveDatabase.InventoryMovements.AsNoTracking()
            .Where(movement => movement.TenantId == tenantId && movement.PostedAtUtc >= fromUtc && movement.PostedAtUtc <= toUtc)
            .GroupBy(movement => movement.Type)
            .Select(group => new { Name = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        return groups.Select(group => new ReportSummaryGroup(group.Name, group.Count)).OrderByDescending(group => group.Count).ToList();
    }
}

internal sealed class QualityMeasurementDataset : IOdsDataset
{
    public string Key => "quality-measurements";
    public string Title => "Quality measurements";
    public string Description => "Every measured value with its limits and whether it conformed.";
    public string SummaryGroupName => "Source";
    public bool RequiresMachine => false;

    public IReadOnlyList<ReportColumn> Columns { get; } =
    [
        new("recordedAt", "Recorded"), new("source", "Source"), new("characteristic", "Characteristic"),
        new("sampleNumber", "Sample"), new("value", "Value"), new("lowerLimit", "Lower limit"),
        new("upperLimit", "Upper limit"), new("isConforming", "Conforming"), new("serialNumber", "Serial number"),
        new("recordedBy", "Recorded by"),
    ];

    public async Task<List<ReportRow>> LoadAsync(
        MesArchiveDbContext archiveDatabase, Guid tenantId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
        ReportCursor? cursor, Guid? machineId, int rowCount, CancellationToken cancellationToken)
    {
        var measurements = archiveDatabase.QualityMeasurements.AsNoTracking()
            .Where(measurement => measurement.TenantId == tenantId && measurement.RecordedAtUtc >= fromUtc && measurement.RecordedAtUtc <= toUtc);
        if (cursor is not null)
        {
            measurements = measurements.Where(measurement =>
                measurement.RecordedAtUtc < cursor.At || (measurement.RecordedAtUtc == cursor.At && measurement.Id.CompareTo(cursor.Id) < 0));
        }

        var loadedRows = await measurements
            .OrderByDescending(measurement => measurement.RecordedAtUtc).ThenByDescending(measurement => measurement.Id)
            .Take(rowCount)
            .Select(measurement => new
            {
                measurement.RecordedAtUtc, measurement.Id, measurement.Source, measurement.CharacteristicName,
                measurement.SampleNumber, measurement.Value, measurement.LowerLimit, measurement.UpperLimit,
                measurement.IsConforming, measurement.SerialNumber, measurement.RecordedBy,
            })
            .ToListAsync(cancellationToken);

        return loadedRows
            .Select(row => new ReportRow(row.RecordedAtUtc, row.Id, new object?[]
            {
                row.RecordedAtUtc, row.Source, row.CharacteristicName, row.SampleNumber, row.Value, row.LowerLimit,
                row.UpperLimit, row.IsConforming, row.SerialNumber, row.RecordedBy,
            }))
            .ToList();
    }

    public async Task<List<ReportSummaryGroup>> SummarizeAsync(
        MesArchiveDbContext archiveDatabase, Guid tenantId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
        Guid? machineId, CancellationToken cancellationToken)
    {
        var groups = await archiveDatabase.QualityMeasurements.AsNoTracking()
            .Where(measurement => measurement.TenantId == tenantId && measurement.RecordedAtUtc >= fromUtc && measurement.RecordedAtUtc <= toUtc)
            .GroupBy(measurement => measurement.Source)
            .Select(group => new { Name = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        return groups.Select(group => new ReportSummaryGroup(group.Name, group.Count)).OrderByDescending(group => group.Count).ToList();
    }
}

internal sealed class ReasonDataset : IOdsDataset
{
    public string Key => "reasons";
    public string Title => "Recorded reasons";
    public string Description => "Downtime, scrap, rework and other reasons with their category, minutes and quantity.";
    public string SummaryGroupName => "Category";
    public bool RequiresMachine => false;

    public IReadOnlyList<ReportColumn> Columns { get; } =
    [
        new("occurredAt", "Occurred"), new("category", "Category"), new("code", "Code"), new("name", "Name"),
        new("context", "Context"), new("quantity", "Quantity"), new("minutes", "Minutes"),
        new("machineId", "Machine id"), new("recordedBy", "Recorded by"), new("comment", "Comment"),
    ];

    public async Task<List<ReportRow>> LoadAsync(
        MesArchiveDbContext archiveDatabase, Guid tenantId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
        ReportCursor? cursor, Guid? machineId, int rowCount, CancellationToken cancellationToken)
    {
        var reasons = archiveDatabase.ReasonUsages.AsNoTracking()
            .Where(reason => reason.TenantId == tenantId && reason.OccurredAtUtc >= fromUtc && reason.OccurredAtUtc <= toUtc);
        if (cursor is not null)
        {
            reasons = reasons.Where(reason =>
                reason.OccurredAtUtc < cursor.At || (reason.OccurredAtUtc == cursor.At && reason.Id.CompareTo(cursor.Id) < 0));
        }

        var loadedRows = await reasons
            .OrderByDescending(reason => reason.OccurredAtUtc).ThenByDescending(reason => reason.Id)
            .Take(rowCount)
            .Select(reason => new
            {
                reason.OccurredAtUtc, reason.Id, reason.Category, reason.Code, reason.Name, reason.Context,
                reason.Quantity, reason.Minutes, reason.MachineId, reason.RecordedBy, reason.Comment,
            })
            .ToListAsync(cancellationToken);

        return loadedRows
            .Select(row => new ReportRow(row.OccurredAtUtc, row.Id, new object?[]
            {
                row.OccurredAtUtc, row.Category, row.Code, row.Name, row.Context, row.Quantity, row.Minutes,
                row.MachineId, row.RecordedBy, row.Comment,
            }))
            .ToList();
    }

    public async Task<List<ReportSummaryGroup>> SummarizeAsync(
        MesArchiveDbContext archiveDatabase, Guid tenantId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
        Guid? machineId, CancellationToken cancellationToken)
    {
        var groups = await archiveDatabase.ReasonUsages.AsNoTracking()
            .Where(reason => reason.TenantId == tenantId && reason.OccurredAtUtc >= fromUtc && reason.OccurredAtUtc <= toUtc)
            .GroupBy(reason => reason.Category)
            .Select(group => new { Name = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        return groups.Select(group => new ReportSummaryGroup(group.Name, group.Count)).OrderByDescending(group => group.Count).ToList();
    }
}

internal sealed class ProductionOrderDataset : IOdsDataset
{
    public string Key => "production-orders";
    public string Title => "Finished production orders";
    public string Description => "Orders that were finished and moved to the historical database, with good and scrap quantities.";
    public string SummaryGroupName => "Status";
    public bool RequiresMachine => false;

    public IReadOnlyList<ReportColumn> Columns { get; } =
    [
        new("finishedAt", "Finished"), new("number", "Order"), new("status", "Status"), new("productCode", "Product"),
        new("productName", "Product name"), new("plantCode", "Plant"), new("quantity", "Quantity"),
        new("goodQuantity", "Good"), new("scrapQuantity", "Scrap"), new("batchNumber", "Batch"),
        new("actualStart", "Started"),
    ];

    public async Task<List<ReportRow>> LoadAsync(
        MesArchiveDbContext archiveDatabase, Guid tenantId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
        ReportCursor? cursor, Guid? machineId, int rowCount, CancellationToken cancellationToken)
    {
        // The (potentially large) SnapshotJson column is never selected: reports do not need it.
        var orders = archiveDatabase.ProductionOrders.AsNoTracking()
            .Where(order => order.TenantId == tenantId && order.FinishedAtUtc >= fromUtc && order.FinishedAtUtc <= toUtc);
        if (cursor is not null)
        {
            orders = orders.Where(order =>
                order.FinishedAtUtc < cursor.At || (order.FinishedAtUtc == cursor.At && order.Id.CompareTo(cursor.Id) < 0));
        }

        var loadedRows = await orders
            .OrderByDescending(order => order.FinishedAtUtc).ThenByDescending(order => order.Id)
            .Take(rowCount)
            .Select(order => new
            {
                order.FinishedAtUtc, order.Id, order.Number, order.Status, order.ProductCode, order.ProductName,
                order.PlantCode, order.Quantity, order.GoodQuantity, order.ScrapQuantity, order.BatchNumber,
                order.ActualStart,
            })
            .ToListAsync(cancellationToken);

        return loadedRows
            .Select(row => new ReportRow(row.FinishedAtUtc, row.Id, new object?[]
            {
                row.FinishedAtUtc, row.Number, row.Status, row.ProductCode, row.ProductName, row.PlantCode,
                row.Quantity, row.GoodQuantity, row.ScrapQuantity, row.BatchNumber, row.ActualStart,
            }))
            .ToList();
    }

    public async Task<List<ReportSummaryGroup>> SummarizeAsync(
        MesArchiveDbContext archiveDatabase, Guid tenantId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
        Guid? machineId, CancellationToken cancellationToken)
    {
        var groups = await archiveDatabase.ProductionOrders.AsNoTracking()
            .Where(order => order.TenantId == tenantId && order.FinishedAtUtc >= fromUtc && order.FinishedAtUtc <= toUtc)
            .GroupBy(order => order.Status)
            .Select(group => new { Name = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        return groups.Select(group => new ReportSummaryGroup(group.Name, group.Count)).OrderByDescending(group => group.Count).ToList();
    }
}

internal sealed class MachineAlarmDataset : IOdsDataset
{
    public string Key => "machine-alarms";
    public string Title => "Machine alarms";
    public string Description => "Alarms that were raised and cleared. Choose a machine: the ODS indexes alarms per machine and time.";
    public string SummaryGroupName => "Severity";
    public bool RequiresMachine => true;

    public IReadOnlyList<ReportColumn> Columns { get; } =
    [
        new("raisedAt", "Raised"), new("clearedAt", "Cleared"), new("code", "Code"), new("severity", "Severity"),
        new("message", "Message"), new("triggerValue", "Trigger value"), new("acknowledgedBy", "Acknowledged by"),
    ];

    public async Task<List<ReportRow>> LoadAsync(
        MesArchiveDbContext archiveDatabase, Guid tenantId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
        ReportCursor? cursor, Guid? machineId, int rowCount, CancellationToken cancellationToken)
    {
        var alarms = archiveDatabase.MachineAlarms.AsNoTracking()
            .Where(alarm => alarm.MachineId == machineId!.Value && alarm.TenantId == tenantId
                && alarm.RaisedAtUtc >= fromUtc && alarm.RaisedAtUtc <= toUtc);
        if (cursor is not null)
        {
            alarms = alarms.Where(alarm =>
                alarm.RaisedAtUtc < cursor.At || (alarm.RaisedAtUtc == cursor.At && alarm.Id.CompareTo(cursor.Id) < 0));
        }

        var loadedRows = await alarms
            .OrderByDescending(alarm => alarm.RaisedAtUtc).ThenByDescending(alarm => alarm.Id)
            .Take(rowCount)
            .Select(alarm => new
            {
                alarm.RaisedAtUtc, alarm.Id, alarm.ClearedAtUtc, alarm.Code, alarm.Severity, alarm.Message,
                alarm.TriggerValue, alarm.AcknowledgedBy,
            })
            .ToListAsync(cancellationToken);

        return loadedRows
            .Select(row => new ReportRow(row.RaisedAtUtc, row.Id, new object?[]
            {
                row.RaisedAtUtc, row.ClearedAtUtc, row.Code, row.Severity, row.Message, row.TriggerValue, row.AcknowledgedBy,
            }))
            .ToList();
    }

    public async Task<List<ReportSummaryGroup>> SummarizeAsync(
        MesArchiveDbContext archiveDatabase, Guid tenantId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
        Guid? machineId, CancellationToken cancellationToken)
    {
        var groups = await archiveDatabase.MachineAlarms.AsNoTracking()
            .Where(alarm => alarm.MachineId == machineId!.Value && alarm.TenantId == tenantId
                && alarm.RaisedAtUtc >= fromUtc && alarm.RaisedAtUtc <= toUtc)
            .GroupBy(alarm => alarm.Severity)
            .Select(group => new { Name = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        return groups.Select(group => new ReportSummaryGroup(group.Name, group.Count)).OrderByDescending(group => group.Count).ToList();
    }
}

internal sealed class MachineStateDataset : IOdsDataset
{
    public string Key => "machine-states";
    public string Title => "Machine states";
    public string Description => "Running, stopped and other states per machine with start and end. Choose a machine.";
    public string SummaryGroupName => "State";
    public bool RequiresMachine => true;

    public IReadOnlyList<ReportColumn> Columns { get; } =
    [
        new("startedAt", "Started"), new("endedAt", "Ended"), new("state", "State"), new("minutes", "Minutes"),
    ];

    public async Task<List<ReportRow>> LoadAsync(
        MesArchiveDbContext archiveDatabase, Guid tenantId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
        ReportCursor? cursor, Guid? machineId, int rowCount, CancellationToken cancellationToken)
    {
        var states = archiveDatabase.StateHistory.AsNoTracking()
            .Where(state => state.MachineId == machineId!.Value && state.TenantId == tenantId
                && state.StartUtc >= fromUtc && state.StartUtc <= toUtc);
        if (cursor is not null)
        {
            states = states.Where(state =>
                state.StartUtc < cursor.At || (state.StartUtc == cursor.At && state.Id.CompareTo(cursor.Id) < 0));
        }

        var loadedRows = await states
            .OrderByDescending(state => state.StartUtc).ThenByDescending(state => state.Id)
            .Take(rowCount)
            .Select(state => new { state.StartUtc, state.Id, state.EndUtc, state.State })
            .ToListAsync(cancellationToken);

        return loadedRows
            .Select(row => new ReportRow(row.StartUtc, row.Id, new object?[]
            {
                row.StartUtc, row.EndUtc, row.State, Math.Round((row.EndUtc - row.StartUtc).TotalMinutes, 2),
            }))
            .ToList();
    }

    public async Task<List<ReportSummaryGroup>> SummarizeAsync(
        MesArchiveDbContext archiveDatabase, Guid tenantId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
        Guid? machineId, CancellationToken cancellationToken)
    {
        var groups = await archiveDatabase.StateHistory.AsNoTracking()
            .Where(state => state.MachineId == machineId!.Value && state.TenantId == tenantId
                && state.StartUtc >= fromUtc && state.StartUtc <= toUtc)
            .GroupBy(state => state.State)
            .Select(group => new { Name = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        return groups.Select(group => new ReportSummaryGroup(group.Name, group.Count)).OrderByDescending(group => group.Count).ToList();
    }
}
