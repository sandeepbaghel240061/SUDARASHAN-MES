using MES.Infrastructure;
using MES.Infrastructure.Archive;
using MES.Infrastructure.Seeding;
using MES.ReportingClient.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Npgsql;

namespace MES.ReportingClientTests;

/// <summary>
/// The Reporting Client reads only the historical database (ODS). These tests create a throw-away ODS database on the
/// server named by MES_TEST_CONNECTIONSTRING (PostgreSQL), fill it, and run the reporting service against it.
/// They are skipped when that variable is not set.
/// </summary>
public sealed class ReportingClientTests : IAsyncLifetime
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid OtherTenantId = Guid.NewGuid();
    private static readonly DateTimeOffset BaseTime = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private string? serverConnection;
    private string databaseName = "";
    private string archiveConnection = "";

    public async ValueTask InitializeAsync()
    {
        serverConnection = Environment.GetEnvironmentVariable("MES_TEST_CONNECTIONSTRING");
        if (string.IsNullOrWhiteSpace(serverConnection) ||
            string.Equals(Environment.GetEnvironmentVariable("MES_TEST_PROVIDER"), "SqlServer", StringComparison.OrdinalIgnoreCase))
        {
            serverConnection = null;
            return;
        }

        databaseName = "mes_it_rc_" + Guid.NewGuid().ToString("N")[..8];
        archiveConnection = new NpgsqlConnectionStringBuilder(serverConnection) { Database = databaseName }.ConnectionString;
        await using var archiveDatabase = CreateContext();
        await archiveDatabase.Database.MigrateAsync();

        // 25 stock movements: five share the same instant, which is the hard case for paging.
        for (var index = 0; index < 25; index++)
        {
            archiveDatabase.InventoryMovements.Add(new InventoryMovementRecord
            {
                Id = Guid.NewGuid(), TenantId = TenantId, Type = index % 2 == 0 ? "GoodsReceipt" : "Issue",
                PlantId = Guid.NewGuid(), MaterialId = Guid.NewGuid(), Quantity = index + 1, UomId = Guid.NewGuid(),
                PostedAtUtc = BaseTime.AddMinutes(index < 5 ? 0 : -index), PostedBy = "tester", ArchivedAtUtc = BaseTime,
            });
        }

        archiveDatabase.InventoryMovements.Add(new InventoryMovementRecord
        {
            Id = Guid.NewGuid(), TenantId = OtherTenantId, Type = "Issue", PlantId = Guid.NewGuid(),
            MaterialId = Guid.NewGuid(), Quantity = 999, UomId = Guid.NewGuid(), PostedAtUtc = BaseTime, PostedBy = "other",
            ArchivedAtUtc = BaseTime,
        });
        await archiveDatabase.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (serverConnection is null)
        {
            return;
        }

        NpgsqlConnection.ClearAllPools();
        await using var connection = new NpgsqlConnection(serverConnection);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE)";
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task Paging_returns_every_row_once_even_when_rows_share_the_same_time()
    {
        Assert.SkipWhen(serverConnection is null, "MES_TEST_CONNECTIONSTRING is not set.");
        await using var archiveDatabase = CreateContext();
        var service = CreateService(archiveDatabase);

        var seenQuantities = new List<decimal>();
        string? cursor = null;
        var pageCount = 0;
        do
        {
            var page = await service.QueryAsync(
                "stock-movements", new ReportRequest(BaseTime.AddDays(-1), BaseTime.AddMinutes(1), 7, cursor, null), CancellationToken.None);
            seenQuantities.AddRange(page.Rows.Select(row => (decimal)row[6]!));
            cursor = page.NextCursor;
            pageCount++;
        }
        while (cursor is not null);

        pageCount.ShouldBe(4);
        seenQuantities.Count.ShouldBe(25);
        seenQuantities.Distinct().Count().ShouldBe(25);
        seenQuantities.ShouldNotContain(999m);
    }

    [Fact]
    public async Task Summary_counts_per_type_inside_the_database_and_is_cached()
    {
        Assert.SkipWhen(serverConnection is null, "MES_TEST_CONNECTIONSTRING is not set.");
        await using var archiveDatabase = CreateContext();
        var service = CreateService(archiveDatabase);
        var request = new ReportRequest(BaseTime.AddDays(-1), BaseTime.AddMinutes(1), null, null, null);

        var summary = await service.SummarizeAsync("stock-movements", request, CancellationToken.None);

        summary.Groups.Single(group => group.Name == "GoodsReceipt").Count.ShouldBe(13);
        summary.Groups.Single(group => group.Name == "Issue").Count.ShouldBe(12);
        (await service.SummarizeAsync("stock-movements", request, CancellationToken.None)).ShouldBeSameAs(summary);
    }

    [Fact]
    public async Task Csv_export_writes_a_header_and_all_rows_in_batches()
    {
        Assert.SkipWhen(serverConnection is null, "MES_TEST_CONNECTIONSTRING is not set.");
        await using var archiveDatabase = CreateContext();
        var service = CreateService(archiveDatabase, exportBatchSize: 100);
        using var output = new MemoryStream();

        await service.WriteCsvAsync(
            "stock-movements", new ReportRequest(BaseTime.AddDays(-1), BaseTime.AddMinutes(1), null, null, null), output, CancellationToken.None);

        var lines = System.Text.Encoding.UTF8.GetString(output.ToArray()).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lines.Length.ShouldBe(26);
    }

    [Fact]
    public async Task Too_long_ranges_and_missing_machine_are_refused()
    {
        Assert.SkipWhen(serverConnection is null, "MES_TEST_CONNECTIONSTRING is not set.");
        await using var archiveDatabase = CreateContext();
        var service = CreateService(archiveDatabase);

        await Should.ThrowAsync<ReportRequestException>(() => service.QueryAsync(
            "stock-movements", new ReportRequest(BaseTime.AddYears(-3), BaseTime, null, null, null), CancellationToken.None));
        await Should.ThrowAsync<ReportRequestException>(() => service.QueryAsync(
            "machine-alarms", new ReportRequest(null, null, null, null, null), CancellationToken.None));
        await Should.ThrowAsync<ReportRequestException>(() => service.QueryAsync(
            "stock-movements", new ReportRequest(null, null, null, "not-a-cursor", null), CancellationToken.None));
    }

    private MesArchiveDbContext CreateContext()
    {
        var contextOptions = new DbContextOptionsBuilder<MesArchiveDbContext>();
        DependencyInjection.ConfigureArchiveProvider(contextOptions, DatabaseProvider.PostgreSql, archiveConnection);
        return new MesArchiveDbContext(contextOptions.Options);
    }

    private static OdsReportService CreateService(MesArchiveDbContext archiveDatabase, int exportBatchSize = 2000)
    {
        var settings = new ReportingClientOptions { TenantId = TenantId, ExportBatchSize = exportBatchSize };
        return new OdsReportService(
            archiveDatabase, new MemoryCache(new MemoryCacheOptions()), Options.Create(settings),
            new FixedTimeProvider(BaseTime));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
