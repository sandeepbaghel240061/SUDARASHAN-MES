using MES.Domain.Engineering;
using MES.Engineering;

namespace MES.API.Endpoints;

internal static class EngineeringEndpoints
{
    public static RouteGroupBuilder MapEngineeringEndpoints(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/engineering");
        MapBoms(g.MapGroup("/boms").WithTags("Engineering: BOM"));
        MapRoutings(g.MapGroup("/routings").WithTags("Engineering: routing"));
        MapChangeOrders(g.MapGroup("/change-orders").WithTags("Engineering: change orders"));
        MapResources(g.MapGroup("").WithTags("Engineering: equipment and resources"));

        g.MapGet("/materials/{materialId:guid}/where-used", (Guid materialId, bool? multiLevel, bool? includeHistory, IBomService s, CancellationToken ct)
                => s.WhereUsedAsync(materialId, multiLevel ?? true, includeHistory ?? false, ct))
            .WithTags("Engineering: BOM")
            .WithSummary("Where-used analysis: BOM revisions that use the material as a component or substitute; multi-level follows parent products upwards.");
        g.MapGet("/materials", (string? search, int? take, IBomService s, CancellationToken ct) => s.SearchMaterialsAsync(search, take ?? 50, ct))
            .WithTags("Engineering: BOM").WithSummary("Component picker: materials that are not obsolete.");
        return api;
    }

    private static void MapBoms(RouteGroupBuilder g)
    {
        g.MapGet("", ([AsParameters] PageQuery p, Guid? productId, BomUsage? usage, IBomService s, CancellationToken ct) => s.ListAsync(p.ToRequest(), productId, usage, ct));
        g.MapGet("/{id:guid}", (Guid id, IBomService s, CancellationToken ct) => s.GetAsync(id, ct));
        g.MapPost("", (BomRequest r, IBomService s, CancellationToken ct) => s.CreateAsync(r, ct))
            .WithSummary("Create a BOM header for a product, usage (EBOM, MBOM, …), plant, variant and alternative. Revision A is created as Draft.");
        g.MapPut("/{id:guid}", (Guid id, BomRequest r, IBomService s, CancellationToken ct) => s.UpdateAsync(id, r, ct));
        g.MapPost("/{id:guid}/active", (Guid id, ActiveRequest r, IBomService s, CancellationToken ct) => s.SetActiveAsync(id, r.Active, ct));
        g.MapPost("/{id:guid}/derive-mbom", (Guid id, DeriveBomRequest r, IBomService s, CancellationToken ct) => s.DeriveManufacturingBomAsync(id, r, ct))
            .WithSummary("Create a manufacturing BOM (Draft revision A) from the released revision of an engineering BOM.");
        g.MapPost("/{id:guid}/explode", (Guid id, ExplosionRequest r, IBomService s, CancellationToken ct) => s.ExplodeAsync(id, r, ct))
            .WithSummary("Multi-level explosion with quantity, scrap and yield calculation, date effectivity, variant conditions and alternates.");
        g.MapGet("/compare", (Guid left, Guid right, IBomService s, CancellationToken ct) => s.CompareAsync(left, right, ct))
            .WithSummary("Compare two BOM revisions (of the same or different BOMs, e.g. EBOM vs MBOM).");

        g.MapPost("/{id:guid}/revisions", (Guid id, EngineeringRevisionRequest r, IBomService s, CancellationToken ct) => s.AddRevisionAsync(id, r, ct))
            .WithSummary("New Draft revision; copies the latest revision's items unless copyFromRevisionId is given.");
        g.MapGet("/{id:guid}/revisions/{revisionId:guid}", (Guid id, Guid revisionId, IBomService s, CancellationToken ct) => s.GetRevisionAsync(id, revisionId, ct));
        g.MapPut("/{id:guid}/revisions/{revisionId:guid}", (Guid id, Guid revisionId, EngineeringRevisionRequest r, IBomService s, CancellationToken ct) => s.EditRevisionAsync(id, revisionId, r, ct));
        g.MapGet("/{id:guid}/revisions/{revisionId:guid}/validation", (Guid id, Guid revisionId, IBomService s, CancellationToken ct) => s.ValidateAsync(id, revisionId, ct))
            .WithSummary("BOM validation and manufacturing-feasibility check.");
        g.MapPost("/{id:guid}/revisions/{revisionId:guid}/submit", (Guid id, Guid revisionId, IBomService s, CancellationToken ct) => s.SubmitRevisionAsync(id, revisionId, ct));
        g.MapPost("/{id:guid}/revisions/{revisionId:guid}/approve", (Guid id, Guid revisionId, EngineeringReviewRequest r, IBomService s, CancellationToken ct) => s.ApproveRevisionAsync(id, revisionId, r, ct))
            .WithSummary("Release a revision In review. Requires engineering.approve and a different person than the submitter. Revisions under a change order are released by implementing it.");
        g.MapPost("/{id:guid}/revisions/{revisionId:guid}/reject", (Guid id, Guid revisionId, EngineeringReviewRequest r, IBomService s, CancellationToken ct) => s.RejectRevisionAsync(id, revisionId, r, ct));
        g.MapPost("/{id:guid}/revisions/{revisionId:guid}/obsolete", (Guid id, Guid revisionId, IBomService s, CancellationToken ct) => s.ObsoleteRevisionAsync(id, revisionId, ct));

        g.MapPost("/{id:guid}/revisions/{revisionId:guid}/items", (Guid id, Guid revisionId, BomItemRequest r, IBomService s, CancellationToken ct) => s.AddItemAsync(id, revisionId, r, ct));
        g.MapPut("/{id:guid}/revisions/{revisionId:guid}/items/{itemId:guid}", (Guid id, Guid revisionId, Guid itemId, BomItemRequest r, IBomService s, CancellationToken ct) => s.UpdateItemAsync(id, revisionId, itemId, r, ct));
        g.MapDelete("/{id:guid}/revisions/{revisionId:guid}/items/{itemId:guid}", (Guid id, Guid revisionId, Guid itemId, IBomService s, CancellationToken ct) => s.RemoveItemAsync(id, revisionId, itemId, ct));
        g.MapPost("/{id:guid}/revisions/{revisionId:guid}/items/reorder", (Guid id, Guid revisionId, ReorderRequest r, IBomService s, CancellationToken ct) => s.ReorderItemsAsync(id, revisionId, r, ct))
            .WithSummary("Renumber the items (10, 20, 30 …) in the given order.");
        g.MapPost("/{id:guid}/revisions/{revisionId:guid}/items/{itemId:guid}/substitutes", (Guid id, Guid revisionId, Guid itemId, SubstituteRequest r, IBomService s, CancellationToken ct) => s.AddSubstituteAsync(id, revisionId, itemId, r, ct));
        g.MapDelete("/{id:guid}/revisions/{revisionId:guid}/items/{itemId:guid}/substitutes/{substituteId:guid}", (Guid id, Guid revisionId, Guid itemId, Guid substituteId, IBomService s, CancellationToken ct) => s.RemoveSubstituteAsync(id, revisionId, itemId, substituteId, ct));
    }

