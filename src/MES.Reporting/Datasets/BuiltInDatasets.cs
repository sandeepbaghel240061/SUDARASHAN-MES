using MES.Application.Abstractions;
using MES.Domain.Machines;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;
using static MES.Reporting.Datasets.DatasetHelpers;

namespace MES.Reporting.Datasets;

/// <summary>Production orders with product, plant, quantities, scrap rate and lateness.</summary>
internal sealed class ProductionOrderDataset : IReportDataset
{
    public string Key => "production-orders";
    public string Title => "Production orders";
    public string Description => "Orders with product, plant, planned and actual times, good and scrap quantities and whether they are late.";
    public string ReadPermission => Permissions.Production.Read;
    public string DateFieldKey => "createdAt";

    public IReadOnlyList<ReportFieldInfo> Fields { get; } =
    [
        Text("number", "Order"), Text("type", "Type"), Text("status", "Status"),
        Text("productCode", "Product"), Text("productName", "Product name"), Text("plant", "Plant"),
        Number("quantity", "Quantity"), Number("goodQuantity", "Good quantity"), Number("scrapQuantity", "Scrap quantity"),
        Number("scrapRatePercent", "Scrap rate %"), Number("priority", "Priority"),
        Date("createdAt", "Created"), Date("plannedStart", "Planned start"), Date("dueDate", "Due date"),
        Date("actualStart", "Actual start"), Date("actualEnd", "Actual end"),
        Number("leadTimeHours", "Lead time (hours)"), Flag("isLate", "Late"), Text("batchNumber", "Batch"),
    ];

    public async Task<ReportDatasetRows> LoadAsync(
        IApplicationDbContext db, DateTimeOffset now, DateTimeOffset? from, DateTimeOffset? to, int rowLimit, CancellationToken cancellationToken)
    {
        var orders = db.ProductionOrders.AsNoTracking().AsQueryable();
        if (from is { } fromValue)
        {
            orders = orders.Where(order => order.CreatedAtUtc >= fromValue);
        }
        if (to is { } toValue)
        {
            orders = orders.Where(order => order.CreatedAtUtc <= toValue);
        }
        var loadedOrders = await orders
            .OrderByDescending(order => order.CreatedAtUtc)
            .Take(rowLimit + 1)
            .ToListAsync(cancellationToken);

        var productIds = loadedOrders.Select(order => order.ProductId).Distinct().ToList();
        var products = await db.Products.AsNoTracking()
            .Where(product => productIds.Contains(product.Id))
            .Select(product => new { product.Id, product.Code, product.Name })
            .ToDictionaryAsync(product => product.Id, cancellationToken);
        var plantIds = loadedOrders.Select(order => order.PlantId).Distinct().ToList();
        var plants = await db.Plants.AsNoTracking()
            .Where(plant => plantIds.Contains(plant.Id))
            .Select(plant => new { plant.Id, plant.Code })
            .ToDictionaryAsync(plant => plant.Id, plant => plant.Code, cancellationToken);

        var rows = new List<ReportRow>();
        foreach (var order in loadedOrders)
        {
            products.TryGetValue(order.ProductId, out var product);
            plants.TryGetValue(order.PlantId, out var plantCode);
            var producedQuantity = order.GoodQuantity + order.ScrapQuantity;
            decimal? scrapRate = producedQuantity > 0
                ? Math.Round(order.ScrapQuantity / producedQuantity * 100m, 2)
                : null;
            var finishedAt = order.ActualEnd;
            var isLate = order.DueDate is { } dueDate
                && (finishedAt is { } end ? end > dueDate : now > dueDate);
            rows.Add(new ReportRow
            {
                ["number"] = order.Number,
                ["type"] = order.Type.ToString(),
                ["status"] = order.Status.ToString(),
                ["productCode"] = product?.Code,
                ["productName"] = product?.Name,
                ["plant"] = plantCode,
                ["quantity"] = order.Quantity,
                ["goodQuantity"] = order.GoodQuantity,
                ["scrapQuantity"] = order.ScrapQuantity,
                ["scrapRatePercent"] = scrapRate,
                ["priority"] = (decimal)order.Priority,
                ["createdAt"] = order.CreatedAtUtc,
                ["plannedStart"] = order.PlannedStart,
                ["dueDate"] = order.DueDate,
                ["actualStart"] = order.ActualStart,
                ["actualEnd"] = order.ActualEnd,
                ["leadTimeHours"] = Minutes(order.ActualStart, order.ActualEnd) / 60m,
                ["isLate"] = order.DueDate is null ? null : isLate,
                ["batchNumber"] = order.BatchNumber,
            });
        }
        return Finish(rows, rowLimit);
    }
}

