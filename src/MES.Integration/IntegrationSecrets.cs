using Microsoft.Extensions.Configuration;

namespace MES.Integration;

/// <summary>
/// Looks up the secret a connection names. Secrets are kept outside the database, in the host configuration
/// (user secrets, environment variables, a key vault provider) under "Integration:Secrets:{name}".
/// </summary>
public interface IIntegrationSecrets
{
    string? Find(string? secretName);
}

internal sealed class ConfigurationIntegrationSecrets(IConfiguration configuration) : IIntegrationSecrets
{
    public string? Find(string? secretName)
    {
        if (string.IsNullOrWhiteSpace(secretName))
        {
            return null;
        }
        return configuration[$"{IntegrationOptions.Section}:Secrets:{secretName}"];
    }
}
