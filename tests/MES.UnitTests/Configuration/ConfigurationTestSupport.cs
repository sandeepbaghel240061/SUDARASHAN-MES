using MES.Configuration;

namespace MES.UnitTests.Configuration;

/// <summary>A throw-away configuration directory for one test.</summary>
internal sealed class TemporaryConfigurationDirectory : IDisposable
{
    public TemporaryConfigurationDirectory()
    {
        RootDirectory = Path.Combine(Path.GetTempPath(), "mes-config-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(RootDirectory);
        Locations = new ConfigurationLocations(RootDirectory);
        Protector = new DataProtectionSecretProtector(Locations.KeysDirectory);
        Store = new SettingsStore(Locations, Protector);
    }

    public string RootDirectory { get; }
    public ConfigurationLocations Locations { get; }
    public ISecretProtector Protector { get; }
    public SettingsStore Store { get; }

    public void Dispose()
    {
        if (Directory.Exists(RootDirectory))
        {
            Directory.Delete(RootDirectory, recursive: true);
        }
    }

    public static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "SUDARASHAN-MES.sln")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
