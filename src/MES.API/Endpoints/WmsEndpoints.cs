using MES.Domain.Wms;
using MES.Wms;

namespace MES.API.Endpoints;

/// <summary>Warehouse management: deliveries, putaway, picking, replenishment and cycle counts.</summary>
internal static class WmsEndpoints
{
    public static RouteGroupBuilder MapWmsEndpoints(this RouteGroupBuilder api)
    {
        var wms = api.MapGroup("/wms").WithTags("Warehouse management");
        wms.MapGet("/overview", (IWmsService service, CancellationToken cancellationToken) => service.OverviewAsync(cancellationToken));

        var deliveries = wms.MapGroup("/deliveries");
        deliveries.MapGet("", ([AsParameters] PageQuery pageQuery, InboundDeliveryStatus? status, IWmsService service, CancellationToken cancellationToken)
            => service.ListDeliveriesAsync(pageQuery.ToRequest(), new DeliveryFilter(status), cancellationToken));
        deliveries.MapPost("", async (CreateDeliveryRequest request, IWmsService service, CancellationToken cancellationToken) =>
        {
            var created = await service.CreateDeliveryAsync(request, cancellationToken);
            return Results.Created($"/api/v1/wms/deliveries/{created.Id}", created);
        });
        deliveries.MapGet("/{id:guid}", (Guid id, IWmsService service, CancellationToken cancellationToken) => service.GetDeliveryAsync(id, cancellationToken));
        deliveries.MapPost("/{id:guid}/lines/{lineId:guid}/receive", (Guid id, Guid lineId, ReceiveLineRequest request, IWmsService service, CancellationToken cancellationToken)
                => service.ReceiveLineAsync(id, lineId, request, cancellationToken))
            .WithSummary("Receives goods of one delivery line into the receiving location and creates the putaway task.");
        deliveries.MapPost("/{id:guid}/cancel", (Guid id, IWmsService service, CancellationToken cancellationToken) => service.CancelDeliveryAsync(id, cancellationToken));

        var tasks = wms.MapGroup("/tasks");
        tasks.MapGet("", ([AsParameters] PageQuery pageQuery, WarehouseTaskType? type, WarehouseTaskStatus? status, bool? onlyOpen, string? assignedTo, IWmsService service, CancellationToken cancellationToken)
            => service.ListTasksAsync(pageQuery.ToRequest(), new WarehouseTaskFilter(type, status, onlyOpen ?? false, assignedTo), cancellationToken));
        tasks.MapPost("/{id:guid}/claim", (Guid id, IWmsService service, CancellationToken cancellationToken) => service.ClaimTaskAsync(id, cancellationToken));
        tasks.MapPost("/{id:guid}/complete", (Guid id, CompleteTaskRequest request, IWmsService service, CancellationToken cancellationToken) => service.CompleteTaskAsync(id, request, cancellationToken))
            .WithSummary("Does the move: the stock is transferred in the inventory ledger.");
        tasks.MapPost("/{id:guid}/cancel", (Guid id, CancelTaskRequest request, IWmsService service, CancellationToken cancellationToken) => service.CancelTaskAsync(id, request, cancellationToken));

        var pickLists = wms.MapGroup("/pick-lists");
        pickLists.MapGet("", ([AsParameters] PageQuery pageQuery, IWmsService service, CancellationToken cancellationToken) => service.ListPickListsAsync(pageQuery.ToRequest(), cancellationToken));
        pickLists.MapPost("", async (CreateOrderPickListRequest request, IWmsService service, CancellationToken cancellationToken) =>
            {
                var created = await service.CreateOrderPickListAsync(request, cancellationToken);
                return Results.Created($"/api/v1/wms/pick-lists/{created.Id}", created);
            })
            .WithSummary("Allocates stock (earliest expiry first) for the open components of a production order.");
        pickLists.MapGet("/{id:guid}", (Guid id, IWmsService service, CancellationToken cancellationToken) => service.GetPickListAsync(id, cancellationToken));
        pickLists.MapPost("/{id:guid}/cancel", (Guid id, IWmsService service, CancellationToken cancellationToken) => service.CancelPickListAsync(id, cancellationToken));

        var putaway = wms.MapGroup("/putaway-rules");
        putaway.MapGet("", (IWmsService service, CancellationToken cancellationToken) => service.ListPutawayRulesAsync(cancellationToken));
        putaway.MapPost("", (CreatePutawayRuleRequest request, IWmsService service, CancellationToken cancellationToken) => service.CreatePutawayRuleAsync(request, cancellationToken));
        putaway.MapPost("/{id:guid}/deactivate", async (Guid id, IWmsService service, CancellationToken cancellationToken) =>
        {
            await service.DeactivatePutawayRuleAsync(id, cancellationToken);
            return Results.NoContent();
        });

        var replenishment = wms.MapGroup("/replenishment");
        replenishment.MapGet("/rules", (IWmsService service, CancellationToken cancellationToken) => service.ListReplenishmentRulesAsync(cancellationToken));
        replenishment.MapPost("/rules", (CreateReplenishmentRuleRequest request, IWmsService service, CancellationToken cancellationToken) => service.CreateReplenishmentRuleAsync(request, cancellationToken));
        replenishment.MapPost("/rules/{id:guid}/deactivate", async (Guid id, IWmsService service, CancellationToken cancellationToken) =>
        {
            await service.DeactivateReplenishmentRuleAsync(id, cancellationToken);
            return Results.NoContent();
        });
        replenishment.MapPost("/run", (IWmsService service, CancellationToken cancellationToken) => service.RunReplenishmentAsync(cancellationToken))
            .WithSummary("Creates replenishment tasks for every rule whose stock (with what is on the way) is at or below the minimum.");

        var counts = wms.MapGroup("/counts");
        counts.MapGet("", ([AsParameters] PageQuery pageQuery, IWarehouseCountService service, CancellationToken cancellationToken) => service.ListAsync(pageQuery.ToRequest(), cancellationToken));
        counts.MapPost("", async (CreateCountRequest request, IWarehouseCountService service, CancellationToken cancellationToken) =>
        {
            var created = await service.CreateAsync(request, cancellationToken);
            return Results.Created($"/api/v1/wms/counts/{created.Summary.Id}", created);
        });
        counts.MapGet("/{id:guid}", (Guid id, IWarehouseCountService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        counts.MapPost("/{id:guid}/lines", (Guid id, AddCountLineRequest request, IWarehouseCountService service, CancellationToken cancellationToken) => service.AddLineAsync(id, request, cancellationToken));
        counts.MapPost("/{id:guid}/lines/{lineId:guid}/count", (Guid id, Guid lineId, RecordCountRequest request, IWarehouseCountService service, CancellationToken cancellationToken)
            => service.RecordCountAsync(id, lineId, request, cancellationToken));
        counts.MapPost("/{id:guid}/submit", (Guid id, IWarehouseCountService service, CancellationToken cancellationToken) => service.SubmitAsync(id, cancellationToken));
        counts.MapPost("/{id:guid}/reopen", (Guid id, IWarehouseCountService service, CancellationToken cancellationToken) => service.ReopenAsync(id, cancellationToken));
        counts.MapPost("/{id:guid}/post", (Guid id, IWarehouseCountService service, CancellationToken cancellationToken) => service.PostAsync(id, cancellationToken))
            .WithSummary("Posts the differences as adjustments; the approver must not have counted any line.");
        counts.MapPost("/{id:guid}/cancel", (Guid id, IWarehouseCountService service, CancellationToken cancellationToken) => service.CancelAsync(id, cancellationToken));
        return api;
    }
}
