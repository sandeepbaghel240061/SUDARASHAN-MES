using Microsoft.Data.SqlClient;
using Npgsql;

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

        var provider = effectiveValues.TryGetValue("Database:Provider", out var configuredProvider) ? configuredProvider : "PostgreSql";
        var database = Read("Database").Trim();
        var userName = Read("UserName").Trim();
        var password = Read("Password");
        var trustServerCertificate = string.Equals(Read("TrustServerCertificate"), "true", StringComparison.OrdinalIgnoreCase);
        var useWindowsSignIn = string.Equals(Read("IntegratedSecurity"), "true", StringComparison.OrdinalIgnoreCase);
        var port = int.TryParse(Read("Port"), out var parsedPort) ? parsedPort : 0;

        return string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase)
            ? ComposeSqlServer(server, port, database, userName, password, trustServerCertificate, useWindowsSignIn)
            : ComposePostgreSql(server, port, database, userName, password, trustServerCertificate);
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
