using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>End-to-end checks of Phase 10 (reporting, analytics, digital twin) through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class ReportingAnalyticsApiTests(MesApiFactory factory)
{
    private const string Reporting = "/api/v1/reporting";
    private const string Analytics = "/api/v1/analytics";
    private const string Production = "/api/v1/production";

    [Fact]
    public async Task A_report_over_production_orders_filters_groups_exports_and_is_saved()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "rep.planner", "ProductionPlanner");
        await TestUsers.CreateAsync(admin, "rep.qm", "QualityManager");
        await TestUsers.CreateAsync(admin, "rep.operator", "Operator");
        await TestUsers.CreateAsync(admin, "rep.supervisor", "ProductionSupervisor");
        var planner = await factory.LoginAsync("rep.planner", TestUsers.Password);
        var qualityManager = await factory.LoginAsync("rep.qm", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("rep.operator", TestUsers.Password);
        var supervisor = await factory.LoginAsync("rep.supervisor", TestUsers.Password);
        var (product, _, plant, _) = await ProductionApiTests.SetUpProductAsync(admin, qualityManager, "REP");

        await Ok(planner.PostJsonAsync($"{Production}/orders", new { productId = product, plantId = plant, quantity = 10, batchNumber = "REP-1" }));
        await Ok(planner.PostJsonAsync($"{Production}/orders", new { productId = product, plantId = plant, quantity = 30, batchNumber = "REP-2" }));

        // Operators have no reporting permission; supervisors may report but only on subjects they may read.
        (await operatorClient.GetAsync($"{Reporting}/datasets")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var datasets = await Ok(supervisor.GetAsync($"{Reporting}/datasets"));
        datasets.EnumerateArray().Select(dataset => dataset.GetProperty("key").GetString()).ShouldContain("production-orders");

        // A plain report: filter on the product, sort by quantity.
        var plain = new
        {
            datasetKey = "production-orders",
            columns = new[] { "number", "productCode", "quantity", "status" },
            filters = new[] { new { field = "batchNumber", @operator = "StartsWith", value = "REP-" } },
            sortField = "quantity",
            sortDescending = true,
            groupBy = Array.Empty<string>(),
            aggregates = Array.Empty<object>(),
        };
        var result = await Ok(supervisor.PostJsonAsync($"{Reporting}/run", plain));
        result.GetProperty("rows").GetArrayLength().ShouldBe(2);
        result.GetProperty("rows")[0][2].GetDecimal().ShouldBe(30m);
        result.GetProperty("rows")[1][2].GetDecimal().ShouldBe(10m);
        result.GetProperty("columns").GetArrayLength().ShouldBe(4);

        // A grouped report: total quantity per status.
        var grouped = new
        {
            datasetKey = "production-orders",
            columns = Array.Empty<string>(),
            filters = new[] { new { field = "batchNumber", @operator = "StartsWith", value = "REP-" } },
            groupBy = new[] { "status" },
            aggregates = new object[]
            {
                new { function = "Count" },
                new { function = "Sum", field = "quantity" },
            },
        };
        var groupedResult = await Ok(supervisor.PostJsonAsync($"{Reporting}/run", grouped));
        groupedResult.GetProperty("rows").GetArrayLength().ShouldBe(1);
        groupedResult.GetProperty("rows")[0][1].GetDecimal().ShouldBe(2m);
        groupedResult.GetProperty("rows")[0][2].GetDecimal().ShouldBe(40m);

        // A report cannot name a field the dataset does not have, and cannot use another dataset's field.
        var unknownField = await supervisor.PostJsonAsync(
            $"{Reporting}/run",
            new { datasetKey = "production-orders", columns = new[] { "passwordHash" } });
        unknownField.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await supervisor.PostJsonAsync($"{Reporting}/run", new { datasetKey = "users" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        // CSV export.
        var export = await supervisor.PostJsonAsync($"{Reporting}/export", plain);
        export.StatusCode.ShouldBe(HttpStatusCode.OK);
        export.Content.Headers.ContentType!.MediaType.ShouldBe("text/csv");
        var csv = await export.Content.ReadAsStringAsync();
        csv.ShouldContain("Order,Product,Quantity,Status");
        csv.ShouldContain("30");

        // Excel export: a real .xlsx workbook (a zip file) with the same headings.
        var excelExport = await supervisor.PostJsonAsync($"{Reporting}/export-excel", plain);
        excelExport.StatusCode.ShouldBe(HttpStatusCode.OK);
        excelExport.Content.Headers.ContentType!.MediaType.ShouldBe("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        var workbookBytes = await excelExport.Content.ReadAsByteArrayAsync();
        workbookBytes[0].ShouldBe((byte)'P');
        workbookBytes[1].ShouldBe((byte)'K');

        // PDF export.
        var pdfExport = await supervisor.PostJsonAsync($"{Reporting}/export-pdf", plain);
        pdfExport.StatusCode.ShouldBe(HttpStatusCode.OK);
        pdfExport.Content.Headers.ContentType!.MediaType.ShouldBe("application/pdf");
        var pdfText = System.Text.Encoding.Latin1.GetString(await pdfExport.Content.ReadAsByteArrayAsync());
        pdfText.ShouldStartWith("%PDF-1.4");
        pdfText.ShouldContain("(Order)");
        pdfText.TrimEnd().ShouldEndWith("%%EOF");

        // Saving needs reporting.design (the supervisor can only run reports); the engineer's private report is private.
        (await supervisor.PostJsonAsync(
            $"{Reporting}/saved",
            new { code = "REP-A", name = "A", specification = plain, isShared = true })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var saved = await Ok(admin.PostJsonAsync(
            $"{Reporting}/saved",
            new { code = "REP-SHARED", name = "Orders by status", specification = grouped, isShared = true }));
        var sharedId = saved.GetProperty("id").GetGuid();
        var privateReport = await Ok(admin.PostJsonAsync(
            $"{Reporting}/saved",
            new { code = "REP-PRIVATE", name = "Only mine", specification = plain, isShared = false }));
        var privateId = privateReport.GetProperty("id").GetGuid();
        (await admin.PostJsonAsync(
            $"{Reporting}/saved",
            new { code = "REP-SHARED", name = "Again", specification = plain, isShared = false })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await admin.PostJsonAsync(
            $"{Reporting}/saved",
            new { code = "REP-BAD", name = "Bad", specification = new { datasetKey = "production-orders", columns = new[] { "nope" } }, isShared = false }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var visibleToSupervisor = await Ok(supervisor.GetAsync($"{Reporting}/saved"));
        var codes = visibleToSupervisor.EnumerateArray().Select(report => report.GetProperty("code").GetString()).ToList();
        codes.ShouldContain("REP-SHARED");
        codes.ShouldNotContain("REP-PRIVATE");
        (await supervisor.GetAsync($"{Reporting}/saved/{privateId}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var rerun = await Ok(supervisor.PostAsync($"{Reporting}/saved/{sharedId}/run", null));
        rerun.GetProperty("rows")[0][2].GetDecimal().ShouldBe(40m);

        // Only the owner changes or deletes a report.
        (await supervisor.DeleteAsync($"{Reporting}/saved/{sharedId}")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.DeleteAsync($"{Reporting}/saved/{privateId}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.GetAsync($"{Reporting}/saved/{privateId}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Kpis_series_forecast_anomalies_and_the_digital_twin_work_and_respect_permissions()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "ana.operator", "Operator");
        await TestUsers.CreateAsync(admin, "ana.auditor", "Auditor");
        var operatorClient = await factory.LoginAsync("ana.operator", TestUsers.Password);
        var auditor = await factory.LoginAsync("ana.auditor", TestUsers.Password);

        (await operatorClient.GetAsync($"{Analytics}/kpis")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await operatorClient.GetAsync($"{Analytics}/digital-twin")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var status = await Ok(auditor.GetAsync($"{Analytics}/status"));
        status.GetProperty("pythonConfigured").GetBoolean().ShouldBeFalse();

        (await auditor.GetAsync($"{Analytics}/kpis")).StatusCode.ShouldBe(HttpStatusCode.OK);
        var kpis = await Ok(admin.GetAsync($"{Analytics}/kpis"));
        kpis.GetProperty("production").GetProperty("ordersCompleted").GetInt32().ShouldBeGreaterThanOrEqualTo(0);
        kpis.GetProperty("quality").GetProperty("openNonconformances").GetInt32().ShouldBeGreaterThanOrEqualTo(0);
        (await admin.GetAsync($"{Analytics}/kpis?from=2026-02-01T00:00:00Z&to=2026-01-01T00:00:00Z")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var metrics = await Ok(admin.GetAsync($"{Analytics}/metrics"));
        metrics.GetArrayLength().ShouldBe(6);
        foreach (var metric in metrics.EnumerateArray())
        {
            var key = metric.GetProperty("key").GetString();
            var series = await Ok(admin.GetAsync($"{Analytics}/series/{key}?days=14"));
            series.GetProperty("points").GetArrayLength().ShouldBe(14);
            var forecast = await Ok(admin.GetAsync($"{Analytics}/forecast/{key}?historyDays=30&horizonDays=5"));
            forecast.GetProperty("forecast").GetArrayLength().ShouldBe(5);
            forecast.GetProperty("engineUsed").GetString()!.ShouldStartWith("built-in");
            forecast.GetProperty("forecast")[0].GetProperty("lower").GetDouble().ShouldBeGreaterThanOrEqualTo(0);
            var anomalies = await Ok(admin.GetAsync($"{Analytics}/anomalies/{key}?historyDays=30"));
            anomalies.GetProperty("points").GetArrayLength().ShouldBe(30);
        }
        (await admin.GetAsync($"{Analytics}/series/not-a-metric")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        // The Python engine was asked for explicitly but is not configured.
        (await admin.GetAsync($"{Analytics}/forecast/andon-calls?engine=Python")).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var twin = await Ok(admin.GetAsync($"{Analytics}/digital-twin"));
        twin.GetProperty("plants").ValueKind.ShouldBe(JsonValueKind.Array);
        twin.GetProperty("machineCount").GetInt32().ShouldBeGreaterThanOrEqualTo(0);
    }

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new ShouldAssertException($"{(int)response.StatusCode} {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: {body}");
        }
        return await response.JsonAsync();
    }
}