/// <summary>Material lots with material, supplier, status and expiry.</summary>
internal sealed class MaterialLotDataset : IReportDataset
{
    public string Key => "material-lots";
    public string Title => "Material lots";
    public string Description => "Lots with material, supplier, origin, status, received quantity and days until expiry.";
    public string ReadPermission => Permissions.Inventory.Read;
    public string DateFieldKey => "firstSeenAt";

    public IReadOnlyList<ReportFieldInfo> Fields { get; } =
    [
        Text("lotNumber", "Lot"), Text("materialCode", "Material"), Text("materialName", "Material name"),
        Text("origin", "Origin"), Text("status", "Status"), Text("statusReason", "Status reason"),
        Text("supplier", "Supplier"), Text("supplierLotNumber", "Supplier lot"),
        Number("receivedQuantity", "Received quantity"),
        Date("firstSeenAt", "First seen"), Date("manufacturedOn", "Manufactured"), Date("expiresOn", "Expires"),
        Number("daysToExpiry", "Days to expiry"),
    ];

    public async Task<ReportDatasetRows> LoadAsync(
        IApplicationDbContext db, DateTimeOffset now, DateTimeOffset? from, DateTimeOffset? to, int rowLimit, CancellationToken cancellationToken)
    {
        var lots = db.MaterialLots.AsNoTracking().AsQueryable();
        if (from is { } fromValue)
        {
            lots = lots.Where(lot => lot.CreatedFirstAtUtc >= fromValue);
        }
        if (to is { } toValue)
        {
            lots = lots.Where(lot => lot.CreatedFirstAtUtc <= toValue);
        }
        var loadedLots = await lots
            .OrderByDescending(lot => lot.CreatedFirstAtUtc)
            .Take(rowLimit + 1)
            .ToListAsync(cancellationToken);

        var materialIds = loadedLots.Select(lot => lot.MaterialId).Distinct().ToList();
        var materials = await db.Materials.AsNoTracking()
            .Where(material => materialIds.Contains(material.Id))
            .Select(material => new { material.Id, material.Code, material.Name })
            .ToDictionaryAsync(material => material.Id, cancellationToken);
        var supplierIds = loadedLots.Where(lot => lot.SupplierId != null).Select(lot => lot.SupplierId!.Value).Distinct().ToList();
        var suppliers = await db.Suppliers.AsNoTracking()
            .Where(supplier => supplierIds.Contains(supplier.Id))
            .Select(supplier => new { supplier.Id, supplier.Code })
            .ToDictionaryAsync(supplier => supplier.Id, supplier => supplier.Code, cancellationToken);

        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var rows = new List<ReportRow>();
        foreach (var lot in loadedLots)
        {
            materials.TryGetValue(lot.MaterialId, out var material);
            string? supplierCode = null;
            if (lot.SupplierId is { } supplierId)
            {
                suppliers.TryGetValue(supplierId, out supplierCode);
            }
            decimal? daysToExpiry = lot.ExpiresOn is { } expiresOn
                ? expiresOn.DayNumber - today.DayNumber
                : null;
            rows.Add(new ReportRow
            {
                ["lotNumber"] = lot.LotNumber,
                ["materialCode"] = material?.Code,
                ["materialName"] = material?.Name,
                ["origin"] = lot.Origin.ToString(),
                ["status"] = lot.Status.ToString(),
                ["statusReason"] = lot.StatusReason,
                ["supplier"] = supplierCode,
                ["supplierLotNumber"] = lot.SupplierLotNumber,
                ["receivedQuantity"] = lot.ReceivedQuantity,
                ["firstSeenAt"] = lot.CreatedFirstAtUtc,
                ["manufacturedOn"] = DateOf(lot.ManufacturedOn),
                ["expiresOn"] = DateOf(lot.ExpiresOn),
                ["daysToExpiry"] = daysToExpiry,
            });
        }
        return Finish(rows, rowLimit);
    }
}

