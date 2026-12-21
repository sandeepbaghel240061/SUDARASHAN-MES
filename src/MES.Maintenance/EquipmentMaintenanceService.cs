using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Engineering;
using MES.Domain.Maintenance;
using MES.Domain.MasterData;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Maintenance;

public interface IEquipmentMaintenanceService
{
    /// <summary>Equipment with its maintenance and calibration state.</summary>
    Task<IReadOnlyList<EquipmentMaintenanceDto>> EquipmentAsync(
        Guid? plantId,
        string? search,
        CancellationToken cancellationToken = default);

    /// <summary>Maintenance history of one asset: work orders, calibrations, plans and reliability over the period.</summary>
    Task<EquipmentHistoryDto> HistoryAsync(
        Guid equipmentId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        CancellationToken cancellationToken = default);

    /// <summary>MTBF, MTTR and availability of every asset with breakdowns in the period (default: the last 90 days).</summary>
    Task<ReliabilityReportDto> ReliabilityAsync(
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        Guid? plantId,
        CancellationToken cancellationToken = default);

    /// <summary>Ends the life cycle of an asset (maintenance.plan). Its active plans are deactivated.</summary>
    Task<EquipmentMaintenanceDto> RetireAsync(Guid equipmentId, DateOnly? decommissionedOn, CancellationToken cancellationToken = default);

    Task<MaintenanceDashboardDto> DashboardAsync(Guid? plantId, CancellationToken cancellationToken = default);
}

