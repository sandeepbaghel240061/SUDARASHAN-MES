using MES.Domain.Inventory;
using MES.Traceability;
using MES.Warehouse;

namespace MES.API.Endpoints;

public sealed record SerialNumberStatusBody(bool Blocked, string? Reason);

internal static class InventoryEndpoints
{
    public static RouteGroupBuilder MapInventoryEndpoints(this RouteGroupBuilder api)
    {
        var inventory = api.MapGroup("/inventory");
        MapStock(inventory.MapGroup("").WithTags("Inventory: stock"));
        MapLots(inventory.MapGroup("").WithTags("Inventory: lots and serial numbers"));
        MapOrderMaterial(api.MapGroup("/production/orders/{orderId:guid}/material").WithTags("Inventory: order material"));
        MapTraceability(api.MapGroup("/traceability").WithTags("Traceability"));
        return api;
    }

    private static void MapStock(RouteGroupBuilder group)
    {
        group.MapGet(
            "/materials",
            (string? search, IInventoryService inventoryService, CancellationToken cancellationToken)
                => inventoryService.MaterialOptionsAsync(search, cancellationToken));
        group.MapGet(
            "/locations",
            (Guid? plantId, IInventoryService inventoryService, CancellationToken cancellationToken)
                => inventoryService.LocationsAsync(plantId, cancellationToken));
        group
            .MapGet(
                "/stock",
                (
                    [AsParameters] PageQuery pageQuery,
                    Guid? plantId,
                    Guid? warehouseId,
                    Guid? storageLocationId,
                    Guid? materialId,
                    Guid? lotId,
                    bool? usableOnly,
                    IInventoryService inventoryService,
                    CancellationToken cancellationToken)
                => inventoryService.StockAsync(
                    pageQuery.ToRequest(),
                    new StockFilter(plantId, warehouseId, storageLocationId, materialId, lotId, usableOnly ?? false),
                    cancellationToken))
            .WithSummary("Stock on hand per material, lot and location (base unit). Search matches material and lot.");
        group
            .MapPost(
                "/receipts",
                (GoodsReceiptRequest request, IInventoryService inventoryService, CancellationToken cancellationToken)
                    => inventoryService.ReceiveGoodsAsync(request, cancellationToken))
            .WithSummary(
                "Goods receipt into a location. Creates the lot (generated number when empty) and serial numbers; lots start in Quarantine unless releaseOnReceipt.");
        group
            .MapPost(
                "/transfers",
                (TransferRequest request, IInventoryService inventoryService, CancellationToken cancellationToken)
                    => inventoryService.TransferAsync(request, cancellationToken))
            .WithSummary("Move stock between locations of the same plant (for example to line-side).");
        group
            .MapPost(
                "/counts",
                (StockCountRequest request, IInventoryService inventoryService, CancellationToken cancellationToken)
                    => inventoryService.CountAsync(request, cancellationToken))
            .WithSummary("Record a stock count; the difference to the book quantity is posted as an adjustment (inventory.adjust).");
        group
            .MapPost(
                "/scrap",
                (ScrapRequest request, IInventoryService inventoryService, CancellationToken cancellationToken)
                    => inventoryService.ScrapAsync(request, cancellationToken))
            .WithSummary("Scrap stock from a location (inventory.adjust).");
        group
            .MapGet(
                "/movements",
                (
                    Guid? materialId,
                    Guid? lotId,
                    Guid? serialUnitId,
                    Guid? storageLocationId,
                    Guid? productionOrderId,
                    DateTimeOffset? fromUtc,
                    DateTimeOffset? toUtc,
                    int? maximumRows,
                    IInventoryService inventoryService,
                    CancellationToken cancellationToken)
                => inventoryService.MovementsAsync(
                    new MovementFilter(
                        materialId,
                        lotId,
                        serialUnitId,
                        storageLocationId,
                        productionOrderId,
                        fromUtc,
                        toUtc,
                        maximumRows ?? 200),
                    cancellationToken))
            .WithSummary("Stock movements, newest first; older movements are read from the historical database (ODS).");
    }

