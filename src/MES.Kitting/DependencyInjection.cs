using Microsoft.Extensions.DependencyInjection;

namespace MES.Kitting;

public static class DependencyInjection
{
    /// <summary>Registers kitting: kits per production order with pick lines, staging and issue to the order.</summary>
    public static IServiceCollection AddMesKitting(this IServiceCollection services)
    {
        services.AddScoped<IKitService, KitService>();
        return services;
    }
}
