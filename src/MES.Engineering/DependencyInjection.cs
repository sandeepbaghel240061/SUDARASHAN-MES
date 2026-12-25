using Microsoft.Extensions.DependencyInjection;

namespace MES.Engineering;

public static class DependencyInjection
{
    /// <summary>Registers the product-engineering module (BOM, routing, change orders, equipment and resources).</summary>
    public static IServiceCollection AddMesEngineering(this IServiceCollection services)
    {
        services.AddScoped<EngineeringData>();
        services.AddScoped<IBomService, BomService>();
        services.AddScoped<MES.Application.Spreadsheets.IExcelImportDefinition, BomImportDefinition>();
        services.AddScoped<MES.Application.Spreadsheets.IExcelImportDefinition, RoutingImportDefinition>();
        services.AddScoped<IRoutingService, RoutingService>();
        services.AddScoped<IChangeOrderService, ChangeOrderService>();
        services.AddScoped<IResourceService, ResourceService>();
        services.AddScoped<IProjectRevisionReleaser, ProjectRevisionReleaser>();
        return services;
    }
}
