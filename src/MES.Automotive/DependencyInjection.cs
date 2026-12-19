using Microsoft.Extensions.DependencyInjection;

namespace MES.Automotive;

public static class DependencyInjection
{
    /// <summary>Registers the automotive package: FMEA studies and PPAP submissions.</summary>
    public static IServiceCollection AddMesAutomotive(this IServiceCollection services)
    {
        services.AddScoped<IFmeaService, FmeaService>();
        services.AddScoped<IPpapService, PpapService>();
        return services;
    }
}
