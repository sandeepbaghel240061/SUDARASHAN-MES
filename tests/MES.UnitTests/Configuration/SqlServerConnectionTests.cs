using MES.Configuration;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace MES.UnitTests.Configuration;

/// <summary>
/// Runs against a real Microsoft SQL Server. Set MES_TEST_SQLSERVER_HOST (for example "localhost,1433"),
/// MES_TEST_SQLSERVER_USER and MES_TEST_SQLSERVER_PASSWORD; without them the tests are skipped. The tests only read.
/// </summary>
public class SqlServerConnectionTests
{
    private static (string Host, string User, string Password)? ServerFromEnvironment()
    {
        var host = Environment.GetEnvironmentVariable("MES_TEST_SQLSERVER_HOST");
        var user = Environment.GetEnvironmentVariable("MES_TEST_SQLSERVER_USER");
        var password = Environment.GetEnvironmentVariable("MES_TEST_SQLSERVER_PASSWORD");
        return string.IsNullOrEmpty(host) || string.IsNullOrEmpty(user) || string.IsNullOrEmpty(password) ? null : (host, user, password);
    }

    [Fact]
    public async Task The_manager_settings_open_a_real_sql_server_for_both_databases()
    {
        var server = ServerFromEnvironment();
        Assert.SkipUnless(server is not null, "No SQL Server configured in MES_TEST_SQLSERVER_*.");

        using var directory = new TemporaryConfigurationDirectory();
        var state = directory.Store.Load();
        state.Variables["AppAddress"] = server!.Value.Host;
        state.Set("Database:Provider", "SqlServer");
        foreach (var (name, database) in new[] { ("Pds", "master"), ("Ods", "tempdb") })
        {
            state.Set($"DatabaseConnections:{name}:Server", "${AppAddress}");
            state.Set($"DatabaseConnections:{name}:Database", database);
            state.Set($"DatabaseConnections:{name}:UserName", server.Value.User);
            state.Set($"DatabaseConnections:{name}:Password", server.Value.Password);
            state.Set($"DatabaseConnections:{name}:TrustServerCertificate", "true");
        }
        directory.Store.Save(state, "tester");

        var provider = new ServiceCollection().AddMesConfigurationManagement(directory.Locations).BuildServiceProvider();
        var runner = provider.GetRequiredService<ConnectionTestRunner>();
        var effectiveValues = directory.Store.Load().ToEffectiveValues();

        var pdsResult = await runner.RunAsync("pds", effectiveValues, "", CancellationToken.None);
        var odsResult = await runner.RunAsync("ods", effectiveValues, "", CancellationToken.None);

        pdsResult.Succeeded.ShouldBeTrue(pdsResult.Message);
        pdsResult.Details.ShouldContain(detail => detail.StartsWith("Version: 16."));
        odsResult.Succeeded.ShouldBeTrue(odsResult.Message);

        // The connection strings that the applications receive also work.
        var configuration = new ConfigurationBuilder().AddMesSharedConfiguration(directory.Locations).Build();
        await using var connection = new SqlConnection(configuration.GetConnectionString("MesArchive"));
        await connection.OpenAsync();
        connection.Database.ShouldBe("tempdb");
    }

    [Fact]
    public async Task A_wrong_sql_server_password_is_reported_without_showing_it()
    {
        var server = ServerFromEnvironment();
        Assert.SkipUnless(server is not null, "No SQL Server configured in MES_TEST_SQLSERVER_*.");

        using var directory = new TemporaryConfigurationDirectory();
        var provider = new ServiceCollection().AddMesConfigurationManagement(directory.Locations).BuildServiceProvider();
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Database:Provider"] = "SqlServer",
            ["DatabaseConnections:Pds:Server"] = server!.Value.Host,
            ["DatabaseConnections:Pds:UserName"] = server.Value.User,
            ["DatabaseConnections:Pds:Password"] = "WrongPassword-12345",
            ["DatabaseConnections:Pds:TrustServerCertificate"] = "true",
        };

        var result = await provider.GetRequiredService<ConnectionTestRunner>().RunAsync("pds", values, "", CancellationToken.None);

        result.Succeeded.ShouldBeFalse();
        result.Message.ShouldNotContain("WrongPassword-12345");
    }
}
