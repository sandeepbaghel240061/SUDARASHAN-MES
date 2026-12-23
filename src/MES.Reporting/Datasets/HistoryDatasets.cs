using MES.Application.Abstractions;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;
using static MES.Reporting.Datasets.DatasetHelpers;

namespace MES.Reporting.Datasets;

/// <summary>
/// Stock movements. Recent movements come from the live database (PDS); older movements that were moved to the
/// historical database (ODS) are added when it is configured.
/// </summary>
internal sealed class InventoryMovementDataset(IInventoryHistoryArchive historyArchive, ICurrentUser currentUser) : IReportDataset
{
    public string Key => "inventory-movements";
    public string Title => "Stock movements";
    public string Description => "Every stock movement (receipt, issue, transfer, adjustment) with material, lot, locations and quantity. Recent movements from the live database, older ones from the historical database when it is configured.";
    public string ReadPermission => Permissions.Inventory.Read;
    public string DateFieldKey => "postedAt";

    public IReadOnlyList<ReportFieldInfo> Fields { get; } =
    [
        Text("type", "Type"), Text("materialCode", "Material"), Text("materialName", "Material name"),
        Text("lotNumber", "Lot"), Text("serialNumber", "Serial number"),
        Text("fromLocation", "From location"), Text("toLocation", "To location"),
        Number("quantity", "Quantity"), Text("unit", "Unit"), Text("orderNumber", "Order"),
        Number("operationNumber", "Operation"), Text("reason", "Reason"), Text("reference", "Reference"),
        Date("postedAt", "Posted"), Text("postedBy", "Posted by"), Text("source", "Source (live or archive)"),
    ];