    private static void MapLots(RouteGroupBuilder group)
    {
        group.MapGet(
            "/lots",
            (
                [AsParameters] PageQuery pageQuery,
                Guid? materialId,
                LotStatus? status,
                bool? onlyWithStock,
                int? expiringWithinDays,
                ILotService lotService,
                CancellationToken cancellationToken)
            => lotService.ListLotsAsync(
                pageQuery.ToRequest(),
                new LotFilter(materialId, status, onlyWithStock ?? false, expiringWithinDays),
                cancellationToken));
        group.MapGet(
            "/lots/{id:guid}",
            (Guid id, ILotService lotService, CancellationToken cancellationToken)
                => lotService.GetLotAsync(id, cancellationToken));
        group
            .MapPost(
                "/lots/{id:guid}/status",
                (Guid id, LotStatusRequest request, ILotService lotService, CancellationToken cancellationToken)
                    => lotService.ChangeLotStatusAsync(id, request, cancellationToken))
            .WithSummary("Quality decision on a lot: Released, Blocked, Rejected (inventory.release).");
        group
            .MapPost(
                "/lots/{id:guid}/expiry",
                (Guid id, LotExpiryRequest request, ILotService lotService, CancellationToken cancellationToken)
                    => lotService.ChangeExpiryDateAsync(id, request, cancellationToken))
            .WithSummary("Change the expiry date of a lot, for example after a retest (inventory.release).");
        group.MapGet(
            "/serial-numbers",
            (
                [AsParameters] PageQuery pageQuery,
                Guid? materialId,
                Guid? lotId,
                SerialStatus? status,
                ILotService lotService,
                CancellationToken cancellationToken)
            => lotService.ListSerialNumbersAsync(
                pageQuery.ToRequest(),
                new SerialFilter(materialId, lotId, status),
                cancellationToken));
        group.MapGet(
            "/serial-numbers/{id:guid}",
            (Guid id, ILotService lotService, CancellationToken cancellationToken)
                => lotService.GetSerialNumberAsync(id, cancellationToken));
        group
            .MapPost(
                "/serial-numbers/{id:guid}/status",
                (Guid id, SerialNumberStatusBody body, ILotService lotService, CancellationToken cancellationToken)
                    => lotService.ChangeSerialStatusAsync(id, new SerialStatusRequest(body.Blocked, body.Reason), cancellationToken))
            .WithSummary("Block or unblock a serial number in stock (inventory.release).");
    }

    private static void MapOrderMaterial(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "",
                (Guid orderId, IOrderMaterialService orderMaterialService, CancellationToken cancellationToken)
                    => orderMaterialService.GetAsync(orderId, cancellationToken))
            .WithSummary("Material availability, consumed lots and serial numbers, and received output of an order.");
        group
            .MapPost(
                "/issues",
                (
                    Guid orderId,
                    IssueRequest request,
                    IOrderMaterialService orderMaterialService,
                    CancellationToken cancellationToken)
                => orderMaterialService.IssueAsync(orderId, request, cancellationToken))
            .WithSummary(
                "Issue stock to an order component (quantity in the component's unit). Without lotId, lots are taken earliest expiry first.");
        group
            .MapPost(
                "/returns",
                (
                    Guid orderId,
                    ReturnRequest request,
                    IOrderMaterialService orderMaterialService,
                    CancellationToken cancellationToken)
                => orderMaterialService.ReturnAsync(orderId, request, cancellationToken))
            .WithSummary("Return issued material from an order component to stock.");
        group
            .MapPost(
                "/output",
                (
                    Guid orderId,
                    OutputReceiptRequest request,
                    IOrderMaterialService orderMaterialService,
                    CancellationToken cancellationToken)
                => orderMaterialService.ReceiveOutputAsync(orderId, request, cancellationToken))
            .WithSummary(
                "Receive good output into stock as a produced lot (quantity in the order's unit). Lot number defaults to the batch or order number.");
    }

    private static void MapTraceability(RouteGroupBuilder group)
    {
        group.MapGet(
            "/search",
            (string? text, ITraceabilityService traceabilityService, CancellationToken cancellationToken)
                => traceabilityService.SearchAsync(text, cancellationToken));
        group
            .MapGet(
                "/{kind}/{id:guid}/backward",
                (TraceNodeKind kind, Guid id, ITraceabilityService traceabilityService, CancellationToken cancellationToken)
                    => traceabilityService.TraceAsync(kind, id, TraceDirection.Backward, cancellationToken))
            .WithSummary("Backward genealogy of a lot or serial number (kind Lot or Serial): what went into it.");
        group
            .MapGet(
                "/{kind}/{id:guid}/forward",
                (TraceNodeKind kind, Guid id, ITraceabilityService traceabilityService, CancellationToken cancellationToken)
                    => traceabilityService.TraceAsync(kind, id, TraceDirection.Forward, cancellationToken))
            .WithSummary("Forward genealogy of a lot or serial number: where it went.");
        group
            .MapGet(
                "/{kind}/{id:guid}/recall",
                (TraceNodeKind kind, Guid id, ITraceabilityService traceabilityService, CancellationToken cancellationToken)
                    => traceabilityService.RecallAsync(kind, id, cancellationToken))
            .WithSummary("Recall analysis: all orders, lots and serial numbers reached forward, with stock.");
        group
            .MapPost(
                "/recall/block",
                (BlockAffectedRequest request, ITraceabilityService traceabilityService, CancellationToken cancellationToken)
                    => traceabilityService.BlockAffectedAsync(request, cancellationToken))
            .WithSummary("Block the suspect item and every lot and serial number in stock it reached (inventory.release).");
        group.MapGet(
            "/orders/{orderId:guid}",
            (Guid orderId, ITraceabilityService traceabilityService, CancellationToken cancellationToken)
                => traceabilityService.OrderGenealogyAsync(orderId, cancellationToken));
    }
}
