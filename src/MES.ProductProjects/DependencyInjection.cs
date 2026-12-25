using Microsoft.Extensions.DependencyInjection;

namespace MES.ProductProjects;

public static class DependencyInjection
{
    /// <summary>Registers the product project generator: product, BOM, routing and serial scheme in one step, plus a sample order walkthrough.</summary>
    public static IServiceCollection AddMesProductProjects(this IServiceCollection services)
    {
        services.AddScoped<IProductProjectService, ProductProjectService>();
        return services;
    }
}
