using MES.Domain.Shipping;
using MES.Shipping;

namespace MES.API.Endpoints;

/// <summary>Handling units, shipments and serial trace.</summary>
internal static class ShippingEndpoints
{
    public static RouteGroupBuilder MapShippingEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/shipping").WithTags("Shipping");

        var units = group.MapGroup("/pack-units");
        units.MapGet("", ([AsParameters] PageQuery pageQuery, PackUnitStatus? status, PackUnitKind? kind, IShippingService service, CancellationToken cancellationToken)
            => service.ListPackUnitsAsync(pageQuery.ToRequest(), new PackUnitFilter(status, kind), cancellationToken));
        units.MapGet("/{id:guid}", (Guid id, IShippingService service, CancellationToken cancellationToken) => service.GetPackUnitAsync(id, cancellationToken));
        units.MapPost("", async (CreatePackUnitRequest request, IShippingService service, CancellationToken cancellationToken) =>
        {
            var created = await service.CreatePackUnitAsync(request, cancellationToken);
            return Results.Created($"/api/v1/shipping/pack-units/{created.Id}", created);
        });
        units.MapPost("/{id:guid}/serials", (Guid id, PackSerialRequest request, IShippingService service, CancellationToken cancellationToken) => service.PackSerialAsync(id, request, cancellationToken))
            .WithSummary("Packs a serial number (in stock, not packed elsewhere, no open defect).");
        units.MapDelete("/{id:guid}/serials/{serialNumber}", (Guid id, string serialNumber, IShippingService service, CancellationToken cancellationToken) => service.UnpackSerialAsync(id, serialNumber, cancellationToken));
        units.MapPost("/{id:guid}/quantity", (Guid id, PackQuantityRequest request, IShippingService service, CancellationToken cancellationToken) => service.PackQuantityAsync(id, request, cancellationToken));
        units.MapPost("/{id:guid}/close", (Guid id, IShippingService service, CancellationToken cancellationToken) => service.CloseAsync(id, cancellationToken));
        units.MapPost("/{id:guid}/reopen", (Guid id, IShippingService service, CancellationToken cancellationToken) => service.ReopenAsync(id, cancellationToken));
        units.MapPost("/{id:guid}/cancel", (Guid id, IShippingService service, CancellationToken cancellationToken) => service.CancelPackUnitAsync(id, cancellationToken));
        units.MapPost("/{id:guid}/pack-into", (Guid id, PackIntoRequest request, IShippingService service, CancellationToken cancellationToken) => service.PackIntoAsync(id, request, cancellationToken))
            .WithSummary("Packs a closed unit into an open larger unit (carton into pallet into container).");
        units.MapPost("/{id:guid}/unpack", (Guid id, IShippingService service, CancellationToken cancellationToken) => service.UnpackAsync(id, cancellationToken));

        var shipments = group.MapGroup("/shipments");
        shipments.MapGet("", ([AsParameters] PageQuery pageQuery, ShipmentStatus? status, string? customerCode, IShippingService service, CancellationToken cancellationToken)
            => service.ListShipmentsAsync(pageQuery.ToRequest(), new ShipmentFilter(status, customerCode), cancellationToken));
        shipments.MapGet("/{id:guid}", (Guid id, IShippingService service, CancellationToken cancellationToken) => service.GetShipmentAsync(id, cancellationToken))
            .WithSummary("The shipment with its handling units and their contents (pack list).");
        shipments.MapPost("", async (CreateShipmentRequest request, IShippingService service, CancellationToken cancellationToken) =>
        {
            var created = await service.CreateShipmentAsync(request, cancellationToken);
            return Results.Created($"/api/v1/shipping/shipments/{created.Id}", created);
        });
        shipments.MapPost("/{id:guid}/units", (Guid id, AddShipmentUnitRequest request, IShippingService service, CancellationToken cancellationToken) => service.AddUnitAsync(id, request, cancellationToken));
        shipments.MapDelete("/{id:guid}/units/{packUnitId:guid}", (Guid id, Guid packUnitId, IShippingService service, CancellationToken cancellationToken) => service.RemoveUnitAsync(id, packUnitId, cancellationToken));
        shipments.MapPost("/{id:guid}/ship", (Guid id, ShipRequest request, IShippingService service, CancellationToken cancellationToken) => service.ShipAsync(id, request, cancellationToken));
        shipments.MapGet("/{id:guid}/delivery-note", async (Guid id, IShippingService service, CancellationToken cancellationToken)
            => Results.Content(await service.GetDeliveryNoteHtmlAsync(id, cancellationToken), "text/html; charset=utf-8"))
            .WithSummary("Printable delivery note of a shipment (HTML).");
        shipments.MapGet("/{id:guid}/asn", (Guid id, IShippingService service, CancellationToken cancellationToken) => service.GetAdvanceShippingNoticeAsync(id, cancellationToken))
            .WithSummary("Advance shipping notice (ASN) of a shipment as JSON.");
        shipments.MapPost("/{id:guid}/cancel", (Guid id, IShippingService service, CancellationToken cancellationToken) => service.CancelShipmentAsync(id, cancellationToken));

        group.MapGet("/serials/{serialNumber}/trace", (string serialNumber, IShippingService service, CancellationToken cancellationToken) => service.TraceSerialAsync(serialNumber, cancellationToken))
            .WithSummary("Where a packed serial number is: its carton, pallet and shipment.");
        return api;
    }
}