/// <summary>Nonconformances with severity, defect code, source and time to close.</summary>
internal sealed class NonconformanceDataset : IReportDataset
{
    public string Key => "nonconformances";
    public string Title => "Nonconformances";
    public string Description => "Nonconformance reports with source, severity, defect code, material, order, disposition and days open.";
    public string ReadPermission => Permissions.Quality.Read;
    public string DateFieldKey => "reportedAt";

    public IReadOnlyList<ReportFieldInfo> Fields { get; } =
    [
        Text("number", "Number"), Text("title", "Title"), Text("source", "Source"), Text("severity", "Severity"),
        Text("status", "Status"), Text("defectCode", "Defect code"), Text("materialCode", "Material"),
        Text("orderNumber", "Order"), Number("affectedQuantity", "Affected quantity"), Text("disposition", "Disposition"),
        Text("reportedBy", "Reported by"), Date("reportedAt", "Reported"), Date("closedAt", "Closed"),
        Number("daysOpen", "Days open"),
    ];

    public async Task<ReportDatasetRows> LoadAsync(
        IApplicationDbContext db, DateTimeOffset now, DateTimeOffset? from, DateTimeOffset? to, int rowLimit, CancellationToken cancellationToken)
    {
        var reports = db.Nonconformances.AsNoTracking().AsQueryable();
        if (from is { } fromValue)
        {
            reports = reports.Where(report => report.ReportedAtUtc >= fromValue);
        }
        if (to is { } toValue)
        {
            reports = reports.Where(report => report.ReportedAtUtc <= toValue);
        }
        var loadedReports = await reports
            .OrderByDescending(report => report.ReportedAtUtc)
            .Take(rowLimit + 1)
            .ToListAsync(cancellationToken);

        var defectCodeIds = loadedReports.Where(report => report.DefectCodeId != null).Select(report => report.DefectCodeId!.Value).Distinct().ToList();
        var defectCodes = await db.DefectCodes.AsNoTracking()
            .Where(defectCode => defectCodeIds.Contains(defectCode.Id))
            .Select(defectCode => new { defectCode.Id, defectCode.Code })
            .ToDictionaryAsync(defectCode => defectCode.Id, defectCode => defectCode.Code, cancellationToken);
        var materialIds = loadedReports.Where(report => report.MaterialId != null).Select(report => report.MaterialId!.Value).Distinct().ToList();
        var materials = await db.Materials.AsNoTracking()
            .Where(material => materialIds.Contains(material.Id))
            .Select(material => new { material.Id, material.Code })
            .ToDictionaryAsync(material => material.Id, material => material.Code, cancellationToken);
        var orderIds = loadedReports.Where(report => report.ProductionOrderId != null).Select(report => report.ProductionOrderId!.Value).Distinct().ToList();
        var orders = await db.ProductionOrders.AsNoTracking()
            .Where(order => orderIds.Contains(order.Id))
            .Select(order => new { order.Id, order.Number })
            .ToDictionaryAsync(order => order.Id, order => order.Number, cancellationToken);

        var rows = new List<ReportRow>();
        foreach (var report in loadedReports)
        {
            string? defectCode = null;
            if (report.DefectCodeId is { } defectCodeId)
            {
                defectCodes.TryGetValue(defectCodeId, out defectCode);
            }
            string? materialCode = null;
            if (report.MaterialId is { } materialId)
            {
                materials.TryGetValue(materialId, out materialCode);
            }
            string? orderNumber = null;
            if (report.ProductionOrderId is { } orderId)
            {
                orders.TryGetValue(orderId, out orderNumber);
            }
            var endOfOpenPeriod = report.ClosedAtUtc ?? now;
            rows.Add(new ReportRow
            {
                ["number"] = report.Number,
                ["title"] = report.Title,
                ["source"] = report.Source.ToString(),
                ["severity"] = report.Severity.ToString(),
                ["status"] = report.Status.ToString(),
                ["defectCode"] = defectCode,
                ["materialCode"] = materialCode,
                ["orderNumber"] = orderNumber,
                ["affectedQuantity"] = report.AffectedQuantity,
                ["disposition"] = report.Disposition?.ToString(),
                ["reportedBy"] = report.ReportedBy,
                ["reportedAt"] = report.ReportedAtUtc,
                ["closedAt"] = report.ClosedAtUtc,
                ["daysOpen"] = Math.Round((decimal)Math.Max(0, (endOfOpenPeriod - report.ReportedAtUtc).TotalDays), 1),
            });
        }
        return Finish(rows, rowLimit);
    }
}

