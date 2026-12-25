using MES.Configuration;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace MES.UnitTests.Configuration;

public class ConfigurationSourceTests
{
    private static SettingsState StateWithDatabaseAndMail(TemporaryConfigurationDirectory directory)
    {
        var state = directory.Store.Load();
        state.Variables["AppAddress"] = "APP01";
        state.Set("Database:Provider", "SqlServer");
        state.Set("DatabaseConnections:Pds:Server", "${AppAddress}");
        state.Set("DatabaseConnections:Pds:Database", "sudarshanPDS");
        state.Set("DatabaseConnections:Pds:UserName", "mes");
        state.Set("DatabaseConnections:Pds:Password", "DbPassword!9");
        state.Set("DatabaseConnections:Ods:Server", "${AppAddress}");
        state.Set("DatabaseConnections:Ods:Database", "SudarshanODS");
        state.Set("DatabaseConnections:Ods:IntegratedSecurity", "true");
        state.Set("MesApi:BaseUrl", "http://${AppAddress}:5101");
        state.Set("Integration:AllowedHosts", "erp.example.com\nplm.example.com");
        state.Set("Notification:Smtp:Password", "MailPassword!1");
        return state;
    }

    [Fact]
    public void The_settings_file_becomes_part_of_the_configuration_of_an_application()
    {
        using var directory = new TemporaryConfigurationDirectory();
        directory.Store.Save(StateWithDatabaseAndMail(directory), "tester");

        var configuration = new ConfigurationBuilder().AddMesSharedConfiguration(directory.Locations).Build();

        configuration["MesApi:BaseUrl"].ShouldBe("http://APP01:5101");
        configuration["Notification:Smtp:Password"].ShouldBe("MailPassword!1");
        configuration["Integration:AllowedHosts:0"].ShouldBe("erp.example.com");
        configuration["Integration:AllowedHosts:1"].ShouldBe("plm.example.com");
        configuration["Variables:AppAddress"].ShouldBe("APP01");
    }

    [Fact]
    public void The_connection_strings_are_built_from_the_separate_fields()
    {
        using var directory = new TemporaryConfigurationDirectory();
        directory.Store.Save(StateWithDatabaseAndMail(directory), "tester");

        var configuration = new ConfigurationBuilder().AddMesSharedConfiguration(directory.Locations).Build();

        var pds = configuration.GetConnectionString("Mes")!;
        pds.ShouldContain("APP01");
        pds.ShouldContain("sudarshanPDS");
        pds.ShouldContain("DbPassword!9");
        var ods = configuration.GetConnectionString("MesArchive")!;
        ods.ShouldContain("SudarshanODS");
        ods.ShouldContain("Integrated Security=True");
        configuration["DatabaseConnections:Pds:Password"].ShouldBeNull("Only the finished connection string is handed to the applications.");
    }

    [Fact]
    public void An_environment_variable_still_wins_over_the_settings_file()
    {
        using var directory = new TemporaryConfigurationDirectory();
        var state = directory.Store.Load();
        state.Set("Seed:TenantCode", "FROMFILE");
        directory.Store.Save(state, "tester");
        Environment.SetEnvironmentVariable("Seed__TenantCode", "FROMENV");
        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Seed:TenantCode"] = "FROMJSON" })
                .AddEnvironmentVariables()
                .AddMesSharedConfiguration(directory.Locations)
                .Build();

            configuration["Seed:TenantCode"].ShouldBe("FROMENV");
        }
        finally
        {
            Environment.SetEnvironmentVariable("Seed__TenantCode", null);
        }
    }

    [Fact]
    public void The_settings_file_wins_over_appsettings()
    {
        using var directory = new TemporaryConfigurationDirectory();
        var state = directory.Store.Load();
        state.Set("Seed:TenantCode", "FROMFILE");
        directory.Store.Save(state, "tester");

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Seed:TenantCode"] = "FROMJSON" })
            .AddMesSharedConfiguration(directory.Locations)
            .Build();

        configuration["Seed:TenantCode"].ShouldBe("FROMFILE");
    }

    [Fact]
    public void Without_a_settings_file_the_configuration_is_untouched()
    {
        using var directory = new TemporaryConfigurationDirectory();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Seed:TenantCode"] = "FROMJSON" })
            .AddMesSharedConfiguration(directory.Locations)
            .Build();

        configuration["Seed:TenantCode"].ShouldBe("FROMJSON");
    }

    [Fact]
    public void A_missing_directory_is_ignored()
    {
        var missing = new ConfigurationLocations(Path.Combine(Path.GetTempPath(), "does-not-exist-" + Guid.NewGuid().ToString("N")));

        var configuration = new ConfigurationBuilder().AddMesSharedConfiguration(missing).Build();

        configuration["Seed:TenantCode"].ShouldBeNull();
    }
}