/// <summary>Reads equipment with its maintenance state (shared by several services).</summary>
internal sealed class EquipmentReader(MaintenanceData data)
{
    public async Task<EquipmentMaintenanceDto> EquipmentAsync(Guid equipmentId, CancellationToken cancellationToken)
    {
        var equipment = await data.Db.Equipment
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == equipmentId, cancellationToken)
            ?? throw new NotFoundException("Equipment", equipmentId);
        return (await MapAsync([equipment], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<EquipmentMaintenanceDto>> MapAsync(
        IReadOnlyList<Equipment> equipmentList,
        CancellationToken cancellationToken)
    {
        var equipmentIds = equipmentList.Select(equipment => (Guid?)equipment.Id).ToList();
        var openWorkOrderCounts = await data.Db.MaintenanceWorkOrders
            .AsNoTracking()
            .Where(workOrder => equipmentIds.Contains(workOrder.EquipmentId)
                && workOrder.Status != MaintenanceWorkOrderStatus.Completed
                && workOrder.Status != MaintenanceWorkOrderStatus.Closed
                && workOrder.Status != MaintenanceWorkOrderStatus.Cancelled)
            .GroupBy(workOrder => workOrder.EquipmentId)
            .Select(group => new { EquipmentId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.EquipmentId!.Value, row => row.Count, cancellationToken);
        var activePlanCounts = await data.Db.MaintenancePlans
            .AsNoTracking()
            .Where(plan => equipmentIds.Contains(plan.EquipmentId) && plan.IsActive)
            .GroupBy(plan => plan.EquipmentId)
            .Select(group => new { EquipmentId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.EquipmentId!.Value, row => row.Count, cancellationToken);
        var rows = new List<EquipmentMaintenanceDto>();
        foreach (var equipment in equipmentList)
        {
            rows.Add(new EquipmentMaintenanceDto(
                equipment.Id,
                equipment.Code,
                equipment.Name,
                equipment.Class,
                equipment.Status,
                equipment.PlantId,
                equipment.ParentEquipmentId,
                equipment.MachineId,
                equipment.CommissionedOn,
                equipment.DecommissionedOn,
                equipment.CalibrationIntervalDays,
                equipment.LastCalibratedOn,
                equipment.LastCalibrationResult,
                equipment.CalibrationDueOn,
                openWorkOrderCounts.GetValueOrDefault(equipment.Id),
                activePlanCounts.GetValueOrDefault(equipment.Id)));
        }
        return rows;
    }
}

/// <summary>Equipment life cycle, maintenance history, MTBF / MTTR and the maintenance dashboard.</summary>
internal sealed class EquipmentMaintenanceService(
    MaintenanceData data,
    EquipmentReader equipmentReader,
    IAccessGuard guard,
    IAuditTrail audit) : IEquipmentMaintenanceService
{
    private const int DefaultReliabilityDays = 90;

    private IApplicationDbContext Db => data.Db;

    public async Task<IReadOnlyList<EquipmentMaintenanceDto>> EquipmentAsync(
        Guid? plantId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        var equipmentQuery = Db.Equipment.AsNoTracking();
        if (plantId is { } plantIdValue)
        {
            equipmentQuery = equipmentQuery.Where(equipment => equipment.PlantId == plantIdValue);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = QueryExtensions.LikePattern(search);
            equipmentQuery = equipmentQuery.Where(equipment => EF.Functions.Like(equipment.Code.ToUpper(), pattern, "\\")
                || EF.Functions.Like(equipment.Name.ToUpper(), pattern, "\\"));
        }
        var equipmentList = await equipmentQuery.OrderBy(equipment => equipment.Code).Take(500).ToListAsync(cancellationToken);
        return await equipmentReader.MapAsync(equipmentList, cancellationToken);
    }

    public async Task<EquipmentHistoryDto> HistoryAsync(
        Guid equipmentId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        var equipment = await equipmentReader.EquipmentAsync(equipmentId, cancellationToken);
        var (periodStartUtc, periodEndUtc) = Period(fromUtc, toUtc);
        var reliabilityRows = await ReliabilityRowsAsync([equipmentId], periodStartUtc, periodEndUtc, cancellationToken);
        var reliability = reliabilityRows.FirstOrDefault()
            ?? new ReliabilityRowDto(equipment.Id, equipment.Code, equipment.Name, 0, 0, null, null, 100);
        var workOrders = await Db.MaintenanceWorkOrders
            .AsNoTracking()
            .Where(workOrder => workOrder.EquipmentId == equipmentId)
            .OrderByDescending(workOrder => workOrder.ReportedAtUtc)
            .Take(200)
            .ToListAsync(cancellationToken);
        var calibrations = await Db.CalibrationRecords
            .AsNoTracking()
            .Include(record => record.Points)
            .Where(record => record.EquipmentId == equipmentId)
            .OrderByDescending(record => record.CalibratedOn)
            .Take(100)
            .ToListAsync(cancellationToken);
        var plans = await Db.MaintenancePlans
            .AsNoTracking()
            .Where(plan => plan.EquipmentId == equipmentId)
            .OrderBy(plan => plan.Code)
            .ToListAsync(cancellationToken);
        return new EquipmentHistoryDto(
            equipment,
            reliability,
            await data.WorkOrderSummariesAsync(workOrders, cancellationToken),
            await data.CalibrationSummariesAsync(calibrations, cancellationToken),
            await data.PlanSummariesAsync(plans, cancellationToken));
    }

    public async Task<ReliabilityReportDto> ReliabilityAsync(
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        Guid? plantId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        var (periodStartUtc, periodEndUtc) = Period(fromUtc, toUtc);
        var equipmentWithBreakdowns = Db.MaintenanceWorkOrders
            .AsNoTracking()
            .Where(workOrder => workOrder.Type == MaintenanceType.Breakdown
                && workOrder.EquipmentId != null
                && workOrder.Status != MaintenanceWorkOrderStatus.Cancelled
                && workOrder.FailureStartedAtUtc < periodEndUtc
                && (workOrder.RestoredAtUtc == null || workOrder.RestoredAtUtc > periodStartUtc));
        if (plantId is { } plantIdValue)
        {
            equipmentWithBreakdowns = equipmentWithBreakdowns.Where(workOrder => workOrder.PlantId == plantIdValue);
        }
        var equipmentIds = await equipmentWithBreakdowns
            .Select(workOrder => workOrder.EquipmentId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);
        var rows = await ReliabilityRowsAsync(equipmentIds, periodStartUtc, periodEndUtc, cancellationToken);
        return new ReliabilityReportDto(periodStartUtc, periodEndUtc, rows);
    }

    public async Task<EquipmentMaintenanceDto> RetireAsync(
        Guid equipmentId,
        DateOnly? decommissionedOn,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Plan, cancellationToken);
        var equipment = await data.EquipmentAsync(equipmentId, cancellationToken);
        var hasOpenWorkOrders = await Db.MaintenanceWorkOrders
            .AnyAsync(workOrder => workOrder.EquipmentId == equipmentId
                && workOrder.Status != MaintenanceWorkOrderStatus.Completed
                && workOrder.Status != MaintenanceWorkOrderStatus.Closed
                && workOrder.Status != MaintenanceWorkOrderStatus.Cancelled,
                cancellationToken);
        if (hasOpenWorkOrders)
        {
            throw new ValidationFailedException("equipmentId", $"Equipment {equipment.Code} still has open maintenance work orders.");
        }
        equipment.Retire(decommissionedOn ?? data.Today);
        var activePlans = await Db.MaintenancePlans
            .Where(plan => plan.EquipmentId == equipmentId && plan.IsActive)
            .ToListAsync(cancellationToken);
        foreach (var plan in activePlans)
        {
            plan.SetActive(false);
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Equipment),
            equipment.Id.ToString(),
            $"Equipment {equipment.Code} retired on {equipment.DecommissionedOn:yyyy-MM-dd}; {activePlans.Count} plan(s) deactivated");
        await Db.SaveChangesAsync(cancellationToken);
        return await equipmentReader.EquipmentAsync(equipment.Id, cancellationToken);
    }

    public async Task<MaintenanceDashboardDto> DashboardAsync(Guid? plantId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        var today = data.Today;
        var openWorkOrders = Db.MaintenanceWorkOrders
            .AsNoTracking()
            .Where(workOrder => workOrder.Status != MaintenanceWorkOrderStatus.Completed
                && workOrder.Status != MaintenanceWorkOrderStatus.Closed
                && workOrder.Status != MaintenanceWorkOrderStatus.Cancelled);
        if (plantId is { } plantIdValue)
        {
            openWorkOrders = openWorkOrders.Where(workOrder => workOrder.PlantId == plantIdValue);
        }
        var openWorkOrderCount = await openWorkOrders.CountAsync(cancellationToken);
        var overdueWorkOrderCount = await openWorkOrders
            .CountAsync(workOrder => workOrder.DueOn != null && workOrder.DueOn < today, cancellationToken);
        var openBreakdowns = await openWorkOrders
            .Where(workOrder => workOrder.Type == MaintenanceType.Breakdown)
            .OrderByDescending(workOrder => workOrder.Priority)
            .ThenBy(workOrder => workOrder.ReportedAtUtc)
            .ToListAsync(cancellationToken);

        var activePlansQuery = Db.MaintenancePlans.AsNoTracking().Where(plan => plan.IsActive);
        if (plantId is { } planPlantId)
        {
            activePlansQuery = activePlansQuery.Where(plan => plan.PlantId == planPlantId);
        }
        var activePlans = await activePlansQuery.ToListAsync(cancellationToken);
        var duePlanCount = activePlans.Count(plan => plan.IsDue(today));
        var overduePlanCount = activePlans.Count(plan => plan.IsOverdue(today));

        var calibrationDueList = await CalibrationService.DueListAsync(data, 30, cancellationToken);
        var calibrationsOverdue = calibrationDueList.Count(row => row.IsOverdue || row.LastCalibrationFailed);
        var calibrationsDueSoon = calibrationDueList.Count - calibrationsOverdue;

        var toolsQuery = Db.Tools.AsNoTracking().Where(tool => tool.Status != ToolStatus.Retired);
        if (plantId is { } toolPlantId)
        {
            toolsQuery = toolsQuery.Where(tool => tool.PlantId == null || tool.PlantId == toolPlantId);
        }
        var tools = await toolsQuery.ToListAsync(cancellationToken);
        var toolsWithProblems = tools.Count(tool => tool.UsageProblems(today).Count > 0);
        var toolsNearLifeLimit = tools.Count(tool => tool.IsLifeWarning && !tool.IsLifeExhausted);

        var equipmentDownQuery = Db.Equipment.AsNoTracking().Where(equipment => equipment.Status == EquipmentStatus.Down);
        if (plantId is { } equipmentPlantId)
        {
            equipmentDownQuery = equipmentDownQuery.Where(equipment => equipment.PlantId == equipmentPlantId);
        }
        var equipmentDownCount = await equipmentDownQuery.CountAsync(cancellationToken);

        var periodEndUtc = data.Now;
        var periodStartUtc = periodEndUtc.AddDays(-DefaultReliabilityDays);
        var reliability = await ReliabilityAsync(periodStartUtc, periodEndUtc, plantId, cancellationToken);
        var worstReliability = reliability.Rows
            .OrderBy(row => row.AvailabilityPercent)
            .ThenByDescending(row => row.FailureCount)
            .Take(10)
            .ToList();

        return new MaintenanceDashboardDto(
            openWorkOrderCount,
            openBreakdowns.Count,
            overdueWorkOrderCount,
            duePlanCount,
            overduePlanCount,
            calibrationsDueSoon,
            calibrationsOverdue,
            toolsWithProblems,
            toolsNearLifeLimit,
            equipmentDownCount,
            await data.WorkOrderSummariesAsync(openBreakdowns.Take(20).ToList(), cancellationToken),
            calibrationDueList.Take(20).ToList(),
            worstReliability);
    }

    private (DateTimeOffset PeriodStartUtc, DateTimeOffset PeriodEndUtc) Period(DateTimeOffset? fromUtc, DateTimeOffset? toUtc)
    {
        var periodEndUtc = toUtc ?? data.Now;
        var periodStartUtc = fromUtc ?? periodEndUtc.AddDays(-DefaultReliabilityDays);
        if (periodEndUtc <= periodStartUtc)
        {
            throw new ValidationFailedException("fromUtc", "The period must end after it starts.");
        }
        return (periodStartUtc, periodEndUtc);
    }

    private async Task<IReadOnlyList<ReliabilityRowDto>> ReliabilityRowsAsync(
        IReadOnlyList<Guid> equipmentIds,
        DateTimeOffset periodStartUtc,
        DateTimeOffset periodEndUtc,
        CancellationToken cancellationToken)
    {
        var nullableEquipmentIds = equipmentIds.Select(equipmentId => (Guid?)equipmentId).ToList();
        var breakdowns = await Db.MaintenanceWorkOrders
            .AsNoTracking()
            .Where(workOrder => workOrder.Type == MaintenanceType.Breakdown
                && nullableEquipmentIds.Contains(workOrder.EquipmentId)
                && workOrder.Status != MaintenanceWorkOrderStatus.Cancelled
                && workOrder.FailureStartedAtUtc != null
                && workOrder.FailureStartedAtUtc < periodEndUtc
                && (workOrder.RestoredAtUtc == null || workOrder.RestoredAtUtc > periodStartUtc))
            .Select(workOrder => new
            {
                EquipmentId = workOrder.EquipmentId!.Value,
                FailedAtUtc = workOrder.FailureStartedAtUtc!.Value,
                workOrder.RestoredAtUtc
            })
            .ToListAsync(cancellationToken);
        var equipmentLabels = await Db.Equipment
            .AsNoTracking()
            .Where(equipment => equipmentIds.Contains(equipment.Id))
            .ToDictionaryAsync(equipment => equipment.Id, equipment => (equipment.Code, equipment.Name), cancellationToken);
        var rows = new List<ReliabilityRowDto>();
        foreach (var equipmentId in equipmentIds)
        {
            var intervals = breakdowns
                .Where(breakdown => breakdown.EquipmentId == equipmentId)
                .Select(breakdown => new BreakdownInterval(breakdown.FailedAtUtc, breakdown.RestoredAtUtc))
                .ToList();
            var figures = ReliabilityCalculator.Calculate(intervals, periodStartUtc, periodEndUtc);
            var label = equipmentLabels.GetValueOrDefault(equipmentId, ("?", "?"));
            rows.Add(new ReliabilityRowDto(
                equipmentId,
                label.Item1,
                label.Item2,
                figures.FailureCount,
                figures.DowntimeHours,
                figures.MeanTimeBetweenFailuresHours,
                figures.MeanTimeToRepairHours,
                figures.AvailabilityPercent));
        }
        return rows.OrderBy(row => row.EquipmentCode, StringComparer.Ordinal).ToList();
    }
}
