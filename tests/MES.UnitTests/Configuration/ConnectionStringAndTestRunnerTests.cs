using System.Net;
using System.Net.Sockets;
using MES.Configuration;
using MES.ConfigurationManager.Services;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace MES.UnitTests.Configuration;

public class ConnectionStringAndTestRunnerTests
{
    private static Dictionary<string, string> Values(params (string Key, string Value)[] entries)
    {
        return entries.ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_postgresql_connection_string_is_built_from_the_fields()
    {
        var values = Values(
            ("Database:Provider", "PostgreSql"),
            ("DatabaseConnections:Pds:Server", "db01"),
            ("DatabaseConnections:Pds:Port", "5433"),
            ("DatabaseConnections:Pds:Database", "mes"),
            ("DatabaseConnections:Pds:UserName", "mesuser"),
            ("DatabaseConnections:Pds:Password", "pw;with=odd chars"));

        var connectionString = ConnectionStringComposer.Compose(values, "Pds")!;
        var parsed = new Npgsql.NpgsqlConnectionStringBuilder(connectionString);

        parsed.Host.ShouldBe("db01");
        parsed.Port.ShouldBe(5433);
        parsed.Database.ShouldBe("mes");
        parsed.Username.ShouldBe("mesuser");
        parsed.Password.ShouldBe("pw;with=odd chars");
    }

    [Fact]
    public void A_sql_server_connection_string_supports_instance_port_and_windows_sign_in()
    {
        var values = Values(
            ("Database:Provider", "SqlServer"),
            ("DatabaseConnections:Ods:Server", "LAPTOP\\SQLEXPRESS"),
            ("DatabaseConnections:Ods:Database", "SudarshanODS"),
            ("DatabaseConnections:Ods:IntegratedSecurity", "true"),
            ("DatabaseConnections:Ods:TrustServerCertificate", "true"));

        var parsed = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ConnectionStringComposer.Compose(values, "Ods")!);

        parsed.DataSource.ShouldBe("LAPTOP\\SQLEXPRESS");
        parsed.InitialCatalog.ShouldBe("SudarshanODS");
        parsed.IntegratedSecurity.ShouldBeTrue();
        parsed.TrustServerCertificate.ShouldBeTrue();

        values["DatabaseConnections:Ods:Port"] = "1444";
        new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ConnectionStringComposer.Compose(values, "Ods")!)
            .DataSource.ShouldBe("LAPTOP\\SQLEXPRESS,1444");
    }

    [Fact]
    public void A_complete_connection_string_wins_and_an_empty_server_gives_none()
    {
        var withOverride = Values(
            ("DatabaseConnections:Pds:Server", "ignored"),
            ("DatabaseConnections:Pds:ConnectionStringOverride", "Host=x;Database=y"));
        ConnectionStringComposer.Compose(withOverride, "Pds").ShouldBe("Host=x;Database=y");

        ConnectionStringComposer.Compose(Values(), "Ods").ShouldBeNull();
    }

    private static ConnectionTestRunner CreateRunner()
    {
        using var directory = new TemporaryConfigurationDirectory();
        var services = new ServiceCollection();
        services.AddMesConfigurationManagement(directory.Locations);
        return services.BuildServiceProvider().GetRequiredService<ConnectionTestRunner>();
    }

    [Fact]
    public async Task A_database_test_that_fails_never_shows_the_password()
    {
        var values = Values(
            ("Database:Provider", "PostgreSql"),
            ("DatabaseConnections:Pds:Server", "127.0.0.1"),
            ("DatabaseConnections:Pds:Port", "1"),
            ("DatabaseConnections:Pds:Database", "x"),
            ("DatabaseConnections:Pds:UserName", "u"),
            ("DatabaseConnections:Pds:Password", "TopSecretPw123"));

        var result = await CreateRunner().RunAsync("pds", values, "", CancellationToken.None);

        result.Succeeded.ShouldBeFalse();
        result.Message.ShouldNotContain("TopSecretPw123");
    }

    [Fact]
    public async Task A_database_test_without_a_server_says_so()
    {
        var result = await CreateRunner().RunAsync("ods", Values(), "", CancellationToken.None);

        result.Succeeded.ShouldBeFalse();
        result.Message.ShouldContain("No server");
    }

    [Fact]
    public async Task The_machine_test_connects_to_an_open_port_and_reports_a_closed_one()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var openPort = ((IPEndPoint)listener.LocalEndpoint).Port;
        try
        {
            var open = await CreateRunner().RunAsync("opcua", Values(), $"opc.tcp://127.0.0.1:{openPort}/server", CancellationToken.None);
            open.Succeeded.ShouldBeTrue();
        }
        finally
        {
            listener.Stop();
        }

        var closed = await CreateRunner().RunAsync("opcua", Values(), $"127.0.0.1:{openPort}", CancellationToken.None);
        closed.Succeeded.ShouldBeFalse();
    }

    [Fact]
    public async Task The_keys_directory_test_writes_and_removes_a_probe_file()
    {
        using var directory = new TemporaryConfigurationDirectory();
        var keysDirectory = Path.Combine(directory.RootDirectory, "probe");

        var result = await CreateRunner().RunAsync("keys", Values(("DataProtection:KeysDirectory", keysDirectory)), "", CancellationToken.None);

        result.Succeeded.ShouldBeTrue();
        Directory.GetFiles(keysDirectory).ShouldBeEmpty();
    }

    [Fact]
    public async Task An_unknown_test_is_reported()
    {
        var result = await CreateRunner().RunAsync("nothing", Values(), "", CancellationToken.None);

        result.Succeeded.ShouldBeFalse();
    }

    [Fact]
    public void Secrets_are_removed_from_error_texts()
    {
        var values = Values(("Jwt:SigningKey", "abcdefgh-secret-12345"));

        ConnectionTestRunner.Scrub("failed with abcdefgh-secret-12345 inside", values).ShouldBe("failed with *** inside");
    }

    [Fact]
    public void Only_requests_from_this_computer_are_accepted_by_default()
    {
        LocalAccessMiddleware.IsLocalRequest(IPAddress.Loopback).ShouldBeTrue();
        LocalAccessMiddleware.IsLocalRequest(IPAddress.IPv6Loopback).ShouldBeTrue();
        LocalAccessMiddleware.IsLocalRequest(IPAddress.Parse("::ffff:127.0.0.1")).ShouldBeTrue();
        LocalAccessMiddleware.IsLocalRequest(IPAddress.Parse("192.168.1.20")).ShouldBeFalse();
        LocalAccessMiddleware.IsLocalRequest(IPAddress.Parse("203.0.113.9")).ShouldBeFalse();
    }
}
