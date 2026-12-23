using System.Text.Json;
using MES.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace MES.IntegrationTests;

/// <summary>
/// Reports read old rows from the historical database (ODS) as well as the live database (PDS). These tests write
/// rows straight into the historical database and then run reports through the REST API.
/// </summary>
[Collection(nameof(ApiCollection))]
public class ArchiveReportApiTests(MesApiFactory factory)
{
    private const string Reporting = "/api/v1/reporting";

    [Fact]
    public async Task Reports_include_archived_stock_movements_quality_measurements_reasons_and_alarms()
    {
        var admin = await factory.LoginAsync();
        var tenantId = await ActiveTenantIdAsync();
        var oneYearAgo = DateTimeOffset.UtcNow.AddYears(-1);
        var marker = "ODS-" + Guid.NewGuid().ToString("N")[..8];
        var machineId = Guid.NewGuid();

        using (var scope = factory.Services.CreateScope())
        {
            var services = scope.ServiceProvider;
            await services.GetRequiredService<IInventoryHistoryArchive>().ArchiveAsync(
            [
                new ArchivedInventoryMovement(
                    Guid.NewGuid(), tenantId, "GoodsReceipt", Guid.NewGuid(), Guid.NewGuid(), null, null, null, null,
                    12.5m, Guid.NewGuid(), null, null, null, null, marker, oneYearAgo, "archive.tester"),
            ]);
            await services.GetRequiredService<IQualityHistoryArchive>().ArchiveAsync(
            [
                new ArchivedQualityMeasurement(
                    Guid.NewGuid(), tenantId, "Inspection", null, null, null, null, null, null, null, null, null,
                    marker, 9.9m, 10.1m, 1, 10.0m, true, null, null, null, true, oneYearAgo, "archive.tester"),
            ]);
            await services.GetRequiredService<IReasonCodeHistoryArchive>().ArchiveAsync(
            [
                new ArchivedReasonUsage(
                    Guid.NewGuid(), tenantId, Guid.NewGuid(), marker, "Archived reason", "Scrap", null, "ScrapReport",
                    oneYearAgo, "archive.tester", null, 3m, null, null, null, null, null, null, null, null, null, null, null),
            ]);
            await services.GetRequiredService<IMachineHistoryArchive>().ArchiveAsync(
                [],
                [],
                [],
                [
                    new ArchivedMachineAlarm(
                        Guid.NewGuid(), tenantId, machineId, Guid.NewGuid(), marker, "Archived alarm", "Warning", "5",
                        oneYearAgo, oneYearAgo.AddMinutes(20), null, null, null),
                ]);
        }

        await AssertArchivedRowAsync(admin, "inventory-movements", "reference", marker, "quantity", 12.5m);
        await AssertArchivedRowAsync(admin, "quality-measurements", "characteristic", marker, "value", 10.0m);
        await AssertArchivedRowAsync(admin, "reason-events", "code", marker, "quantity", 3m);
        await AssertArchivedRowAsync(admin, "machine-alarms", "alarmCode", marker, "durationMinutes", 20m);
    }

    [Fact]
    public async Task The_new_history_datasets_are_listed_and_run_on_the_live_database()
    {
        var admin = await factory.LoginAsync();
        var datasets = await (await admin.GetAsync($"{Reporting}/datasets")).JsonAsync();
        var keys = datasets.EnumerateArray().Select(dataset => dataset.GetProperty("key").GetString()).ToList();
        keys.ShouldContain("inventory-movements");
        keys.ShouldContain("quality-measurements");
        keys.ShouldContain("machine-alarms");
        foreach (var key in new[] { "inventory-movements", "quality-measurements", "machine-alarms", "reason-events", "machine-states" })
        {
            var response = await admin.PostJsonAsync($"{Reporting}/run", new { datasetKey = key, columns = new[] { "source" } });
            response.IsSuccessStatusCode.ShouldBeTrue(key);
        }
    }

    private static async Task AssertArchivedRowAsync(
        HttpClient client, string datasetKey, string filterField, string marker, string valueColumn, decimal expectedValue)
    {
        var request = new
        {
            datasetKey,
            columns = new[] { "source", valueColumn },
            filters = new[] { new { field = filterField, @operator = "Contains", value = marker } },
        };
        var response = await client.PostJsonAsync($"{Reporting}/run", request);
        var body = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{datasetKey}: {body}");
        var result = JsonDocument.Parse(body).RootElement;
        var rows = result.GetProperty("rows");
        rows.GetArrayLength().ShouldBe(1, $"{datasetKey}: {body}");
        rows[0][0].GetString().ShouldBe("archive");
        rows[0][1].GetDecimal().ShouldBe(expectedValue);
    }

    private async Task<Guid> ActiveTenantIdAsync()
    {
        using var scope = factory.Services.CreateScope();
        var tenantScope = scope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
        return (await tenantScope.ActiveTenantIdsAsync()).First();
    }
}
