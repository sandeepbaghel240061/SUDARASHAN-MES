using MES.Domain.ModelDefects;
using MES.Domain.Quality;
using MES.ModelDefects;
using MES.Models3D;
using Microsoft.AspNetCore.Http.Features;

namespace MES.API.Endpoints;

/// <summary>Quality defects on 3D models: part mappings, defects with markers and photos, heat-map and Pareto.</summary>
internal static class ModelDefectEndpoints
{
    private const long MaximumPhotoBytes = 3L * 1024 * 1024;

    public static RouteGroupBuilder MapModelDefectEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/model-defects").WithTags("3D defects");

        group.MapGet("/choices", (IModelDefectService service, CancellationToken cancellationToken) => service.GetChoicesAsync(cancellationToken))
            .WithSummary("Defect types (quality defect catalog) and reasons to choose from.");
        group.MapGet("/models", (string? search, IModelDefectService service, CancellationToken cancellationToken) => service.ListModelSummariesAsync(search, cancellationToken))
            .WithSummary("Models with their defect counts and how many parts are mapped.");

        group.MapGet(
            "",
            ([AsParameters] PageQuery pageQuery, [AsParameters] DefectFilterQuery filterQuery, IModelDefectService service, CancellationToken cancellationToken)
                => service.ListAsync(pageQuery.ToRequest(), filterQuery.ToFilter(), cancellationToken));
        group.MapGet("/{id:guid}", (Guid id, IModelDefectService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        group.MapPost(
            "",
            async (RecordModelDefectRequest request, IModelDefectService service, CancellationToken cancellationToken) =>
            {
                var recorded = await service.RecordAsync(request, cancellationToken);
                return Results.Created($"/api/v1/model-defects/{recorded.Id}", recorded);
            }).WithSummary("Records a defect on a model part. With raiseNonconformance true an NCR is reported in the quality module and linked.");
        group.MapPut("/{id:guid}/photo", SetPhotoAsync)
            .WithSummary("Adds or replaces the photo (PNG, JPEG or WebP, up to 3 MB). The image is the request body.");
        group.MapGet("/{id:guid}/photo", async (Guid id, IModelDefectService service, CancellationToken cancellationToken) =>
        {
            var photo = await service.GetPhotoAsync(id, cancellationToken);
            return Results.File(photo.Content, photo.ContentType);
        });
        group.MapPost("/{id:guid}/nonconformance", (Guid id, IModelDefectService service, CancellationToken cancellationToken) => service.RaiseNonconformanceAsync(id, cancellationToken))
            .WithSummary("Reports a nonconformance for the defect and links it.");
        group.MapPost("/{id:guid}/resolve", (Guid id, ResolveModelDefectRequest request, IModelDefectService service, CancellationToken cancellationToken) => service.ResolveAsync(id, request, cancellationToken));
        group.MapPost("/{id:guid}/cancel", (Guid id, ResolveModelDefectRequest request, IModelDefectService service, CancellationToken cancellationToken) => service.CancelAsync(id, request, cancellationToken));

        group.MapGet(
            "/models/{modelId:guid}/heat-map",
            (Guid modelId, HeatMapMetric? metric, [AsParameters] DefectFilterQuery filterQuery, IModelDefectService service, CancellationToken cancellationToken)
                => service.GetHeatMapAsync(modelId, filterQuery.ToFilter(), metric ?? HeatMapMetric.DefectCount, cancellationToken))
            .WithSummary("Per part: defect count, quantity, severity score and a colour, for colouring the model.");
        group.MapGet(
            "/models/{modelId:guid}/pareto",
            (Guid modelId, ParetoGrouping? groupBy, [AsParameters] DefectFilterQuery filterQuery, IModelDefectService service, CancellationToken cancellationToken)
                => service.GetParetoAsync(modelId, filterQuery.ToFilter(), groupBy ?? ParetoGrouping.Component, cancellationToken));

        var mappings = group.MapGroup("/models/{modelId:guid}/mappings");
        mappings.MapGet("", (Guid modelId, IModelComponentMappingService service, CancellationToken cancellationToken) => service.GetOverviewAsync(modelId, cancellationToken));
        mappings.MapGet("/suggestions", (Guid modelId, double? minimumScore, IModelComponentMappingService service, CancellationToken cancellationToken) => service.SuggestAsync(modelId, minimumScore, cancellationToken))
            .WithSummary("Proposals for the unmapped parts, from the names of materials, tools and machines. Nothing is saved.");
        mappings.MapPost(
            "",
            async (Guid modelId, ComponentMappingRequest request, IModelComponentMappingService service, CancellationToken cancellationToken) =>
                Results.Created(string.Empty, await service.AddAsync(modelId, request, cancellationToken)));
        mappings.MapPost("/accept", (Guid modelId, AcceptSuggestionsRequest request, IModelComponentMappingService service, CancellationToken cancellationToken) => service.AcceptSuggestionsAsync(modelId, request, cancellationToken));
        mappings.MapDelete(
            "/{mappingId:guid}",
            async (Guid modelId, Guid mappingId, IModelComponentMappingService service, CancellationToken cancellationToken) =>
            {
                await service.RemoveAsync(modelId, mappingId, cancellationToken);
                return Results.NoContent();
            });
        return api;
    }

    private static async Task<IResult> SetPhotoAsync(
        Guid id,
        HttpContext httpContext,
        IModelDefectService service,
        CancellationToken cancellationToken)
    {
        var feature = httpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (feature is { IsReadOnly: false })
        {
            feature.MaxRequestBodySize = MaximumPhotoBytes + 1;
        }
        var content = await ModelFileReader.ReadLimitedAsync(httpContext.Request.Body, MaximumPhotoBytes, cancellationToken);
        return Results.Ok(await service.SetPhotoAsync(id, content, cancellationToken));
    }
}

/// <summary>The filter values of the defect list, heat-map and Pareto as query parameters.</summary>
internal sealed record DefectFilterQuery(
    Guid? ModelId,
    string? PartName,
    DateTimeOffset? From,
    DateTimeOffset? To,
    string? OrderNumber,
    string? LotNumber,
    string? SerialNumber,
    ModelDefectStatus? Status,
    DefectSeverity? Severity)
{
    public ModelDefectFilter ToFilter() => new(ModelId, PartName, From, To, OrderNumber, LotNumber, SerialNumber, Status, Severity);
}
