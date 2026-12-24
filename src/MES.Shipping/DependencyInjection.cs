using Microsoft.Extensions.DependencyInjection;

namespace MES.Shipping;

public static class DependencyInjection
{
    /// <summary>Registers packaging and shipping: cartons, pallets, containers, serial packing, shipments and serial trace.</summary>
    public static IServiceCollection AddMesShipping(this IServiceCollection services)
    {
        services.AddScoped<IShippingService, ShippingService>();
        return services;
    }
}
