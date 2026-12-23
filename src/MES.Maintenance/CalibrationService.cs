using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Engineering;
using MES.Domain.Maintenance;
using MES.Domain.MasterData;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Maintenance;

public interface ICalibrationService
{
    Task<PagedResult<CalibrationSummaryDto>> ListAsync(
        PageRequest page,
        CalibrationFilter filter,
        CancellationToken cancellationToken = default);

    Task<CalibrationDetailDto> GetAsync(Guid calibrationRecordId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records a calibration (maintenance.calibrate). The equipment or tool takes over the result and its next due
    /// date; a failed calibration blocks it for production until a calibration passes.
    /// </summary>
    Task<CalibrationDetailDto> RecordAsync(RecordCalibrationRequest request, CancellationToken cancellationToken = default);

    /// <summary>Equipment and tools whose calibration is overdue, failed, or due within the horizon.</summary>
    Task<IReadOnlyList<CalibrationDueDto>> DueAsync(int horizonDays, CancellationToken cancellationToken = default);

    /// <summary>Sets how often an equipment item must be calibrated (maintenance.plan). Tools: see tool settings.</summary>
    Task<EquipmentMaintenanceDto> SetEquipmentIntervalAsync(
        Guid equipmentId,
        CalibrationIntervalRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Production made with the device since its previous calibration, for a calibration found out of tolerance:
    /// orders that used the tool, or orders reported on the machine linked to the equipment.
    /// </summary>
    Task<CalibrationImpactDto> ImpactAsync(Guid calibrationRecordId, CancellationToken cancellationToken = default);
}

/// <summary>Calibration records, due lists and out-of-tolerance impact analysis.</summary>
internal sealed class CalibrationService(
    MaintenanceData data,
    IAccessGuard guard,
    IAuditTrail audit,
    ICurrentUser currentUser,
    IToolUsageArchive toolUsageArchive,
    EquipmentReader equipmentReader) : ICalibrationService
{
    private const int MaximumImpactRows = 50000;

    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<CalibrationSummaryDto>> ListAsync(
        PageRequest page,
        CalibrationFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        var records = Db.CalibrationRecords.AsNoTracking().Include(record => record.Points).AsQueryable();
        if (filter.EquipmentId is { } equipmentId)
        {
            records = records.Where(record => record.EquipmentId == equipmentId);
        }
        if (filter.ToolId is { } toolId)
        {
            records = records.Where(record => record.ToolId == toolId);
        }
        if (filter.Result is { } result)
        {
            records = records.Where(record => record.Result == result);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            records = records.Where(record => EF.Functions.Like(record.Number.ToUpper(), pattern, "\\")
                || (record.CertificateNumber != null && EF.Functions.Like(record.CertificateNumber.ToUpper(), pattern, "\\")));
        }
        var totalCount = await records.CountAsync(cancellationToken);
        var pageOfRecords = await records
            .OrderByDescending(record => record.CalibratedOn)
            .ThenByDescending(record => record.RecordedAtUtc)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var summaries = await data.CalibrationSummariesAsync(pageOfRecords, cancellationToken);
        return new PagedResult<CalibrationSummaryDto>(summaries, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<CalibrationDetailDto> GetAsync(Guid calibrationRecordId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        var record = await Db.CalibrationRecords
            .AsNoTracking()
            .Include(existing => existing.Points)
            .FirstOrDefaultAsync(existing => existing.Id == calibrationRecordId, cancellationToken)
            ?? throw new NotFoundException("Calibration record", calibrationRecordId);
        return await DetailAsync(record, cancellationToken);
    }

    public async Task<CalibrationDetailDto> RecordAsync(
        RecordCalibrationRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Calibrate, cancellationToken);
        var target = new MaintenanceTarget(request.EquipmentId, request.ToolId);
        target.EnsureValid();
        if (request.MaintenanceWorkOrderId is { } workOrderId)
        {
            await EnsureCalibrationWorkOrderAsync(workOrderId, target, cancellationToken);
        }
        var number = await data.NextCalibrationNumberAsync(cancellationToken);
        var calibrationData = new CalibrationData(
            request.CalibratedOn,
            string.IsNullOrWhiteSpace(request.PerformedBy) ? guard.ActorName : request.PerformedBy,
            request.ExternalLaboratory,
            request.CertificateNumber,
            request.ReferenceStandard,
            request.Notes,
            request.MaintenanceWorkOrderId);
        var points = request.Points
            .Select(point => new CalibrationPointData(
                point.Description,
                point.NominalValue,
                point.Tolerance,
                point.Unit,
                point.AsFoundValue,
                point.AsLeftValue))
            .ToList();
        CalibrationRecord record;
        string targetCode;
        if (target.EquipmentId is { } equipmentId)
        {
            var equipment = await data.EquipmentAsync(equipmentId, cancellationToken);
            record = new CalibrationRecord(
                number,
                target,
                calibrationData,
                points,
                equipment.CalibrationIntervalDays,
                data.Today,
                data.Now,
                guard.ActorName);
            equipment.ApplyCalibration(record);
            targetCode = $"equipment {equipment.Code}";
        }
        else
        {
            var tool = await data.ToolAsync(target.ToolId!.Value, cancellationToken);
            record = new CalibrationRecord(
                number,
                target,
                calibrationData,
                points,
                tool.CalibrationIntervalDays,
                data.Today,
                data.Now,
                guard.ActorName);
            var failed = record.Result == CalibrationResult.Fail;
            tool.ApplyCalibration(record.CalibratedOn, failed, record.NextDueOn);
            if (failed && tool.Status != ToolStatus.Retired)
            {
                tool.ChangeStatus(ToolStatus.InCalibration);
            }
            targetCode = $"tool {tool.Code}";
        }
        Db.CalibrationRecords.Add(record);
        var outOfToleranceNote = record.WasFoundOutOfTolerance ? " (found out of tolerance: check the impact on production)" : "";
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(CalibrationRecord),
            record.Id.ToString(),
            $"Calibration {record.Number} of {targetCode}: {record.Result}{outOfToleranceNote}");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(record, cancellationToken);
    }

    public async Task<IReadOnlyList<CalibrationDueDto>> DueAsync(int horizonDays, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        return await DueListAsync(data, horizonDays, cancellationToken);
    }

    /// <summary>Shared with the dashboard.</summary>
    internal static async Task<IReadOnlyList<CalibrationDueDto>> DueListAsync(
        MaintenanceData data,
        int horizonDays,
        CancellationToken cancellationToken)
    {
        var today = data.Today;
        var horizon = today.AddDays(Math.Clamp(horizonDays, 0, 3650));
        var equipmentDue = await data.Db.Equipment
            .AsNoTracking()
            .Where(equipment => equipment.CalibrationIntervalDays != null
                && equipment.Status != EquipmentStatus.Retired
                && (equipment.CalibrationDueOn == null
                    || equipment.CalibrationDueOn <= horizon
                    || equipment.LastCalibrationResult == CalibrationResult.Fail))
            .ToListAsync(cancellationToken);
        var toolsDue = await data.Db.Tools
            .AsNoTracking()
            .Where(tool => tool.Status != ToolStatus.Retired
                && (tool.CalibrationIntervalDays != null || tool.CalibrationDueOn != null)
                && (tool.CalibrationDueOn == null || tool.CalibrationDueOn <= horizon || tool.LastCalibrationFailed))
            .ToListAsync(cancellationToken);
        var dueList = new List<CalibrationDueDto>();
        foreach (var equipment in equipmentDue)
        {
            var target = new MaintenanceTargetDto(equipment.Id, null, equipment.Code, equipment.Name, "Equipment");
            dueList.Add(DueRow(
                target,
                equipment.CalibrationIntervalDays,
                equipment.LastCalibratedOn,
                equipment.CalibrationDueOn,
                equipment.LastCalibrationResult == CalibrationResult.Fail,
                today));
        }
        foreach (var tool in toolsDue)
        {
            var target = new MaintenanceTargetDto(null, tool.Id, tool.Code, tool.Name, "Tool");
            dueList.Add(DueRow(
                target,
                tool.CalibrationIntervalDays,
                tool.LastCalibratedOn,
                tool.CalibrationDueOn,
                tool.LastCalibrationFailed,
                today));
        }
        return dueList
            .OrderByDescending(row => row.LastCalibrationFailed)
            .ThenBy(row => row.DueOn ?? DateOnly.MinValue)
            .ThenBy(row => row.Target.Code, StringComparer.Ordinal)
            .ToList();
    }

    private static CalibrationDueDto DueRow(
        MaintenanceTargetDto target,
        int? intervalDays,
        DateOnly? lastCalibratedOn,
        DateOnly? dueOn,
        bool lastCalibrationFailed,
        DateOnly today)
    {
        int? daysLeft = null;
        if (dueOn is { } dueOnValue)
        {
            daysLeft = dueOnValue.DayNumber - today.DayNumber;
        }
        var isOverdue = dueOn is null || dueOn < today;
        return new CalibrationDueDto(target, intervalDays, lastCalibratedOn, dueOn, daysLeft, isOverdue, lastCalibrationFailed);
    }

    public async Task<EquipmentMaintenanceDto> SetEquipmentIntervalAsync(
        Guid equipmentId,
        CalibrationIntervalRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Plan, cancellationToken);
        var equipment = await data.EquipmentAsync(equipmentId, cancellationToken);
        equipment.SetCalibrationInterval(request.IntervalDays, request.FirstDueOn);
        await Db.SaveChangesAsync(cancellationToken);
        return await equipmentReader.EquipmentAsync(equipment.Id, cancellationToken);
    }

    public async Task<CalibrationImpactDto> ImpactAsync(Guid calibrationRecordId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        var record = await Db.CalibrationRecords
            .AsNoTracking()
            .Include(existing => existing.Points)
            .FirstOrDefaultAsync(existing => existing.Id == calibrationRecordId, cancellationToken)
            ?? throw new NotFoundException("Calibration record", calibrationRecordId);
        var previousCalibrationOn = await Db.CalibrationRecords
            .AsNoTracking()
            .Where(other => other.Id != record.Id
                && other.EquipmentId == record.EquipmentId
                && other.ToolId == record.ToolId
                && other.Result != CalibrationResult.Fail
                && other.CalibratedOn <= record.CalibratedOn)
            .OrderByDescending(other => other.CalibratedOn)
            .Select(other => (DateOnly?)other.CalibratedOn)
            .FirstOrDefaultAsync(cancellationToken);
        var windowStartUtc = previousCalibrationOn is { } previousOn
            ? new DateTimeOffset(previousOn.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)
            : DateTimeOffset.MinValue;
        var windowEndUtc = new DateTimeOffset(record.CalibratedOn.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);
        var sincePhrase = previousCalibrationOn is null
            ? "since the first recorded use"
            : $"since the previous calibration on {previousCalibrationOn:yyyy-MM-dd}";
        IReadOnlyList<AffectedOrderDto> affectedOrders;
        string basis;
        if (record.ToolId is { } toolId)
        {
            affectedOrders = await OrdersUsingToolAsync(toolId, windowStartUtc, windowEndUtc, cancellationToken);
            basis = $"Production orders that counted a use of the tool {sincePhrase}.";
        }
        else
        {
            var machineId = await Db.Equipment
                .AsNoTracking()
                .Where(equipment => equipment.Id == record.EquipmentId)
                .Select(equipment => equipment.MachineId)
                .FirstOrDefaultAsync(cancellationToken);
            if (machineId is { } machineIdValue)
            {
                affectedOrders = await OrdersOnMachineAsync(machineIdValue, windowStartUtc, windowEndUtc, cancellationToken);
                basis = $"Production orders reported on the machine linked to the equipment {sincePhrase}.";
            }
            else
            {
                affectedOrders = [];
                basis = "The equipment is not linked to a machine, so its use cannot be traced to production orders.";
            }
        }
        return new CalibrationImpactDto(
            record.Id,
            record.Number,
            record.WasFoundOutOfTolerance,
            previousCalibrationOn,
            record.CalibratedOn,
            basis,
            affectedOrders);
    }

    private async Task<IReadOnlyList<AffectedOrderDto>> OrdersUsingToolAsync(
        Guid toolId,
        DateTimeOffset windowStartUtc,
        DateTimeOffset windowEndUtc,
        CancellationToken cancellationToken)
    {
        var liveUses = await Db.ToolUsageRecords
            .AsNoTracking()
            .Where(usage => usage.ToolId == toolId
                && usage.ProductionOrderId != null
                && usage.RecordedAtUtc >= windowStartUtc
                && usage.RecordedAtUtc <= windowEndUtc)
            .Select(usage => new UseRow(usage.ProductionOrderId!.Value, usage.OperationNumber, usage.Quantity, usage.RecordedAtUtc))
            .ToListAsync(cancellationToken);
        var uses = new List<UseRow>(liveUses);
        if (toolUsageArchive.IsConfigured && currentUser.TenantId is { } tenantId)
        {
            var archivedUses = await toolUsageArchive.UsageAsync(tenantId, toolId, MaximumImpactRows, cancellationToken);
            var liveIds = await Db.ToolUsageRecords
                .AsNoTracking()
                .Where(usage => usage.ToolId == toolId)
                .Select(usage => usage.Id)
                .ToListAsync(cancellationToken);
            var liveIdSet = liveIds.ToHashSet();
            foreach (var archivedUse in archivedUses)
            {
                var isInWindow = archivedUse.RecordedAtUtc >= windowStartUtc && archivedUse.RecordedAtUtc <= windowEndUtc;
                if (!isInWindow || archivedUse.ProductionOrderId is null || liveIdSet.Contains(archivedUse.Id))
                {
                    continue;
                }
                uses.Add(new UseRow(
                    archivedUse.ProductionOrderId.Value,
                    archivedUse.OperationNumber,
                    archivedUse.Quantity,
                    archivedUse.RecordedAtUtc));
            }
        }
        return await GroupByOrderAsync(uses, cancellationToken);
    }

    private async Task<IReadOnlyList<AffectedOrderDto>> OrdersOnMachineAsync(
        Guid machineId,
        DateTimeOffset windowStartUtc,
        DateTimeOffset windowEndUtc,
        CancellationToken cancellationToken)
    {
        var uses = await Db.ProductionOrders
            .AsNoTracking()
            .SelectMany(order => order.Confirmations
                .Where(confirmation => confirmation.MachineId == machineId
                    && !confirmation.IsReversed
                    && confirmation.ReversalOfId == null
                    && confirmation.ConfirmedAtUtc >= windowStartUtc
                    && confirmation.ConfirmedAtUtc <= windowEndUtc)
                .Select(confirmation => new UseRow(
                    order.Id,
                    confirmation.OperationNumber,
                    confirmation.GoodQuantity + confirmation.ScrapQuantity + confirmation.ReworkQuantity,
                    confirmation.ConfirmedAtUtc)))
            .Take(MaximumImpactRows)
            .ToListAsync(cancellationToken);
        return await GroupByOrderAsync(uses, cancellationToken);
    }

    private async Task<IReadOnlyList<AffectedOrderDto>> GroupByOrderAsync(
        IReadOnlyList<UseRow> uses,
        CancellationToken cancellationToken)
    {
        var orderIds = uses.Select(use => use.ProductionOrderId).Distinct().ToList();
        var orderNumbers = await Db.ProductionOrders
            .AsNoTracking()
            .Where(order => orderIds.Contains(order.Id))
            .ToDictionaryAsync(order => order.Id, order => order.Number, cancellationToken);
        var affectedOrders = new List<AffectedOrderDto>();
        foreach (var usesOfOrder in uses.GroupBy(use => use.ProductionOrderId))
        {
            var operationNumbers = usesOfOrder
                .Where(use => use.OperationNumber is not null)
                .Select(use => use.OperationNumber!.Value)
                .Distinct()
                .OrderBy(operationNumber => operationNumber)
                .Select(operationNumber => operationNumber.ToString());
            affectedOrders.Add(new AffectedOrderDto(
                usesOfOrder.Key,
                orderNumbers.GetValueOrDefault(usesOfOrder.Key, "?"),
                string.Join(", ", operationNumbers),
                usesOfOrder.Sum(use => use.Quantity),
                usesOfOrder.Min(use => use.UsedAtUtc),
                usesOfOrder.Max(use => use.UsedAtUtc)));
        }
        return affectedOrders.OrderBy(order => order.FirstUseAtUtc).ToList();
    }

    private async Task EnsureCalibrationWorkOrderAsync(Guid workOrderId, MaintenanceTarget target, CancellationToken cancellationToken)
    {
        var workOrder = await Db.MaintenanceWorkOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == workOrderId, cancellationToken)
            ?? throw new ValidationFailedException("maintenanceWorkOrderId", "Work order not found.");
        if (workOrder.Type != MaintenanceType.Calibration)
        {
            throw new ValidationFailedException("maintenanceWorkOrderId", $"Work order {workOrder.Number} is not a calibration.");
        }
        if (workOrder.EquipmentId != target.EquipmentId || workOrder.ToolId != target.ToolId)
        {
            throw new ValidationFailedException("maintenanceWorkOrderId", $"Work order {workOrder.Number} is for another device.");
        }
        if (!workOrder.IsOpen)
        {
            throw new ValidationFailedException("maintenanceWorkOrderId", $"Work order {workOrder.Number} is {workOrder.Status}.");
        }
    }

