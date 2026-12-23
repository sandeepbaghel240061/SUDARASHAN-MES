using Microsoft.Extensions.DependencyInjection;

namespace MES.Models3D;

public static class DependencyInjection
{
    /// <summary>Registers 3D models: storage, links to products and operations, annotations and work instruction steps.</summary>
    /// <param name="maxFileMegabytes">Largest model file accepted, in megabytes (configuration key Models3D:MaxFileMegabytes).</param>
    public static IServiceCollection AddMesModels3D(this IServiceCollection services, int maxFileMegabytes = 50)
    {
        services.AddSingleton(new Model3DOptions { MaxFileBytes = maxFileMegabytes * 1024L * 1024L });
        services.AddScoped<IModel3DService, Model3DService>();
        return services;
    }
}
