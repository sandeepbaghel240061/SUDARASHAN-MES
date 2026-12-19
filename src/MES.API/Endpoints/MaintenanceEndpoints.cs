using MES.Domain.Maintenance;
using MES.Maintenance;

namespace MES.API.Endpoints;

internal static class MaintenanceEndpoints
{
    public static RouteGroupBuilder MapMaintenanceEndpoints(this RouteGroupBuilder api)
    {
        var maintenance = api.MapGroup("/maintenance");
        MapPlans(maintenance.MapGroup("/plans").WithTags("Maintenance: plans"));
        MapWorkOrders(maintenance.MapGroup("/work-orders").WithTags("Maintenance: work orders"));
        MapCalibrations(maintenance.MapGroup("/calibrations").WithTags("Maintenance: calibration"));
        MapTools(maintenance.MapGroup("/tools").WithTags("Maintenance: tool management"));
        MapEquipment(maintenance.MapGroup("").WithTags("Maintenance: equipment, reliability and dashboard"));
        return api;
    }

    private static void MapPlans(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (
                [AsParameters] PageQuery pageQuery,
                Guid? equipmentId,
                Guid? toolId,
                MaintenanceType? type,
                bool? dueOnly,
                IMaintenancePlanService planService,
                CancellationToken cancellationToken)
            => planService.ListAsync(
                pageQuery.ToRequest(),
                new MaintenancePlanFilter(equipmentId, toolId, type, dueOnly ?? false, pageQuery.IncludeInactive ?? false),
                cancellationToken));
        group.MapGet(
            "/{id:guid}",
            (Guid id, IMaintenancePlanService planService, CancellationToken cancellationToken)
                => planService.GetAsync(id, cancellationToken));
        group
            .MapPost(
                "",
                (MaintenancePlanRequest request, IMaintenancePlanService planService, CancellationToken cancellationToken)
                    => planService.CreateAsync(request, cancellationToken))
            .WithSummary("Create a preventive, predictive, inspection or calibration plan for an equipment item or a tool (maintenance.plan).");
        group.MapPut(
            "/{id:guid}",
            (Guid id, MaintenancePlanRequest request, IMaintenancePlanService planService, CancellationToken cancellationToken)
                => planService.UpdateAsync(id, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/active",
            (Guid id, ActiveRequest request, IMaintenancePlanService planService, CancellationToken cancellationToken)
                => planService.SetActiveAsync(id, request.Active, cancellationToken));
        group.MapPost(
            "/{id:guid}/reschedule",
            (Guid id, RescheduleRequest request, IMaintenancePlanService planService, CancellationToken cancellationToken)
                => planService.RescheduleAsync(id, request, cancellationToken));
        group
            .MapPost(
                "/{id:guid}/meter-readings",
                (Guid id, MeterReadingRequest request, IMaintenancePlanService planService, CancellationToken cancellationToken)
                    => planService.RecordMeterReadingAsync(id, request, cancellationToken))
            .WithSummary("Record a meter reading (operating hours, strokes) for a usage-based or predictive plan.");
        group.MapPost(
            "/{id:guid}/work-orders",
            (Guid id, IMaintenancePlanService planService, CancellationToken cancellationToken)
                => planService.CreateWorkOrderNowAsync(id, cancellationToken));
        group
            .MapPost(
                "/generate-due",
                (IMaintenancePlanService planService, CancellationToken cancellationToken)
                    => planService.GenerateDueWorkOrdersAsync(cancellationToken))
            .WithSummary("Create the work orders of every due plan now (the housekeeping job does this on its schedule).");
    }

