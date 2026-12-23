using MES.Domain.Models3D;
using MES.Models3D;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Net.Http.Headers;

namespace MES.API.Endpoints;

/// <summary>3D models: upload, download, links to products and operations, annotations and work instruction steps.</summary>
internal static class Model3DEndpoints
{
    public static RouteGroupBuilder MapModel3DEndpoints(this RouteGroupBuilder api)
    {
        var models = api.MapGroup("/models-3d").WithTags("3D models");

        models.MapGet(
            "",
            ([AsParameters] PageQuery pageQuery, string? search, IModel3DService service, CancellationToken cancellationToken)
                => service.ListAsync(pageQuery.ToRequest(), search, cancellationToken));
        models.MapGet(
            "/{id:guid}",
            (Guid id, IModel3DService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        models.MapGet(
            "/for-target",
            (Model3DTargetKind kind, string code, IModel3DService service, CancellationToken cancellationToken)
                => service.FindForTargetAsync(kind, code, cancellationToken))
            .WithSummary("Active models linked to a product, routing, operation, machine or tool.");

        models.MapGet("/{id:guid}/file", DownloadFileAsync)
            .WithSummary("The GLB file. Supports If-None-Match with the SHA-256 tag.");
        models.MapPost("", UploadAsync)
            .WithSummary("Upload a GLB model. The file is the request body (application/octet-stream); code, name, revision and fileName are query values.");
        models.MapPut("/{id:guid}/file", ReplaceFileAsync)
            .WithSummary("Replace the file of a model. The file is the request body.");

        models.MapPut(
            "/{id:guid}",
            (Guid id, Model3DUpdateRequest request, IModel3DService service, CancellationToken cancellationToken)
                => service.UpdateAsync(id, request, cancellationToken));
        models.MapPost(
            "/{id:guid}/active",
            (Guid id, ActiveRequest request, IModel3DService service, CancellationToken cancellationToken)
                => service.SetActiveAsync(id, request.Active, cancellationToken));
        models.MapPost(
            "/{id:guid}/links",
            (Guid id, Model3DLinkRequest request, IModel3DService service, CancellationToken cancellationToken)
                => service.LinkAsync(id, request, cancellationToken));
        models.MapDelete(
            "/{id:guid}/links/{linkId:guid}",
            (Guid id, Guid linkId, IModel3DService service, CancellationToken cancellationToken)
                => service.UnlinkAsync(id, linkId, cancellationToken));
        models.MapPost(
            "/{id:guid}/annotations",
            (Guid id, Model3DAnnotationRequest request, IModel3DService service, CancellationToken cancellationToken)
                => service.AddAnnotationAsync(id, request, cancellationToken));
        models.MapPut(
            "/{id:guid}/annotations/{annotationId:guid}",
            (Guid id, Guid annotationId, Model3DAnnotationRequest request, IModel3DService service, CancellationToken cancellationToken)
                => service.UpdateAnnotationAsync(id, annotationId, request, cancellationToken));
        models.MapDelete(
            "/{id:guid}/annotations/{annotationId:guid}",
            (Guid id, Guid annotationId, IModel3DService service, CancellationToken cancellationToken)
                => service.RemoveAnnotationAsync(id, annotationId, cancellationToken));
        return api;
    }

    private static async Task<IResult> DownloadFileAsync(
        Guid id,
        HttpContext httpContext,
        IModel3DService service,
        CancellationToken cancellationToken)
    {
        var file = await service.GetFileAsync(id, cancellationToken);
        var entityTag = $"\"{file.ContentSha256}\"";
        if (httpContext.Request.Headers.IfNoneMatch.Contains(entityTag))
        {
            return Results.StatusCode(StatusCodes.Status304NotModified);
        }
        httpContext.Response.Headers[HeaderNames.ETag] = entityTag;
        httpContext.Response.Headers[HeaderNames.CacheControl] = "private, max-age=0, must-revalidate";
        return Results.File(file.Content, "model/gltf-binary", file.FileName);
    }

    private static async Task<IResult> UploadAsync(
        string code,
        string name,
        string? description,
        string? revision,
        string fileName,
        HttpContext httpContext,
        IModel3DService service,
        Model3DOptions options,
        CancellationToken cancellationToken)
    {
        LiftBodyLimit(httpContext, options);
        var content = await ModelFileReader.ReadLimitedAsync(httpContext.Request.Body, options.MaxFileBytes, cancellationToken);
        var created = await service.UploadAsync(
            new Model3DUploadRequest(code, name, description, revision ?? "A", fileName, content),
            cancellationToken);
        return Results.Created(string.Empty, created);
    }

    private static async Task<IResult> ReplaceFileAsync(
        Guid id,
        string revision,
        string fileName,
        HttpContext httpContext,
        IModel3DService service,
        Model3DOptions options,
        CancellationToken cancellationToken)
    {
        LiftBodyLimit(httpContext, options);
        var content = await ModelFileReader.ReadLimitedAsync(httpContext.Request.Body, options.MaxFileBytes, cancellationToken);
        var updated = await service.ReplaceFileAsync(id, new Model3DReplaceFileRequest(fileName, revision, content), cancellationToken);
        return Results.Ok(updated);
    }

    /// <summary>Kestrel refuses bodies above 30 MB by default; the model limit is checked while reading.</summary>
    private static void LiftBodyLimit(HttpContext httpContext, Model3DOptions options)
    {
        var feature = httpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (feature is { IsReadOnly: false })
        {
            feature.MaxRequestBodySize = options.MaxFileBytes + 1;
        }
    }
}