/// <summary>Maintenance work orders with equipment, downtime and repair time.</summary>
internal sealed class MaintenanceWorkOrderDataset : IReportDataset
{
    public string Key => "maintenance-work-orders";
    public string Title => "Maintenance work orders";
    public string Description => "Work orders with type, priority, equipment, technician, failure code, downtime and repair time.";
    public string ReadPermission => Permissions.Maintenance.Read;
    public string DateFieldKey => "reportedAt";

    public IReadOnlyList<ReportFieldInfo> Fields { get; } =
    [
        Text("number", "Number"), Text("type", "Type"), Text("priority", "Priority"), Text("status", "Status"),
        Text("title", "Title"), Text("equipmentCode", "Equipment"), Text("technician", "Technician"),
        Text("failureCode", "Failure code"), Text("cause", "Cause"),
        Date("reportedAt", "Reported"), Date("failureStartedAt", "Failure started"), Date("restoredAt", "Restored"),
        Date("completedAt", "Completed"), Number("downtimeMinutes", "Downtime (minutes)"),
        Number("repairMinutes", "Repair time (minutes)"),
    ];

    public async Task<ReportDatasetRows> LoadAsync(
        IApplicationDbContext db, DateTimeOffset now, DateTimeOffset? from, DateTimeOffset? to, int rowLimit, CancellationToken cancellationToken)
    {
        var workOrders = db.MaintenanceWorkOrders.AsNoTracking().AsQueryable();
        if (from is { } fromValue)
        {
            workOrders = workOrders.Where(workOrder => workOrder.ReportedAtUtc >= fromValue);
        }
        if (to is { } toValue)
        {
            workOrders = workOrders.Where(workOrder => workOrder.ReportedAtUtc <= toValue);
        }
        var loadedWorkOrders = await workOrders
            .OrderByDescending(workOrder => workOrder.ReportedAtUtc)
            .Take(rowLimit + 1)
            .ToListAsync(cancellationToken);

        var equipmentIds = loadedWorkOrders.Where(workOrder => workOrder.EquipmentId != null).Select(workOrder => workOrder.EquipmentId!.Value).Distinct().ToList();
        var equipmentCodes = await db.Equipment.AsNoTracking()
            .Where(equipment => equipmentIds.Contains(equipment.Id))
            .Select(equipment => new { equipment.Id, equipment.Code })
            .ToDictionaryAsync(equipment => equipment.Id, equipment => equipment.Code, cancellationToken);

        var rows = new List<ReportRow>();
        foreach (var workOrder in loadedWorkOrders)
        {
            string? equipmentCode = null;
            if (workOrder.EquipmentId is { } equipmentId)
            {
                equipmentCodes.TryGetValue(equipmentId, out equipmentCode);
            }
            rows.Add(new ReportRow
            {
                ["number"] = workOrder.Number,
                ["type"] = workOrder.Type.ToString(),
                ["priority"] = workOrder.Priority.ToString(),
                ["status"] = workOrder.Status.ToString(),
                ["title"] = workOrder.Title,
                ["equipmentCode"] = equipmentCode,
                ["technician"] = workOrder.AssignedTechnician,
                ["failureCode"] = workOrder.FailureCode,
                ["cause"] = workOrder.Cause,
                ["reportedAt"] = workOrder.ReportedAtUtc,
                ["failureStartedAt"] = workOrder.FailureStartedAtUtc,
                ["restoredAt"] = workOrder.RestoredAtUtc,
                ["completedAt"] = workOrder.CompletedAtUtc,
                ["downtimeMinutes"] = Minutes(workOrder.FailureStartedAtUtc, workOrder.RestoredAtUtc),
                ["repairMinutes"] = Minutes(workOrder.StartedAtUtc, workOrder.CompletedAtUtc),
            });
        }
        return Finish(rows, rowLimit);
    }
}