    private static void MapWorkOrders(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (
                [AsParameters] PageQuery pageQuery,
                MaintenanceWorkOrderStatus? status,
                MaintenanceType? type,
                Guid? equipmentId,
                Guid? toolId,
                string? technician,
                bool? openOnly,
                bool? overdueOnly,
                IMaintenanceWorkOrderService workOrderService,
                CancellationToken cancellationToken)
            => workOrderService.ListAsync(
                pageQuery.ToRequest(),
                new WorkOrderFilter(status, type, equipmentId, toolId, technician, openOnly ?? false, overdueOnly ?? false),
                cancellationToken));
        group.MapGet(
            "/{id:guid}",
            (Guid id, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                => workOrderService.GetAsync(id, cancellationToken));
        group
            .MapPost(
                "",
                (CreateWorkOrderRequest request, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                    => workOrderService.CreateAsync(request, cancellationToken))
            .WithSummary("Open a work order. Breakdowns (maintenance.request) set the equipment Down at once.");
        group.MapPut(
            "/{id:guid}",
            (Guid id, UpdateWorkOrderRequest request, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                => workOrderService.UpdateAsync(id, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/assign",
            (Guid id, AssignWorkOrderRequest request, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                => workOrderService.AssignAsync(id, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/start",
            (Guid id, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                => workOrderService.StartAsync(id, cancellationToken));
        group.MapPost(
            "/{id:guid}/hold",
            (Guid id, WorkOrderReasonRequest request, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                => workOrderService.HoldAsync(id, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/resume",
            (Guid id, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                => workOrderService.ResumeAsync(id, cancellationToken));
        group.MapPost(
            "/{id:guid}/tasks",
            (Guid id, MaintenanceTaskRequest request, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                => workOrderService.AddTaskAsync(id, request, cancellationToken));
        group.MapDelete(
            "/{id:guid}/tasks/{taskId:guid}",
            (Guid id, Guid taskId, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                => workOrderService.RemoveTaskAsync(id, taskId, cancellationToken));
        group.MapPost(
            "/{id:guid}/tasks/{taskId:guid}/record",
            (Guid id, Guid taskId, RecordTaskRequest request, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                => workOrderService.RecordTaskAsync(id, taskId, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/spare-parts",
            (Guid id, PlanSparePartRequest request, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                => workOrderService.PlanSparePartAsync(id, request, cancellationToken));
        group
            .MapPost(
                "/{id:guid}/spare-parts/use",
                (Guid id, UseSparePartRequest request, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                    => workOrderService.UseSparePartAsync(id, request, cancellationToken))
            .WithSummary("Record spare parts used; with a storage location the stock is issued in the same transaction.");
        group.MapPost(
            "/{id:guid}/labor",
            (Guid id, LaborRequest request, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                => workOrderService.AddLaborAsync(id, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/complete",
            (Guid id, CompleteWorkOrderRequest request, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                => workOrderService.CompleteAsync(id, request, cancellationToken));
        group
            .MapPost(
                "/{id:guid}/close",
                (Guid id, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                    => workOrderService.CloseAsync(id, cancellationToken))
            .WithSummary("Close checked work (maintenance.supervise). The person who completed it cannot close it.");
        group.MapPost(
            "/{id:guid}/reopen",
            (Guid id, WorkOrderReasonRequest request, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                => workOrderService.ReopenAsync(id, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/cancel",
            (Guid id, WorkOrderReasonRequest request, IMaintenanceWorkOrderService workOrderService, CancellationToken cancellationToken)
                => workOrderService.CancelAsync(id, request, cancellationToken));
    }

    private static void MapCalibrations(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (
                [AsParameters] PageQuery pageQuery,
                Guid? equipmentId,
                Guid? toolId,
                CalibrationResult? result,
                ICalibrationService calibrationService,
                CancellationToken cancellationToken)
            => calibrationService.ListAsync(
                pageQuery.ToRequest(),
                new CalibrationFilter(equipmentId, toolId, result),
                cancellationToken));
        group
            .MapGet(
                "/due",
                (int? horizonDays, ICalibrationService calibrationService, CancellationToken cancellationToken)
                    => calibrationService.DueAsync(horizonDays ?? 30, cancellationToken))
            .WithSummary("Equipment and tools whose calibration is overdue, failed or due within the horizon (default 30 days).");
        group.MapGet(
            "/{id:guid}",
            (Guid id, ICalibrationService calibrationService, CancellationToken cancellationToken)
                => calibrationService.GetAsync(id, cancellationToken));
        group
            .MapGet(
                "/{id:guid}/impact",
                (Guid id, ICalibrationService calibrationService, CancellationToken cancellationToken)
                    => calibrationService.ImpactAsync(id, cancellationToken))
            .WithSummary("Production orders made with the device since its previous calibration (for out-of-tolerance findings).");
        group
            .MapPost(
                "",
                (RecordCalibrationRequest request, ICalibrationService calibrationService, CancellationToken cancellationToken)
                    => calibrationService.RecordAsync(request, cancellationToken))
            .WithSummary("Record a calibration with as-found and as-left readings (maintenance.calibrate).");
        group.MapPut(
            "/equipment/{equipmentId:guid}/interval",
            (Guid equipmentId, CalibrationIntervalRequest request, ICalibrationService calibrationService, CancellationToken cancellationToken)
                => calibrationService.SetEquipmentIntervalAsync(equipmentId, request, cancellationToken));
    }

    private static void MapTools(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (
                [AsParameters] PageQuery pageQuery,
                string? toolType,
                Guid? machineId,
                bool? problemsOnly,
                bool? torqueToolsOnly,
                IToolManagementService toolService,
                CancellationToken cancellationToken)
            => toolService.ListAsync(
                pageQuery.ToRequest(),
                new ToolFilter(toolType, machineId, problemsOnly ?? false, torqueToolsOnly ?? false, pageQuery.IncludeInactive ?? false),
                cancellationToken));
        group
            .MapGet(
                "/validate",
                (string code, IToolManagementService toolService, CancellationToken cancellationToken)
                    => toolService.ValidateAsync(code, cancellationToken))
            .WithSummary("Check whether a scanned tool (code or serial number) may be used now.");
        group.MapGet(
            "/{id:guid}",
            (Guid id, IToolManagementService toolService, CancellationToken cancellationToken)
                => toolService.GetAsync(id, cancellationToken));
        group.MapGet(
            "/{id:guid}/history",
            (Guid id, IToolManagementService toolService, CancellationToken cancellationToken)
                => toolService.HistoryAsync(id, cancellationToken));
        group.MapPut(
            "/{id:guid}/management",
            (Guid id, ToolManagementRequest request, IToolManagementService toolService, CancellationToken cancellationToken)
                => toolService.ConfigureAsync(id, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/assign",
            (Guid id, ToolAssignmentRequest request, IToolManagementService toolService, CancellationToken cancellationToken)
                => toolService.AssignAsync(id, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/reset-life",
            (Guid id, ResetToolLifeRequest request, IToolManagementService toolService, CancellationToken cancellationToken)
                => toolService.ResetLifeAsync(id, request, cancellationToken));
    }

    private static void MapEquipment(RouteGroupBuilder group)
    {
        group.MapGet(
            "/dashboard",
            (Guid? plantId, IEquipmentMaintenanceService equipmentService, CancellationToken cancellationToken)
                => equipmentService.DashboardAsync(plantId, cancellationToken));
        group.MapGet(
            "/equipment",
            (Guid? plantId, string? search, IEquipmentMaintenanceService equipmentService, CancellationToken cancellationToken)
                => equipmentService.EquipmentAsync(plantId, search, cancellationToken));
        group.MapGet(
            "/equipment/{id:guid}/history",
            (
                Guid id,
                DateTimeOffset? fromUtc,
                DateTimeOffset? toUtc,
                IEquipmentMaintenanceService equipmentService,
                CancellationToken cancellationToken)
            => equipmentService.HistoryAsync(id, fromUtc, toUtc, cancellationToken));
        group.MapPost(
            "/equipment/{id:guid}/retire",
            (Guid id, RetireEquipmentRequest request, IEquipmentMaintenanceService equipmentService, CancellationToken cancellationToken)
                => equipmentService.RetireAsync(id, request.DecommissionedOn, cancellationToken));
        group
            .MapGet(
                "/reliability",
                (
                    DateTimeOffset? fromUtc,
                    DateTimeOffset? toUtc,
                    Guid? plantId,
                    IEquipmentMaintenanceService equipmentService,
                    CancellationToken cancellationToken)
                => equipmentService.ReliabilityAsync(fromUtc, toUtc, plantId, cancellationToken))
            .WithSummary("MTBF, MTTR and availability per equipment from breakdown work orders (default: last 90 days).");
    }
}

public sealed record RetireEquipmentRequest(DateOnly? DecommissionedOn);
