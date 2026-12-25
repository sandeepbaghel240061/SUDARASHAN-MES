using System.Diagnostics;
using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using Microsoft.Data.SqlClient;
using Npgsql;
using Oracle.ManagedDataAccess.Client;

namespace MES.Configuration;

/// <summary>The answer of a test button: it worked or not, a sentence, and details (server version, time...).</summary>
public sealed record ConnectionTestResult(bool Succeeded, string Message, IReadOnlyList<string> Details, long ElapsedMilliseconds);

/// <summary>
/// Runs the test buttons of the Configuration Manager against the values on the screen (saved or not). A test only
/// looks and connects; it never changes anything, except that the mail test sends one mail when an address is given.
/// Passwords never appear in an answer.
/// </summary>
public sealed class ConnectionTestRunner(IHttpClientFactory httpClientFactory)
{
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(10);

    public async Task<ConnectionTestResult> RunAsync(
        string testId,
        IReadOnlyDictionary<string, string> effectiveValues,
        string input,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(TestTimeout);
            var result = await DispatchAsync(testId, effectiveValues, input.Trim(), timeoutSource.Token);
            return result with { ElapsedMilliseconds = stopwatch.ElapsedMilliseconds };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Failure($"No answer within {TestTimeout.TotalSeconds:0} seconds.", stopwatch);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return Failure(Scrub(exception.Message, effectiveValues), stopwatch);
        }
    }

    private Task<ConnectionTestResult> DispatchAsync(string testId, IReadOnlyDictionary<string, string> values, string input, CancellationToken cancellationToken)
    {
        return testId switch
        {
            "pds" => TestDatabaseAsync(ConnectionStringComposer.PdsName, values, cancellationToken),
            "ods" => TestDatabaseAsync(ConnectionStringComposer.OdsName, values, cancellationToken),
            "addresses" => TestAddressesAsync(values, cancellationToken),
            "keys" => Task.FromResult(TestDirectory(Value(values, "DataProtection:KeysDirectory"))),
            "smtp" => TestSmtpAsync(values, input, cancellationToken),
            "opcua" => TestTcpTextAsync(input, 4840, cancellationToken),
            "collector" => TestTcpUrlAsync(Value(values, "OpenTelemetry:OtlpEndpoint"), cancellationToken),
            "analytics" => TestHttpAsync(Value(values, "Analytics:PythonService:BaseUrl"), cancellationToken),
            "gateway" => TestHttpAsync(Value(values, "EdgeGateway:ServerUrl").TrimEnd('/') + "/health", cancellationToken),
            "http" => TestHttpAsync(input, cancellationToken),
            _ => Task.FromResult(new ConnectionTestResult(false, $"Unknown test '{testId}'.", [], 0)),
        };
    }

    // ----- databases -----------------------------------------------------------------------------------------------

    private static async Task<ConnectionTestResult> TestDatabaseAsync(string databaseName, IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken)
    {
        var connectionString = ConnectionStringComposer.Compose(values, databaseName);
        if (connectionString is null)
        {
            return new ConnectionTestResult(false, "No server is entered for this database.", [], 0);
        }

        var provider = ConnectionStringComposer.ProviderOf(values, databaseName);
        var details = new List<string>();
        details.Add("Product: " + provider);
        if (string.Equals(provider, "Oracle", StringComparison.OrdinalIgnoreCase))
        {
            var builder = new OracleConnectionStringBuilder(connectionString) { ConnectionTimeout = 8 };
            await using var connection = new OracleConnection(builder.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            details.Add("Server: " + builder.DataSource);
            details.Add("Service: " + connection.ServiceName);
            details.Add("Version: " + connection.ServerVersion);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT USER FROM DUAL";
            details.Add("Signed in as: " + Convert.ToString(await command.ExecuteScalarAsync(cancellationToken)));
            // The user needs the right to create tables when the MES updates the structure at startup.
            command.CommandText = "SELECT COUNT(*) FROM USER_TABLES";
            details.Add("Tables in this schema: " + Convert.ToString(await command.ExecuteScalarAsync(cancellationToken)));
        }
        else if (string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase))
        {
            var builder = new SqlConnectionStringBuilder(connectionString) { ConnectTimeout = 8 };
            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            details.Add("Server: " + builder.DataSource);
            details.Add("Database: " + connection.Database);
            details.Add("Version: " + connection.ServerVersion);
        }
        else
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString) { Timeout = 8 };
            await using var connection = new NpgsqlConnection(builder.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            details.Add("Server: " + builder.Host + (builder.Port != 5432 ? ":" + builder.Port : ""));
            details.Add("Database: " + connection.Database);
            details.Add("Version: " + connection.PostgreSqlVersion);
        }
        return new ConnectionTestResult(true, "Connected.", details, 0);
    }

    // ----- addresses -----------------------------------------------------------------------------------------------

    private async Task<ConnectionTestResult> TestAddressesAsync(IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken)
    {
        var details = new List<string>();
        var allWorked = true;
        foreach (var variableName in new[] { "WebAddress", "AppAddress" })
        {
            var hostName = Value(values, SettingCatalog.VariablesKeyPrefix + variableName);
            if (hostName.Length == 0)
            {
                details.Add($"{variableName}: not set.");
                continue;
            }
            try
            {
                var addresses = await Dns.GetHostAddressesAsync(hostName, cancellationToken);
                details.Add($"{variableName} {hostName}: {string.Join(", ", addresses.Select(address => address.ToString()))}");
            }
            catch (SocketException)
            {
                allWorked = false;
                details.Add($"{variableName} {hostName}: the name cannot be resolved.");
            }
        }

        var apiAddress = Value(values, "MesApi:BaseUrl");
        if (apiAddress.Length > 0)
        {
            var apiResult = await TestHttpAsync(apiAddress.TrimEnd('/') + "/health", cancellationToken);
            details.Add("MES API: " + apiResult.Message);
            allWorked &= apiResult.Succeeded;
        }
        return new ConnectionTestResult(allWorked, allWorked ? "The addresses work." : "At least one address does not work.", details, 0);
    }

    // ----- directory -----------------------------------------------------------------------------------------------

    private static ConnectionTestResult TestDirectory(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return new ConnectionTestResult(false, "No directory is entered. The keys are then kept in memory only.", [], 0);
        }
        Directory.CreateDirectory(directory);
        var probePath = Path.Combine(directory, ".mes-write-test-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(probePath, "test");
        File.Delete(probePath);
        return new ConnectionTestResult(true, "The directory exists and can be written.", [Path.GetFullPath(directory)], 0);
    }

    // ----- mail ----------------------------------------------------------------------------------------------------

    private static async Task<ConnectionTestResult> TestSmtpAsync(IReadOnlyDictionary<string, string> values, string recipient, CancellationToken cancellationToken)
    {
        var host = Value(values, "Notification:Smtp:Host");
        if (host.Length == 0)
        {
            return new ConnectionTestResult(false, "No mail server is entered; e-mail is off.", [], 0);
        }
        var port = int.TryParse(Value(values, "Notification:Smtp:Port"), out var parsedPort) ? parsedPort : 587;

        using var client = new TcpClient();
        await client.ConnectAsync(host, port, cancellationToken);
        var details = new List<string> { $"Connected to {host}:{port}." };
        using (var reader = new StreamReader(client.GetStream(), leaveOpen: true))
        {
            var greeting = await reader.ReadLineAsync(cancellationToken);
            details.Add("Greeting: " + (greeting ?? "(none)"));
        }

        if (recipient.Length > 0)
        {
            using var smtpClient = new SmtpClient(host, port)
            {
                EnableSsl = string.Equals(Value(values, "Notification:Smtp:EnableSsl"), "true", StringComparison.OrdinalIgnoreCase),
                Timeout = (int)TestTimeout.TotalMilliseconds,
            };
            var userName = Value(values, "Notification:Smtp:UserName");
            if (userName.Length > 0)
            {
                smtpClient.Credentials = new NetworkCredential(userName, Value(values, "Notification:Smtp:Password"));
            }
            using var message = new MailMessage(Value(values, "Notification:Smtp:From"), recipient, "SUDARASHAN-MES test mail", "This mail was sent by the Test button of the Configuration Manager.");
            await smtpClient.SendMailAsync(message, cancellationToken);
            details.Add("Test mail sent to " + recipient + ".");
        }
        return new ConnectionTestResult(true, "The mail server answers.", details, 0);
    }

    // ----- network -------------------------------------------------------------------------------------------------

    private static async Task<ConnectionTestResult> TestTcpTextAsync(string hostAndPort, int defaultPort, CancellationToken cancellationToken)
    {
        if (hostAndPort.Length == 0)
        {
            return new ConnectionTestResult(false, "Enter an address first, for example plc01:4840.", [], 0);
        }
        var text = hostAndPort.Replace("opc.tcp://", "", StringComparison.OrdinalIgnoreCase).Split('/')[0];
        var separatorPosition = text.LastIndexOf(':');
        var host = separatorPosition > 0 ? text[..separatorPosition] : text;
        var port = separatorPosition > 0 && int.TryParse(text[(separatorPosition + 1)..], out var parsedPort) ? parsedPort : defaultPort;
        return await ConnectTcpAsync(host, port, cancellationToken);
    }

    private static async Task<ConnectionTestResult> TestTcpUrlAsync(string url, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return new ConnectionTestResult(false, "No address is entered.", [], 0);
        }
        return await ConnectTcpAsync(uri.Host, uri.Port, cancellationToken);
    }

    private static async Task<ConnectionTestResult> ConnectTcpAsync(string host, int port, CancellationToken cancellationToken)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(host, port, cancellationToken);
        return new ConnectionTestResult(true, $"A connection to {host}:{port} could be opened.", [], 0);
    }

    private async Task<ConnectionTestResult> TestHttpAsync(string url, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return new ConnectionTestResult(false, "Enter a web address starting with http:// or https://.", [], 0);
        }
        var httpClient = httpClientFactory.CreateClient("configuration-tests");
        using var response = await httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        var statusText = $"{(int)response.StatusCode} {response.ReasonPhrase}";
        var details = new List<string> { "Address: " + uri.GetLeftPart(UriPartial.Path) };
        if (response.Headers.TryGetValues("X-Mes-Version", out var versionValues))
        {
            details.Add("MES version: " + string.Join(", ", versionValues));
        }
        // Any answer proves that something listens; 5xx means the service itself reports a problem.
        var succeeded = (int)response.StatusCode < 500;
        return new ConnectionTestResult(succeeded, "HTTP " + statusText, details, 0);
    }

    // ----- helpers -------------------------------------------------------------------------------------------------

    private static string Value(IReadOnlyDictionary<string, string> values, string key)
    {
        return values.TryGetValue(key, out var value) ? value : SettingCatalog.Find(key)?.DefaultValue ?? "";
    }

    private static ConnectionTestResult Failure(string message, Stopwatch stopwatch)
    {
        return new ConnectionTestResult(false, message, [], stopwatch.ElapsedMilliseconds);
    }

    /// <summary>Removes every secret value from an error text so that a password never reaches the screen.</summary>
    internal static string Scrub(string message, IReadOnlyDictionary<string, string> effectiveValues)
    {
        var scrubbed = message;
        foreach (var entry in effectiveValues.Where(entry => SettingCatalog.IsSecretKey(entry.Key)))
        {
            if (entry.Value.Length >= 4)
            {
                scrubbed = scrubbed.Replace(entry.Value, "***", StringComparison.Ordinal);
            }
        }
        return scrubbed;
    }
}
