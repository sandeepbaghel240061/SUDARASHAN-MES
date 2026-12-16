using MES.Domain.Production;
using MES.Production;

namespace MES.API.Endpoints;

internal static class ProductionEndpoints
{
    public static RouteGroupBuilder MapProductionEndpoints(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/production");
        MapOrders(g.MapGroup("/orders").WithTags("Production: orders"));
        MapShopFloor(g.MapGroup("").WithTags("Production: shop floor"));
        MapScheduling(g.MapGroup("/schedule").WithTags("Production: scheduling"));
        MapMonitoring(g.MapGroup("").WithTags("Production: monitoring"));
        return api;
    }

    private static void MapOrders(RouteGroupBuilder g)
    {
        g.MapGet("", ([AsParameters] PageQuery p, OrderStatus? status, Guid? plantId, Guid? productId, bool? openOnly, IProductionOrderService s, CancellationToken ct)
            => s.ListAsync(p.ToRequest(), new OrderListFilter(status, plantId, productId, openOnly ?? false), ct));
        g.MapGet("/{id:guid}", (Guid id, IProductionOrderService s, CancellationToken ct) => s.GetAsync(id, ct))
            .WithSummary("Order with operations (work orders), components, confirmations, history and related orders.");
        g.MapGet("/source", (Guid productId, Guid plantId, Guid? variantId, Guid? lineId, decimal? quantity, DateTimeOffset? at, IProductionOrderService s, CancellationToken ct)
                => s.PreviewSourceAsync(productId, plantId, variantId, lineId, quantity ?? 1, at, ct))
            .WithSummary("The routing and BOM revisions a new order would use.");
        g.MapPost("", (CreateOrderRequest r, IProductionOrderService s, CancellationToken ct) => s.CreateAsync(r, ct))
            .WithSummary("Create a production or batch order. Routing and BOM are selected automatically unless given; set release=true to release at once.");
        g.MapPut("/{id:guid}/planning", (Guid id, PlanningRequest r, IProductionOrderService s, CancellationToken ct) => s.UpdatePlanningAsync(id, r, ct));
        g.MapPost("/{id:guid}/release", (Guid id, IProductionOrderService s, CancellationToken ct) => s.ReleaseAsync(id, ct));
        g.MapPost("/{id:guid}/hold", (Guid id, ReasonBody r, IProductionOrderService s, CancellationToken ct) => s.HoldAsync(id, r.Reason, ct));
        g.MapPost("/{id:guid}/resume", (Guid id, IProductionOrderService s, CancellationToken ct) => s.ResumeAsync(id, ct));
        g.MapPost("/{id:guid}/cancel", (Guid id, ReasonBody r, IProductionOrderService s, CancellationToken ct) => s.CancelAsync(id, r.Reason, ct))
            .WithSummary("Cancel an order on which no production has been reported.");
        g.MapPost("/{id:guid}/split", (Guid id, QuantityRequest r, IProductionOrderService s, CancellationToken ct) => s.SplitAsync(id, r.Quantity, ct))
            .WithSummary("Move part of the open quantity to a new order (status Created).");
        g.MapPost("/{id:guid}/merge", (Guid id, MergeRequest r, IProductionOrderService s, CancellationToken ct) => s.MergeAsync(id, r, ct))
            .WithSummary("Merge other orders of the same product, plant, routing and BOM revision into this one; they are cancelled.");
        g.MapPost("/{id:guid}/complete", (Guid id, CompleteOrderRequest r, IProductionOrderService s, CancellationToken ct) => s.CompleteAsync(id, r.ShortCloseReason, ct))
            .WithSummary("Complete the order. With shortCloseReason (production.supervise) open operations are closed or skipped.");
        g.MapPost("/{id:guid}/close", (Guid id, IProductionOrderService s, CancellationToken ct) => s.CloseAsync(id, ct));
        g.MapPost("/{id:guid}/rework-orders", (Guid id, ReworkOrderRequest r, IProductionOrderService s, CancellationToken ct) => s.CreateReworkOrderAsync(id, r, ct))
            .WithSummary("Create a rework order for rework quantity reported on this order, using the product's rework routing.");
        g.MapPost("/{id:guid}/confirmations/{confirmationId:guid}/reverse", (Guid id, Guid confirmationId, ReasonBody r, IShopFloorService s, CancellationToken ct)
                => s.ReverseConfirmationAsync(id, confirmationId, r.Reason, ct))
            .WithSummary("Cancel a confirmation by posting a reversal (production.supervise).");
        g.MapPost("/{id:guid}/components/{componentId:guid}/consumption", (Guid id, Guid componentId, ConsumptionRequest r, IShopFloorService s, CancellationToken ct)
                => s.RecordConsumptionAsync(id, componentId, r.Quantity, ct))
            .WithSummary("Record consumption of a component that is not backflushed (negative to correct). No stock posting until the material module exists.");
    }