/// <summary>Andon calls with location, category and response times.</summary>
internal sealed class AndonCallDataset : IReportDataset
{
    public string Key => "andon-calls";
    public string Title => "Andon calls";
    public string Description => "Calls for help with category, plant, machine, escalation level and minutes to acknowledge and resolve.";
    public string ReadPermission => Permissions.Andon.Read;
    public string DateFieldKey => "raisedAt";

    public IReadOnlyList<ReportFieldInfo> Fields { get; } =
    [
        Text("number", "Number"), Text("category", "Category"), Text("source", "Source"), Text("status", "Status"),
        Text("plant", "Plant"), Text("machine", "Machine"), Text("message", "Message"), Text("raisedBy", "Raised by"),
        Number("escalationLevel", "Escalation level"), Date("raisedAt", "Raised"), Date("acknowledgedAt", "Acknowledged"),
        Date("resolvedAt", "Resolved"), Number("minutesToAcknowledge", "Minutes to acknowledge"),
        Number("minutesToResolve", "Minutes to resolve"),
    ];

    public async Task<ReportDatasetRows> LoadAsync(
        IApplicationDbContext db, DateTimeOffset now, DateTimeOffset? from, DateTimeOffset? to, int rowLimit, CancellationToken cancellationToken)
    {
        var calls = db.AndonCalls.AsNoTracking().AsQueryable();
        if (from is { } fromValue)
        {
            calls = calls.Where(call => call.RaisedAtUtc >= fromValue);
        }
        if (to is { } toValue)
        {
            calls = calls.Where(call => call.RaisedAtUtc <= toValue);
        }
        var loadedCalls = await calls
            .OrderByDescending(call => call.RaisedAtUtc)
            .Take(rowLimit + 1)
            .ToListAsync(cancellationToken);

        var plantIds = loadedCalls.Select(call => call.PlantId).Distinct().ToList();
        var plants = await db.Plants.AsNoTracking()
            .Where(plant => plantIds.Contains(plant.Id))
            .Select(plant => new { plant.Id, plant.Code })
            .ToDictionaryAsync(plant => plant.Id, plant => plant.Code, cancellationToken);
        var machineIds = loadedCalls.Where(call => call.MachineId != null).Select(call => call.MachineId!.Value).Distinct().ToList();
        var machines = await db.Machines.AsNoTracking()
            .Where(machine => machineIds.Contains(machine.Id))
            .Select(machine => new { machine.Id, machine.Code })
            .ToDictionaryAsync(machine => machine.Id, machine => machine.Code, cancellationToken);

        var rows = new List<ReportRow>();
        foreach (var call in loadedCalls)
        {
            plants.TryGetValue(call.PlantId, out var plantCode);
            string? machineCode = null;
            if (call.MachineId is { } machineId)
            {
                machines.TryGetValue(machineId, out machineCode);
            }
            rows.Add(new ReportRow
            {
                ["number"] = call.Number,
                ["category"] = call.Category.ToString(),
                ["source"] = call.Source.ToString(),
                ["status"] = call.Status.ToString(),
                ["plant"] = plantCode,
                ["machine"] = machineCode,
                ["message"] = call.Message,
                ["raisedBy"] = call.RaisedBy,
                ["escalationLevel"] = (decimal)call.EscalationLevel,
                ["raisedAt"] = call.RaisedAtUtc,
                ["acknowledgedAt"] = call.AcknowledgedAtUtc,
                ["resolvedAt"] = call.ResolvedAtUtc,
                ["minutesToAcknowledge"] = Minutes(call.RaisedAtUtc, call.AcknowledgedAtUtc),
                ["minutesToResolve"] = Minutes(call.RaisedAtUtc, call.ResolvedAtUtc),
            });
        }
        return Finish(rows, rowLimit);
    }
}

