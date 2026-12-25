using System.Reflection;
using System.Text.RegularExpressions;
using System.Text.Json;
using MES.Configuration;
using Shouldly;

namespace MES.UnitTests.Configuration;

/// <summary>
/// Guards the rule "nothing fixed in code": every setting that a module reads, and every value in the appsettings
/// files of the applications, must be a setting of the Configuration Manager (or be listed here with the reason why
/// it stays outside).
/// </summary>
public partial class NoHardCodedSettingsTests
{
    [GeneratedRegex("(?:GetValue(?:<[A-Za-z?]+>)?\\(|[Cc]onfiguration\\[|GetSection\\(|GetConnectionString\\()\\s*\"(?<key>[A-Za-z][A-Za-z0-9]*(?::[A-Za-z0-9]+)+)\"")]
    private static partial Regex ConfigurationKeyPattern();

    /// <summary>Settings that are deliberately not in the manager, with the reason.</summary>
    private static readonly Dictionary<string, string> StaysOutside = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Logging"] = "Per-category log levels are a developer tool; the manager sets the default level.",
        ["ConnectionStrings:Mes"] = "Built by the manager from the database fields (DatabaseConnections:Pds:*).",
        ["ConnectionStrings:MesArchive"] = "Built by the manager from the database fields (DatabaseConnections:Ods:*).",
        ["Database:SkipInitialization"] = "A per-application switch set by the installer (the portal must not race the API to create tables); in a shared file it would stop the API too.",
        ["Database:InitializeAndExit"] = "A one-off command line switch of the installer (create the database and exit).",
        ["LicenceCreator:AllowRemoteAccess"] = "Decides who may open the Licence Creator (a supplier application, not part of a customer installation).",
        ["ConfigurationManager:AllowRemoteAccess"] = "Decides who may open the manager itself, so it cannot live inside it.",
        ["LicenceCreator:AllowRemoteAccess"] = "Decides who may open the Licence Creator itself, so it cannot live inside the manager.",
    };

    private static IEnumerable<string> KeysOfOptionsClass(Type optionsType, string section)
    {
        foreach (var property in optionsType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var key = section + ":" + property.Name;
            var propertyType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            if (property.PropertyType.IsClass && property.PropertyType != typeof(string) && !property.PropertyType.IsArray
                && !typeof(System.Collections.IEnumerable).IsAssignableFrom(property.PropertyType))
            {
                foreach (var nested in KeysOfOptionsClass(property.PropertyType, key))
                {
                    yield return nested;
                }
            }
            else if (!typeof(System.Collections.IDictionary).IsAssignableFrom(propertyType) && property.SetMethod is not null)
            {
                yield return key;
            }
        }
    }

    private static string[] KeysMissingFromCatalog(IEnumerable<string> keys)
    {
        return keys
            .Where(key => SettingCatalog.Find(key) is null && !SettingCatalog.IsDynamicSecretKey(key))
            .Where(key => !StaysOutside.Keys.Any(excluded => key.Equals(excluded, StringComparison.OrdinalIgnoreCase)
                                                             || key.StartsWith(excluded + ":", StringComparison.OrdinalIgnoreCase)))
            .Order()
            .ToArray();
    }

    [Fact]
    public void Every_setting_of_every_options_class_is_in_the_catalog()
    {
        var optionsClasses = new (Type Type, string Section)[]
        {
            (typeof(MES.Infrastructure.Seeding.SeedOptions), "Seed"),
            (typeof(MES.Infrastructure.Seeding.DatabaseOptions), "Database"),
            (typeof(MES.Notification.SmtpOptions), "Notification:Smtp"),
            (typeof(MES.Analytics.AnalyticsOptions), "Analytics"),
            (typeof(MES.Deployment.DeploymentSettings), "Deployment"),
            (typeof(MES.ReasonCodes.ReasonCodeOptions), "ReasonCodes"),
            (typeof(MES.Warehouse.InventoryOptions), "Inventory"),
            (typeof(MES.Production.ProductionOptions), "Production"),
            (typeof(MES.Quality.QualityOptions), "Quality"),
            (typeof(MES.Maintenance.MaintenanceOptions), "Maintenance"),
            (typeof(MES.Integration.IntegrationOptions), "Integration"),
            (typeof(MES.ProcessEngine.ProcessEngineOptions), "ProcessEngine"),
            (typeof(MES.RuleEngine.RuleEngineOptions), "RuleEngine"),
            (typeof(MES.MachineIntegration.Services.MachineIntegrationOptions), "MachineIntegration"),
            (typeof(MES.EdgeGateway.EdgeGatewayOptions), "EdgeGateway"),
        };

        var missing = KeysMissingFromCatalog(optionsClasses.SelectMany(entry => KeysOfOptionsClass(entry.Type, entry.Section)));

        missing.ShouldBeEmpty("Add these to SettingCatalog (or to StaysOutside with a reason): " + string.Join(", ", missing));
    }

    [Theory]
    [InlineData("MES.API")]
    [InlineData("MES.Web")]
    [InlineData("MES.ProcessBuilder")]
    [InlineData("MES.GlobalProcessManager")]
    [InlineData("MES.EdgeGateway")]
    public void Every_value_in_an_appsettings_file_is_a_setting_of_the_manager(string project)
    {
        var path = Path.Combine(TemporaryConfigurationDirectory.FindRepositoryRoot(), "src", project, "appsettings.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var keys = new List<string>();
        CollectLeafKeys(document.RootElement, "", keys);

        var missing = KeysMissingFromCatalog(keys.Where(key => key != "AllowedHosts" || SettingCatalog.Find(key) is null));

        missing.ShouldBeEmpty($"{project}/appsettings.json has values the manager does not know: " + string.Join(", ", missing));
    }

    [Theory]
    [InlineData("MES.API")]
    [InlineData("MES.Web")]
    public void The_checked_in_development_files_hold_no_passwords_or_keys(string project)
    {
        var path = Path.Combine(TemporaryConfigurationDirectory.FindRepositoryRoot(), "src", project, "appsettings.Development.json");
        var text = File.ReadAllText(path);

        text.ShouldNotContain("Password=", Case.Insensitive);
        text.ShouldNotContain("SigningKey", Case.Insensitive);
        text.ShouldNotContain("AdminPassword", Case.Insensitive);
    }

    [Fact]
    public void Every_configuration_key_written_in_the_code_is_a_setting_of_the_manager()
    {
        var sourceRoot = Path.Combine(TemporaryConfigurationDirectory.FindRepositoryRoot(), "src");
        var foundKeys = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        var files = Directory.EnumerateFiles(sourceRoot, "*.*", SearchOption.AllDirectories)
            .Where(path => (path.EndsWith(".cs") || path.EndsWith(".razor"))
                           && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                           && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                           && !path.Contains("MES.Configuration"));
        foreach (var file in files)
        {
            foreach (Match match in ConfigurationKeyPattern().Matches(File.ReadAllText(file)))
            {
                foundKeys.Add(match.Groups["key"].Value);
            }
        }

        // A key may name a whole section (GetSection("Security:Password")): it counts when settings exist below it.
        var missing = KeysMissingFromCatalog(foundKeys.Where(key =>
                !SettingCatalog.AllSettings.Any(setting => setting.Key.StartsWith(key + ":", StringComparison.OrdinalIgnoreCase))))
            .ToArray();

        missing.ShouldBeEmpty("These keys are read in code but are not settings of the manager: " + string.Join(", ", missing));
    }

    [Fact]
    public void Everything_that_stays_outside_has_a_reason()
    {
        StaysOutside.ShouldAllBe(entry => entry.Value.Length > 10);
    }

    private static void CollectLeafKeys(JsonElement element, string prefix, List<string> keys)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                CollectLeafKeys(property.Value, prefix.Length == 0 ? property.Name : prefix + ":" + property.Name, keys);
            }
        }
        else
        {
            keys.Add(prefix);
        }
    }
}
