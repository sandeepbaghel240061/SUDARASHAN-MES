using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MES.Production;

public static class DependencyInjection
{
    /// <summary>Registers the production execution module (orders, shop floor, scheduling, monitoring).</summary>
    public static IServiceCollection AddMesProduction(this IServiceCollection services)
    {
        services.AddScoped<ProductionData>();
        services.AddScoped<ProductionMapper>();
        services.AddScoped<ErpChangeContext>();
        services.AddScoped<IOrderReadinessService, OrderReadinessService>();
        services.AddScoped<IProductionOrderService, ProductionOrderService>();
        services.AddScoped<MES.Application.Spreadsheets.IExcelImportDefinition, ProductionOrderImportDefinition>();
        services.AddScoped<OrderArchiveService>();
        services.AddScoped<IOrderArchiveService>(serviceProvider => serviceProvider.GetRequiredService<OrderArchiveService>());
        services.AddScoped<IShopFloorService, ShopFloorService>();
        services.AddScoped<IOfflineSyncService, OfflineSyncService>();
        services.AddScoped<ISchedulingService, SchedulingService>();
        services.AddScoped<ICapacityLoadService, CapacityLoadService>();
        services.AddScoped<IProductionMonitoringService, ProductionMonitoringService>();
        return services;
    }

    /// <summary>Runs the production housekeeping (archiving of finished orders) in this host. Configure <see cref="ProductionOptions"/>.</summary>
    public static IServiceCollection AddMesProductionHousekeeping(this IServiceCollection services, bool runHousekeeping)
    {
        if (runHousekeeping)
        {
            services.AddHostedService<ProductionHousekeepingService>();
        }
        return services;
    }
}
