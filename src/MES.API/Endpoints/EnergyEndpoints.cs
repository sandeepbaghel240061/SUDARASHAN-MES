using MES.Domain.Energy;
using MES.Energy;

namespace MES.API.Endpoints;

/// <summary>Energy meters, readings, emission factors and the consumption summary.</summary>
internal static class EnergyEndpoints
{
    public static RouteGroupBuilder MapEnergyEndpoints(this RouteGroupBuilder api)
    {
        var energy = api.MapGroup("/energy").WithTags("Energy");
        energy.MapGet("/meters", ([AsParameters] PageQuery pageQuery, EnergyType? energyType, bool? isActive, IEnergyService service, CancellationToken cancellationToken)
            => service.ListMetersAsync(pageQuery.ToRequest(), new EnergyMeterFilter(energyType, isActive), cancellationToken));
        energy.MapPost("/meters", async (CreateEnergyMeterRequest request, IEnergyService service, CancellationToken cancellationToken) =>
        {
            var created = await service.CreateMeterAsync(request, cancellationToken);
            return Results.Created($"/api/v1/energy/meters/{created.Id}", created);
        });
        energy.MapPost("/meters/{id:guid}/deactivate", (Guid id, IEnergyService service, CancellationToken cancellationToken) => service.DeactivateMeterAsync(id, cancellationToken));
        energy.MapGet("/meters/{id:guid}/readings", (Guid id, [AsParameters] PageQuery pageQuery, IEnergyService service, CancellationToken cancellationToken)
            => service.ListReadingsAsync(id, pageQuery.ToRequest(), cancellationToken));
        energy.MapPost("/meters/{id:guid}/readings", (Guid id, RecordEnergyReadingRequest request, IEnergyService service, CancellationToken cancellationToken) => service.RecordReadingAsync(id, request, cancellationToken))
            .WithSummary("Records a cumulative meter value; the consumption is the difference to the previous reading.");
        energy.MapGet("/emission-factors", (IEnergyService service, CancellationToken cancellationToken) => service.ListEmissionFactorsAsync(cancellationToken));
        energy.MapPost("/emission-factors", (SetEmissionFactorRequest request, IEnergyService service, CancellationToken cancellationToken) => service.SetEmissionFactorAsync(request, cancellationToken));
        energy.MapGet("/summary", (DateTimeOffset? fromUtc, DateTimeOffset? toUtc, IEnergyService service, CancellationToken cancellationToken) => service.SummaryAsync(fromUtc, toUtc, cancellationToken))
            .WithSummary("Consumption and kg CO2e per energy type and per production order in a period.");
        return api;
    }
}
