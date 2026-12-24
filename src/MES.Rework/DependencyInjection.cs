using Microsoft.Extensions.DependencyInjection;

namespace MES.Rework;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the rework and repair module: reporting a defective unit or quantity, the decision (rework, repair,
    /// use as it is, scrap, return to supplier), numbered rework steps, re-inspection with a limit on attempts, and a summary.
    /// </summary>
    public static IServiceCollection AddMesRework(this IServiceCollection services)
    {
        services.AddScoped<IReworkService, ReworkService>();
        return services;
    }
}