    private static void MapRoutings(RouteGroupBuilder g)
    {
        g.MapGet("", ([AsParameters] PageQuery p, Guid? productId, IRoutingService s, CancellationToken ct) => s.ListAsync(p.ToRequest(), productId, ct));
        g.MapGet("/{id:guid}", (Guid id, IRoutingService s, CancellationToken ct) => s.GetAsync(id, ct));
        g.MapPost("", (RoutingRequest r, IRoutingService s, CancellationToken ct) => s.CreateAsync(r, ct));
        g.MapPut("/{id:guid}", (Guid id, RoutingRequest r, IRoutingService s, CancellationToken ct) => s.UpdateAsync(id, r, ct));
        g.MapPost("/{id:guid}/active", (Guid id, ActiveRequest r, IRoutingService s, CancellationToken ct) => s.SetActiveAsync(id, r.Active, ct));
        g.MapPost("/select", (RoutingSelectionRequest r, IRoutingService s, CancellationToken ct) => s.SelectAsync(r, ct))
            .WithSummary("Conditional routing selection for a product, plant, line, work center, variant, quantity and date.");

        g.MapPost("/{id:guid}/revisions", (Guid id, EngineeringRevisionRequest r, IRoutingService s, CancellationToken ct) => s.AddRevisionAsync(id, r, ct));
        g.MapGet("/{id:guid}/revisions/{revisionId:guid}", (Guid id, Guid revisionId, IRoutingService s, CancellationToken ct) => s.GetRevisionAsync(id, revisionId, ct))
            .WithSummary("Operations, precedence links, validation, and the BOM components mapped to each operation.");
        g.MapPut("/{id:guid}/revisions/{revisionId:guid}", (Guid id, Guid revisionId, EngineeringRevisionRequest r, IRoutingService s, CancellationToken ct) => s.EditRevisionAsync(id, revisionId, r, ct));
        g.MapPost("/{id:guid}/revisions/{revisionId:guid}/submit", (Guid id, Guid revisionId, IRoutingService s, CancellationToken ct) => s.SubmitRevisionAsync(id, revisionId, ct));
        g.MapPost("/{id:guid}/revisions/{revisionId:guid}/approve", (Guid id, Guid revisionId, EngineeringReviewRequest r, IRoutingService s, CancellationToken ct) => s.ApproveRevisionAsync(id, revisionId, r, ct));
        g.MapPost("/{id:guid}/revisions/{revisionId:guid}/reject", (Guid id, Guid revisionId, EngineeringReviewRequest r, IRoutingService s, CancellationToken ct) => s.RejectRevisionAsync(id, revisionId, r, ct));
        g.MapPost("/{id:guid}/revisions/{revisionId:guid}/obsolete", (Guid id, Guid revisionId, IRoutingService s, CancellationToken ct) => s.ObsoleteRevisionAsync(id, revisionId, ct));
        g.MapGet("/{id:guid}/revisions/{revisionId:guid}/schedule", (Guid id, Guid revisionId, decimal? quantity, IRoutingService s, CancellationToken ct) => s.ScheduleAsync(id, revisionId, quantity ?? 1, ct))
            .WithSummary("Lead time, critical path and bottleneck for a quantity (parallel branches overlap).");

        const string ops = "/{id:guid}/revisions/{revisionId:guid}/operations";
        g.MapPost(ops, (Guid id, Guid revisionId, RoutingOperationRequest r, IRoutingService s, CancellationToken ct) => s.AddOperationAsync(id, revisionId, r, ct))
            .WithSummary("Add an operation; values not given are taken from the operation master (operationDefinitionId).");
        g.MapPut(ops + "/{operationId:guid}", (Guid id, Guid revisionId, Guid operationId, RoutingOperationRequest r, IRoutingService s, CancellationToken ct) => s.UpdateOperationAsync(id, revisionId, operationId, r, ct));
        g.MapDelete(ops + "/{operationId:guid}", (Guid id, Guid revisionId, Guid operationId, IRoutingService s, CancellationToken ct) => s.RemoveOperationAsync(id, revisionId, operationId, ct));
        g.MapPost(ops + "/{operationId:guid}/tools", (Guid id, Guid revisionId, Guid operationId, ToolRequirementRequest r, IRoutingService s, CancellationToken ct) => s.AddToolAsync(id, revisionId, operationId, r, ct));
        g.MapDelete(ops + "/{operationId:guid}/tools/{requirementId:guid}", (Guid id, Guid revisionId, Guid operationId, Guid requirementId, IRoutingService s, CancellationToken ct) => s.RemoveToolAsync(id, revisionId, operationId, requirementId, ct));
        g.MapPost(ops + "/{operationId:guid}/checkpoints", (Guid id, Guid revisionId, Guid operationId, CheckpointRequest r, IRoutingService s, CancellationToken ct) => s.AddCheckpointAsync(id, revisionId, operationId, r, ct));
        g.MapDelete(ops + "/{operationId:guid}/checkpoints/{checkpointId:guid}", (Guid id, Guid revisionId, Guid operationId, Guid checkpointId, IRoutingService s, CancellationToken ct) => s.RemoveCheckpointAsync(id, revisionId, operationId, checkpointId, ct));
        g.MapPost("/{id:guid}/revisions/{revisionId:guid}/links", (Guid id, Guid revisionId, LinkRequest r, IRoutingService s, CancellationToken ct) => s.AddLinkAsync(id, revisionId, r, ct))
            .WithSummary("Precedence link for parallel operations. Without links, operations run in operation-number order.");
        g.MapDelete("/{id:guid}/revisions/{revisionId:guid}/links/{linkId:guid}", (Guid id, Guid revisionId, Guid linkId, IRoutingService s, CancellationToken ct) => s.RemoveLinkAsync(id, revisionId, linkId, ct));
    }

