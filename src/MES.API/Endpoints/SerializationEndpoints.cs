using MES.Serialization;

namespace MES.API.Endpoints;

/// <summary>Serial number schemes and defect granularity rules.</summary>
internal static class SerializationEndpoints
{
    public static RouteGroupBuilder MapSerializationEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/serialization").WithTags("Serialization");

        group.MapGet("/schemes", (ISerializationService service, CancellationToken cancellationToken) => service.ListSchemesAsync(cancellationToken));
        group.MapGet("/schemes/{materialId:guid}", (Guid materialId, ISerializationService service, CancellationToken cancellationToken) => service.GetSchemeAsync(materialId, cancellationToken));
        group.MapPut("/schemes/{materialId:guid}", (Guid materialId, SaveSerialSchemeRequest request, ISerializationService service, CancellationToken cancellationToken) => service.SaveSchemeAsync(materialId, request, cancellationToken))
            .WithSummary("Sets the generation scheme of a serial-controlled material.");
        group.MapGet("/schemes/{materialId:guid}/preview", (Guid materialId, int? count, ISerializationService service, CancellationToken cancellationToken) => service.PreviewAsync(materialId, count ?? 5, cancellationToken))
            .WithSummary("Shows the next numbers without using them.");
        group.MapPost("/schemes/{materialId:guid}/reserve", (Guid materialId, ReserveSerialNumbersRequest request, ISerializationService service, CancellationToken cancellationToken) => service.ReserveAsync(materialId, request, cancellationToken))
            .WithSummary("Uses the next numbers (for example for labels printed in advance).");

        group.MapGet("/defect-granularity", (ISerializationService service, CancellationToken cancellationToken) => service.ListGranularityRulesAsync(cancellationToken));
        group.MapPut("/defect-granularity", (SaveDefectGranularityRequest request, ISerializationService service, CancellationToken cancellationToken) => service.SaveGranularityRuleAsync(request, cancellationToken))
            .WithSummary("Order: defects are logged against the order; Unit: against a serial number. Most specific rule wins (product, line, plant).");
        group.MapDelete(
            "/defect-granularity/{id:guid}",
            async (Guid id, ISerializationService service, CancellationToken cancellationToken) =>
            {
                await service.DeleteGranularityRuleAsync(id, cancellationToken);
                return Results.NoContent();
            });
        return api;
    }
}
