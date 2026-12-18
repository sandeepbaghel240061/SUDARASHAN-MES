using Microsoft.Extensions.DependencyInjection;

namespace MES.Production;

public static class DependencyInjection
{
    /// <summary>Registers the production execution module (orders, shop floor, scheduling, monitoring).</summary>
    public static IServiceCollection AddMesProduction(this IServiceCollection services)
    {
        services.AddScoped<ProductionData>();
        services.AddScoped<ProductionMapper>();
        services.AddScoped<IProductionOrderService, ProductionOrderService>();
        services.AddScoped<IShopFloorService, ShopFloorService>();
        services.AddScoped<ISchedulingService, SchedulingService>();
        services.AddScoped<IProductionMonitoringService, ProductionMonitoringService>();
        return services;
    }
}