    private static void MapChangeOrders(RouteGroupBuilder g)
    {
        g.MapGet("", ([AsParameters] PageQuery p, ChangeOrderStatus? status, IChangeOrderService s, CancellationToken ct) => s.ListAsync(p.ToRequest(), status, ct));
        g.MapGet("/notices", ([AsParameters] PageQuery p, IChangeOrderService s, CancellationToken ct) => s.ListNoticesAsync(p.ToRequest(), ct))
            .WithSummary("Engineering change notices: implemented change orders.");
        g.MapGet("/available-revisions", (string? search, IChangeOrderService s, CancellationToken ct) => s.AvailableRevisionsAsync(search, ct))
            .WithSummary("Draft BOM and routing revisions not yet controlled by a change order.");
        g.MapGet("/{id:guid}", (Guid id, IChangeOrderService s, CancellationToken ct) => s.GetAsync(id, ct));
        g.MapPost("", (ChangeOrderRequest r, IChangeOrderService s, CancellationToken ct) => s.CreateAsync(r, ct))
            .WithSummary("Create a Draft change order (number ECO-yyyy-nnnn) with default Engineering and Quality approval steps.");
        g.MapPut("/{id:guid}", (Guid id, ChangeOrderRequest r, IChangeOrderService s, CancellationToken ct) => s.UpdateAsync(id, r, ct));
        g.MapPost("/{id:guid}/items", (Guid id, ChangeOrderItemRequest r, IChangeOrderService s, CancellationToken ct) => s.AddItemAsync(id, r, ct));
        g.MapDelete("/{id:guid}/items/{itemId:guid}", (Guid id, Guid itemId, IChangeOrderService s, CancellationToken ct) => s.RemoveItemAsync(id, itemId, ct));
        g.MapPost("/{id:guid}/approval-steps", (Guid id, ApprovalStepRequest r, IChangeOrderService s, CancellationToken ct) => s.AddApprovalStepAsync(id, r, ct));
        g.MapDelete("/{id:guid}/approval-steps/{stepId:guid}", (Guid id, Guid stepId, IChangeOrderService s, CancellationToken ct) => s.RemoveApprovalStepAsync(id, stepId, ct));
        g.MapPost("/{id:guid}/submit", (Guid id, IChangeOrderService s, CancellationToken ct) => s.SubmitAsync(id, ct));
        g.MapPost("/{id:guid}/approve", (Guid id, DecisionRequest r, IChangeOrderService s, CancellationToken ct) => s.ApproveAsync(id, r, ct))
            .WithSummary("Approve the current step. Requester, submitter and anyone who approved an earlier step are excluded.");
        g.MapPost("/{id:guid}/reject", (Guid id, DecisionRequest r, IChangeOrderService s, CancellationToken ct) => s.RejectAsync(id, r, ct));
        g.MapPost("/{id:guid}/return", (Guid id, DecisionRequest r, IChangeOrderService s, CancellationToken ct) => s.ReturnForReworkAsync(id, r, ct))
            .WithSummary("Return the change order to Draft for rework.");
        g.MapPost("/{id:guid}/implement", (Guid id, ImplementRequest r, IChangeOrderService s, CancellationToken ct) => s.ImplementAsync(id, r, ct))
            .WithSummary("Release every revision of an approved change order and issue the change notice (ECN-yyyy-nnnn).");
        g.MapPost("/{id:guid}/cancel", (Guid id, DecisionRequest r, IChangeOrderService s, CancellationToken ct) => s.CancelAsync(id, r, ct));
    }

