using Microsoft.Extensions.DependencyInjection;

namespace MES.Energy;

public static class DependencyInjection
{
    /// <summary>Registers energy meters, readings, emission factors and the consumption summary.</summary>
    public static IServiceCollection AddMesEnergy(this IServiceCollection services)
    {
        services.AddScoped<IEnergyService, EnergyService>();
        return services;
    }
}
