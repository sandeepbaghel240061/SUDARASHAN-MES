using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Engineering;
using MES.Domain.Machines;
using MES.Domain.Maintenance;
using MES.Domain.ReasonCodes;
using MES.Domain.MasterData;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Maintenance;

public interface IMaintenanceWorkOrderService
{
    Task<PagedResult<WorkOrderSummaryDto>> ListAsync(
        PageRequest page,
        WorkOrderFilter filter,
        CancellationToken cancellationToken = default);

    Task<WorkOrderDetailDto> GetAsync(Guid workOrderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Opens a work order. A breakdown sets the equipment Down (the tool InMaintenance) at once, so production
    /// cannot start operations on it.
    /// </summary>
    Task<WorkOrderDetailDto> CreateAsync(CreateWorkOrderRequest request, CancellationToken cancellationToken = default);

    Task<WorkOrderDetailDto> UpdateAsync(
        Guid workOrderId,
        UpdateWorkOrderRequest request,
        CancellationToken cancellationToken = default);

    Task<WorkOrderDetailDto> AssignAsync(
        Guid workOrderId,
        AssignWorkOrderRequest request,
        CancellationToken cancellationToken = default);

    Task<WorkOrderDetailDto> StartAsync(Guid workOrderId, CancellationToken cancellationToken = default);

    Task<WorkOrderDetailDto> HoldAsync(Guid workOrderId, WorkOrderReasonRequest request, CancellationToken cancellationToken = default);

    Task<WorkOrderDetailDto> ResumeAsync(Guid workOrderId, CancellationToken cancellationToken = default);

    Task<WorkOrderDetailDto> AddTaskAsync(
        Guid workOrderId,
        MaintenanceTaskRequest request,
        CancellationToken cancellationToken = default);

    Task<WorkOrderDetailDto> RemoveTaskAsync(Guid workOrderId, Guid taskId, CancellationToken cancellationToken = default);

    Task<WorkOrderDetailDto> RecordTaskAsync(
        Guid workOrderId,
        Guid taskId,
        RecordTaskRequest request,
        CancellationToken cancellationToken = default);

    Task<WorkOrderDetailDto> PlanSparePartAsync(
        Guid workOrderId,
        PlanSparePartRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Records spare parts used. With a storage location the stock is issued in the same transaction.</summary>
    Task<WorkOrderDetailDto> UseSparePartAsync(
        Guid workOrderId,
        UseSparePartRequest request,
        CancellationToken cancellationToken = default);

    Task<WorkOrderDetailDto> AddLaborAsync(Guid workOrderId, LaborRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finishes the work: the equipment or tool is back in service, and a plan's next due date moves on. A
    /// calibration work order needs its calibration record first.
    /// </summary>
    Task<WorkOrderDetailDto> CompleteAsync(
        Guid workOrderId,
        CompleteWorkOrderRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Supervisor's closure after checking the work. The person who completed it cannot close it.</summary>
    Task<WorkOrderDetailDto> CloseAsync(Guid workOrderId, CancellationToken cancellationToken = default);

    Task<WorkOrderDetailDto> ReopenAsync(Guid workOrderId, WorkOrderReasonRequest request, CancellationToken cancellationToken = default);

    Task<WorkOrderDetailDto> CancelAsync(Guid workOrderId, WorkOrderReasonRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Maintenance work orders: breakdown reporting, planned work, execution, spare parts, labor and closure.</summary>
internal sealed class MaintenanceWorkOrderService(
    MaintenanceData data,
    IAccessGuard guard,
    IAuditTrail audit,
    ISparePartStock sparePartStock,
    IReasonCodeRecorder reasonCodeRecorder) : IMaintenanceWorkOrderService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<WorkOrderSummaryDto>> ListAsync(
        PageRequest page,
        WorkOrderFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        var workOrders = Db.MaintenanceWorkOrders.AsNoTracking();
        if (filter.Status is { } status)
        {
            workOrders = workOrders.Where(workOrder => workOrder.Status == status);
        }
        if (filter.OpenOnly || filter.OverdueOnly)
        {
            workOrders = workOrders.Where(workOrder => workOrder.Status != MaintenanceWorkOrderStatus.Completed
                && workOrder.Status != MaintenanceWorkOrderStatus.Closed
                && workOrder.Status != MaintenanceWorkOrderStatus.Cancelled);
        }
        if (filter.OverdueOnly)
        {
            var today = data.Today;
            workOrders = workOrders.Where(workOrder => workOrder.DueOn != null && workOrder.DueOn < today);
        }
        if (filter.Type is { } type)
        {
            workOrders = workOrders.Where(workOrder => workOrder.Type == type);
        }
        if (filter.EquipmentId is { } equipmentId)
        {
            workOrders = workOrders.Where(workOrder => workOrder.EquipmentId == equipmentId);
        }
        if (filter.ToolId is { } toolId)
        {
            workOrders = workOrders.Where(workOrder => workOrder.ToolId == toolId);
        }
        if (!string.IsNullOrWhiteSpace(filter.AssignedTechnician))
        {
            var technician = filter.AssignedTechnician.Trim();
            workOrders = workOrders.Where(workOrder => workOrder.AssignedTechnician == technician);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            workOrders = workOrders.Where(workOrder => EF.Functions.Like(workOrder.Number.ToUpper(), pattern, "\\")
                || EF.Functions.Like(workOrder.Title.ToUpper(), pattern, "\\"));
        }
        var totalCount = await workOrders.CountAsync(cancellationToken);
        var pageOfWorkOrders = await workOrders
            .OrderByDescending(workOrder => workOrder.Priority)
            .ThenByDescending(workOrder => workOrder.ReportedAtUtc)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var summaries = await data.WorkOrderSummariesAsync(pageOfWorkOrders, cancellationToken);
        return new PagedResult<WorkOrderSummaryDto>(summaries, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<WorkOrderDetailDto> GetAsync(Guid workOrderId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        var workOrder = await data.WorkOrdersWithDetails()
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == workOrderId, cancellationToken)
            ?? throw new NotFoundException("Maintenance work order", workOrderId);
        return await DetailAsync(workOrder, cancellationToken);
    }

    public async Task<WorkOrderDetailDto> CreateAsync(
        CreateWorkOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        var isUnplanned = request.Type is MaintenanceType.Breakdown or MaintenanceType.Corrective;
        var requiredPermission = isUnplanned ? Permissions.Maintenance.Request : Permissions.Maintenance.Plan;
        await guard.DemandAsync(requiredPermission, cancellationToken);
        var equipmentId = request.EquipmentId;
        var toolId = request.ToolId;
        AndonCall? andonCall = null;
        if (request.AndonCallId is { } andonCallId)
        {
            andonCall = await Db.AndonCalls.FirstOrDefaultAsync(call => call.Id == andonCallId, cancellationToken)
                ?? throw new ValidationFailedException("andonCallId", "Andon call not found.");
            if (equipmentId is null && toolId is null)
            {
                equipmentId = await EquipmentOfMachineAsync(andonCall.MachineId, cancellationToken);
            }
        }
        var target = new MaintenanceTarget(equipmentId, toolId);
        target.EnsureValid();
        Equipment? equipment = null;
        Tool? tool = null;
        Guid? plantId;
        if (target.EquipmentId is { } targetEquipmentId)
        {
            equipment = await data.EquipmentAsync(targetEquipmentId, cancellationToken);
            plantId = equipment.PlantId;
        }
        else
        {
            tool = await data.ToolAsync(target.ToolId!.Value, cancellationToken);
            plantId = tool.PlantId ?? andonCall?.PlantId;
        }
        var number = await data.NextWorkOrderNumberAsync(cancellationToken);
        var workOrderData = new MaintenanceWorkOrderData(
            request.Type,
            request.Priority,
            request.Title,
            request.Description,
            request.DueOn,
            AndonCallId: andonCall?.Id,
            FailureStartedAtUtc: request.FailureStartedAtUtc ?? andonCall?.RaisedAtUtc);
        var workOrder = new MaintenanceWorkOrder(number, target, plantId, workOrderData, data.Now, guard.ActorName);
        if (request.Tasks is not null)
        {
            foreach (var task in request.Tasks)
            {
                workOrder.AddTask(ToTaskData(task));
            }
        }
        if (request.Type == MaintenanceType.Breakdown)
        {
            // The asset is down from now on: production cannot start operations on it.
            if (equipment is not null && equipment.Status != EquipmentStatus.Retired)
            {
                equipment.ChangeStatus(EquipmentStatus.Down);
            }
            if (tool is not null && tool.Status != ToolStatus.Retired)
            {
                tool.ChangeStatus(ToolStatus.InMaintenance);
            }
        }
        Db.MaintenanceWorkOrders.Add(workOrder);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(MaintenanceWorkOrder),
            workOrder.Id.ToString(),
            $"{workOrder.Type} work order {workOrder.Number} opened: {workOrder.Title}");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(workOrder, cancellationToken);
    }

    public async Task<WorkOrderDetailDto> UpdateAsync(
        Guid workOrderId,
        UpdateWorkOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        await DemandAnyAsync(cancellationToken, Permissions.Maintenance.Plan, Permissions.Maintenance.Supervise);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        if (request.Version is { } expectedVersion)
        {
            Db.ExpectVersion(workOrder, expectedVersion);
        }
        workOrder.UpdateHeader(request.Priority, request.Title, request.Description, request.DueOn);
        return await SaveAsync(workOrder, null, cancellationToken);
    }

    public async Task<WorkOrderDetailDto> AssignAsync(
        Guid workOrderId,
        AssignWorkOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Supervise, cancellationToken);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        workOrder.Assign(request.Technician, data.Now);
        return await SaveAsync(workOrder, $"assigned to {workOrder.AssignedTechnician}", cancellationToken);
    }

    public async Task<WorkOrderDetailDto> StartAsync(Guid workOrderId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Execute, cancellationToken);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        workOrder.Start(data.Now, guard.ActorName);
        if (workOrder.EquipmentId is { } equipmentId)
        {
            var equipment = await data.EquipmentAsync(equipmentId, cancellationToken);
            if (equipment.Status is not (EquipmentStatus.Retired or EquipmentStatus.Down))
            {
                equipment.ChangeStatus(EquipmentStatus.UnderMaintenance);
            }
        }
        if (workOrder.ToolId is { } toolId)
        {
            var tool = await data.ToolAsync(toolId, cancellationToken);
            if (tool.Status != ToolStatus.Retired)
            {
                var toolStatus = workOrder.Type == MaintenanceType.Calibration ? ToolStatus.InCalibration : ToolStatus.InMaintenance;
                tool.ChangeStatus(toolStatus);
            }
        }
        return await SaveAsync(workOrder, "started", cancellationToken);
    }

    public async Task<WorkOrderDetailDto> HoldAsync(
        Guid workOrderId,
        WorkOrderReasonRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Execute, cancellationToken);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        var resolution = await RecordReasonAsync(ReasonContext.MaintenanceHold, request, workOrder, cancellationToken);
        workOrder.Hold(resolution.Text ?? "");
        return await SaveAsync(workOrder, $"put on hold ({resolution.Text})", cancellationToken);
    }

    public async Task<WorkOrderDetailDto> ResumeAsync(Guid workOrderId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Execute, cancellationToken);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        workOrder.Resume();
        return await SaveAsync(workOrder, "resumed", cancellationToken);
    }

    public async Task<WorkOrderDetailDto> AddTaskAsync(
        Guid workOrderId,
        MaintenanceTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Execute, cancellationToken);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        workOrder.AddTask(ToTaskData(request));
        return await SaveAsync(workOrder, null, cancellationToken);
    }

