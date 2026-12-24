using MES.Domain.Rework;
using MES.Rework;

namespace MES.API.Endpoints;

/// <summary>Rework and repair orders: report, decide, carry out steps, re-inspect, cancel, summary.</summary>
internal static class ReworkEndpoints
{
    public static RouteGroupBuilder MapReworkEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/rework").WithTags("Rework");

        group.MapGet("/summary", (IReworkService service, CancellationToken cancellationToken) => service.GetSummaryAsync(cancellationToken))
            .WithSummary("Counts by status, scrapped and completed quantity, orders needing more than one attempt, top reasons.");
        group.MapGet(
            "",
            ([AsParameters] PageQuery pageQuery, ReworkStatus? status, string? productionOrderNumber, string? serialNumber, IReworkService service, CancellationToken cancellationToken)
                => service.ListAsync(pageQuery.ToRequest(), new ReworkFilter(status, productionOrderNumber, serialNumber), cancellationToken));
        group.MapGet("/units/{serialNumber}/history", (string serialNumber, IReworkService service, CancellationToken cancellationToken) => service.GetUnitHistoryAsync(serialNumber, cancellationToken))
            .WithSummary("Every defect, rework and repair of one unit (serial number), oldest first.");
        group.MapGet("/{id:guid}", (Guid id, IReworkService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        group.MapPost(
            "",
            async (ReportReworkRequest request, IReworkService service, CancellationToken cancellationToken) =>
            {
                var reported = await service.ReportAsync(request, cancellationToken);
                return Results.Created($"/api/v1/rework/{reported.Id}", reported);
            }).WithSummary("Reports a defective unit (serial number) or quantity.");
        group.MapPost("/{id:guid}/decision", (Guid id, DecideReworkRequest request, IReworkService service, CancellationToken cancellationToken) => service.DecideAsync(id, request, cancellationToken))
            .WithSummary("Rework or repair (with steps), use as it is (needs notes), scrap (needs notes) or return to supplier.");
        group.MapPost("/{id:guid}/steps/{stepId:guid}/complete", (Guid id, Guid stepId, CompleteReworkStepRequest request, IReworkService service, CancellationToken cancellationToken) => service.CompleteStepAsync(id, stepId, request, cancellationToken));
        group.MapPost("/{id:guid}/reinspection", (Guid id, ReinspectReworkRequest request, IReworkService service, CancellationToken cancellationToken) => service.ReinspectAsync(id, request, cancellationToken))
            .WithSummary("Pass finishes the order. A failure starts the next attempt, or scraps the product when no attempts are left.");
        group.MapPost("/{id:guid}/cancel", (Guid id, CancelReworkRequest request, IReworkService service, CancellationToken cancellationToken) => service.CancelAsync(id, request, cancellationToken));
        return api;
    }
}
