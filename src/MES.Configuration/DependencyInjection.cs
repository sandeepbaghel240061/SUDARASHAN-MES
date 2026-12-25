using Microsoft.Extensions.DependencyInjection;

namespace MES.Configuration;

public static class ConfigurationServiceCollectionExtensions
{
    /// <summary>Registers the settings store, the secret protector and the connection tests (used by the Configuration Manager).</summary>
    public static IServiceCollection AddMesConfigurationManagement(this IServiceCollection services, ConfigurationLocations locations)
    {
        services.AddSingleton(locations);
        services.AddSingleton<ISecretProtector>(_ => new DataProtectionSecretProtector(locations.KeysDirectory));
        services.AddSingleton<SettingsStore>();
        services.AddHttpClient();
        services.AddSingleton<ConnectionTestRunner>();
        return services;
    }
}
