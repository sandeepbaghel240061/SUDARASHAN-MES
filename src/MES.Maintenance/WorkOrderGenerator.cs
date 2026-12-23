using MES.Domain.Audit;
using MES.Application.Abstractions;
using MES.Domain.Maintenance;
using Microsoft.EntityFrameworkCore;

namespace MES.Maintenance;

/// <summary>
/// Creates work orders from maintenance plans: for every active plan that is due and has no open work order, a work
/// order with the plan's tasks and spare parts. Tool plans with a usage trigger read the tool's total usage counter
/// as their meter. Used by the housekeeping job and by the "generate now" action; the caller saves.
/// </summary>
internal sealed class WorkOrderGenerator(MaintenanceData data, IAuditTrail audit)
{
    private IApplicationDbContext Db => data.Db;

    public async Task<IReadOnlyList<MaintenanceWorkOrder>> GenerateDueAsync(string actor, CancellationToken cancellationToken)
    {
        var activePlans = await Db.MaintenancePlans
            .Include(plan => plan.Tasks)
            .Include(plan => plan.SpareParts)
            .AsSplitQuery()
            .Where(plan => plan.IsActive)
            .ToListAsync(cancellationToken);
        await SyncToolMetersAsync(activePlans, cancellationToken);
        var today = data.Today;
        var duePlans = activePlans.Where(plan => plan.IsDue(today)).ToList();
        if (duePlans.Count == 0)
        {
            return [];
        }
        var duePlanIds = duePlans.Select(plan => (Guid?)plan.Id).ToList();
        var planIdsWithOpenWorkOrder = await Db.MaintenanceWorkOrders
            .Where(workOrder => duePlanIds.Contains(workOrder.MaintenancePlanId)
                && workOrder.Status != MaintenanceWorkOrderStatus.Completed
                && workOrder.Status != MaintenanceWorkOrderStatus.Closed
                && workOrder.Status != MaintenanceWorkOrderStatus.Cancelled)
            .Select(workOrder => workOrder.MaintenancePlanId)
            .ToListAsync(cancellationToken);
        var createdWorkOrders = new List<MaintenanceWorkOrder>();
        foreach (var plan in duePlans)
        {
            if (planIdsWithOpenWorkOrder.Contains(plan.Id))
            {
                continue;
            }
            var workOrder = await CreateFromPlanAsync(plan, actor, cancellationToken);
            createdWorkOrders.Add(workOrder);
        }
        return createdWorkOrders;
    }

    public async Task<MaintenanceWorkOrder> CreateFromPlanAsync(MaintenancePlan plan, string actor, CancellationToken cancellationToken)
    {
        var number = await data.NextWorkOrderNumberAsync(cancellationToken);
        var dueOn = plan.NextDueOn ?? data.Today;
        if (dueOn < data.Today)
        {
            dueOn = data.Today;
        }
        var workOrderData = new MaintenanceWorkOrderData(
            plan.Type,
            plan.Priority,
            plan.Name,
            plan.Description,
            dueOn,
            MaintenancePlanId: plan.Id);
        var workOrder = new MaintenanceWorkOrder(
            number,
            new MaintenanceTarget(plan.EquipmentId, plan.ToolId),
            plan.PlantId,
            workOrderData,
            data.Now,
            actor);
        foreach (var task in plan.Tasks.OrderBy(task => task.Sequence))
        {
            workOrder.AddTask(task.ToData());
        }
        foreach (var sparePart in plan.SpareParts)
        {
            workOrder.PlanSparePart(sparePart.MaterialId, sparePart.Quantity);
        }
        Db.MaintenanceWorkOrders.Add(workOrder);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(MaintenanceWorkOrder),
            workOrder.Id.ToString(),
            $"Work order {workOrder.Number} created from maintenance plan {plan.Code}");
        return workOrder;
    }

    /// <summary>Tool plans with a usage trigger take the tool's total usage as their meter reading.</summary>
    public async Task SyncToolMetersAsync(IReadOnlyList<MaintenancePlan> plans, CancellationToken cancellationToken)
    {
        var toolPlans = plans.Where(plan => plan.ToolId is not null && plan.UsesUsage).ToList();
        if (toolPlans.Count == 0)
        {
            return;
        }
        var toolIds = toolPlans.Select(plan => plan.ToolId!.Value).Distinct().ToList();
        var toolUsage = await Db.Tools
            .AsNoTracking()
            .Where(tool => toolIds.Contains(tool.Id))
            .ToDictionaryAsync(tool => tool.Id, tool => tool.TotalUsageCount, cancellationToken);
        foreach (var plan in toolPlans)
        {
            if (toolUsage.TryGetValue(plan.ToolId!.Value, out var totalUsage) && totalUsage > plan.CurrentMeterReading)
            {
                plan.RecordMeterReading(totalUsage, data.Now);
            }
        }
    }
}
