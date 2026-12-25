using MES.Configuration;
using MES.Infrastructure;
using MES.Infrastructure.Archive;
using MES.Infrastructure.Persistence;
using MES.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oracle.ManagedDataAccess.Client;
using Shouldly;

namespace MES.UnitTests.Configuration;

public class OracleSupportTests
{
    private const string OracleConnectionString = "User Id=mes;Password=secret;Data Source=localhost:1521/FREEPDB1";

    private static Dictionary<string, string> Values(params (string Key, string Value)[] entries)
    {
        return entries.ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.OrdinalIgnoreCase);
    }

    private static IModel BuildOracleModel<TContext>(Action<DbContextOptionsBuilder<TContext>, string> configure, Func<DbContextOptions<TContext>, TContext> create) where TContext : DbContext
    {
        var optionsBuilder = new DbContextOptionsBuilder<TContext>();
        configure(optionsBuilder, OracleConnectionString);
        using var context = create(optionsBuilder.Options);
        return context.GetService<IDesignTimeModel>().Model;
    }

    [Fact]
    public void An_oracle_connection_string_uses_host_port_and_service_name()
    {
        var values = Values(
            ("Database:Provider", "Oracle"),
            ("DatabaseConnections:Pds:Server", "orahost"),
            ("DatabaseConnections:Pds:Database", "ORCLPDB1"),
            ("DatabaseConnections:Pds:UserName", "mes_pds"),
            ("DatabaseConnections:Pds:Password", "pw"));

        var parsed = new OracleConnectionStringBuilder(ConnectionStringComposer.Compose(values, "Pds")!);

        parsed.DataSource.ShouldBe("orahost:1521/ORCLPDB1");
        parsed.UserID.ShouldBe("mes_pds");

        values["DatabaseConnections:Pds:Port"] = "1522";
        new OracleConnectionStringBuilder(ConnectionStringComposer.Compose(values, "Pds")!).DataSource.ShouldBe("orahost:1522/ORCLPDB1");
    }

    [Fact]
    public void The_history_database_can_use_another_product_than_the_production_database()
    {
        var values = Values(
            ("Database:Provider", "Oracle"),
            ("Database:ArchiveProvider", "PostgreSql"),
            ("DatabaseConnections:Pds:Server", "orahost"),
            ("DatabaseConnections:Pds:Database", "ORCLPDB1"),
            ("DatabaseConnections:Ods:Server", "pghost"),
            ("DatabaseConnections:Ods:Database", "SudarshanODS"));

        ConnectionStringComposer.ProviderOf(values, "Pds").ShouldBe("Oracle");
        ConnectionStringComposer.ProviderOf(values, "Ods").ShouldBe("PostgreSql");
        new Npgsql.NpgsqlConnectionStringBuilder(ConnectionStringComposer.Compose(values, "Ods")!).Host.ShouldBe("pghost");

        values["Database:ArchiveProvider"] = "";
        ConnectionStringComposer.ProviderOf(values, "Ods").ShouldBe("Oracle");
    }

    [Fact]
    public void An_empty_archive_product_in_the_configuration_means_the_same_product_as_production()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = "Oracle",
                ["Database:ArchiveProvider"] = "",
            })
            .Build();

        var options = configuration.GetSection(DatabaseOptions.Section).Get<DatabaseOptions>()!;

        options.Provider.ShouldBe(DatabaseProvider.Oracle);
        options.ArchiveProvider.ShouldBeNull();
        options.EffectiveArchiveProvider.ShouldBe(DatabaseProvider.Oracle);
    }

    [Fact]
    public async Task The_oracle_test_button_reports_a_failure_instead_of_throwing_when_the_server_is_unreachable()
    {
        var values = Values(
            ("Database:Provider", "Oracle"),
            ("DatabaseConnections:Pds:Server", "127.0.0.1"),
            ("DatabaseConnections:Pds:Port", "1"),
            ("DatabaseConnections:Pds:Database", "FREEPDB1"),
            ("DatabaseConnections:Pds:UserName", "mes"),
            ("DatabaseConnections:Pds:Password", "very-secret-password"));
        var runner = new ConnectionTestRunner(new ServiceCollection().AddHttpClient().BuildServiceProvider().GetRequiredService<IHttpClientFactory>());

        var result = await runner.RunAsync("pds", values, "", CancellationToken.None);

        result.Succeeded.ShouldBeFalse();
        result.Message.ShouldNotContain("very-secret-password");
    }

    [Fact]
    public async Task The_oracle_test_button_connects_to_a_real_server_when_one_is_given()
    {
        // Runs only when MES_TEST_ORACLE_CONNECTION points at an Oracle server (as in the integration tests).
        var connection = Environment.GetEnvironmentVariable("MES_TEST_ORACLE_CONNECTION");
        if (string.IsNullOrWhiteSpace(connection))
        {
            return;
        }
        var parsed = new OracleConnectionStringBuilder(connection);
        var hostAndService = parsed.DataSource.Split('/');
        var hostAndPort = hostAndService[0].Split(':');
        var values = Values(
            ("Database:Provider", "Oracle"),
            ("DatabaseConnections:Pds:Server", hostAndPort[0]),
            ("DatabaseConnections:Pds:Port", hostAndPort.Length > 1 ? hostAndPort[1] : "0"),
            ("DatabaseConnections:Pds:Database", hostAndService[1]),
            ("DatabaseConnections:Pds:UserName", parsed.UserID),
            ("DatabaseConnections:Pds:Password", parsed.Password));
        var runner = new ConnectionTestRunner(new ServiceCollection().AddHttpClient().BuildServiceProvider().GetRequiredService<IHttpClientFactory>());

        var result = await runner.RunAsync("pds", values, "", CancellationToken.None);

        result.Succeeded.ShouldBeTrue(result.Message);
        result.Details.ShouldContain(detail => detail.StartsWith("Version:"));
    }

    [Fact]
    public void The_oracle_model_has_no_schemas_and_uses_prefixed_table_names()
    {
        var model = BuildOracleModel<MesDbContext>((builder, connection) =>
            DependencyInjection.ConfigureProvider(builder, DatabaseProvider.Oracle, connection),
            options => new MesDbContext(options));

        var entityTypes = model.GetEntityTypes().Where(entityType => entityType.GetTableName() is not null).ToList();
        entityTypes.ShouldNotBeEmpty();
        entityTypes.ShouldAllBe(entityType => entityType.GetSchema() == null);
        entityTypes.Select(entityType => entityType.GetTableName()!).ShouldContain("production_ProductionOrders");
        model.GetEntityTypes().Where(entityType => entityType.GetTableName() is not null)
            .Select(entityType => entityType.GetTableName()!.Length).Max().ShouldBeLessThanOrEqualTo(128);
    }

    [Fact]
    public void Oracle_text_columns_never_exceed_the_limit_of_a_varchar_column_and_required_texts_accept_the_empty_text()
    {
        var model = BuildOracleModel<MesDbContext>((builder, connection) =>
            DependencyInjection.ConfigureProvider(builder, DatabaseProvider.Oracle, connection),
            options => new MesDbContext(options));

        foreach (var property in model.GetEntityTypes().SelectMany(entityType => entityType.GetProperties()).Where(property => property.ClrType == typeof(string)))
        {
            var isLob = property.GetColumnType() == "NCLOB";
            if (!isLob)
            {
                (property.GetMaxLength() ?? 0).ShouldBeLessThanOrEqualTo(2000, $"{property.DeclaringType.DisplayName()}.{property.Name}");
            }
            if (!property.IsKey() && !property.IsForeignKey())
            {
                // Oracle turns '' into NULL, so a required text column must allow NULL (read back as "").
                property.IsNullable.ShouldBeTrue($"{property.DeclaringType.DisplayName()}.{property.Name}");
            }
        }
    }

    [Fact]
    public void The_oracle_history_model_has_no_schema_either()
    {
        var model = BuildOracleModel<MesArchiveDbContext>((builder, connection) =>
            DependencyInjection.ConfigureArchiveProvider(builder, DatabaseProvider.Oracle, connection),
            options => new MesArchiveDbContext(options));

        model.GetEntityTypes().ShouldAllBe(entityType => entityType.GetSchema() == null);
        model.GetEntityTypes().Select(entityType => entityType.GetTableName()).ShouldContain("archive_TagHistory");
    }

    [Fact]
    public void The_oracle_scripts_replace_filtered_unique_indexes_with_function_based_unique_indexes()
    {
        var root = FindRepositoryRoot();
        foreach (var scriptName in new[] { "migrate-idempotent.sql", "migrate-archive-idempotent.sql" })
        {
            var script = File.ReadAllText(Path.Combine(root, "database", "Scripts", "Oracle", scriptName));
            script.ShouldContain("CREATE TABLE");
            // An Oracle index cannot have a WHERE clause; soft-deleted rows are excluded with CASE WHEN ... THEN column END.
            script.ShouldNotContain("WHERE \"IsDeleted\"");
        }
        File.ReadAllText(Path.Combine(root, "database", "Scripts", "Oracle", "migrate-idempotent.sql"))
            .ShouldContain("CREATE UNIQUE INDEX \"IX_automation_AndonCalls_TenantId_Number\" ON \"automation_AndonCalls\" (CASE WHEN \"IsDeleted\" = 0 THEN \"TenantId\" END");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "SUDARASHAN-MES.sln")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
