using MES.Operations;

namespace MES.API.Endpoints;

/// <summary>Operations cockpit, containment cases and compliance reports.</summary>
internal static class OperationsEndpoints
{
    public static RouteGroupBuilder MapOperationsEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/cockpit", (ICockpitService service, CancellationToken cancellationToken) => service.GetAsync(cancellationToken))
            .WithTags("Operations cockpit");

        var containment = api.MapGroup("/containment").WithTags("Containment");
        containment.MapGet("", (bool? openOnly, IContainmentService service, CancellationToken cancellationToken) => service.ListAsync(openOnly ?? false, cancellationToken));
        containment.MapPost("", async (OpenContainmentRequest request, IContainmentService service, CancellationToken cancellationToken) =>
        {
            var created = await service.OpenAsync(request, cancellationToken);
            return Results.Created($"/api/v1/containment/{created.Id}", created);
        });
        containment.MapGet("/{id:guid}", (Guid id, IContainmentService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        containment.MapPost("/{id:guid}/actions", (Guid id, AddContainmentActionRequest request, IContainmentService service, CancellationToken cancellationToken) => service.AddActionAsync(id, request, cancellationToken));
        containment.MapPost("/{id:guid}/actions/{actionId:guid}/complete", (Guid id, Guid actionId, CompleteContainmentActionRequest request, IContainmentService service, CancellationToken cancellationToken)
                => service.CompleteActionAsync(id, actionId, request, cancellationToken))
            .WithSummary("Completes an action; a block-lot action blocks the lot, a hold-order action holds the order.");
        containment.MapPost("/{id:guid}/close", (Guid id, CloseContainmentRequest request, IContainmentService service, CancellationToken cancellationToken) => service.CloseAsync(id, request, cancellationToken));

        var compliance = api.MapGroup("/compliance").WithTags("Compliance reports");
        compliance.MapGet("/part11", (DateTimeOffset? fromUtc, DateTimeOffset? toUtc, IComplianceReportService service, CancellationToken cancellationToken) => service.Part11Async(fromUtc, toUtc, cancellationToken));
        compliance.MapGet("/data-subject", (string userName, IComplianceReportService service, CancellationToken cancellationToken) => service.DataSubjectAsync(userName, cancellationToken));
        return api;
    }
}
