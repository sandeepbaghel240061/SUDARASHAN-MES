namespace MES.Configuration;

/// <summary>
/// Where the shared settings file, its encryption keys and its history live. One directory for the whole computer so
/// that the Configuration Manager and every MES service see the same files. Set the environment variable
/// MES_CONFIG_DIRECTORY to use another directory.
/// </summary>
public sealed class ConfigurationLocations
{
    public const string DirectoryEnvironmentVariable = "MES_CONFIG_DIRECTORY";
    public const string SettingsFileName = "mes-configuration.json";

    public ConfigurationLocations(string rootDirectory)
    {
        RootDirectory = rootDirectory;
    }

    public string RootDirectory { get; }
    public string SettingsFilePath => Path.Combine(RootDirectory, SettingsFileName);
    public string KeysDirectory => Path.Combine(RootDirectory, "keys");
    public string BackupDirectory => Path.Combine(RootDirectory, "history");
    public string ChangeLogPath => Path.Combine(RootDirectory, "changes.jsonl");

    public static ConfigurationLocations FromEnvironment()
    {
        var configuredDirectory = Environment.GetEnvironmentVariable(DirectoryEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(configuredDirectory))
        {
            return new ConfigurationLocations(Path.GetFullPath(configuredDirectory));
        }

        var commonDataDirectory = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        if (string.IsNullOrWhiteSpace(commonDataDirectory))
        {
            commonDataDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        }
        return new ConfigurationLocations(Path.Combine(commonDataDirectory, "Sudarshan", "MES", "config"));
    }
}
