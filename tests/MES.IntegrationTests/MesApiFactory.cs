using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Npgsql;
using Oracle.ManagedDataAccess.Client;
using Testcontainers.PostgreSql;

namespace MES.IntegrationTests;

/// <summary>
/// Hosts the API in memory against a throw-away PostgreSQL database.
/// Set MES_TEST_CONNECTIONSTRING to use an existing server (a new database is created and dropped);
/// otherwise a PostgreSQL container is started with Testcontainers (requires Docker).
/// Set MES_TEST_ORACLE_CONNECTION (and MES_TEST_ORACLE_ARCHIVE_CONNECTION) to run the same tests against an Oracle
/// server instead. Those two Oracle users must be throw-away users: ALL tables of both users are dropped before the run.
/// Set MES_TEST_PROVIDER=SqlServer (with MES_TEST_CONNECTIONSTRING pointing to a SQL Server, for example
/// "Server=localhost;User Id=sa;Password=...;TrustServerCertificate=true") to run the same tests on Microsoft SQL Server.
/// </summary>
public sealed class MesApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminPassword = "Test#Admin-12345";
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    /// <summary>Folder where Log to file actions of the Machine Integrator write during the tests.</summary>
    public static readonly string IntegratorLogDirectory =
        Path.Combine(Path.GetTempPath(), "mes-it-integrator-" + Guid.NewGuid().ToString("N")[..8]);

    /// <summary>The licence that the API sees during the tests. Tests that change it must restore it (see LicenceApiTests).</summary>
    public TestLicenceProvider TestLicence { get; } = new();
    private static readonly bool UseSqlServer =
        string.Equals(Environment.GetEnvironmentVariable("MES_TEST_PROVIDER"), "SqlServer", StringComparison.OrdinalIgnoreCase);

    private PostgreSqlContainer? _container;
    private string _connectionString = "";
    private string? _serverConnection;
    private string? _databaseName;
    private string _archiveConnectionString = "";
    private string _archiveDatabaseName = "";

    private bool _oracle;

    public async ValueTask InitializeAsync()
    {
        var oracleConnection = Environment.GetEnvironmentVariable("MES_TEST_ORACLE_CONNECTION");
        if (!string.IsNullOrWhiteSpace(oracleConnection))
        {
            _oracle = true;
            _connectionString = oracleConnection;
            _archiveConnectionString = Environment.GetEnvironmentVariable("MES_TEST_ORACLE_ARCHIVE_CONNECTION")
                ?? throw new InvalidOperationException("MES_TEST_ORACLE_ARCHIVE_CONNECTION is required together with MES_TEST_ORACLE_CONNECTION.");
            await DropAllOracleTablesAsync(_connectionString);
            await DropAllOracleTablesAsync(_archiveConnectionString);
            _ = Server;
            return;
        }

        var external = Environment.GetEnvironmentVariable("MES_TEST_CONNECTIONSTRING");
        if (UseSqlServer)
        {
            if (string.IsNullOrWhiteSpace(external))
            {
                throw new InvalidOperationException("Set MES_TEST_CONNECTIONSTRING to a SQL Server connection when MES_TEST_PROVIDER=SqlServer.");
            }
            _serverConnection = external;
            _databaseName = "mes_it_" + Guid.NewGuid().ToString("N")[..12];
            _connectionString = new SqlConnectionStringBuilder(external) { InitialCatalog = _databaseName }.ConnectionString;
            _archiveDatabaseName = "mes_it_ods_" + Guid.NewGuid().ToString("N")[..8];
            _archiveConnectionString = new SqlConnectionStringBuilder(external) { InitialCatalog = _archiveDatabaseName }.ConnectionString;
            _ = Server;
            return;
        }
        if (!string.IsNullOrWhiteSpace(external))
        {
            _serverConnection = external;
            _databaseName = "mes_it_" + Guid.NewGuid().ToString("N")[..12];
            _connectionString = new NpgsqlConnectionStringBuilder(external) { Database = _databaseName }.ConnectionString;
        }
        else
        {
            _container = new PostgreSqlBuilder("postgres:16-alpine").Build();
            await _container.StartAsync();
            _connectionString = _container.GetConnectionString();
        }
        // The historical database (ODS) is a second database on the same server; it is created by the migrations.
        _archiveDatabaseName = "mes_it_ods_" + Guid.NewGuid().ToString("N")[..8];
        _archiveConnectionString = new NpgsqlConnectionStringBuilder(_connectionString) { Database = _archiveDatabaseName }.ConnectionString;
        // Force host start-up (runs migrations and seeding).
        _ = Server;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Mes", _connectionString);
        builder.UseSetting("ConnectionStrings:MesArchive", _archiveConnectionString);
        builder.UseSetting("Database:Provider", _oracle ? "Oracle" : UseSqlServer ? "SqlServer" : "PostgreSql");
        builder.UseSetting("Jwt:SigningKey", "integration-test-signing-key-0123456789-abcdef");
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
        builder.UseSetting("Seed:DemoData", "true");
        // Most tests create orders without a line; the one-order-one-line tests switch the rule on while they run.
        builder.UseSetting("Production:RequireProductionLine", "false");
        builder.UseSetting("Security:LoginRateLimitPerMinute", "1000");
        builder.UseSetting("Security:Lockout:MaxFailedAttempts", "3");
        // Tests post gateway uploads themselves; the background housekeeping would race with the assertions.
        builder.UseSetting("MachineIntegration:RunHousekeeping", "false");
        // Tests deliver outbound messages themselves, to a local receiver (plain http on the loopback address).
        builder.UseSetting("Integration:RunHousekeeping", "false");
        builder.UseSetting("Integration:AllowInsecureHttp", "true");
        builder.UseSetting("Integration:Secrets:TEST_KEY", "integration-test-secret");
        builder.UseSetting("MachineIntegration:AllowSimulatedMachines", "true");
        // Tests run the Machine Integrator action processor themselves, one round at a time.
        builder.UseSetting("MachineIntegration:Integrator:RunProcessor", "false");
        builder.UseSetting("MachineIntegration:Integrator:LogDirectory", IntegratorLogDirectory);
        // The licence is controlled by the tests (a development licence allows everything); see LicenceApiTests.
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<MES.Licensing.ILicenceProvider>();
            services.AddSingleton<MES.Licensing.ILicenceProvider>(TestLicence);
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
        if (_oracle)
        {
            OracleConnection.ClearAllPools();
        }
        if (UseSqlServer && _serverConnection is not null && _databaseName is not null)
        {
            SqlConnection.ClearAllPools();
            await using var sqlConnection = new SqlConnection(_serverConnection);
            await sqlConnection.OpenAsync();
            foreach (var databaseName in new[] { _databaseName, _archiveDatabaseName })
            {
                await using var sqlCommand = sqlConnection.CreateCommand();
                sqlCommand.CommandText =
                    $"IF DB_ID(N'{databaseName}') IS NOT NULL BEGIN ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{databaseName}]; END";
                await sqlCommand.ExecuteNonQueryAsync();
            }
            return;
        }
        if (_serverConnection is not null && _databaseName is not null)
        {
            NpgsqlConnection.ClearAllPools();
            await using var connection = new NpgsqlConnection(_serverConnection);
            await connection.OpenAsync();
            foreach (var databaseName in new[] { _databaseName, _archiveDatabaseName })
            {
                await using var command = new NpgsqlCommand(
                    $"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE)",
                    connection);
                await command.ExecuteNonQueryAsync();
            }
        }
    }

    private static async Task DropAllOracleTablesAsync(string connectionString)
    {
        await using var connection = new OracleConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            BEGIN
              FOR table_row IN (SELECT table_name FROM user_tables) LOOP
                EXECUTE IMMEDIATE 'DROP TABLE "' || table_row.table_name || '" CASCADE CONSTRAINTS PURGE';
              END LOOP;
            END;
            """;
        await command.ExecuteNonQueryAsync();
    }

    public async Task<HttpClient> LoginAsync(string userName = "admin", string? password = null)
    {
        var token = await GetTokenAsync(userName, password ?? AdminPassword);
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public async Task<string> GetTokenAsync(string userName, string password)
    {
        var response = await CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { userName, password }, Json);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        return body.GetProperty("accessToken").GetString()!;
    }
}

[CollectionDefinition(nameof(ApiCollection))]
public sealed class ApiCollection : ICollectionFixture<MesApiFactory>;

public static class HttpExtensions
{
    public static async Task<JsonElement> JsonAsync(this HttpResponseMessage response)
    {
        return await response.Content.ReadFromJsonAsync<JsonElement>(MesApiFactory.Json);
    }

    public static Task<HttpResponseMessage> PostJsonAsync<T>(this HttpClient client, string url, T body)
    {
        return client.PostAsJsonAsync(url, body, MesApiFactory.Json);
    }

    public static Task<HttpResponseMessage> PutJsonAsync<T>(this HttpClient client, string url, T body)
    {
        return client.PutAsJsonAsync(url, body, MesApiFactory.Json);
    }
}

/// <summary>A licence provider for tests: allows everything until a test sets another status.</summary>
public sealed class TestLicenceProvider : MES.Licensing.ILicenceProvider
{
    public static MES.Licensing.LicenceStatus Everything { get; } = MES.Licensing.LicenceEvaluator.Evaluate(
        new MES.Licensing.LicenceEvaluationInput
        {
            NowUtc = DateTimeOffset.UtcNow,
            IsDevelopmentEnvironment = true,
            InstallationId = "MES-TEST",
            TrialStartedUtc = DateTimeOffset.UtcNow,
        });

    public MES.Licensing.LicenceStatus Current { get; set; } = Everything;

    public MES.Licensing.LicenceStatus Reload() => Current;
}
