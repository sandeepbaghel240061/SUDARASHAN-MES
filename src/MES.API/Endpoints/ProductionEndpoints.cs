using MES.Domain.Production;
using MES.Production;

namespace MES.API.Endpoints;

internal static class ProductionEndpoints
{
    public static RouteGroupBuilder MapProductionEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/production");
        MapOrders(group.MapGroup("/orders").WithTags("Production: orders"));
        MapShopFloor(group.MapGroup("").WithTags("Production: shop floor"));
        MapScheduling(group.MapGroup("/schedule").WithTags("Production: scheduling"));
        MapMonitoring(group.MapGroup("").WithTags("Production: monitoring"));
        return api;
    }

    private static void MapOrders(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (
                [AsParameters] PageQuery pageQuery,
                OrderStatus? status,
                Guid? plantId,
                Guid? productId,
                bool? openOnly,
                Guid? lineId,
                int? mostUrgentPriority,
                DateTimeOffset? dueFrom,
                DateTimeOffset? dueTo,
                bool? overdueOnly,
                bool? includeArchived,
                OrderSource? source,
                IProductionOrderService productionOrderService,
                CancellationToken cancellationToken)
            => productionOrderService.ListAsync(
                pageQuery.ToRequest(),
                new OrderListFilter(
                    status,
                    plantId,
                    productId,
                    openOnly ?? false,
                    lineId,
                    mostUrgentPriority,
                    dueFrom,
                    dueTo,
                    overdueOnly ?? false,
                    includeArchived ?? false,
                    source),
                cancellationToken));
        group
            .MapGet(
                "/{id:guid}",
                (
                    Guid id,
                    IProductionOrderService productionOrderService,
                    CancellationToken cancellationToken) => productionOrderService.GetAsync(id, cancellationToken))
            .WithSummary("Order with operations (work orders), components, confirmations, history and related orders.");
        group
            .MapGet(
                "/source",
                (
                    Guid productId,
                    Guid plantId,
                    Guid? variantId,
                    Guid? lineId,
                    decimal? quantity,
                    DateTimeOffset? at,
                    IProductionOrderService productionOrderService,
                    CancellationToken cancellationToken)
                => productionOrderService.PreviewSourceAsync(
                    productId,
                    plantId,
                    variantId,
                    lineId,
                    quantity ?? 1,
                    at,
                    cancellationToken))
            .WithSummary("The routing and BOM revisions a new order would use.");
        group
            .MapPost(
                "",
                (
                    CreateOrderRequest createOrderRequest,
                    IProductionOrderService productionOrderService,
                    CancellationToken cancellationToken) => productionOrderService.CreateAsync(
                        createOrderRequest,
                        cancellationToken))
            .WithSummary(
                "Create a production or batch order. Routing and BOM are selected automatically unless given; set release=true to release at once.");
        group.MapPut(
            "/{id:guid}/planning",
            (
                Guid id,
                PlanningRequest planningRequest,
                IProductionOrderService productionOrderService,
                CancellationToken cancellationToken) => productionOrderService.UpdatePlanningAsync(
                    id,
                    planningRequest,
                    cancellationToken));
        group
            .MapPost(
                "/{id:guid}/release",
                (
                    Guid id,
                    ReleaseOrderRequest? releaseRequest,
                    IProductionOrderService productionOrderService,
                    CancellationToken cancellationToken) => productionOrderService.ReleaseAsync(
                        id,
                        releaseRequest ?? new ReleaseOrderRequest(),
                        cancellationToken))
            .WithSummary("Releases the order after the readiness check. Blocking problems need an override reason (supervisor).");
        group
            .MapGet(
                "/{id:guid}/readiness",
                (
                    Guid id,
                    bool? requireMaterial,
                    IOrderReadinessService readinessService,
                    CancellationToken cancellationToken) => readinessService.CheckAsync(
                        id,
                        requireMaterial ?? false,
                        cancellationToken))
            .WithSummary("Checks material, equipment, tools, routing revision and dates before release; changes nothing.");
        group
            .MapPost(
                "/{id:guid}/reopen",
                (
                    Guid id,
                    ReopenOrderRequest reopenRequest,
                    IProductionOrderService productionOrderService,
                    CancellationToken cancellationToken) => productionOrderService.ReopenAsync(
                        id,
                        reopenRequest.Reason,
                        cancellationToken))
            .WithSummary("Takes a completed (not closed) order back into production.");
        group.MapPost(
            "/{id:guid}/priority",
            (
                Guid id,
                PriorityRequest priorityRequest,
                IProductionOrderService productionOrderService,
                CancellationToken cancellationToken) => productionOrderService.ChangePriorityAsync(
                    id,
                    priorityRequest.Priority,
                    cancellationToken));
        group.MapPost(
            "/{id:guid}/reschedule",
            (
                Guid id,
                RescheduleOrderRequest rescheduleRequest,
                IProductionOrderService productionOrderService,
                CancellationToken cancellationToken) => productionOrderService.RescheduleAsync(
                    id,
                    rescheduleRequest,
                    cancellationToken));
        group
            .MapPost(
                "/bulk",
                (
                    BulkOrderActionRequest bulkRequest,
                    IProductionOrderService productionOrderService,
                    CancellationToken cancellationToken) => productionOrderService.BulkActionAsync(
                        bulkRequest,
                        cancellationToken))
            .WithSummary("Release, hold, resume, cancel or reprioritise several orders; each order succeeds or fails on its own.");
        group
            .MapGet(
                "/archive",
                (
                    [AsParameters] PageQuery pageQuery,
                    DateTimeOffset? finishedFrom,
                    DateTimeOffset? finishedTo,
                    IOrderArchiveService orderArchiveService,
                    CancellationToken cancellationToken) => orderArchiveService.ListAsync(
                        pageQuery.ToRequest(),
                        finishedFrom,
                        finishedTo,
                        cancellationToken))
            .WithSummary("Finished orders in the historical database (ODS).");
        group.MapGet(
            "/archive/{id:guid}",
            (
                Guid id,
                IOrderArchiveService orderArchiveService,
                CancellationToken cancellationToken) => orderArchiveService.GetAsync(id, cancellationToken));
        group
            .MapPost(
                "/archive/run",
                (
                    ArchiveRunRequest? archiveRunRequest,
                    IOrderArchiveService orderArchiveService,
                    CancellationToken cancellationToken) => orderArchiveService.RunAsync(
                        archiveRunRequest?.OlderThanDays,
                        cancellationToken))
            .WithSummary("Copies closed and cancelled orders to the historical database now.");
        group.MapPost(
            "/{id:guid}/hold",
            (
                Guid id,
                ReasonBody reasonBody,
                IProductionOrderService productionOrderService,
                CancellationToken cancellationToken) => productionOrderService.HoldAsync(
                    id,
                    reasonBody.Reason,
                    cancellationToken,
                    reasonBody.ReasonCode));
        group.MapPost(
            "/{id:guid}/resume",
            (
                Guid id,
                IProductionOrderService productionOrderService,
                CancellationToken cancellationToken) => productionOrderService.ResumeAsync(id, cancellationToken));
        group
            .MapPost(
                "/{id:guid}/cancel",
                (
                    Guid id,
                    ReasonBody reasonBody,
                    IProductionOrderService productionOrderService,
                    CancellationToken cancellationToken) => productionOrderService.CancelAsync(
                        id,
                        reasonBody.Reason,
                        cancellationToken,
                        reasonBody.ReasonCode))
            .WithSummary("Cancel an order on which no production has been reported.");
        group
            .MapPost(
                "/{id:guid}/split",
                (
                    Guid id,
                    QuantityRequest quantityRequest,
                    IProductionOrderService productionOrderService,
                    CancellationToken cancellationToken) => productionOrderService.SplitAsync(
                        id,
                        quantityRequest.Quantity,
                        cancellationToken))
            .WithSummary("Move part of the open quantity to a new order (status Created).");
        group
            .MapPost(
                "/{id:guid}/merge",
                (
                    Guid id,
                    MergeRequest mergeRequest,
                    IProductionOrderService productionOrderService,
                    CancellationToken cancellationToken) => productionOrderService.MergeAsync(
                        id,
                        mergeRequest,
                        cancellationToken))
            .WithSummary(
                "Merge other orders of the same product, plant, routing and BOM revision into this one; they are cancelled.");
        group
            .MapPost(
                "/{id:guid}/complete",
                (
                    Guid id,
                    CompleteOrderRequest completeOrderRequest,
                    IProductionOrderService productionOrderService,
                    CancellationToken cancellationToken) => productionOrderService.CompleteAsync(
                        id,
                        completeOrderRequest.ShortCloseReason,
                        cancellationToken,
                        completeOrderRequest.ReasonCode))
            .WithSummary(
                "Complete the order. With shortCloseReason (production.supervise) open operations are closed or skipped.");
        group.MapPost(
            "/{id:guid}/close",
            (
                Guid id,
                IProductionOrderService productionOrderService,
                CancellationToken cancellationToken) => productionOrderService.CloseAsync(id, cancellationToken));
        group
            .MapPost(
                "/{id:guid}/rework-orders",
                (
                    Guid id,
                    ReworkOrderRequest reworkOrderRequest,
                    IProductionOrderService productionOrderService,
                    CancellationToken cancellationToken) => productionOrderService.CreateReworkOrderAsync(
                        id,
                        reworkOrderRequest,
                        cancellationToken))
            .WithSummary(
                "Create a rework order for rework quantity reported on this order, using the product's rework routing.");
        group
            .MapPost(
                "/{id:guid}/confirmations/{confirmationId:guid}/reverse",
                (
                    Guid id,
                    Guid confirmationId,
                    ReasonBody reasonBody,
                    IShopFloorService shopFloorService,
                    CancellationToken cancellationToken)
                => shopFloorService.ReverseConfirmationAsync(id, confirmationId, reasonBody.Reason, cancellationToken))
            .WithSummary("Cancel a confirmation by posting a reversal (production.supervise).");
        group
            .MapPost(
                "/{id:guid}/components/{componentId:guid}/consumption",
                (
                    Guid id,
                    Guid componentId,
                    ConsumptionRequest consumptionRequest,
                    IShopFloorService shopFloorService,
                    CancellationToken cancellationToken)
                => shopFloorService.RecordConsumptionAsync(
                    id,
                    componentId,
                    consumptionRequest.Quantity,
                    cancellationToken))
            .WithSummary(
                "Record consumption of a component that is not backflushed (negative to correct). No stock posting until the material module exists.");
    }

    private static void MapShopFloor(RouteGroupBuilder group)
    {
        group.MapPost(
                "/offline/sync",
                (IReadOnlyList<OfflineAction> actions, IOfflineSyncService offlineSyncService, CancellationToken cancellationToken)
                    => offlineSyncService.SyncAsync(actions, cancellationToken))
            .WithSummary("Replays actions that a terminal recorded while offline. Every action carries its own id, so a repeat is answered 'Duplicate' and never posted twice.");
        group.MapGet(
            "/work-centers",
            (
                Guid? plantId,
                IShopFloorService shopFloorService,
                CancellationToken cancellationToken) => shopFloorService.WorkCentersAsync(plantId, cancellationToken));
        group.MapGet(
            "/operators",
            (
                Guid? plantId,
                IShopFloorService shopFloorService,
                CancellationToken cancellationToken) => shopFloorService.OperatorsAsync(plantId, cancellationToken));
        group
            .MapGet(
                "/work-centers/{workCenterId:guid}/dispatch-list",
                (
                    Guid workCenterId,
                    bool? includePending,
                    IShopFloorService shopFloorService,
                    CancellationToken cancellationToken)
                => shopFloorService.DispatchListAsync(workCenterId, includePending ?? false, cancellationToken))
            .WithSummary(
                "Operations of released orders at the work center: running, paused, then the queue in dispatch order.");
        group
            .MapPost(
                "/work-centers/{workCenterId:guid}/sequence",
                (
                    Guid workCenterId,
                    ResequenceRequest resequenceRequest,
                    IShopFloorService shopFloorService,
                    CancellationToken cancellationToken)
                => shopFloorService.ResequenceAsync(workCenterId, resequenceRequest, cancellationToken))
            .WithSummary("Set the dispatch sequence of the given operations (10, 20, 30 …).");
        var operation = group.MapGroup("/operations/{operationId:guid}");
        operation.MapGet(
            "",
            (
                Guid operationId,
                IShopFloorService shopFloorService,
                CancellationToken cancellationToken) => shopFloorService.GetOperationAsync(
                    operationId,
                    cancellationToken));
        operation
            .MapPost(
                "/dispatch",
                (
                    Guid operationId,
                    DispatchRequest dispatchRequest,
                    IShopFloorService shopFloorService,
                    CancellationToken cancellationToken) => shopFloorService.DispatchAsync(
                        operationId,
                        dispatchRequest,
                        cancellationToken))
            .WithSummary("Allocate a machine (of the work center) and an operator, and set the queue position.");
        operation.MapPost(
            "/start",
            (
                Guid operationId,
                StartRequest startRequest,
                IShopFloorService shopFloorService,
                CancellationToken cancellationToken) => shopFloorService.StartAsync(
                    operationId,
                    startRequest,
                    cancellationToken));
        operation.MapPost(
            "/pause",
            (
                Guid operationId,
                PauseRequest pauseRequest,
                IShopFloorService shopFloorService,
                CancellationToken cancellationToken) => shopFloorService.PauseAsync(
                    operationId,
                    pauseRequest.Reason,
                    cancellationToken,
                    pauseRequest.ReasonCode));
        operation.MapPost(
            "/resume",
            (
                Guid operationId,
                IShopFloorService shopFloorService,
                CancellationToken cancellationToken) => shopFloorService.ResumeAsync(operationId, cancellationToken));
        operation
            .MapPost(
                "/confirm",
                (
                    Guid operationId,
                    ConfirmRequest confirmRequest,
                    IShopFloorService shopFloorService,
                    CancellationToken cancellationToken) => shopFloorService.ConfirmAsync(
                        operationId,
                        confirmRequest,
                        cancellationToken))
            .WithSummary(
                "Report good, scrap and rework (partial or final). Backflushed components of the operation are consumed.");
        operation.MapPost(
            "/complete",
            (
                Guid operationId,
                IShopFloorService shopFloorService,
                CancellationToken cancellationToken) => shopFloorService.CompleteOperationAsync(
                    operationId,
                    cancellationToken));
    }

    private static void MapScheduling(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "/capacity-load",
                (
                    Guid plantId,
                    DateOnly? fromDate,
                    int? days,
                    bool? includeCreated,
                    ICapacityLoadService capacityLoadService,
                    CancellationToken cancellationToken) => capacityLoadService.GetAsync(
                        plantId,
                        fromDate,
                        days ?? 14,
                        includeCreated ?? false,
                        cancellationToken))
            .WithSummary(
                "Capacity planning: work still to be done against available shift time, per work center and day (default 14 days).");
        group
            .MapPost(
                "/preview",
                (
                    ScheduleRequest scheduleRequest,
                    ISchedulingService schedulingService,
                    CancellationToken cancellationToken) => schedulingService.PreviewAsync(
                        scheduleRequest,
                        cancellationToken))
            .WithSummary(
                "Simulate a finite or infinite capacity schedule for the plant's open orders without saving it.");
        group
            .MapPost(
                "/apply",
                (
                    ScheduleRequest scheduleRequest,
                    ISchedulingService schedulingService,
                    CancellationToken cancellationToken) => schedulingService.ApplyAsync(
                        scheduleRequest,
                        cancellationToken))
            .WithSummary("Calculate the schedule and store scheduled start and end on every operation and order.");
    }

    private static void MapMonitoring(RouteGroupBuilder group)
    {
        group.MapGet(
            "/overview",
            (
                Guid? plantId,
                IProductionMonitoringService productionMonitoringService,
                CancellationToken cancellationToken) => productionMonitoringService.OverviewAsync(
                    plantId,
                    cancellationToken));
        group
            .MapGet(
                "/wip",
                (
                    Guid? plantId,
                    IProductionMonitoringService productionMonitoringService,
                    CancellationToken cancellationToken) => productionMonitoringService.WipAsync(
                        plantId,
                        cancellationToken))
            .WithSummary("Work in process per work center.");
        group
            .MapGet(
                "/history",
                (
                    [AsParameters] PageQuery pageQuery,
                    DateTimeOffset? from,
                    DateTimeOffset? to,
                    Guid? workCenterId,
                    Guid? orderId,
                    Guid? productId,
                    IProductionMonitoringService productionMonitoringService,
                    CancellationToken cancellationToken) => productionMonitoringService.HistoryAsync(
                        pageQuery.ToRequest(),
                        new HistoryFilter(from, to, workCenterId, orderId, productId),
                        cancellationToken))
            .WithSummary("Production confirmations (including reversals), newest first.");
    }
}
