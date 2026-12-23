using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Engineering;
using MES.Domain.Maintenance;
using MES.Domain.MasterData;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Maintenance;

/// <summary>Shared lookups, numbering and mapping of the maintenance services.</summary>
internal sealed class MaintenanceData(IApplicationDbContext dbContext, IClock clock)
{
    public const string WorkOrderPrefix = "MWO";
    public const string CalibrationPrefix = "CAL";

    public IApplicationDbContext Db => dbContext;

    public DateTimeOffset Now => clock.UtcNow;

    public DateOnly Today => DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);

    // ---- numbering ------------------------------------------------------------------------------

    public Task<string> NextWorkOrderNumberAsync(CancellationToken cancellationToken)
    {
        var storedNumbers = dbContext.MaintenanceWorkOrders.IgnoreQueryFilters().Select(workOrder => workOrder.Number);
        var pendingNumbers = dbContext.MaintenanceWorkOrders.Local.Select(workOrder => workOrder.Number);
        return NextNumberAsync(WorkOrderPrefix, storedNumbers, pendingNumbers, cancellationToken);
    }

    public Task<string> NextCalibrationNumberAsync(CancellationToken cancellationToken)
    {
        var storedNumbers = dbContext.CalibrationRecords.IgnoreQueryFilters().Select(record => record.Number);
        var pendingNumbers = dbContext.CalibrationRecords.Local.Select(record => record.Number);
        return NextNumberAsync(CalibrationPrefix, storedNumbers, pendingNumbers, cancellationToken);
    }

    /// <summary>
    /// Next number in the form PREFIX-yyyy-00001. Numbers added in this unit of work count too, so one save can
    /// create several records. The unique index on the number protects against races between users.
    /// </summary>
    private async Task<string> NextNumberAsync(
        string prefix,
        IQueryable<string> storedNumbers,
        IEnumerable<string> pendingNumbers,
        CancellationToken cancellationToken)
    {
        var stem = $"{prefix}-{clock.UtcNow:yyyy}-";
        var numbersThisYear = await storedNumbers
            .Where(number => number.StartsWith(stem))
            .ToListAsync(cancellationToken);
        var highestNumber = 0;
        foreach (var number in numbersThisYear.Concat(pendingNumbers.ToList()))
        {
            if (!number.StartsWith(stem, StringComparison.Ordinal))
            {
                continue;
            }
            if (int.TryParse(number[stem.Length..], out var parsedNumber) && parsedNumber > highestNumber)
            {
                highestNumber = parsedNumber;
            }
        }
        return $"{stem}{highestNumber + 1:00000}";
    }

    // ---- loading --------------------------------------------------------------------------------

    public async Task<Equipment> EquipmentAsync(Guid equipmentId, CancellationToken cancellationToken)
    {
        return await dbContext.Equipment.FirstOrDefaultAsync(equipment => equipment.Id == equipmentId, cancellationToken)
            ?? throw new ValidationFailedException("equipmentId", "Equipment not found.");
    }

    public async Task<Tool> ToolAsync(Guid toolId, CancellationToken cancellationToken)
    {
        return await dbContext.Tools.FirstOrDefaultAsync(tool => tool.Id == toolId, cancellationToken)
            ?? throw new ValidationFailedException("toolId", "Tool not found.");
    }

    public async Task<MaintenanceWorkOrder> WorkOrderAsync(Guid workOrderId, CancellationToken cancellationToken)
    {
        return await WorkOrdersWithDetails()
            .FirstOrDefaultAsync(workOrder => workOrder.Id == workOrderId, cancellationToken)
            ?? throw new NotFoundException("Maintenance work order", workOrderId);
    }

    public IQueryable<MaintenanceWorkOrder> WorkOrdersWithDetails()
    {
        return dbContext.MaintenanceWorkOrders
            .Include(workOrder => workOrder.Tasks)
            .Include(workOrder => workOrder.SpareParts)
            .Include(workOrder => workOrder.LaborEntries)
            .AsSplitQuery();
    }

    public async Task<MaintenancePlan> PlanAsync(Guid planId, CancellationToken cancellationToken)
    {
        return await dbContext.MaintenancePlans
            .Include(plan => plan.Tasks)
            .Include(plan => plan.SpareParts)
            .AsSplitQuery()
            .FirstOrDefaultAsync(plan => plan.Id == planId, cancellationToken)
            ?? throw new NotFoundException("Maintenance plan", planId);
    }

    public async Task EnsureMaterialsAsync(IEnumerable<Guid> materialIds, CancellationToken cancellationToken)
    {
        var wantedIds = materialIds.Distinct().ToList();
        if (wantedIds.Count == 0)
        {
            return;
        }
        var foundCount = await dbContext.Materials.CountAsync(material => wantedIds.Contains(material.Id), cancellationToken);
        if (foundCount != wantedIds.Count)
        {
            throw new ValidationFailedException("materialId", "A spare part material was not found.");
        }
    }

    // ---- mapping --------------------------------------------------------------------------------

    /// <summary>Code and name of the equipment items and tools that the given records point to.</summary>
    public async Task<Func<Guid?, Guid?, MaintenanceTargetDto>> TargetResolverAsync(
        IEnumerable<(Guid? EquipmentId, Guid? ToolId)> targets,
        CancellationToken cancellationToken)
    {
        var targetList = targets.ToList();
        var equipmentIds = targetList
            .Where(target => target.EquipmentId is not null)
            .Select(target => target.EquipmentId!.Value)
            .Distinct()
            .ToList();
        var toolIds = targetList
            .Where(target => target.ToolId is not null)
            .Select(target => target.ToolId!.Value)
            .Distinct()
            .ToList();
        var equipmentById = await dbContext.Equipment
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(equipment => equipmentIds.Contains(equipment.Id))
            .ToDictionaryAsync(equipment => equipment.Id, equipment => (equipment.Code, equipment.Name), cancellationToken);
        var toolById = await dbContext.Tools
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(tool => toolIds.Contains(tool.Id))
            .ToDictionaryAsync(tool => tool.Id, tool => (tool.Code, tool.Name), cancellationToken);
        return (equipmentId, toolId) =>
        {
            if (equipmentId is { } equipmentIdValue)
            {
                var equipment = equipmentById.GetValueOrDefault(equipmentIdValue, ("?", "?"));
                return new MaintenanceTargetDto(equipmentIdValue, null, equipment.Item1, equipment.Item2, "Equipment");
            }
            var toolIdValue = toolId ?? Guid.Empty;
            var tool = toolById.GetValueOrDefault(toolIdValue, ("?", "?"));
            return new MaintenanceTargetDto(null, toolIdValue, tool.Item1, tool.Item2, "Tool");
        };
    }

    public async Task<IReadOnlyList<WorkOrderSummaryDto>> WorkOrderSummariesAsync(
        IReadOnlyList<MaintenanceWorkOrder> workOrders,
        CancellationToken cancellationToken)
    {
        var resolveTarget = await TargetResolverAsync(
            workOrders.Select(workOrder => (workOrder.EquipmentId, workOrder.ToolId)),
            cancellationToken);
        var planIds = workOrders
            .Where(workOrder => workOrder.MaintenancePlanId is not null)
            .Select(workOrder => workOrder.MaintenancePlanId!.Value)
            .Distinct()
            .ToList();
        var planCodes = await dbContext.MaintenancePlans
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(plan => planIds.Contains(plan.Id))
            .ToDictionaryAsync(plan => plan.Id, plan => plan.Code, cancellationToken);
        var today = Today;
        var summaries = new List<WorkOrderSummaryDto>();
        foreach (var workOrder in workOrders)
        {
            string? planCode = null;
            if (workOrder.MaintenancePlanId is { } planId)
            {
                planCode = planCodes.GetValueOrDefault(planId);
            }
            summaries.Add(new WorkOrderSummaryDto(
                workOrder.Id,
                workOrder.Number,
                workOrder.Type,
                workOrder.Priority,
                workOrder.Title,
                resolveTarget(workOrder.EquipmentId, workOrder.ToolId),
                workOrder.Status,
                workOrder.AssignedTechnician,
                workOrder.DueOn,
                workOrder.IsOverdue(today),
                workOrder.ReportedAtUtc,
                workOrder.ReportedBy,
                workOrder.CompletedAtUtc,
                RoundMinutes(workOrder.DowntimeMinutes),
                planCode));
        }
        return summaries;
    }

    public async Task<IReadOnlyList<MaintenancePlanSummaryDto>> PlanSummariesAsync(
        IReadOnlyList<MaintenancePlan> plans,
        CancellationToken cancellationToken)
    {
        var resolveTarget = await TargetResolverAsync(
            plans.Select(plan => (plan.EquipmentId, plan.ToolId)),
            cancellationToken);
        var planIds = plans.Select(plan => (Guid?)plan.Id).ToList();
        var openWorkOrders = await dbContext.MaintenanceWorkOrders
            .AsNoTracking()
            .Where(workOrder => planIds.Contains(workOrder.MaintenancePlanId)
                && workOrder.Status != MaintenanceWorkOrderStatus.Completed
                && workOrder.Status != MaintenanceWorkOrderStatus.Closed
                && workOrder.Status != MaintenanceWorkOrderStatus.Cancelled)
            .Select(workOrder => new { workOrder.MaintenancePlanId, workOrder.Number })
            .ToListAsync(cancellationToken);
        var today = Today;
        var summaries = new List<MaintenancePlanSummaryDto>();
        foreach (var plan in plans)
        {
            var openWorkOrder = openWorkOrders.FirstOrDefault(workOrder => workOrder.MaintenancePlanId == plan.Id);
            summaries.Add(new MaintenancePlanSummaryDto(
                plan.Id,
                plan.Code,
                plan.Name,
                resolveTarget(plan.EquipmentId, plan.ToolId),
                plan.Type,
                plan.Trigger,
                plan.IntervalDays,
                plan.UsageInterval,
                plan.UsageUnit,
                plan.LastPerformedOn,
                plan.NextDueOn,
                plan.UsageRemaining,
                plan.IsDue(today),
                plan.IsOverdue(today),
                plan.IsActive,
                openWorkOrder?.Number));
        }
        return summaries;
    }

    public async Task<IReadOnlyList<CalibrationSummaryDto>> CalibrationSummariesAsync(
        IReadOnlyList<CalibrationRecord> records,
        CancellationToken cancellationToken)
    {
        var resolveTarget = await TargetResolverAsync(
            records.Select(record => (record.EquipmentId, record.ToolId)),
            cancellationToken);
        var summaries = new List<CalibrationSummaryDto>();
        foreach (var record in records)
        {
            summaries.Add(new CalibrationSummaryDto(
                record.Id,
                record.Number,
                resolveTarget(record.EquipmentId, record.ToolId),
                record.CalibratedOn,
                record.PerformedBy,
                record.ExternalLaboratory,
                record.CertificateNumber,
                record.Result,
                record.WasFoundOutOfTolerance,
                record.NextDueOn));
        }
        return summaries;
    }

    /// <summary>Code, name and unit of the given materials, for spare part lines.</summary>
    public async Task<Dictionary<Guid, (string Code, string Name, string Unit)>> MaterialLabelsAsync(
        IEnumerable<Guid> materialIds,
        CancellationToken cancellationToken)
    {
        var wantedIds = materialIds.Distinct().ToList();
        var materials = await dbContext.Materials
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(material => wantedIds.Contains(material.Id))
            .Select(material => new { material.Id, material.Code, material.Name, material.BaseUomId })
            .ToListAsync(cancellationToken);
        var unitIds = materials.Select(material => material.BaseUomId).Distinct().ToList();
        var unitCodes = await dbContext.UnitsOfMeasure
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(unit => unitIds.Contains(unit.Id))
            .ToDictionaryAsync(unit => unit.Id, unit => unit.Code, cancellationToken);
        var labels = new Dictionary<Guid, (string Code, string Name, string Unit)>();
        foreach (var material in materials)
        {
            labels[material.Id] = (material.Code, material.Name, unitCodes.GetValueOrDefault(material.BaseUomId, ""));
        }
        return labels;
    }

    public static decimal? RoundMinutes(decimal? minutes)
    {
        if (minutes is not { } value)
        {
            return null;
        }
        return Math.Round(value, 1);
    }
}
