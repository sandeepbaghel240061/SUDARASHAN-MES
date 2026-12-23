using Microsoft.Extensions.DependencyInjection;

namespace MES.Electronics;

public static class DependencyInjection
{
    /// <summary>Registers the electronics package: moisture sensitive components and solder paste.</summary>
    public static IServiceCollection AddMesElectronics(this IServiceCollection services)
    {
        services.AddScoped<IMoistureSensitiveService, MoistureSensitiveService>();
        services.AddScoped<ISolderPasteService, SolderPasteService>();
        return services;
    }
}