/// <summary>
/// Machine state periods (running, idle, setup, down, offline). Recent periods come from the live database (PDS);
/// older periods that were moved to the historical database (ODS) are added when it is configured.
/// </summary>
internal sealed class MachineStateDataset(IMachineHistoryArchive historyArchive, ICurrentUser currentUser) : IReportDataset
{
    public string Key => "machine-states";
    public string Title => "Machine states";
    public string Description => "Periods in which a machine was running, idle, in setup, down or offline. Recent periods from the live database, older ones from the historical database when it is configured.";
    public string ReadPermission => Permissions.Machines.Read;
    public string DateFieldKey => "startedAt";

    public IReadOnlyList<ReportFieldInfo> Fields { get; } =
    [
        Text("machineCode", "Machine"), Text("machineName", "Machine name"), Text("state", "State"),
        Date("startedAt", "Started"), Date("endedAt", "Ended"), Number("durationMinutes", "Duration (minutes)"),
        Flag("isOpen", "Still in this state"), Text("source", "Source (live or archive)"),
    ];

    public async Task<ReportDatasetRows> LoadAsync(
        IApplicationDbContext db, DateTimeOffset now, DateTimeOffset? from, DateTimeOffset? to, int rowLimit, CancellationToken cancellationToken)
    {
        var records = db.MachineStateRecords.AsNoTracking().AsQueryable();
        if (from is { } fromValue)
        {
            records = records.Where(record => record.StartUtc >= fromValue);
        }
        if (to is { } toValue)
        {
            records = records.Where(record => record.StartUtc <= toValue);
        }
        var loadedRecords = await records
            .OrderByDescending(record => record.StartUtc)
            .Take(rowLimit + 1)
            .ToListAsync(cancellationToken);

        var machineIds = loadedRecords.Select(record => record.MachineId).Distinct().ToList();
        var machines = await db.Machines.AsNoTracking()
            .Where(machine => machineIds.Contains(machine.Id))
            .Select(machine => new { machine.Id, machine.Code, machine.Name })
            .ToDictionaryAsync(machine => machine.Id, cancellationToken);

        var rows = new List<ReportRow>();
        foreach (var record in loadedRecords)
        {
            machines.TryGetValue(record.MachineId, out var machine);
            rows.Add(new ReportRow
            {
                ["machineCode"] = machine?.Code,
                ["machineName"] = machine?.Name,
                ["state"] = record.State.ToString(),
                ["startedAt"] = record.StartUtc,
                ["endedAt"] = record.EndUtc,
                ["durationMinutes"] = Minutes(record.StartUtc, record.EndUtc ?? now),
                ["isOpen"] = record.EndUtc is null,
                ["source"] = "live",
            });
        }

        // Fill up with archived periods (older than anything the live database still holds).
        if (historyArchive.IsConfigured && rows.Count <= rowLimit && currentUser.TenantId is { } tenantId)
        {
            var archivedPeriods = await historyArchive.StatePeriodsAsync(
                tenantId, from, to, rowLimit + 1 - rows.Count, cancellationToken);
            var archivedMachineIds = archivedPeriods
                .Select(period => period.MachineId)
                .Where(machineId => !machines.ContainsKey(machineId))
                .Distinct()
                .ToList();
            if (archivedMachineIds.Count > 0)
            {
                var moreMachines = await db.Machines.AsNoTracking()
                    .Where(machine => archivedMachineIds.Contains(machine.Id))
                    .Select(machine => new { machine.Id, machine.Code, machine.Name })
                    .ToListAsync(cancellationToken);
                foreach (var machine in moreMachines)
                {
                    machines[machine.Id] = machine;
                }
            }
            foreach (var period in archivedPeriods)
            {
                machines.TryGetValue(period.MachineId, out var machine);
                rows.Add(new ReportRow
                {
                    ["machineCode"] = machine?.Code,
                    ["machineName"] = machine?.Name,
                    ["state"] = period.State,
                    ["startedAt"] = period.StartUtc,
                    ["endedAt"] = period.EndUtc,
                    ["durationMinutes"] = Minutes(period.StartUtc, period.EndUtc),
                    ["isOpen"] = false,
                    ["source"] = "archive",
                });
            }
        }
        return Finish(rows, rowLimit);
    }
}