    private async Task<CalibrationDetailDto> DetailAsync(CalibrationRecord record, CancellationToken cancellationToken)
    {
        var summary = (await data.CalibrationSummariesAsync([record], cancellationToken))[0];
        string? workOrderNumber = null;
        if (record.MaintenanceWorkOrderId is { } workOrderId)
        {
            workOrderNumber = await Db.MaintenanceWorkOrders
                .AsNoTracking()
                .Where(workOrder => workOrder.Id == workOrderId)
                .Select(workOrder => workOrder.Number)
                .FirstOrDefaultAsync(cancellationToken);
        }
        var points = record.Points
            .OrderBy(point => point.Sequence)
            .Select(point => new CalibrationPointDto(
                point.Sequence,
                point.Description,
                point.NominalValue,
                point.Tolerance,
                point.Unit,
                point.AsFoundValue,
                point.AsLeftValue,
                point.IsAsFoundInTolerance,
                point.IsAsLeftInTolerance))
            .ToList();
        return new CalibrationDetailDto(
            summary,
            record.ReferenceStandard,
            record.Notes,
            record.MaintenanceWorkOrderId,
            workOrderNumber,
            record.RecordedAtUtc,
            record.RecordedBy,
            points);
    }

    private sealed record UseRow(Guid ProductionOrderId, int? OperationNumber, decimal Quantity, DateTimeOffset UsedAtUtc);
}
