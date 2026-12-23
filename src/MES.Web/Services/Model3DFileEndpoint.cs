using MES.Models3D;
using Microsoft.Net.Http.Headers;

namespace MES.Web.Services;

/// <summary>
/// Gives the browser the file of a 3D model. The viewer downloads it directly (not through the Blazor connection),
/// with the sign-in cookie; the model permission is checked by the model service. The SHA-256 of the file is the
/// cache tag, so an unchanged model is not sent again.
/// </summary>
public static class Model3DFileEndpoint
{
    public static void MapModel3DFile(this IEndpointRouteBuilder app)
    {
        app
            .MapGet(
                "/models-3d/{id:guid}/file",
                async (Guid id, HttpContext httpContext, IModel3DService service, CancellationToken cancellationToken) =>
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
                })
            .RequireAuthorization();
    }
}
