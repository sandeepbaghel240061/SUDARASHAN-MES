using Microsoft.Extensions.DependencyInjection;

namespace MES.Traceability;

public static class DependencyInjection
{
    /// <summary>Registers the traceability module (genealogy traces, order genealogy, recall).</summary>
    public static IServiceCollection AddMesTraceability(this IServiceCollection services)
    {
        services.AddScoped<ITraceabilityService, TraceabilityService>();
        return services;
    }
}
