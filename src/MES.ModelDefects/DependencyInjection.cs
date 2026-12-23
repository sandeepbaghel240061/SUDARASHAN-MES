using Microsoft.Extensions.DependencyInjection;

namespace MES.ModelDefects;

public static class DependencyInjection
{
    /// <summary>
    /// Registers quality defects on 3D models: mapping of model parts to MES items, defects with markers and photos,
    /// the heat-map and the Pareto chart. Needs AddMesModels3D and AddMesQuality.
    /// </summary>
    public static IServiceCollection AddMesModelDefects(this IServiceCollection services)
    {
        services.AddScoped<IModelComponentMappingService, ModelComponentMappingService>();
        services.AddScoped<IModelDefectService, ModelDefectService>();
        services.AddScoped<IDefectReasonCatalog, SharedCatalogDefectReasonCatalog>();
        return services;
    }
}