/// <summary>Recorded reasons of every module: scrap, rework, holds, machine stops, rejected material, maintenance and quality.</summary>
internal sealed class ReasonEventDataset(IReasonCodeHistoryArchive historyArchive, ICurrentUser currentUser) : IReportDataset
{
    public string Key => "reason-events";
    public string Title => "Reasons (all modules)";
    public string Description => "Every reason recorded with the shared reason catalog: module, category, code, quantity, minutes, order and the nonconformance it raised. Recent rows from the live database, older ones from the historical database when it is configured.";
    public string ReadPermission => Permissions.ReasonCodes.Read;
    public string DateFieldKey => "occurredAt";

    public IReadOnlyList<ReportFieldInfo> Fields { get; } =
    [
        Text("module", "Module"), Text("context", "Asked when"), Text("category", "Category"), Text("code", "Reason code"),
        Text("name", "Reason"), Text("parentCode", "Group"), Number("quantity", "Quantity"), Number("minutes", "Minutes"),
        Text("orderNumber", "Order"), Text("machineCode", "Machine"), Text("nonconformance", "Nonconformance"),
        Text("recordedBy", "Recorded by"), Text("comment", "Comment"), Date("occurredAt", "Occurred"),
        Text("source", "Source (live or archive)"),
    ];

    public async Task<ReportDatasetRows> LoadAsync(
        IApplicationDbContext db, DateTimeOffset now, DateTimeOffset? from, DateTimeOffset? to, int rowLimit, CancellationToken cancellationToken)
    {
        var usages = db.ReasonCodeUsages.AsNoTracking().AsQueryable();
        if (from is { } fromValue)
        {
            usages = usages.Where(usage => usage.OccurredAtUtc >= fromValue);
        }
        if (to is { } toValue)
        {
            usages = usages.Where(usage => usage.OccurredAtUtc <= toValue);
        }
        var loadedUsages = await usages
            .OrderByDescending(usage => usage.OccurredAtUtc)
            .Take(rowLimit + 1)
            .ToListAsync(cancellationToken);

        // Both sources are turned into the same record, so the rows below are built in one place.
        var sourceRecords = new List<(ArchivedReasonUsage Usage, bool IsArchived)>();
        foreach (var usage in loadedUsages)
        {
            sourceRecords.Add((ToRecord(usage), false));
        }

        // Fill up with archived rows (older than anything the live database still holds).
        if (historyArchive.IsConfigured && sourceRecords.Count <= rowLimit && currentUser.TenantId is { } tenantId)
        {
            var archivedUsages = await historyArchive.UsagesAsync(
                new ReasonUsageHistoryQuery(
                    tenantId, from, to, Category: null, Context: null, PlantId: null, MachineId: null, MaterialId: null,
                    MaximumRows: rowLimit + 1 - sourceRecords.Count),
                cancellationToken);
            var liveIds = loadedUsages.Select(usage => usage.Id).ToHashSet();
            foreach (var archivedUsage in archivedUsages)
            {
                if (!liveIds.Contains(archivedUsage.Id))
                {
                    sourceRecords.Add((archivedUsage, true));
                }
            }
        }

        var orderIds = sourceRecords.Where(record => record.Usage.ProductionOrderId != null).Select(record => record.Usage.ProductionOrderId!.Value).Distinct().ToList();
        var orders = await db.ProductionOrders.AsNoTracking()
            .Where(order => orderIds.Contains(order.Id))
            .Select(order => new { order.Id, order.Number })
            .ToDictionaryAsync(order => order.Id, order => order.Number, cancellationToken);
        var machineIds = sourceRecords.Where(record => record.Usage.MachineId != null).Select(record => record.Usage.MachineId!.Value).Distinct().ToList();
        var machines = await db.Machines.AsNoTracking()
            .Where(machine => machineIds.Contains(machine.Id))
            .Select(machine => new { machine.Id, machine.Code })
            .ToDictionaryAsync(machine => machine.Id, machine => machine.Code, cancellationToken);
        var nonconformanceIds = sourceRecords.Where(record => record.Usage.NonconformanceId != null).Select(record => record.Usage.NonconformanceId!.Value).Distinct().ToList();
        var nonconformances = await db.Nonconformances.AsNoTracking()
            .Where(nonconformance => nonconformanceIds.Contains(nonconformance.Id))
            .Select(nonconformance => new { nonconformance.Id, nonconformance.Number })
            .ToDictionaryAsync(nonconformance => nonconformance.Id, nonconformance => nonconformance.Number, cancellationToken);

        var rows = new List<ReportRow>();
        foreach (var (usage, isArchived) in sourceRecords.OrderByDescending(record => record.Usage.OccurredAtUtc))
        {
            string? orderNumber = null;
            if (usage.ProductionOrderId is { } orderId)
            {
                orders.TryGetValue(orderId, out orderNumber);
            }
            string? machineCode = null;
            if (usage.MachineId is { } machineId)
            {
                machines.TryGetValue(machineId, out machineCode);
            }
            string? nonconformanceNumber = null;
            if (usage.NonconformanceId is { } nonconformanceId)
            {
                nonconformances.TryGetValue(nonconformanceId, out nonconformanceNumber);
            }
            var moduleName = Enum.TryParse<MES.Domain.ReasonCodes.ReasonContext>(usage.Context, out var parsedContext)
                ? MES.Domain.ReasonCodes.ReasonContextModules.ModuleOf(parsedContext)
                : null;
            rows.Add(new ReportRow
            {
                ["module"] = moduleName,
                ["context"] = usage.Context,
                ["category"] = usage.Category,
                ["code"] = usage.Code,
                ["name"] = usage.Name,
                ["parentCode"] = usage.ParentCode,
                ["quantity"] = usage.Quantity,
                ["minutes"] = usage.Minutes,
                ["orderNumber"] = orderNumber,
                ["machineCode"] = machineCode,
                ["nonconformance"] = nonconformanceNumber,
                ["recordedBy"] = usage.RecordedBy,
                ["comment"] = usage.Comment,
                ["occurredAt"] = usage.OccurredAtUtc,
                ["source"] = isArchived ? "archive" : "live",
            });
        }
        return Finish(rows, rowLimit);
    }

    private static ArchivedReasonUsage ToRecord(MES.Domain.ReasonCodes.ReasonCodeUsage usage)
    {
        return new ArchivedReasonUsage(
            usage.Id,
            usage.TenantId,
            usage.ReasonCodeId,
            usage.Code,
            usage.Name,
            usage.Category.ToString(),
            usage.ParentCode,
            usage.Context.ToString(),
            usage.OccurredAtUtc,
            usage.RecordedBy,
            usage.Comment,
            usage.Quantity,
            usage.Minutes,
            usage.PlantId,
            usage.MaterialId,
            usage.MaterialLotId,
            usage.ProductionOrderId,
            usage.OrderOperationId,
            usage.MachineId,
            usage.MaintenanceWorkOrderId,
            usage.NonconformanceId,
            usage.SourceType,
            usage.SourceId);
    }
}
