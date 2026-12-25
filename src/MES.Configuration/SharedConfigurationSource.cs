using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.FileProviders;

namespace MES.Configuration;

/// <summary>
/// Makes the settings file of the Configuration Manager part of the configuration of an application. The file is
/// read after appsettings.json and user secrets and before environment variables and the command line, so a value
/// set by the Configuration Manager replaces the one in appsettings.json, and an operator can still override it
/// with an environment variable. The file is watched: values that the application reads again on change take effect
/// without a restart; most settings need a restart (the screen says which).
/// </summary>
public static class SharedConfigurationExtensions
{
    public static IConfigurationBuilder AddMesSharedConfiguration(this IConfigurationBuilder builder, ConfigurationLocations? locations = null)
    {
        locations ??= ConfigurationLocations.FromEnvironment();
        if (!Directory.Exists(locations.RootDirectory))
        {
            return builder;
        }

        var source = new SharedConfigurationSource
        {
            FileProvider = new PhysicalFileProvider(locations.RootDirectory),
            Path = ConfigurationLocations.SettingsFileName,
            Optional = true,
            ReloadOnChange = true,
            Locations = locations,
        };

        var environmentVariablesPosition = builder.Sources
            .Select((configurationSource, position) => (configurationSource, position))
            .FirstOrDefault(pair => pair.configurationSource is EnvironmentVariablesConfigurationSource)
            .position;
        var hasEnvironmentVariables = builder.Sources.Any(configurationSource => configurationSource is EnvironmentVariablesConfigurationSource);
        if (hasEnvironmentVariables)
        {
            builder.Sources.Insert(environmentVariablesPosition, source);
        }
        else
        {
            builder.Add(source);
        }
        return builder;
    }
}

public sealed class SharedConfigurationSource : FileConfigurationSource
{
    public ConfigurationLocations Locations { get; set; } = ConfigurationLocations.FromEnvironment();

    public override IConfigurationProvider Build(IConfigurationBuilder builder)
    {
        EnsureDefaults(builder);
        return new SharedConfigurationProvider(this);
    }
}

public sealed class SharedConfigurationProvider(SharedConfigurationSource source) : FileConfigurationProvider(source)
{
    public override void Load(Stream stream)
    {
        var protector = new DataProtectionSecretProtector(source.Locations.KeysDirectory);
        var state = SettingsFileDocument.Parse(stream).ToState(protector);
        Data = SettingsFlattener.Flatten(state);
    }
}

/// <summary>Turns the settings into the flat key/value pairs of the .NET configuration system.</summary>
public static class SettingsFlattener
{
    public static Dictionary<string, string?> Flatten(SettingsState state)
    {
        var flattened = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var effectiveValues = state.ToEffectiveValues();

        foreach (var storedKey in state.Values.Keys)
        {
            var definition = SettingCatalog.Find(storedKey);
            var value = effectiveValues.TryGetValue(storedKey, out var resolved) ? resolved : state.Values[storedKey];
            if (definition?.Kind == SettingKind.List)
            {
                AddList(flattened, storedKey, value);
            }
            else
            {
                flattened[storedKey] = value;
            }
        }

        foreach (var variable in state.Variables.Keys)
        {
            flattened[SettingCatalog.VariablesKeyPrefix + variable] = effectiveValues[SettingCatalog.VariablesKeyPrefix + variable];
        }

        foreach (var databaseName in new[] { ConnectionStringComposer.PdsName, ConnectionStringComposer.OdsName })
        {
            var connectionString = ConnectionStringComposer.Compose(effectiveValues, databaseName);
            if (connectionString is not null)
            {
                flattened[ConnectionStringComposer.ConnectionStringKey(databaseName)] = connectionString;
            }
        }

        // The structured connection fields are only for the Configuration Manager; the applications read the connection strings.
        foreach (var fieldKey in flattened.Keys.Where(key => key.StartsWith(ConnectionStringComposer.SectionName + ":", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            flattened.Remove(fieldKey);
        }
        return flattened;
    }

    private static void AddList(Dictionary<string, string?> flattened, string key, string value)
    {
        var items = value.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (var index = 0; index < items.Length; index++)
        {
            flattened[$"{key}:{index}"] = items[index];
        }
    }
}
