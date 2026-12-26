using MES.Dispensing;

namespace MES.API.Endpoints;

/// <summary>Weighing and dispensing of recipe ingredients.</summary>
internal static class DispensingEndpoints
{
    public static RouteGroupBuilder MapDispensingEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/dispensing").WithTags("Weighing and dispensing");

        group.MapGet("/scales", (IDispensingService service, CancellationToken cancellationToken) => service.ListScalesAsync(cancellationToken));
        group.MapPost("/scales", async (CreateScaleRequest request, IDispensingService service, CancellationToken cancellationToken) =>
        {
            var created = await service.CreateScaleAsync(request, cancellationToken);
            return Results.Created($"/api/v1/dispensing/scales/{created.Id}", created);
        });
        group.MapPost("/scales/{id:guid}/calibrate", (Guid id, IDispensingService service, CancellationToken cancellationToken) => service.CalibrateScaleAsync(id, cancellationToken));
        group.MapPost("/scales/{id:guid}/connection", (Guid id, ScaleConnectionRequest request, IDispensingService service, CancellationToken cancellationToken) => service.ConfigureScaleConnectionAsync(id, request, cancellationToken))
            .WithSummary("Sets how the scale is connected (manual, network or serial) and its protocol.");
        group.MapGet("/scales/{id:guid}/reading", (Guid id, IDispensingService service, CancellationToken cancellationToken) => service.ReadScaleAsync(id, cancellationToken))
            .WithSummary("Reads the current weight from the connected scale.");
        group.MapPost("/scales/{id:guid}/deactivate", (Guid id, IDispensingService service, CancellationToken cancellationToken) => service.DeactivateScaleAsync(id, cancellationToken));

        group.MapGet("/batches/{batchId:guid}", (Guid batchId, IDispensingService service, CancellationToken cancellationToken) => service.WorklistAsync(batchId, cancellationToken))
            .WithSummary("Ingredients of the batch with planned, limits, dispensed and remaining quantity.");
        group.MapGet("/batches/{batchId:guid}/records", (Guid batchId, IDispensingService service, CancellationToken cancellationToken) => service.RecordsAsync(batchId, cancellationToken));
        group.MapPost("/batches/{batchId:guid}/ingredients/{ingredientId:guid}/dispense", (Guid batchId, Guid ingredientId, DispenseRequest request, IDispensingService service, CancellationToken cancellationToken)
                => service.DispenseAsync(batchId, ingredientId, request, cancellationToken))
            .WithSummary("Weighs one container of an ingredient on a calibrated scale; Complete writes the total into the batch record.");
        group.MapPost("/records/{id:guid}/verify", (Guid id, IDispensingService service, CancellationToken cancellationToken) => service.VerifyAsync(id, cancellationToken));
        return api;
    }
}
