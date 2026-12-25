using Microsoft.Data.SqlClient;
using Npgsql;
using Oracle.ManagedDataAccess.Client;

namespace MES.Configuration;

/// <summary>Builds the connection strings of the two databases from the separate fields of the Database connections tab.</summary>
public static class ConnectionStringComposer
{
    public const string SectionName = "DatabaseConnections";
    public const string PdsName = "Pds";
    public const string OdsName = "Ods";

    /// <summary>The configuration key that the applications read for each database.</summary>
    public static string ConnectionStringKey(string databaseName)
    {
        return databaseName == OdsName ? "ConnectionStrings:MesArchive" : "ConnectionStrings:Mes";
    }

    /// <summary>
    /// Returns the connection string of one database, or null when nothing is configured for it. A complete connection
    /// string typed by the administrator wins over the separate fields.
    /// </summary>
    public static string? Compose(IReadOnlyDictionary<string, string> effectiveValues, string databaseName)
    {
        string Read(string field) => effectiveValues.TryGetValue($"{SectionName}:{databaseName}:{field}", out var value) ? value : "";

        var completeConnectionString = Read("ConnectionStringOverride");
        if (!string.IsNullOrWhiteSpace(completeConnectionString))
        {
            return completeConnectionString;
        }

        var server = Read("Server").Trim();
        if (server.Length == 0)
        {
            return null;
        }

        var provider = ProviderOf(effectiveValues, databaseName);
        var database = Read("Database").Trim();
        var userName = Read("UserName").Trim();
        var password = Read("Password");
        var trustServerCertificate = string.Equals(Read("TrustServerCertificate"), "true", StringComparison.OrdinalIgnoreCase);
        var useWindowsSignIn = string.Equals(Read("IntegratedSecurity"), "true", StringComparison.OrdinalIgnoreCase);
        var port = int.TryParse(Read("Port"), out var parsedPort) ? parsedPort : 0;

        if (string.Equals(provider, "Oracle", StringComparison.OrdinalIgnoreCase))
        {
            return ComposeOracle(server, port, database, userName, password);
        }
        return string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase)
            ? ComposeSqlServer(server, port, database, userName, password, trustServerCertificate, useWindowsSignIn)
            : ComposePostgreSql(server, port, database, userName, password, trustServerCertificate);
    }

    /// <summary>
    /// The database product of one database: the history database may use its own product (Database:ArchiveProvider);
    /// when that is empty it uses the product of the production database.
    /// </summary>
    public static string ProviderOf(IReadOnlyDictionary<string, string> effectiveValues, string databaseName)
    {
        var production = effectiveValues.TryGetValue("Database:Provider", out var configuredProvider) && configuredProvider.Length > 0
            ? configuredProvider
            : "PostgreSql";
        if (databaseName == OdsName
            && effectiveValues.TryGetValue("Database:ArchiveProvider", out var archiveProvider)
            && !string.IsNullOrWhiteSpace(archiveProvider))
        {
            return archiveProvider;
        }
        return production;
    }

    /// <summary>Oracle connects to a service name: Data Source=host:port/service.</summary>
    private static string ComposeOracle(string server, int port, string serviceName, string userName, string password)
    {
        var builder = new OracleConnectionStringBuilder
        {
            DataSource = $"{server}:{(port > 0 ? port : 1521)}/{serviceName}",
            UserID = userName,
            Password = password,
        };
        return builder.ConnectionString;
    }

    private static string ComposePostgreSql(string server, int port, string database, string userName, string password, bool trustServerCertificate)
    {
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = server,
            Database = database,
            Username = userName,
            Password = password,
        };
        if (port > 0)
        {
            builder.Port = port;
        }
        if (trustServerCertificate)
        {
            builder.SslMode = SslMode.Prefer;
        }
        return builder.ConnectionString;
    }

    private static string ComposeSqlServer(string server, int port, string database, string userName, string password, bool trustServerCertificate, bool useWindowsSignIn)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = port > 0 ? $"{server},{port}" : server,
            InitialCatalog = database,
            TrustServerCertificate = trustServerCertificate,
            MultipleActiveResultSets = true,
        };
        if (useWindowsSignIn)
        {
            builder.IntegratedSecurity = true;
        }
        else
        {
            builder.UserID = userName;
            builder.Password = password;
        }
        return builder.ConnectionString;
    }
}