    public async Task<ReportDatasetRows> LoadAsync(
        IApplicationDbContext db, DateTimeOffset now, DateTimeOffset? from, DateTimeOffset? to, int rowLimit, CancellationToken cancellationToken)
    {
        var movements = db.InventoryMovements.AsNoTracking().AsQueryable();
        if (from is { } fromValue)
        {
            movements = movements.Where(movement => movement.PostedAtUtc >= fromValue);
        }
        if (to is { } toValue)
        {
            movements = movements.Where(movement => movement.PostedAtUtc <= toValue);
        }
        var loadedMovements = await movements
            .OrderByDescending(movement => movement.PostedAtUtc)
            .Take(rowLimit + 1)
            .ToListAsync(cancellationToken);

        var sourceRecords = new List<(ArchivedInventoryMovement Movement, bool IsArchived)>();
        foreach (var movement in loadedMovements)
        {
            sourceRecords.Add((ToRecord(movement), false));
        }

        if (historyArchive.IsConfigured && sourceRecords.Count <= rowLimit && currentUser.TenantId is { } tenantId)
        {
            var archivedMovements = await historyArchive.MovementsAsync(
                new InventoryMovementQuery(
                    tenantId, MaterialId: null, LotId: null, SerialUnitId: null, StorageLocationId: null,
                    ProductionOrderId: null, FromUtc: from, ToUtc: to, MaximumRows: rowLimit + 1 - sourceRecords.Count),
                cancellationToken);
            var liveIds = loadedMovements.Select(movement => movement.Id).ToHashSet();
            foreach (var archivedMovement in archivedMovements)
            {
                if (!liveIds.Contains(archivedMovement.Id))
                {
                    sourceRecords.Add((archivedMovement, true));
                }
            }
        }

        var materialIds = sourceRecords.Select(record => record.Movement.MaterialId).Distinct().ToList();
        var materials = await db.Materials.AsNoTracking()
            .Where(material => materialIds.Contains(material.Id))
            .Select(material => new { material.Id, material.Code, material.Name })
            .ToDictionaryAsync(material => material.Id, cancellationToken);
        var lotIds = sourceRecords.Where(record => record.Movement.LotId != null).Select(record => record.Movement.LotId!.Value).Distinct().ToList();
        var lotNumbers = await db.MaterialLots.AsNoTracking()
            .Where(lot => lotIds.Contains(lot.Id))
            .ToDictionaryAsync(lot => lot.Id, lot => lot.LotNumber, cancellationToken);
        var serialUnitIds = sourceRecords.Where(record => record.Movement.SerialUnitId != null).Select(record => record.Movement.SerialUnitId!.Value).Distinct().ToList();
        var serialNumbers = await db.SerialUnits.AsNoTracking()
            .Where(serialUnit => serialUnitIds.Contains(serialUnit.Id))
            .ToDictionaryAsync(serialUnit => serialUnit.Id, serialUnit => serialUnit.SerialNumber, cancellationToken);
        var locationIds = sourceRecords
            .SelectMany(record => new[] { record.Movement.FromLocationId, record.Movement.ToLocationId })
            .Where(locationId => locationId != null)
            .Select(locationId => locationId!.Value)
            .Distinct()
            .ToList();
        var locationCodes = await (from location in db.StorageLocations.AsNoTracking()
                                   join warehouse in db.Warehouses.AsNoTracking() on location.WarehouseId equals warehouse.Id
                                   where locationIds.Contains(location.Id)
                                   select new { location.Id, Code = warehouse.Code + "/" + location.Code })
            .ToDictionaryAsync(location => location.Id, location => location.Code, cancellationToken);
        var orderIds = sourceRecords.Where(record => record.Movement.ProductionOrderId != null).Select(record => record.Movement.ProductionOrderId!.Value).Distinct().ToList();
        var orderNumbers = await db.ProductionOrders.AsNoTracking()
            .Where(order => orderIds.Contains(order.Id))
            .ToDictionaryAsync(order => order.Id, order => order.Number, cancellationToken);
        var unitCodes = await db.UnitsOfMeasure.AsNoTracking()
            .ToDictionaryAsync(unitOfMeasure => unitOfMeasure.Id, unitOfMeasure => unitOfMeasure.Code, cancellationToken);

        var rows = new List<ReportRow>();
        foreach (var (movement, isArchived) in sourceRecords.OrderByDescending(record => record.Movement.PostedAtUtc))
        {
            materials.TryGetValue(movement.MaterialId, out var material);
            string? lotNumber = null;
            if (movement.LotId is { } lotId)
            {
                lotNumbers.TryGetValue(lotId, out lotNumber);
            }
            string? serialNumber = null;
            if (movement.SerialUnitId is { } serialUnitId)
            {
                serialNumbers.TryGetValue(serialUnitId, out serialNumber);
            }
            string? fromLocation = null;
            if (movement.FromLocationId is { } fromLocationId)
            {
                locationCodes.TryGetValue(fromLocationId, out fromLocation);
            }
            string? toLocation = null;
            if (movement.ToLocationId is { } toLocationId)
            {
                locationCodes.TryGetValue(toLocationId, out toLocation);
            }
            string? orderNumber = null;
            if (movement.ProductionOrderId is { } orderId)
            {
                orderNumbers.TryGetValue(orderId, out orderNumber);
            }
            unitCodes.TryGetValue(movement.UomId, out var unitCode);
            rows.Add(new ReportRow
            {
                ["type"] = movement.Type,
                ["materialCode"] = material?.Code,
                ["materialName"] = material?.Name,
                ["lotNumber"] = lotNumber,
                ["serialNumber"] = serialNumber,
                ["fromLocation"] = fromLocation,
                ["toLocation"] = toLocation,
                ["quantity"] = movement.Quantity,
                ["unit"] = unitCode,
                ["orderNumber"] = orderNumber,
                ["operationNumber"] = movement.OperationNumber is { } operationNumber ? (decimal)operationNumber : null,
                ["reason"] = movement.Reason,
                ["reference"] = movement.Reference,
                ["postedAt"] = movement.PostedAtUtc,
                ["postedBy"] = movement.PostedBy,
                ["source"] = isArchived ? "archive" : "live",
            });
        }
        return Finish(rows, rowLimit);
    }

    private static ArchivedInventoryMovement ToRecord(MES.Domain.Inventory.InventoryMovement movement)
    {
        return new ArchivedInventoryMovement(
            movement.Id,
            movement.TenantId,
            movement.Type.ToString(),
            movement.PlantId,
            movement.MaterialId,
            movement.LotId,
            movement.SerialUnitId,
            movement.FromLocationId,
            movement.ToLocationId,
            movement.Quantity,
            movement.UomId,
            movement.ProductionOrderId,
            movement.OrderComponentId,
            movement.OperationNumber,
            movement.Reason,
            movement.Reference,
            movement.PostedAtUtc,
            movement.PostedBy);
    }
}

