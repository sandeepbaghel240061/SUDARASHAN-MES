using MES.ModelDefects;

namespace MES.Web.Services;

/// <summary>Gives the browser the photo of a defect recorded on a 3D model (sign-in cookie; permission checked by the service).</summary>
public static class ModelDefectPhotoEndpoint
{
    public static void MapModelDefectPhoto(this IEndpointRouteBuilder app)
    {
        app
            .MapGet(
                "/model-defects/{id:guid}/photo",
                async (Guid id, IModelDefectService service, CancellationToken cancellationToken) =>
                {
                    var photo = await service.GetPhotoAsync(id, cancellationToken);
                    return Results.File(photo.Content, photo.ContentType);
                })
            .RequireAuthorization();
    }
}
