using Microsoft.Extensions.DependencyInjection;

namespace MES.Licensing;

public static class LicensingServiceCollectionExtensions
{
    /// <summary>
    /// Registers the licence provider. <paramref name="configurationRootDirectory"/> is the shared configuration
    /// directory of the MES (the licence files live in its "licence" folder).
    /// </summary>
    public static IServiceCollection AddMesLicensing(this IServiceCollection services, string configurationRootDirectory, bool isDevelopmentEnvironment)
    {
        var locations = new LicenceLocations(configurationRootDirectory);
        var provider = new FileLicenceProvider(locations, isDevelopmentEnvironment);
        services.AddSingleton(locations);
        services.AddSingleton(provider);
        services.AddSingleton<ILicenceProvider>(provider);
        services.AddSingleton(new LicenceManager(locations, provider));
        return services;
    }
}