/// <summary>
/// Quality measurements (inspection and operation checkpoint values). Recent measurements come from the live
/// database (PDS); older ones that were moved to the historical database (ODS) are added when it is configured.
/// </summary>
internal sealed class QualityMeasurementDataset(IQualityHistoryArchive historyArchive, ICurrentUser currentUser) : IReportDataset
{
    public string Key => "quality-measurements";
    public string Title => "Quality measurements";
    public string Description => "Every measured value with its limits and whether it conforms. Recent measurements from the live database, older ones from the historical database when it is configured.";
    public string ReadPermission => Permissions.Quality.Read;
    public string DateFieldKey => "recordedAt";

    public IReadOnlyList<ReportFieldInfo> Fields { get; } =
    [
        Text("characteristic", "Characteristic"), Text("materialCode", "Material"), Text("orderNumber", "Order"),
        Text("machineCode", "Machine"), Number("sampleNumber", "Sample"), Number("value", "Value"),
        Number("lowerLimit", "Lower limit"), Number("upperLimit", "Upper limit"), Flag("isConforming", "Conforming"),
        Text("serialNumber", "Serial number"), Text("defectCode", "Defect"), Text("comment", "Comment"),
        Flag("isValid", "Valid"), Text("origin", "Origin"), Date("recordedAt", "Recorded"), Text("recordedBy", "Recorded by"),
        Text("source", "Source (live or archive)"),
    ];

    public async Task<ReportDatasetRows> LoadAsync(
        IApplicationDbContext db, DateTimeOffset now, DateTimeOffset? from, DateTimeOffset? to, int rowLimit, CancellationToken cancellationToken)
    {
        var measurements = db.QualityMeasurements.AsNoTracking().AsQueryable();
        if (from is { } fromValue)
        {
            measurements = measurements.Where(measurement => measurement.RecordedAtUtc >= fromValue);
        }
        if (to is { } toValue)
        {
            measurements = measurements.Where(measurement => measurement.RecordedAtUtc <= toValue);
        }
        var loadedMeasurements = await measurements
            .OrderByDescending(measurement => measurement.RecordedAtUtc)
            .Take(rowLimit + 1)
            .ToListAsync(cancellationToken);

        var sourceRecords = new List<(ArchivedQualityMeasurement Measurement, bool IsArchived)>();
        foreach (var measurement in loadedMeasurements)
        {
            sourceRecords.Add((ToRecord(measurement), false));
        }

        if (historyArchive.IsConfigured && sourceRecords.Count <= rowLimit && currentUser.TenantId is { } tenantId)
        {
            var archivedMeasurements = await historyArchive.MeasurementsAsync(
                new QualityMeasurementQuery(
                    tenantId, InspectionCharacteristicId: null, QualityCheckpointId: null, InspectionLotId: null,
                    OrderOperationId: null, FromUtc: from, ToUtc: to, ValidOnly: false,
                    MaximumRows: rowLimit + 1 - sourceRecords.Count),
                cancellationToken);
            var liveIds = loadedMeasurements.Select(measurement => measurement.Id).ToHashSet();
            foreach (var archivedMeasurement in archivedMeasurements)
            {
                if (!liveIds.Contains(archivedMeasurement.Id))
                {
                    sourceRecords.Add((archivedMeasurement, true));
                }
            }
        }

        var materialIds = sourceRecords.Where(record => record.Measurement.MaterialId != null).Select(record => record.Measurement.MaterialId!.Value).Distinct().ToList();
        var materialCodes = await db.Materials.AsNoTracking()
            .Where(material => materialIds.Contains(material.Id))
            .ToDictionaryAsync(material => material.Id, material => material.Code, cancellationToken);
        var orderIds = sourceRecords.Where(record => record.Measurement.ProductionOrderId != null).Select(record => record.Measurement.ProductionOrderId!.Value).Distinct().ToList();
        var orderNumbers = await db.ProductionOrders.AsNoTracking()
            .Where(order => orderIds.Contains(order.Id))
            .ToDictionaryAsync(order => order.Id, order => order.Number, cancellationToken);
        var machineIds = sourceRecords.Where(record => record.Measurement.MachineId != null).Select(record => record.Measurement.MachineId!.Value).Distinct().ToList();
        var machineCodes = await db.Machines.AsNoTracking()
            .Where(machine => machineIds.Contains(machine.Id))
            .ToDictionaryAsync(machine => machine.Id, machine => machine.Code, cancellationToken);
        var defectCodeIds = sourceRecords.Where(record => record.Measurement.DefectCodeId != null).Select(record => record.Measurement.DefectCodeId!.Value).Distinct().ToList();
        var defectCodes = await db.DefectCodes.AsNoTracking()
            .Where(defectCode => defectCodeIds.Contains(defectCode.Id))
            .ToDictionaryAsync(defectCode => defectCode.Id, defectCode => defectCode.Code, cancellationToken);

        var rows = new List<ReportRow>();
        foreach (var (measurement, isArchived) in sourceRecords.OrderByDescending(record => record.Measurement.RecordedAtUtc))
        {
            string? materialCode = null;
            if (measurement.MaterialId is { } materialId)
            {
                materialCodes.TryGetValue(materialId, out materialCode);
            }
            string? orderNumber = null;
            if (measurement.ProductionOrderId is { } orderId)
            {
                orderNumbers.TryGetValue(orderId, out orderNumber);
            }
            string? machineCode = null;
            if (measurement.MachineId is { } machineId)
            {
                machineCodes.TryGetValue(machineId, out machineCode);
            }
            string? defectCode = null;
            if (measurement.DefectCodeId is { } defectCodeId)
            {
                defectCodes.TryGetValue(defectCodeId, out defectCode);
            }
            rows.Add(new ReportRow
            {
                ["characteristic"] = measurement.CharacteristicName,
                ["materialCode"] = materialCode,
                ["orderNumber"] = orderNumber,
                ["machineCode"] = machineCode,
                ["sampleNumber"] = (decimal)measurement.SampleNumber,
                ["value"] = measurement.Value,
                ["lowerLimit"] = measurement.LowerLimit,
                ["upperLimit"] = measurement.UpperLimit,
                ["isConforming"] = measurement.IsConforming,
                ["serialNumber"] = measurement.SerialNumber,
                ["defectCode"] = defectCode,
                ["comment"] = measurement.Comment,
                ["isValid"] = measurement.IsValid,
                ["origin"] = measurement.Source,
                ["recordedAt"] = measurement.RecordedAtUtc,
                ["recordedBy"] = measurement.RecordedBy,
                ["source"] = isArchived ? "archive" : "live",
            });
        }
        return Finish(rows, rowLimit);
    }

