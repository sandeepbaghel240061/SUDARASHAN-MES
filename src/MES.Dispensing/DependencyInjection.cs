using Microsoft.Extensions.DependencyInjection;

namespace MES.Dispensing;

public static class DependencyInjection
{
    /// <summary>Registers weighing and dispensing of recipe ingredients.</summary>
    public static IServiceCollection AddMesDispensing(this IServiceCollection services)
    {
        services.AddScoped<IDispensingService, DispensingService>();
        services.AddSingleton<IScaleReader, ScaleReader>();
        return services;
    }
}
