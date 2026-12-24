using MES.Domain.Kitting;
using MES.Kitting;

namespace MES.API.Endpoints;

/// <summary>Kits staged for production orders: create, pick, clear, issue, cancel.</summary>
internal static class KitEndpoints
{
    public static RouteGroupBuilder MapKitEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/kits").WithTags("Kitting");

        group.MapGet(
            "",
            ([AsParameters] PageQuery pageQuery, KitStatus? status, string? productionOrderNumber, IKitService service, CancellationToken cancellationToken)
                => service.ListAsync(pageQuery.ToRequest(), new KitFilter(status, productionOrderNumber), cancellationToken));
        group.MapGet("/{id:guid}", (Guid id, IKitService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        group.MapPost(
            "",
            async (CreateKitRequest request, IKitService service, CancellationToken cancellationToken) =>
            {
                var created = await service.CreateAsync(request, cancellationToken);
                return Results.Created($"/api/v1/kits/{created.Id}", created);
            }).WithSummary("Creates a kit with a line for every open, non-serial component of the order.");
        group.MapPost("/{id:guid}/lines/{lineId:guid}/pick", (Guid id, Guid lineId, PickKitLineRequest request, IKitService service, CancellationToken cancellationToken) => service.PickAsync(id, lineId, request, cancellationToken));
        group.MapPost("/{id:guid}/lines/{lineId:guid}/clear", (Guid id, Guid lineId, IKitService service, CancellationToken cancellationToken) => service.ClearPickAsync(id, lineId, cancellationToken));
        group.MapPost("/{id:guid}/issue", (Guid id, IKitService service, CancellationToken cancellationToken) => service.IssueAsync(id, cancellationToken))
            .WithSummary("Issues every picked line to the production order. Only a fully picked kit can be issued.");
        group.MapPost("/{id:guid}/cancel", (Guid id, CancelKitRequest request, IKitService service, CancellationToken cancellationToken) => service.CancelAsync(id, request, cancellationToken));
        return api;
    }
}
