using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Maintenance;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Maintenance;

public interface IMaintenancePlanService
{
    Task<PagedResult<MaintenancePlanSummaryDto>> ListAsync(
        PageRequest page,
        MaintenancePlanFilter filter,
        CancellationToken cancellationToken = default);

    Task<MaintenancePlanDetailDto> GetAsync(Guid planId, CancellationToken cancellationToken = default);

    Task<MaintenancePlanDetailDto> CreateAsync(MaintenancePlanRequest request, CancellationToken cancellationToken = default);

    /// <summary>Changes the plan (the target equipment or tool and the code stay as they are).</summary>
    Task<MaintenancePlanDetailDto> UpdateAsync(
        Guid planId,
        MaintenancePlanRequest request,
        CancellationToken cancellationToken = default);

    Task<MaintenancePlanDetailDto> SetActiveAsync(Guid planId, bool active, CancellationToken cancellationToken = default);

    Task<MaintenancePlanDetailDto> RescheduleAsync(
        Guid planId,
        RescheduleRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Records a meter reading (operating hours, strokes) for usage-based and predictive plans.</summary>
    Task<MaintenancePlanDetailDto> RecordMeterReadingAsync(
        Guid planId,
        MeterReadingRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a work order from the plan now, even before it is due (maintenance.plan).</summary>
    Task<WorkOrderSummaryDto> CreateWorkOrderNowAsync(Guid planId, CancellationToken cancellationToken = default);

    /// <summary>Creates the work orders of every due plan now (the housekeeping job does the same on its schedule).</summary>
    Task<GenerationResultDto> GenerateDueWorkOrdersAsync(CancellationToken cancellationToken = default);
}

/// <summary>Preventive, predictive, inspection and calibration plans of equipment and tools.</summary>
internal sealed class MaintenancePlanService(
    MaintenanceData data,
    WorkOrderGenerator generator,
    IAccessGuard guard,
    IAuditTrail audit) : IMaintenancePlanService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<MaintenancePlanSummaryDto>> ListAsync(
        PageRequest page,
        MaintenancePlanFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        var plans = Db.MaintenancePlans.AsNoTracking();
        if (!filter.IncludeInactive)
        {
            plans = plans.Where(plan => plan.IsActive);
        }
        if (filter.EquipmentId is { } equipmentId)
        {
            plans = plans.Where(plan => plan.EquipmentId == equipmentId);
        }
        if (filter.ToolId is { } toolId)
        {
            plans = plans.Where(plan => plan.ToolId == toolId);
        }
        if (filter.Type is { } type)
        {
            plans = plans.Where(plan => plan.Type == type);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            plans = plans.Where(plan => EF.Functions.Like(plan.Code.ToUpper(), pattern, "\\")
                || EF.Functions.Like(plan.Name.ToUpper(), pattern, "\\"));
        }
        // "Due" depends on today's date and on meter readings, so it is worked out in memory.
        var matchingPlans = await plans.OrderBy(plan => plan.NextDueOn).ThenBy(plan => plan.Code).ToListAsync(cancellationToken);
        if (filter.DueOnly)
        {
            var today = data.Today;
            matchingPlans = matchingPlans.Where(plan => plan.IsDue(today)).ToList();
        }
        var pageOfPlans = matchingPlans.Skip(page.Skip).Take(page.SafePageSize).ToList();
        var summaries = await data.PlanSummariesAsync(pageOfPlans, cancellationToken);
        return new PagedResult<MaintenancePlanSummaryDto>(summaries, matchingPlans.Count, page.SafePage, page.SafePageSize);
    }

    public async Task<MaintenancePlanDetailDto> GetAsync(Guid planId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        var plan = await data.PlanAsync(planId, cancellationToken);
        return await DetailAsync(plan, cancellationToken);
    }

    public async Task<MaintenancePlanDetailDto> CreateAsync(
        MaintenancePlanRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Plan, cancellationToken);
        var target = new MaintenanceTarget(request.EquipmentId, request.ToolId);
        target.EnsureValid();
        var plantId = await PlantOfTargetAsync(target, cancellationToken);
        var startsOn = request.FirstDueOn is { } firstDueOn && request.IntervalDays is { } intervalDays
            ? firstDueOn.AddDays(-intervalDays)
            : data.Today;
        var plan = new MaintenancePlan(request.Code, target, plantId, ToPlanData(request), startsOn);
        var codeExists = await Db.MaintenancePlans.AnyAsync(existing => existing.Code == plan.Code, cancellationToken);
        if (codeExists)
        {
            throw new ConflictException($"Maintenance plan {plan.Code} already exists.");
        }
        await ApplyListsAsync(plan, request, cancellationToken);
        Db.MaintenancePlans.Add(plan);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(plan, cancellationToken);
    }

