using MES.Domain.Engineering;
using MES.Engineering;

namespace MES.API.Endpoints;

internal static class EngineeringEndpoints
{
    public static RouteGroupBuilder MapEngineeringEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/engineering");
        MapBoms(group.MapGroup("/boms").WithTags("Engineering: BOM"));
        MapRoutings(group.MapGroup("/routings").WithTags("Engineering: routing"));
        MapChangeOrders(group.MapGroup("/change-orders").WithTags("Engineering: change orders"));
        MapResources(group.MapGroup("").WithTags("Engineering: equipment and resources"));

        group
            .MapGet(
                "/materials/{materialId:guid}/where-used",
                (
                    Guid materialId,
                    bool? multiLevel,
                    bool? includeHistory,
                    IBomService bomService,
                    CancellationToken cancellationToken)
                => bomService.WhereUsedAsync(
                    materialId,
                    multiLevel ?? true,
                    includeHistory ?? false,
                    cancellationToken))
            .WithTags("Engineering: BOM")
            .WithSummary(
                "Where-used analysis: BOM revisions that use the material as a component or substitute; multi-level follows parent products upwards.");
        group
            .MapGet(
                "/materials",
                (
                    string? search,
                    int? take,
                    IBomService bomService,
                    CancellationToken cancellationToken) => bomService.SearchMaterialsAsync(
                        search,
                        take ?? 50,
                        cancellationToken))
            .WithTags("Engineering: BOM")
            .WithSummary("Component picker: materials that are not obsolete.");
        return api;
    }

    private static void MapBoms(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (
                [AsParameters] PageQuery pageQuery,
                Guid? productId,
                BomUsage? usage,
                IBomService bomService,
                CancellationToken cancellationToken) => bomService.ListAsync(
                    pageQuery.ToRequest(),
                    productId,
                    usage,
                    cancellationToken));
        group.MapGet(
            "/{id:guid}",
            (
                Guid id,
                IBomService bomService,
                CancellationToken cancellationToken) => bomService.GetAsync(id, cancellationToken));
        group
            .MapPost(
                "",
                (
                    BomRequest bomRequest,
                    IBomService bomService,
                    CancellationToken cancellationToken) => bomService.CreateAsync(bomRequest, cancellationToken))
            .WithSummary(
                "Create a BOM header for a product, usage (EBOM, MBOM, …), plant, variant and alternative. Revision A is created as Draft.");
        group.MapPut(
            "/{id:guid}",
            (
                Guid id,
                BomRequest bomRequest,
                IBomService bomService,
                CancellationToken cancellationToken) => bomService.UpdateAsync(id, bomRequest, cancellationToken));
        group.MapPost(
            "/{id:guid}/active",
            (
                Guid id,
                ActiveRequest activeRequest,
                IBomService bomService,
                CancellationToken cancellationToken) => bomService.SetActiveAsync(
                    id,
                    activeRequest.Active,
                    cancellationToken));
        group
            .MapPost(
                "/{id:guid}/derive-mbom",
                (
                    Guid id,
                    DeriveBomRequest deriveBomRequest,
                    IBomService bomService,
                    CancellationToken cancellationToken) => bomService.DeriveManufacturingBomAsync(
                        id,
                        deriveBomRequest,
                        cancellationToken))
            .WithSummary(
                "Create a manufacturing BOM (Draft revision A) from the released revision of an engineering BOM.");
        group
            .MapPost(
                "/{id:guid}/explode",
                (
                    Guid id,
                    ExplosionRequest explosionRequest,
                    IBomService bomService,
                    CancellationToken cancellationToken) => bomService.ExplodeAsync(
                        id,
                        explosionRequest,
                        cancellationToken))
            .WithSummary(
                "Multi-level explosion with quantity, scrap and yield calculation, date effectivity, variant conditions and alternates.");
        group
            .MapGet(
                "/compare",
                (
                    Guid left,
                    Guid right,
                    IBomService bomService,
                    CancellationToken cancellationToken) => bomService.CompareAsync(left, right, cancellationToken))
            .WithSummary("Compare two BOM revisions (of the same or different BOMs, e.g. EBOM vs MBOM).");

        group
            .MapPost(
                "/{id:guid}/revisions",
                (
                    Guid id,
                    EngineeringRevisionRequest engineeringRevisionRequest,
                    IBomService bomService,
                    CancellationToken cancellationToken) => bomService.AddRevisionAsync(
                        id,
                        engineeringRevisionRequest,
                        cancellationToken))
            .WithSummary("New Draft revision; copies the latest revision's items unless copyFromRevisionId is given.");
        group.MapGet(
            "/{id:guid}/revisions/{revisionId:guid}",
            (
                Guid id,
                Guid revisionId,
                IBomService bomService,
                CancellationToken cancellationToken) => bomService.GetRevisionAsync(id, revisionId, cancellationToken));
        group.MapPut(
            "/{id:guid}/revisions/{revisionId:guid}",
            (
                Guid id,
                Guid revisionId,
                EngineeringRevisionRequest engineeringRevisionRequest,
                IBomService bomService,
                CancellationToken cancellationToken) => bomService.EditRevisionAsync(
                    id,
                    revisionId,
                    engineeringRevisionRequest,
                    cancellationToken));
        group
            .MapGet(
                "/{id:guid}/revisions/{revisionId:guid}/validation",
                (
                    Guid id,
                    Guid revisionId,
                    IBomService bomService,
                    CancellationToken cancellationToken) => bomService.ValidateAsync(id, revisionId, cancellationToken))
            .WithSummary("BOM validation and manufacturing-feasibility check.");
        group.MapPost(
            "/{id:guid}/revisions/{revisionId:guid}/submit",
            (
                Guid id,
                Guid revisionId,
                IBomService bomService,
                CancellationToken cancellationToken) => bomService.SubmitRevisionAsync(
                    id,
                    revisionId,
                    cancellationToken));
        group
            .MapPost(
                "/{id:guid}/revisions/{revisionId:guid}/approve",
                (
                    Guid id,
                    Guid revisionId,
                    EngineeringReviewRequest engineeringReviewRequest,
                    IBomService bomService,
                    CancellationToken cancellationToken) => bomService.ApproveRevisionAsync(
                        id,
                        revisionId,
                        engineeringReviewRequest,
                        cancellationToken))
            .WithSummary(
                "Release a revision In review. Requires engineering.approve and a different person than the submitter. Revisions under a change order are released by implementing it.");
        group.MapPost(
            "/{id:guid}/revisions/{revisionId:guid}/reject",
            (
                Guid id,
                Guid revisionId,
                EngineeringReviewRequest engineeringReviewRequest,
                IBomService bomService,
                CancellationToken cancellationToken) => bomService.RejectRevisionAsync(
                    id,
                    revisionId,
                    engineeringReviewRequest,
                    cancellationToken));
        group.MapPost(
            "/{id:guid}/revisions/{revisionId:guid}/obsolete",
            (
                Guid id,
                Guid revisionId,
                IBomService bomService,
                CancellationToken cancellationToken) => bomService.ObsoleteRevisionAsync(
                    id,
                    revisionId,
                    cancellationToken));

        group.MapPost(
            "/{id:guid}/revisions/{revisionId:guid}/items",
            (
                Guid id,
                Guid revisionId,
                BomItemRequest bomItemRequest,
                IBomService bomService,
                CancellationToken cancellationToken) => bomService.AddItemAsync(
                    id,
                    revisionId,
                    bomItemRequest,
                    cancellationToken));
        group.MapPut(
            "/{id:guid}/revisions/{revisionId:guid}/items/{itemId:guid}",
            (
                Guid id,
                Guid revisionId,
                Guid itemId,
                BomItemRequest bomItemRequest,
                IBomService bomService,
                CancellationToken cancellationToken) => bomService.UpdateItemAsync(
                    id,
                    revisionId,
                    itemId,
                    bomItemRequest,
                    cancellationToken));
        group.MapDelete(
            "/{id:guid}/revisions/{revisionId:guid}/items/{itemId:guid}",
            (
                Guid id,
                Guid revisionId,
                Guid itemId,
                IBomService bomService,
                CancellationToken cancellationToken) => bomService.RemoveItemAsync(
                    id,
                    revisionId,
                    itemId,
                    cancellationToken));
        group
            .MapPost(
                "/{id:guid}/revisions/{revisionId:guid}/items/reorder",
                (
                    Guid id,
                    Guid revisionId,
                    ReorderRequest reorderRequest,
                    IBomService bomService,
                    CancellationToken cancellationToken) => bomService.ReorderItemsAsync(
                        id,
                        revisionId,
                        reorderRequest,
                        cancellationToken))
            .WithSummary("Renumber the items (10, 20, 30 …) in the given order.");
        group.MapPost(
            "/{id:guid}/revisions/{revisionId:guid}/items/{itemId:guid}/substitutes",
            (
                Guid id,
                Guid revisionId,
                Guid itemId,
                SubstituteRequest substituteRequest,
                IBomService bomService,
                CancellationToken cancellationToken) => bomService.AddSubstituteAsync(
                    id,
                    revisionId,
                    itemId,
                    substituteRequest,
                    cancellationToken));
        group.MapDelete(
            "/{id:guid}/revisions/{revisionId:guid}/items/{itemId:guid}/substitutes/{substituteId:guid}",
            (
                Guid id,
                Guid revisionId,
                Guid itemId,
                Guid substituteId,
                IBomService bomService,
                CancellationToken cancellationToken) => bomService.RemoveSubstituteAsync(
                    id,
                    revisionId,
                    itemId,
                    substituteId,
                    cancellationToken));
    }

    private static void MapRoutings(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (
                [AsParameters] PageQuery pageQuery,
                Guid? productId,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.ListAsync(
                    pageQuery.ToRequest(),
                    productId,
                    cancellationToken));
        group.MapGet(
            "/{id:guid}",
            (
                Guid id,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.GetAsync(id, cancellationToken));
        group.MapPost(
            "",
            (
                RoutingRequest routingRequest,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.CreateAsync(routingRequest, cancellationToken));
        group.MapPut(
            "/{id:guid}",
            (
                Guid id,
                RoutingRequest routingRequest,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.UpdateAsync(
                    id,
                    routingRequest,
                    cancellationToken));
        group.MapPost(
            "/{id:guid}/active",
            (
                Guid id,
                ActiveRequest activeRequest,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.SetActiveAsync(
                    id,
                    activeRequest.Active,
                    cancellationToken));
        group
            .MapPost(
                "/select",
                (
                    RoutingSelectionRequest routingSelectionRequest,
                    IRoutingService routingService,
                    CancellationToken cancellationToken) => routingService.SelectAsync(
                        routingSelectionRequest,
                        cancellationToken))
            .WithSummary(
                "Conditional routing selection for a product, plant, line, work center, variant, quantity and date.");

        group.MapPost(
            "/{id:guid}/revisions",
            (
                Guid id,
                EngineeringRevisionRequest engineeringRevisionRequest,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.AddRevisionAsync(
                    id,
                    engineeringRevisionRequest,
                    cancellationToken));
        group
            .MapGet(
                "/{id:guid}/revisions/{revisionId:guid}",
                (
                    Guid id,
                    Guid revisionId,
                    IRoutingService routingService,
                    CancellationToken cancellationToken) => routingService.GetRevisionAsync(
                        id,
                        revisionId,
                        cancellationToken))
            .WithSummary("Operations, precedence links, validation, and the BOM components mapped to each operation.");
        group.MapPut(
            "/{id:guid}/revisions/{revisionId:guid}",
            (
                Guid id,
                Guid revisionId,
                EngineeringRevisionRequest engineeringRevisionRequest,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.EditRevisionAsync(
                    id,
                    revisionId,
                    engineeringRevisionRequest,
                    cancellationToken));
        group.MapPost(
            "/{id:guid}/revisions/{revisionId:guid}/submit",
            (
                Guid id,
                Guid revisionId,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.SubmitRevisionAsync(
                    id,
                    revisionId,
                    cancellationToken));
        group.MapPost(
            "/{id:guid}/revisions/{revisionId:guid}/approve",
            (
                Guid id,
                Guid revisionId,
                EngineeringReviewRequest engineeringReviewRequest,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.ApproveRevisionAsync(
                    id,
                    revisionId,
                    engineeringReviewRequest,
                    cancellationToken));
        group.MapPost(
            "/{id:guid}/revisions/{revisionId:guid}/reject",
            (
                Guid id,
                Guid revisionId,
                EngineeringReviewRequest engineeringReviewRequest,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.RejectRevisionAsync(
                    id,
                    revisionId,
                    engineeringReviewRequest,
                    cancellationToken));
        group.MapPost(
            "/{id:guid}/revisions/{revisionId:guid}/obsolete",
            (
                Guid id,
                Guid revisionId,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.ObsoleteRevisionAsync(
                    id,
                    revisionId,
                    cancellationToken));
        group
            .MapGet(
                "/{id:guid}/revisions/{revisionId:guid}/schedule",
                (
                    Guid id,
                    Guid revisionId,
                    decimal? quantity,
                    IRoutingService routingService,
                    CancellationToken cancellationToken) => routingService.ScheduleAsync(
                        id,
                        revisionId,
                        quantity ?? 1,
                        cancellationToken))
            .WithSummary("Lead time, critical path and bottleneck for a quantity (parallel branches overlap).");

        const string operationsUrl = "/{id:guid}/revisions/{revisionId:guid}/operations";
        group
            .MapPost(
                operationsUrl,
                (
                    Guid id,
                    Guid revisionId,
                    RoutingOperationRequest routingOperationRequest,
                    IRoutingService routingService,
                    CancellationToken cancellationToken) => routingService.AddOperationAsync(
                        id,
                        revisionId,
                        routingOperationRequest,
                        cancellationToken))
            .WithSummary(
                "Add an operation; values not given are taken from the operation master (operationDefinitionId).");
        group.MapPut(
            operationsUrl + "/{operationId:guid}",
            (
                Guid id,
                Guid revisionId,
                Guid operationId,
                RoutingOperationRequest routingOperationRequest,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.UpdateOperationAsync(
                    id,
                    revisionId,
                    operationId,
                    routingOperationRequest,
                    cancellationToken));
        group.MapDelete(
            operationsUrl + "/{operationId:guid}",
            (
                Guid id,
                Guid revisionId,
                Guid operationId,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.RemoveOperationAsync(
                    id,
                    revisionId,
                    operationId,
                    cancellationToken));
        group.MapPost(
            operationsUrl + "/{operationId:guid}/tools",
            (
                Guid id,
                Guid revisionId,
                Guid operationId,
                ToolRequirementRequest toolRequirementRequest,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.AddToolAsync(
                    id,
                    revisionId,
                    operationId,
                    toolRequirementRequest,
                    cancellationToken));
        group.MapDelete(
            operationsUrl + "/{operationId:guid}/tools/{requirementId:guid}",
            (
                Guid id,
                Guid revisionId,
                Guid operationId,
                Guid requirementId,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.RemoveToolAsync(
                    id,
                    revisionId,
                    operationId,
                    requirementId,
                    cancellationToken));
        group.MapPost(
            operationsUrl + "/{operationId:guid}/checkpoints",
            (
                Guid id,
                Guid revisionId,
                Guid operationId,
                CheckpointRequest checkpointRequest,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.AddCheckpointAsync(
                    id,
                    revisionId,
                    operationId,
                    checkpointRequest,
                    cancellationToken));
        group.MapDelete(
            operationsUrl + "/{operationId:guid}/checkpoints/{checkpointId:guid}",
            (
                Guid id,
                Guid revisionId,
                Guid operationId,
                Guid checkpointId,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.RemoveCheckpointAsync(
                    id,
                    revisionId,
                    operationId,
                    checkpointId,
                    cancellationToken));
        group
            .MapPost(
                "/{id:guid}/revisions/{revisionId:guid}/links",
                (
                    Guid id,
                    Guid revisionId,
                    LinkRequest linkRequest,
                    IRoutingService routingService,
                    CancellationToken cancellationToken) => routingService.AddLinkAsync(
                        id,
                        revisionId,
                        linkRequest,
                        cancellationToken))
            .WithSummary(
                "Precedence link for parallel operations. Without links, operations run in operation-number order.");
        group.MapDelete(
            "/{id:guid}/revisions/{revisionId:guid}/links/{linkId:guid}",
            (
                Guid id,
                Guid revisionId,
                Guid linkId,
                IRoutingService routingService,
                CancellationToken cancellationToken) => routingService.RemoveLinkAsync(
                    id,
                    revisionId,
                    linkId,
                    cancellationToken));
    }

    private static void MapChangeOrders(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (
                [AsParameters] PageQuery pageQuery,
                ChangeOrderStatus? status,
                IChangeOrderService changeOrderService,
                CancellationToken cancellationToken) => changeOrderService.ListAsync(
                    pageQuery.ToRequest(),
                    status,
                    cancellationToken));
        group
            .MapGet(
                "/notices",
                (
                    [AsParameters] PageQuery pageQuery,
                    IChangeOrderService changeOrderService,
                    CancellationToken cancellationToken) => changeOrderService.ListNoticesAsync(
                        pageQuery.ToRequest(),
                        cancellationToken))
            .WithSummary("Engineering change notices: implemented change orders.");
        group
            .MapGet(
                "/available-revisions",
                (
                    string? search,
                    IChangeOrderService changeOrderService,
                    CancellationToken cancellationToken) => changeOrderService.AvailableRevisionsAsync(
                        search,
                        cancellationToken))
            .WithSummary("Draft BOM and routing revisions not yet controlled by a change order.");
        group.MapGet(
            "/{id:guid}",
            (
                Guid id,
                IChangeOrderService changeOrderService,
                CancellationToken cancellationToken) => changeOrderService.GetAsync(id, cancellationToken));
        group
            .MapPost(
                "",
                (
                    ChangeOrderRequest changeOrderRequest,
                    IChangeOrderService changeOrderService,
                    CancellationToken cancellationToken) => changeOrderService.CreateAsync(
                        changeOrderRequest,
                        cancellationToken))
            .WithSummary(
                "Create a Draft change order (number ECO-yyyy-nnnn) with default Engineering and Quality approval steps.");
        group.MapPut(
            "/{id:guid}",
            (
                Guid id,
                ChangeOrderRequest changeOrderRequest,
                IChangeOrderService changeOrderService,
                CancellationToken cancellationToken) => changeOrderService.UpdateAsync(
                    id,
                    changeOrderRequest,
                    cancellationToken));
        group.MapPost(
            "/{id:guid}/items",
            (
                Guid id,
                ChangeOrderItemRequest changeOrderItemRequest,
                IChangeOrderService changeOrderService,
                CancellationToken cancellationToken) => changeOrderService.AddItemAsync(
                    id,
                    changeOrderItemRequest,
                    cancellationToken));
        group.MapDelete(
            "/{id:guid}/items/{itemId:guid}",
            (
                Guid id,
                Guid itemId,
                IChangeOrderService changeOrderService,
                CancellationToken cancellationToken) => changeOrderService.RemoveItemAsync(
                    id,
                    itemId,
                    cancellationToken));
        group.MapPost(
            "/{id:guid}/approval-steps",
            (
                Guid id,
                ApprovalStepRequest approvalStepRequest,
                IChangeOrderService changeOrderService,
                CancellationToken cancellationToken) => changeOrderService.AddApprovalStepAsync(
                    id,
                    approvalStepRequest,
                    cancellationToken));
        group.MapDelete(
            "/{id:guid}/approval-steps/{stepId:guid}",
            (
                Guid id,
                Guid stepId,
                IChangeOrderService changeOrderService,
                CancellationToken cancellationToken) => changeOrderService.RemoveApprovalStepAsync(
                    id,
                    stepId,
                    cancellationToken));
        group.MapPost(
            "/{id:guid}/submit",
            (
                Guid id,
                IChangeOrderService changeOrderService,
                CancellationToken cancellationToken) => changeOrderService.SubmitAsync(id, cancellationToken));
        group
            .MapPost(
                "/{id:guid}/approve",
                (
                    Guid id,
                    DecisionRequest decisionRequest,
                    IChangeOrderService changeOrderService,
                    CancellationToken cancellationToken) => changeOrderService.ApproveAsync(
                        id,
                        decisionRequest,
                        cancellationToken))
            .WithSummary(
                "Approve the current step. Requester, submitter and anyone who approved an earlier step are excluded.");
        group.MapPost(
            "/{id:guid}/reject",
            (
                Guid id,
                DecisionRequest decisionRequest,
                IChangeOrderService changeOrderService,
                CancellationToken cancellationToken) => changeOrderService.RejectAsync(
                    id,
                    decisionRequest,
                    cancellationToken));
        group
            .MapPost(
                "/{id:guid}/return",
                (
                    Guid id,
                    DecisionRequest decisionRequest,
                    IChangeOrderService changeOrderService,
                    CancellationToken cancellationToken) => changeOrderService.ReturnForReworkAsync(
                        id,
                        decisionRequest,
                        cancellationToken))
            .WithSummary("Return the change order to Draft for rework.");
        group
            .MapPost(
                "/{id:guid}/implement",
                (
                    Guid id,
                    ImplementRequest implementRequest,
                    IChangeOrderService changeOrderService,
                    CancellationToken cancellationToken) => changeOrderService.ImplementAsync(
                        id,
                        implementRequest,
                        cancellationToken))
            .WithSummary(
                "Release every revision of an approved change order and issue the change notice (ECN-yyyy-nnnn).");
        group.MapPost(
            "/{id:guid}/cancel",
            (
                Guid id,
                DecisionRequest decisionRequest,
                IChangeOrderService changeOrderService,
                CancellationToken cancellationToken) => changeOrderService.CancelAsync(
                    id,
                    decisionRequest,
                    cancellationToken));
    }

    private static void MapResources(RouteGroupBuilder group)
    {
        group.MapGet(
            "/equipment",
            (
                [AsParameters] PageQuery pageQuery,
                Guid? plantId,
                IResourceService resourceService,
                CancellationToken cancellationToken) => resourceService.ListEquipmentAsync(
                    pageQuery.ToRequest(),
                    plantId,
                    cancellationToken));
        group.MapGet(
            "/equipment/{id:guid}",
            (
                Guid id,
                IResourceService resourceService,
                CancellationToken cancellationToken) => resourceService.GetEquipmentAsync(id, cancellationToken));
        group.MapPost(
            "/equipment",
            (
                EquipmentRequest equipmentRequest,
                IResourceService resourceService,
                CancellationToken cancellationToken) => resourceService.SaveEquipmentAsync(
                    null,
                    equipmentRequest,
                    cancellationToken));
        group.MapPut(
            "/equipment/{id:guid}",
            (
                Guid id,
                EquipmentRequest equipmentRequest,
                IResourceService resourceService,
                CancellationToken cancellationToken) => resourceService.SaveEquipmentAsync(
                    id,
                    equipmentRequest,
                    cancellationToken));
        group.MapPost(
            "/equipment/{id:guid}/status",
            (
                Guid id,
                StatusRequest<EquipmentStatus> request,
                IResourceService resourceService,
                CancellationToken cancellationToken) => resourceService.SetEquipmentStatusAsync(
                    id,
                    request.Status,
                    cancellationToken));
        group.MapGet(
            "/resources",
            (
                [AsParameters] PageQuery pageQuery,
                Guid? plantId,
                IResourceService resourceService,
                CancellationToken cancellationToken) => resourceService.ListResourcesAsync(
                    pageQuery.ToRequest(),
                    plantId,
                    cancellationToken));
        group.MapPost(
            "/resources",
            (
                ResourceRequest resourceRequest,
                IResourceService resourceService,
                CancellationToken cancellationToken) => resourceService.SaveResourceAsync(
                    null,
                    resourceRequest,
                    cancellationToken));
        group.MapPut(
            "/resources/{id:guid}",
            (
                Guid id,
                ResourceRequest resourceRequest,
                IResourceService resourceService,
                CancellationToken cancellationToken) => resourceService.SaveResourceAsync(
                    id,
                    resourceRequest,
                    cancellationToken));
        group.MapPost(
            "/resources/{id:guid}/active",
            (
                Guid id,
                ActiveRequest activeRequest,
                IResourceService resourceService,
                CancellationToken cancellationToken) => resourceService.SetResourceActiveAsync(
                    id,
                    activeRequest.Active,
                    cancellationToken));
        group
            .MapGet(
                "/lookups/{kind}",
                (
                    string kind,
                    Guid? parentId,
                    IResourceService resourceService,
                    CancellationToken cancellationToken) => resourceService.LookupAsync(
                        kind,
                        parentId,
                        cancellationToken))
            .WithSummary(
                "Lookups for forms: plants, lines, workcenters, machines, resources, equipment, tools, operations, products, variants, units.");
    }
}
