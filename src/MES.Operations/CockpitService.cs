using MES.Application.Abstractions;
using MES.Domain.Containment;
using MES.Domain.Machines;
using MES.Domain.Production;
using MES.Domain.Quality;
using MES.Domain.ShopSupport;
using MES.Domain.Wms;
using MES.Domain.Maintenance;
using MES.Domain.Recipes;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Operations;

public interface ICockpitService
{
    Task<CockpitDto> GetAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// The operations cockpit: counts of what needs attention right now across the plant. Each area is only counted
/// for users who may read it, so the cockpit never shows more than the pages behind it.
/// </summary>
internal sealed class CockpitService(IApplicationDbContext db, IAccessGuard guard, IClock clock) : ICockpitService
{
    public async Task<CockpitDto> GetAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Cockpit.Read, cancellationToken);
        var now = clock.UtcNow;
        var tiles = new List<CockpitTileDto>();

        if (await guard.HasAsync(Permissions.Production.Read, cancellationToken))
        {
            var released = await db.ProductionOrders.CountAsync(order => order.Status == OrderStatus.Released || order.Status == OrderStatus.InProgress, cancellationToken);
            var onHold = await db.ProductionOrders.CountAsync(order => order.Status == OrderStatus.OnHold, cancellationToken);
            tiles.Add(new CockpitTileDto("Production", "Orders in execution", released, "Normal", "/production/orders"));
            tiles.Add(new CockpitTileDto("Production", "Orders on hold", onHold, onHold > 0 ? "Warning" : "Normal", "/production/orders"));
        }
        if (await guard.HasAsync(Permissions.Andon.Read, cancellationToken))
        {
            var openCalls = await db.AndonCalls.CountAsync(call => call.Status != AndonStatus.Resolved, cancellationToken);
            tiles.Add(new CockpitTileDto("Andon", "Open Andon calls", openCalls, openCalls > 0 ? "Warning" : "Normal", "/andon"));
        }
        if (await guard.HasAsync(Permissions.Machines.Read, cancellationToken))
        {
            var activeAlarms = await db.MachineAlarms.CountAsync(alarm => alarm.ClearedAtUtc == null, cancellationToken);
            var criticalAlarms = await db.MachineAlarms.CountAsync(alarm => alarm.ClearedAtUtc == null && alarm.Severity == AlarmSeverity.Critical, cancellationToken);
            tiles.Add(new CockpitTileDto("Machines", "Active machine alarms", activeAlarms, criticalAlarms > 0 ? "Critical" : activeAlarms > 0 ? "Warning" : "Normal", "/machines"));
        }
        if (await guard.HasAsync(Permissions.Quality.Read, cancellationToken))
        {
            var openCases = await db.Nonconformances.CountAsync(
                nonconformance => nonconformance.Status == NonconformanceStatus.Open || nonconformance.Status == NonconformanceStatus.Dispositioned, cancellationToken);
            tiles.Add(new CockpitTileDto("Quality", "Open nonconformances", openCases, openCases > 0 ? "Warning" : "Normal", "/quality"));
        }
        if (await guard.HasAsync(Permissions.Maintenance.Read, cancellationToken))
        {
            var openWork = await db.MaintenanceWorkOrders.CountAsync(
                work => work.Status != MaintenanceWorkOrderStatus.Closed && work.Status != MaintenanceWorkOrderStatus.Cancelled, cancellationToken);
            tiles.Add(new CockpitTileDto("Maintenance", "Open maintenance work orders", openWork, "Normal", "/maintenance"));
        }
        if (await guard.HasAsync(Permissions.Recipes.Read, cancellationToken))
        {
            var running = await db.Batches.CountAsync(batch => batch.Status == BatchStatus.Running, cancellationToken);
            tiles.Add(new CockpitTileDto("Recipes", "Running batches", running, "Normal", "/batches"));
        }
        if (await guard.HasAsync(Permissions.Issues.Read, cancellationToken))
        {
            var openIssues = await db.ShopIssues.Where(issue => issue.Status == IssueStatus.Open || issue.Status == IssueStatus.InProgress).ToListAsync(cancellationToken);
            var overdue = openIssues.Count(issue => issue.IsOverdue(now));
            var critical = openIssues.Count(issue => issue.Severity == IssueSeverity.Critical);
            tiles.Add(new CockpitTileDto("Issues", "Open issues", openIssues.Count, critical > 0 ? "Critical" : "Normal", "/issues"));
            tiles.Add(new CockpitTileDto("Issues", "Overdue issues", overdue, overdue > 0 ? "Warning" : "Normal", "/issues"));
        }
        if (await guard.HasAsync(Permissions.Wms.Read, cancellationToken))
        {
            var openTasks = await db.WarehouseTasks.CountAsync(
                task => task.Status == WarehouseTaskStatus.Open || task.Status == WarehouseTaskStatus.InProgress, cancellationToken);
            tiles.Add(new CockpitTileDto("Warehouse", "Open warehouse tasks", openTasks, "Normal", "/wms"));
        }
        if (await guard.HasAsync(Permissions.TimeLabor.Approve, cancellationToken))
        {
            var clockedIn = await db.AttendanceRecords.CountAsync(record => record.Status == AttendanceStatus.Open, cancellationToken);
            var toApprove = await db.AttendanceRecords.CountAsync(record => record.Status == AttendanceStatus.Closed, cancellationToken);
            tiles.Add(new CockpitTileDto("People", "People clocked in", clockedIn, "Normal", "/time-labor"));
            tiles.Add(new CockpitTileDto("People", "Time records to approve", toApprove, "Normal", "/time-labor"));
        }
        if (await guard.HasAsync(Permissions.Dispensing.Read, cancellationToken))
        {
            var scales = await db.WeighingScales.Where(scale => scale.IsActive).ToListAsync(cancellationToken);
            var soon = now.AddDays(7);
            var dueScales = scales.Count(scale => scale.CalibrationDueAtUtc is null || scale.CalibrationDueAtUtc <= soon);
            tiles.Add(new CockpitTileDto("Dispensing", "Scales to calibrate within 7 days", dueScales, dueScales > 0 ? "Warning" : "Normal", "/dispensing"));
        }
        if (await guard.HasAsync(Permissions.Containment.Read, cancellationToken))
        {
            var openCases = await db.ContainmentCases.CountAsync(containment => containment.Status != ContainmentStatus.Closed, cancellationToken);
            tiles.Add(new CockpitTileDto("Containment", "Open containment cases", openCases, openCases > 0 ? "Warning" : "Normal", "/containment"));
        }
        return new CockpitDto(now, tiles);
    }
}