    public async Task<MaintenancePlanDetailDto> UpdateAsync(
        Guid planId,
        MaintenancePlanRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Plan, cancellationToken);
        var plan = await data.PlanAsync(planId, cancellationToken);
        if (request.Version is { } expectedVersion)
        {
            Db.ExpectVersion(plan, expectedVersion);
        }
        plan.Update(ToPlanData(request));
        if (request.FirstDueOn is { } nextDueOn && plan.UsesCalendar && nextDueOn != plan.NextDueOn)
        {
            plan.Reschedule(nextDueOn);
        }
        await ApplyListsAsync(plan, request, cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(plan, cancellationToken);
    }

    public async Task<MaintenancePlanDetailDto> SetActiveAsync(
        Guid planId,
        bool active,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Plan, cancellationToken);
        var plan = await data.PlanAsync(planId, cancellationToken);
        plan.SetActive(active);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(plan, cancellationToken);
    }

    public async Task<MaintenancePlanDetailDto> RescheduleAsync(
        Guid planId,
        RescheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Plan, cancellationToken);
        var plan = await data.PlanAsync(planId, cancellationToken);
        var previousDueOn = plan.NextDueOn;
        plan.Reschedule(request.NextDueOn);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(MaintenancePlan),
            plan.Id.ToString(),
            $"Maintenance plan {plan.Code} rescheduled from {previousDueOn:yyyy-MM-dd} to {request.NextDueOn:yyyy-MM-dd}");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(plan, cancellationToken);
    }

    public async Task<MaintenancePlanDetailDto> RecordMeterReadingAsync(
        Guid planId,
        MeterReadingRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Execute, cancellationToken);
        var plan = await data.PlanAsync(planId, cancellationToken);
        if (!plan.UsesUsage)
        {
            throw new ValidationFailedException("reading", $"Plan {plan.Code} has no usage trigger.");
        }
        plan.RecordMeterReading(request.Reading, data.Now, request.MeterWasReset);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(plan, cancellationToken);
    }

    public async Task<WorkOrderSummaryDto> CreateWorkOrderNowAsync(Guid planId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Plan, cancellationToken);
        var plan = await data.PlanAsync(planId, cancellationToken);
        if (!plan.IsActive)
        {
            throw new ValidationFailedException("planId", $"Plan {plan.Code} is inactive.");
        }
        var openWorkOrderNumber = await Db.MaintenanceWorkOrders
            .Where(workOrder => workOrder.MaintenancePlanId == plan.Id
                && workOrder.Status != MaintenanceWorkOrderStatus.Completed
                && workOrder.Status != MaintenanceWorkOrderStatus.Closed
                && workOrder.Status != MaintenanceWorkOrderStatus.Cancelled)
            .Select(workOrder => workOrder.Number)
            .FirstOrDefaultAsync(cancellationToken);
        if (openWorkOrderNumber is not null)
        {
            throw new ConflictException($"Plan {plan.Code} already has open work order {openWorkOrderNumber}.");
        }
        var workOrder = await generator.CreateFromPlanAsync(plan, guard.ActorName, cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        return (await data.WorkOrderSummariesAsync([workOrder], cancellationToken))[0];
    }

    public async Task<GenerationResultDto> GenerateDueWorkOrdersAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Plan, cancellationToken);
        var createdWorkOrders = await generator.GenerateDueAsync(guard.ActorName, cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        var numbers = createdWorkOrders.Select(workOrder => workOrder.Number).ToList();
        return new GenerationResultDto(numbers.Count, numbers);
    }

    private static MaintenancePlanData ToPlanData(MaintenancePlanRequest request)
    {
        return new MaintenancePlanData(
            request.Name,
            request.Description,
            request.Type,
            request.Trigger,
            request.IntervalDays,
            request.UsageInterval,
            request.UsageUnit,
            request.LeadDays,
            request.Priority,
            request.EstimatedMinutes);
    }

    private async Task ApplyListsAsync(MaintenancePlan plan, MaintenancePlanRequest request, CancellationToken cancellationToken)
    {
        if (request.Tasks is not null)
        {
            var tasks = request.Tasks
                .Select(task => new MaintenanceTaskData(
                    task.Description,
                    task.RequiresMeasurement,
                    task.Unit,
                    task.LowerLimit,
                    task.UpperLimit))
                .ToList();
            plan.SetTasks(tasks);
        }
        if (request.SpareParts is not null)
        {
            await data.EnsureMaterialsAsync(request.SpareParts.Select(sparePart => sparePart.MaterialId), cancellationToken);
            var spareParts = request.SpareParts
                .Select(sparePart => (sparePart.MaterialId, sparePart.Quantity))
                .ToList();
            plan.SetSpareParts(spareParts);
        }
    }

    private async Task<Guid?> PlantOfTargetAsync(MaintenanceTarget target, CancellationToken cancellationToken)
    {
        if (target.EquipmentId is { } equipmentId)
        {
            var equipment = await data.EquipmentAsync(equipmentId, cancellationToken);
            return equipment.PlantId;
        }
        var tool = await data.ToolAsync(target.ToolId!.Value, cancellationToken);
        return tool.PlantId;
    }

    private async Task<MaintenancePlanDetailDto> DetailAsync(MaintenancePlan plan, CancellationToken cancellationToken)
    {
        var summary = (await data.PlanSummariesAsync([plan], cancellationToken))[0];
        var materialLabels = await data.MaterialLabelsAsync(
            plan.SpareParts.Select(sparePart => sparePart.MaterialId),
            cancellationToken);
        var tasks = plan.Tasks
            .OrderBy(task => task.Sequence)
            .Select(task => new MaintenanceTaskDto(
                task.Id,
                task.Sequence,
                task.Description,
                task.RequiresMeasurement,
                task.Unit,
                task.LowerLimit,
                task.UpperLimit))
            .ToList();
        var spareParts = new List<SparePartLineDto>();
        foreach (var sparePart in plan.SpareParts)
        {
            var label = materialLabels.GetValueOrDefault(sparePart.MaterialId, (Code: "?", Name: "?", Unit: ""));
            spareParts.Add(new SparePartLineDto(sparePart.MaterialId, label.Code, label.Name, label.Unit, sparePart.Quantity));
        }
        var recentWorkOrders = await Db.MaintenanceWorkOrders
            .AsNoTracking()
            .Where(workOrder => workOrder.MaintenancePlanId == plan.Id)
            .OrderByDescending(workOrder => workOrder.ReportedAtUtc)
            .Take(20)
            .ToListAsync(cancellationToken);
        var recentSummaries = await data.WorkOrderSummariesAsync(recentWorkOrders, cancellationToken);
        return new MaintenancePlanDetailDto(
            summary,
            plan.Description,
            plan.LeadDays,
            plan.Priority,
            plan.EstimatedMinutes,
            plan.CurrentMeterReading,
            plan.MeterAtLastPerformance,
            plan.MeterReadAtUtc,
            tasks,
            spareParts,
            recentSummaries,
            plan.Version);
    }
}