    private static void MapShopFloor(RouteGroupBuilder g)
    {
        g.MapGet("/work-centers", (Guid? plantId, IShopFloorService s, CancellationToken ct) => s.WorkCentersAsync(plantId, ct));
        g.MapGet("/operators", (Guid? plantId, IShopFloorService s, CancellationToken ct) => s.OperatorsAsync(plantId, ct));
        g.MapGet("/work-centers/{workCenterId:guid}/dispatch-list", (Guid workCenterId, bool? includePending, IShopFloorService s, CancellationToken ct)
                => s.DispatchListAsync(workCenterId, includePending ?? false, ct))
            .WithSummary("Operations of released orders at the work center: running, paused, then the queue in dispatch order.");
        g.MapPost("/work-centers/{workCenterId:guid}/sequence", (Guid workCenterId, ResequenceRequest r, IShopFloorService s, CancellationToken ct)
                => s.ResequenceAsync(workCenterId, r, ct))
            .WithSummary("Set the dispatch sequence of the given operations (10, 20, 30 …).");
        var op = g.MapGroup("/operations/{operationId:guid}");
        op.MapGet("", (Guid operationId, IShopFloorService s, CancellationToken ct) => s.GetOperationAsync(operationId, ct));
        op.MapPost("/dispatch", (Guid operationId, DispatchRequest r, IShopFloorService s, CancellationToken ct) => s.DispatchAsync(operationId, r, ct))
            .WithSummary("Allocate a machine (of the work center) and an operator, and set the queue position.");
        op.MapPost("/start", (Guid operationId, StartRequest r, IShopFloorService s, CancellationToken ct) => s.StartAsync(operationId, r, ct));
        op.MapPost("/pause", (Guid operationId, PauseRequest r, IShopFloorService s, CancellationToken ct) => s.PauseAsync(operationId, r.Reason, ct));
        op.MapPost("/resume", (Guid operationId, IShopFloorService s, CancellationToken ct) => s.ResumeAsync(operationId, ct));
        op.MapPost("/confirm", (Guid operationId, ConfirmRequest r, IShopFloorService s, CancellationToken ct) => s.ConfirmAsync(operationId, r, ct))
            .WithSummary("Report good, scrap and rework (partial or final). Backflushed components of the operation are consumed.");
        op.MapPost("/complete", (Guid operationId, IShopFloorService s, CancellationToken ct) => s.CompleteOperationAsync(operationId, ct));
    }

    private static void MapScheduling(RouteGroupBuilder g)
    {
        g.MapPost("/preview", (ScheduleRequest r, ISchedulingService s, CancellationToken ct) => s.PreviewAsync(r, ct))
            .WithSummary("Simulate a finite or infinite capacity schedule for the plant's open orders without saving it.");
        g.MapPost("/apply", (ScheduleRequest r, ISchedulingService s, CancellationToken ct) => s.ApplyAsync(r, ct))
            .WithSummary("Calculate the schedule and store scheduled start and end on every operation and order.");
    }

    private static void MapMonitoring(RouteGroupBuilder g)
    {
        g.MapGet("/overview", (Guid? plantId, IProductionMonitoringService s, CancellationToken ct) => s.OverviewAsync(plantId, ct));
        g.MapGet("/wip", (Guid? plantId, IProductionMonitoringService s, CancellationToken ct) => s.WipAsync(plantId, ct))
            .WithSummary("Work in process per work center.");
        g.MapGet("/history", ([AsParameters] PageQuery p, DateTimeOffset? from, DateTimeOffset? to, Guid? workCenterId, Guid? orderId, Guid? productId,
                IProductionMonitoringService s, CancellationToken ct) => s.HistoryAsync(p.ToRequest(), new HistoryFilter(from, to, workCenterId, orderId, productId), ct))
            .WithSummary("Production confirmations (including reversals), newest first.");
    }
}