    public async Task<WorkOrderDetailDto> RemoveTaskAsync(
        Guid workOrderId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Execute, cancellationToken);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        workOrder.RemoveTask(taskId);
        return await SaveAsync(workOrder, null, cancellationToken);
    }

    public async Task<WorkOrderDetailDto> RecordTaskAsync(
        Guid workOrderId,
        Guid taskId,
        RecordTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Execute, cancellationToken);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        workOrder.RecordTask(taskId, request.MeasuredValue, request.Remark, data.Now, guard.ActorName);
        return await SaveAsync(workOrder, null, cancellationToken);
    }

    public async Task<WorkOrderDetailDto> PlanSparePartAsync(
        Guid workOrderId,
        PlanSparePartRequest request,
        CancellationToken cancellationToken = default)
    {
        await DemandAnyAsync(cancellationToken, Permissions.Maintenance.Plan, Permissions.Maintenance.Execute);
        await data.EnsureMaterialsAsync([request.MaterialId], cancellationToken);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        workOrder.PlanSparePart(request.MaterialId, request.PlannedQuantity);
        return await SaveAsync(workOrder, null, cancellationToken);
    }

    public async Task<WorkOrderDetailDto> UseSparePartAsync(
        Guid workOrderId,
        UseSparePartRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Execute, cancellationToken);
        await data.EnsureMaterialsAsync([request.MaterialId], cancellationToken);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        workOrder.UseSparePart(request.MaterialId, request.Quantity, request.LotId);
        if (request.StorageLocationId is { } storageLocationId)
        {
            // Stock and work order are saved together: a failed issue leaves both unchanged.
            var issue = new SparePartIssue(
                request.MaterialId,
                request.LotId,
                storageLocationId,
                request.Quantity,
                workOrder.PlantId,
                workOrder.Number);
            await sparePartStock.IssueAsync(issue, cancellationToken);
        }
        return await SaveAsync(workOrder, null, cancellationToken);
    }

    public async Task<WorkOrderDetailDto> AddLaborAsync(
        Guid workOrderId,
        LaborRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Execute, cancellationToken);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        var technician = string.IsNullOrWhiteSpace(request.Technician) ? guard.ActorName : request.Technician.Trim();
        var workedOn = request.WorkedOn ?? data.Today;
        if (workedOn > data.Today)
        {
            throw new ValidationFailedException("workedOn", "Labor cannot be booked for a future day.");
        }
        workOrder.AddLabor(technician, request.Minutes, workedOn, request.Note, data.Now);
        return await SaveAsync(workOrder, null, cancellationToken);
    }

    public async Task<WorkOrderDetailDto> CompleteAsync(
        Guid workOrderId,
        CompleteWorkOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Execute, cancellationToken);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        if (workOrder.Type == MaintenanceType.Calibration)
        {
            var hasCalibrationRecord = await Db.CalibrationRecords
                .AnyAsync(record => record.MaintenanceWorkOrderId == workOrder.Id, cancellationToken);
            if (!hasCalibrationRecord)
            {
                throw new ValidationFailedException(
                    "calibration",
                    $"Record the calibration of work order {workOrder.Number} before completing it.");
            }
        }
        var completionData = new MaintenanceCompletionData(
            request.FailureCode,
            request.Cause,
            request.Remedy,
            request.Notes,
            request.RestoredAtUtc);
        workOrder.Complete(completionData, data.Now, guard.ActorName);
        await ReturnToServiceAsync(workOrder, cancellationToken);
        if (workOrder.MaintenancePlanId is { } planId)
        {
            var plan = await data.PlanAsync(planId, cancellationToken);
            if (request.MeterReading is { } meterReading && plan.UsesUsage)
            {
                plan.RecordMeterReading(meterReading, data.Now);
            }
            else
            {
                await new WorkOrderGenerator(data, audit).SyncToolMetersAsync([plan], cancellationToken);
            }
            var performedOn = DateOnly.FromDateTime((workOrder.RestoredAtUtc ?? data.Now).UtcDateTime);
            plan.RecordPerformed(performedOn);
        }
        return await SaveAsync(workOrder, "completed", cancellationToken);
    }

    public async Task<WorkOrderDetailDto> CloseAsync(Guid workOrderId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Supervise, cancellationToken);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        workOrder.Close(data.Now, guard.ActorName);
        return await SaveAsync(workOrder, "closed", cancellationToken);
    }

    public async Task<WorkOrderDetailDto> ReopenAsync(
        Guid workOrderId,
        WorkOrderReasonRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Supervise, cancellationToken);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        workOrder.Reopen(request.Reason ?? "");
        return await SaveAsync(workOrder, $"reopened ({request.Reason})", cancellationToken);
    }

    public async Task<WorkOrderDetailDto> CancelAsync(
        Guid workOrderId,
        WorkOrderReasonRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Supervise, cancellationToken);
        var workOrder = await data.WorkOrderAsync(workOrderId, cancellationToken);
        var resolution = await RecordReasonAsync(ReasonContext.MaintenanceCancel, request, workOrder, cancellationToken);
        workOrder.Cancel(resolution.Text ?? "", data.Now, guard.ActorName);
        await ReturnToServiceAsync(workOrder, cancellationToken);
        return await SaveAsync(workOrder, $"cancelled ({resolution.Text})", cancellationToken);
    }

    /// <summary>Checks the reason code in the shared catalog and records the event; the text goes into the work order's own reason field.</summary>
    private Task<ReasonResolution> RecordReasonAsync(
        ReasonContext context,
        WorkOrderReasonRequest request,
        MaintenanceWorkOrder workOrder,
        CancellationToken cancellationToken)
    {
        return reasonCodeRecorder.RecordAsync(
            new ReasonCapture(
                context,
                request.ReasonCode,
                request.Reason,
                new ReasonEventFacts(
                    MaintenanceWorkOrderId: workOrder.Id,
                    SourceType: nameof(MaintenanceWorkOrder),
                    SourceId: workOrder.Id)),
            cancellationToken);
    }

    /// <summary>
    /// After completion or cancellation the asset is available again, unless another work order still keeps it out
    /// of service (an open breakdown, or work in progress).
    /// </summary>
    private async Task ReturnToServiceAsync(MaintenanceWorkOrder workOrder, CancellationToken cancellationToken)
    {
        var otherWorkKeepsAssetOut = await Db.MaintenanceWorkOrders
            .AnyAsync(other => other.Id != workOrder.Id
                && other.EquipmentId == workOrder.EquipmentId
                && other.ToolId == workOrder.ToolId
                && (other.Status == MaintenanceWorkOrderStatus.InProgress
                    || other.Status == MaintenanceWorkOrderStatus.OnHold
                    || (other.Type == MaintenanceType.Breakdown
                        && (other.Status == MaintenanceWorkOrderStatus.Open
                            || other.Status == MaintenanceWorkOrderStatus.Assigned))),
                cancellationToken);
        if (otherWorkKeepsAssetOut)
        {
            return;
        }
        if (workOrder.EquipmentId is { } equipmentId)
        {
            var equipment = await data.EquipmentAsync(equipmentId, cancellationToken);
            if (equipment.Status is EquipmentStatus.Down or EquipmentStatus.UnderMaintenance)
            {
                equipment.ChangeStatus(EquipmentStatus.Available);
            }
        }
        if (workOrder.ToolId is { } toolId)
        {
            var tool = await data.ToolAsync(toolId, cancellationToken);
            var toolIsOutOfService = tool.Status is ToolStatus.InMaintenance or ToolStatus.InCalibration;
            // A tool that failed calibration stays in calibration until a calibration passes.
            if (toolIsOutOfService && !tool.LastCalibrationFailed)
            {
                tool.ChangeStatus(ToolStatus.Available);
            }
        }
    }

    private async Task<Guid> EquipmentOfMachineAsync(Guid? machineId, CancellationToken cancellationToken)
    {
        if (machineId is null)
        {
            throw new ValidationFailedException("equipmentId", "The Andon call has no machine; choose the equipment.");
        }
        var equipmentId = await Db.Equipment
            .Where(equipment => equipment.MachineId == machineId)
            .Select(equipment => (Guid?)equipment.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return equipmentId
            ?? throw new ValidationFailedException("equipmentId", "No equipment is linked to the machine of the Andon call; choose the equipment.");
    }

    private async Task DemandAnyAsync(CancellationToken cancellationToken, params string[] permissions)
    {
        foreach (var permission in permissions)
        {
            if (await guard.HasAsync(permission, cancellationToken))
            {
                return;
            }
        }
        throw new ForbiddenException(permissions[0]);
    }

    private static MaintenanceTaskData ToTaskData(MaintenanceTaskRequest request)
    {
        return new MaintenanceTaskData(
            request.Description,
            request.RequiresMeasurement,
            request.Unit,
            request.LowerLimit,
            request.UpperLimit);
    }

    private async Task<WorkOrderDetailDto> SaveAsync(
        MaintenanceWorkOrder workOrder,
        string? businessEvent,
        CancellationToken cancellationToken)
    {
        if (businessEvent is not null)
        {
            audit.Record(
                AuditAction.BusinessEvent,
                nameof(MaintenanceWorkOrder),
                workOrder.Id.ToString(),
                $"Maintenance work order {workOrder.Number} {businessEvent}");
        }
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(workOrder, cancellationToken);
    }

    private async Task<WorkOrderDetailDto> DetailAsync(MaintenanceWorkOrder workOrder, CancellationToken cancellationToken)
    {
        var summary = (await data.WorkOrderSummariesAsync([workOrder], cancellationToken))[0];
        string? andonCallNumber = null;
        if (workOrder.AndonCallId is { } andonCallId)
        {
            andonCallNumber = await Db.AndonCalls
                .AsNoTracking()
                .Where(call => call.Id == andonCallId)
                .Select(call => call.Number)
                .FirstOrDefaultAsync(cancellationToken);
        }
        var materialLabels = await data.MaterialLabelsAsync(
            workOrder.SpareParts.Select(sparePart => sparePart.MaterialId),
            cancellationToken);
        var tasks = workOrder.Tasks
            .OrderBy(task => task.Sequence)
            .Select(task => new WorkOrderTaskDto(
                task.Id,
                task.Sequence,
                task.Description,
                task.RequiresMeasurement,
                task.Unit,
                task.LowerLimit,
                task.UpperLimit,
                task.IsDone,
                task.MeasuredValue,
                task.IsWithinLimits,
                task.Remark,
                task.DoneAtUtc,
                task.DoneBy))
            .ToList();
        var spareParts = new List<WorkOrderSparePartDto>();
        foreach (var sparePart in workOrder.SpareParts)
        {
            var label = materialLabels.GetValueOrDefault(sparePart.MaterialId, (Code: "?", Name: "?", Unit: ""));
            spareParts.Add(new WorkOrderSparePartDto(
                sparePart.MaterialId,
                label.Code,
                label.Name,
                label.Unit,
                sparePart.PlannedQuantity,
                sparePart.UsedQuantity));
        }
        var labor = workOrder.LaborEntries
            .OrderBy(laborEntry => laborEntry.WorkedOn)
            .ThenBy(laborEntry => laborEntry.RecordedAtUtc)
            .Select(laborEntry => new LaborEntryDto(
                laborEntry.Id,
                laborEntry.Technician,
                laborEntry.Minutes,
                laborEntry.WorkedOn,
                laborEntry.Note,
                laborEntry.RecordedAtUtc))
            .ToList();
        return new WorkOrderDetailDto(
            summary,
            workOrder.Description,
            workOrder.PlantId,
            workOrder.MaintenancePlanId,
            workOrder.AndonCallId,
            andonCallNumber,
            workOrder.AssignedAtUtc,
            workOrder.FailureStartedAtUtc,
            workOrder.StartedAtUtc,
            workOrder.HoldReason,
            workOrder.CompletedBy,
            workOrder.RestoredAtUtc,
            workOrder.FailureCode,
            workOrder.Cause,
            workOrder.Remedy,
            workOrder.CompletionNotes,
            workOrder.ClosedAtUtc,
            workOrder.ClosedBy,
            workOrder.CancelReason,
            workOrder.LaborMinutes,
            sparePartStock.PostsStock,
            tasks,
            spareParts,
            labor,
            workOrder.Version);
    }
}