    private static ArchivedQualityMeasurement ToRecord(MES.Domain.Quality.QualityMeasurement measurement)
    {
        return new ArchivedQualityMeasurement(
            measurement.Id,
            measurement.TenantId,
            measurement.Source.ToString(),
            measurement.MaterialId,
            measurement.PlantId,
            measurement.InspectionLotId,
            measurement.InspectionResultId,
            measurement.InspectionCharacteristicId,
            measurement.ProductionOrderId,
            measurement.OrderOperationId,
            measurement.QualityCheckpointId,
            measurement.MachineId,
            measurement.CharacteristicName,
            measurement.LowerLimit,
            measurement.UpperLimit,
            measurement.SampleNumber,
            measurement.Value,
            measurement.IsConforming,
            measurement.SerialNumber,
            measurement.DefectCodeId,
            measurement.Comment,
            measurement.IsValid,
            measurement.RecordedAtUtc,
            measurement.RecordedBy);
    }
}

/// <summary>
/// Machine alarms. Recent alarms come from the live database (PDS); older alarms that were moved to the historical
/// database (ODS) are added when it is configured.
/// </summary>
internal sealed class MachineAlarmDataset(IMachineHistoryArchive historyArchive, ICurrentUser currentUser) : IReportDataset
{
    public string Key => "machine-alarms";
    public string Title => "Machine alarms";
    public string Description => "Alarms raised by machine alarm rules with severity, trigger value, how long they lasted and who acknowledged them. Recent alarms from the live database, older ones from the historical database when it is configured.";
    public string ReadPermission => Permissions.Machines.Read;
    public string DateFieldKey => "raisedAt";

