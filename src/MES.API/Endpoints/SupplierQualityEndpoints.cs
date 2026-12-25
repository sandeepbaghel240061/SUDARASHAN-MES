using MES.Domain.SupplierQuality;
using MES.SupplierQuality;

namespace MES.API.Endpoints;

/// <summary>Supplier corrective action requests and the supplier scorecard.</summary>
internal static class SupplierQualityEndpoints
{
    public static RouteGroupBuilder MapSupplierQualityEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/supplier-quality").WithTags("Supplier quality");
        group.MapGet("/scars", ([AsParameters] PageQuery pageQuery, SupplierCorrectiveActionStatus? status, string? supplierCode, bool? overdue, ISupplierQualityService service, CancellationToken cancellationToken)
            => service.ListScarsAsync(pageQuery.ToRequest(), new ScarFilter(status, supplierCode, overdue), cancellationToken));
        group.MapGet("/scars/{id:guid}", (Guid id, ISupplierQualityService service, CancellationToken cancellationToken) => service.GetScarAsync(id, cancellationToken));
        group.MapPost("/scars", async (CreateScarRequest request, ISupplierQualityService service, CancellationToken cancellationToken) =>
        {
            var created = await service.CreateScarAsync(request, cancellationToken);
            return Results.Created($"/api/v1/supplier-quality/scars/{created.Id}", created);
        });
        group.MapPost("/scars/{id:guid}/response", (Guid id, RecordScarResponseRequest request, ISupplierQualityService service, CancellationToken cancellationToken) => service.RecordResponseAsync(id, request, cancellationToken))
            .WithSummary("Records the supplier's root cause and action.");
        group.MapPost("/scars/{id:guid}/close", (Guid id, CloseScarRequest request, ISupplierQualityService service, CancellationToken cancellationToken) => service.CloseScarAsync(id, request, cancellationToken));
        group.MapPost("/scars/{id:guid}/cancel", (Guid id, CancelScarRequest request, ISupplierQualityService service, CancellationToken cancellationToken) => service.CancelScarAsync(id, request, cancellationToken));
        group.MapGet("/scorecards", (DateTimeOffset? fromUtc, DateTimeOffset? toUtc, ISupplierQualityService service, CancellationToken cancellationToken) => service.ScorecardsAsync(fromUtc, toUtc, cancellationToken))
            .WithSummary("Scorecard of every supplier, worst first. Default period: the last 365 days.");
        group.MapGet("/scorecards/{supplierCode}", (string supplierCode, DateTimeOffset? fromUtc, DateTimeOffset? toUtc, ISupplierQualityService service, CancellationToken cancellationToken) => service.ScorecardAsync(supplierCode, fromUtc, toUtc, cancellationToken));
        return api;
    }
}