    private static void MapResources(RouteGroupBuilder g)
    {
        g.MapGet("/equipment", ([AsParameters] PageQuery p, Guid? plantId, IResourceService s, CancellationToken ct) => s.ListEquipmentAsync(p.ToRequest(), plantId, ct));
        g.MapGet("/equipment/{id:guid}", (Guid id, IResourceService s, CancellationToken ct) => s.GetEquipmentAsync(id, ct));
        g.MapPost("/equipment", (EquipmentRequest r, IResourceService s, CancellationToken ct) => s.SaveEquipmentAsync(null, r, ct));
        g.MapPut("/equipment/{id:guid}", (Guid id, EquipmentRequest r, IResourceService s, CancellationToken ct) => s.SaveEquipmentAsync(id, r, ct));
        g.MapPost("/equipment/{id:guid}/status", (Guid id, StatusRequest<EquipmentStatus> r, IResourceService s, CancellationToken ct) => s.SetEquipmentStatusAsync(id, r.Status, ct));
        g.MapGet("/resources", ([AsParameters] PageQuery p, Guid? plantId, IResourceService s, CancellationToken ct) => s.ListResourcesAsync(p.ToRequest(), plantId, ct));
        g.MapPost("/resources", (ResourceRequest r, IResourceService s, CancellationToken ct) => s.SaveResourceAsync(null, r, ct));
        g.MapPut("/resources/{id:guid}", (Guid id, ResourceRequest r, IResourceService s, CancellationToken ct) => s.SaveResourceAsync(id, r, ct));
        g.MapPost("/resources/{id:guid}/active", (Guid id, ActiveRequest r, IResourceService s, CancellationToken ct) => s.SetResourceActiveAsync(id, r.Active, ct));
        g.MapGet("/lookups/{kind}", (string kind, Guid? parentId, IResourceService s, CancellationToken ct) => s.LookupAsync(kind, parentId, ct))
            .WithSummary("Lookups for forms: plants, lines, workcenters, machines, resources, equipment, tools, operations, products, variants, units.");
    }
}