    public IReadOnlyList<ReportFieldInfo> Fields { get; } =
    [
        Text("machineCode", "Machine"), Text("machineName", "Machine name"), Text("alarmCode", "Alarm"),
        Text("message", "Message"), Text("severity", "Severity"), Text("triggerValue", "Trigger value"),
        Date("raisedAt", "Raised"), Date("clearedAt", "Cleared"), Number("durationMinutes", "Duration (minutes)"),
        Flag("isActive", "Still active"), Date("acknowledgedAt", "Acknowledged"), Text("acknowledgedBy", "Acknowledged by"),
        Text("source", "Source (live or archive)"),
    ];

    public async Task<ReportDatasetRows> LoadAsync(
        IApplicationDbContext db, DateTimeOffset now, DateTimeOffset? from, DateTimeOffset? to, int rowLimit, CancellationToken cancellationToken)
    {
        var alarms = db.MachineAlarms.AsNoTracking().AsQueryable();
        if (from is { } fromValue)
        {
            alarms = alarms.Where(alarm => alarm.RaisedAtUtc >= fromValue);
        }
        if (to is { } toValue)
        {
            alarms = alarms.Where(alarm => alarm.RaisedAtUtc <= toValue);
        }
        var loadedAlarms = await alarms
            .OrderByDescending(alarm => alarm.RaisedAtUtc)
            .Take(rowLimit + 1)
            .ToListAsync(cancellationToken);

        var sourceRecords = new List<(ArchivedMachineAlarm Alarm, DateTimeOffset? ClearedAtUtc, bool IsArchived)>();
        foreach (var alarm in loadedAlarms)
        {
            var record = new ArchivedMachineAlarm(
                alarm.Id, alarm.TenantId, alarm.MachineId, alarm.AlarmRuleId, alarm.Code, alarm.Message,
                alarm.Severity.ToString(), alarm.TriggerValue, alarm.RaisedAtUtc, alarm.ClearedAtUtc ?? default,
                alarm.AcknowledgedAtUtc, alarm.AcknowledgedBy, alarm.AndonCallId);
            sourceRecords.Add((record, alarm.ClearedAtUtc, false));
        }

        if (historyArchive.IsConfigured && sourceRecords.Count <= rowLimit && currentUser.TenantId is { } tenantId)
        {
            var archivedAlarms = await historyArchive.AlarmsAsync(
                tenantId, from, to, rowLimit + 1 - sourceRecords.Count, cancellationToken);
            var liveIds = loadedAlarms.Select(alarm => alarm.Id).ToHashSet();
            foreach (var archivedAlarm in archivedAlarms)
            {
                if (!liveIds.Contains(archivedAlarm.Id))
                {
                    sourceRecords.Add((archivedAlarm, archivedAlarm.ClearedAtUtc, true));
                }
            }
        }

        var machineIds = sourceRecords.Select(record => record.Alarm.MachineId).Distinct().ToList();
        var machines = await db.Machines.AsNoTracking()
            .Where(machine => machineIds.Contains(machine.Id))
            .Select(machine => new { machine.Id, machine.Code, machine.Name })
            .ToDictionaryAsync(machine => machine.Id, cancellationToken);

        var rows = new List<ReportRow>();
        foreach (var (alarm, clearedAtUtc, isArchived) in sourceRecords.OrderByDescending(record => record.Alarm.RaisedAtUtc))
        {
            machines.TryGetValue(alarm.MachineId, out var machine);
            rows.Add(new ReportRow
            {
                ["machineCode"] = machine?.Code,
                ["machineName"] = machine?.Name,
                ["alarmCode"] = alarm.Code,
                ["message"] = alarm.Message,
                ["severity"] = alarm.Severity,
                ["triggerValue"] = alarm.TriggerValue,
                ["raisedAt"] = alarm.RaisedAtUtc,
                ["clearedAt"] = clearedAtUtc,
                ["durationMinutes"] = Minutes(alarm.RaisedAtUtc, clearedAtUtc ?? now),
                ["isActive"] = clearedAtUtc is null,
                ["acknowledgedAt"] = alarm.AcknowledgedAtUtc,
                ["acknowledgedBy"] = alarm.AcknowledgedBy,
                ["source"] = isArchived ? "archive" : "live",
            });
        }
        return Finish(rows, rowLimit);
    }
}
