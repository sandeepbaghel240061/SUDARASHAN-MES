using Microsoft.Extensions.DependencyInjection;

namespace MES.Wms;

public static class DependencyInjection
{
    /// <summary>Registers warehouse management: receiving, putaway, picking, replenishment and cycle counting.</summary>
    public static IServiceCollection AddMesWms(this IServiceCollection services)
    {
        services.AddScoped<WmsLookup>();
        services.AddScoped<IWmsService, WmsService>();
        services.AddScoped<IWarehouseCountService, WarehouseCountService>();
        return services;
    }
}
