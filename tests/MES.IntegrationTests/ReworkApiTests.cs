using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>Rework and repair through the REST API: report, decide, steps, re-inspection with attempt limit, permissions.</summary>
[Collection(nameof(ApiCollection))]
public class ReworkApiTests(MesApiFactory factory)
{
    private const string Rework = "/api/v1/rework";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    [Fact]
    public async Task A_defective_unit_is_reworked_failed_once_reinspected_and_finally_scrapped()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "rwk.operator", "Operator");
        await TestUsers.CreateAsync(admin, "rwk.supervisor", "ProductionSupervisor");
        await TestUsers.CreateAsync(admin, "rwk.inspector", "QualityInspector");
        var operatorClient = await factory.LoginAsync("rwk.operator", TestUsers.Password);
        var supervisor = await factory.LoginAsync("rwk.supervisor", TestUsers.Password);
        var inspector = await factory.LoginAsync("rwk.inspector", TestUsers.Password);

        // validation and permission
        (await operatorClient.PostJsonAsync(Rework, new { problemDescription = "", quantity = 1 })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await operatorClient.PostJsonAsync(Rework, new { problemDescription = "Scratch", quantity = 1, serialNumber = "NO-SUCH-SERIAL" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var reported = await Ok(operatorClient.PostJsonAsync(Rework, new { problemDescription = "Bore too small", quantity = 3, maximumAttempts = 2 }));
        var id = reported.GetProperty("id").GetGuid();
        reported.GetProperty("status").GetString().ShouldBe("Open");
        reported.GetProperty("number").GetString()!.ShouldStartWith("RWK-");

        (await operatorClient.PostJsonAsync($"{Rework}/{id}/decision", new { disposition = "Rework", steps = new[] { "Re-bore" } }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await supervisor.PostJsonAsync($"{Rework}/{id}/decision", new { disposition = "UseAsIs" }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            var decided = await Ok(supervisor.PostJsonAsync($"{Rework}/{id}/decision", new { disposition = "Rework", steps = new[] { "Re-bore", "Clean" } }));
            decided.GetProperty("status").GetString().ShouldBe("InProgress");
            var steps = decided.GetProperty("steps").EnumerateArray().Where(step => step.GetProperty("attemptNumber").GetInt32() == attempt).ToList();
            steps.Count.ShouldBe(2);
            (await operatorClient.PostJsonAsync($"{Rework}/{id}/steps/{steps[1].GetProperty("id").GetGuid()}/complete", new { }))
                .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            await Ok(operatorClient.PostJsonAsync($"{Rework}/{id}/steps/{steps[0].GetProperty("id").GetGuid()}/complete", new { }));
            var waiting = await Ok(operatorClient.PostJsonAsync($"{Rework}/{id}/steps/{steps[1].GetProperty("id").GetGuid()}/complete", new { resultNotes = "done" }));
            waiting.GetProperty("status").GetString().ShouldBe("AwaitingReinspection");

            (await operatorClient.PostJsonAsync($"{Rework}/{id}/reinspection", new { passed = false })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            var result = await Ok(inspector.PostJsonAsync($"{Rework}/{id}/reinspection", new { passed = false, notes = "still small" }));
            result.GetProperty("status").GetString().ShouldBe(attempt == 1 ? "Open" : "Scrapped");
        }

        var summary = await Ok(operatorClient.GetAsync($"{Rework}/summary"));
        summary.GetProperty("scrapped").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
        summary.GetProperty("withMoreThanOneAttempt").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
        var list = await Ok(operatorClient.GetAsync($"{Rework}?status=Scrapped"));
        list.GetProperty("items").EnumerateArray().Any(item => item.GetProperty("id").GetGuid() == id).ShouldBeTrue();
    }

    [Fact]
    public async Task A_passed_reinspection_completes_the_order_and_cancel_closes_an_open_one()
    {
        var admin = await factory.LoginAsync();
        var created = await Ok(admin.PostJsonAsync(Rework, new { problemDescription = "Burr", quantity = 1 }));
        var id = created.GetProperty("id").GetGuid();
        await Ok(admin.PostJsonAsync($"{Rework}/{id}/decision", new { disposition = "Repair", steps = new[] { "Deburr" } }));
        var decided = await Ok(admin.GetAsync($"{Rework}/{id}"));
        var stepId = decided.GetProperty("steps")[0].GetProperty("id").GetGuid();
        await Ok(admin.PostJsonAsync($"{Rework}/{id}/steps/{stepId}/complete", new { }));
        var done = await Ok(admin.PostJsonAsync($"{Rework}/{id}/reinspection", new { passed = true }));
        done.GetProperty("status").GetString().ShouldBe("Completed");

        var second = await Ok(admin.PostJsonAsync(Rework, new { problemDescription = "Reported twice", quantity = 1 }));
        var cancelled = await Ok(admin.PostJsonAsync($"{Rework}/{second.GetProperty("id").GetGuid()}/cancel", new { reason = "duplicate" }));
        cancelled.GetProperty("status").GetString().ShouldBe("Cancelled");
    }

    [Fact]
    public async Task Scrapping_a_serial_number_that_is_in_stock_takes_it_out_of_the_stock_ledger()
    {
        var admin = await factory.LoginAsync();
        var eachUnit = await ProductionApiTests.Unit(admin, "EA");
        var serialMaterial = await ProductionApiTests.Material(admin, "RWK-SCRAP-PUMP", "FinishedGood", eachUnit, isLotControlled: false, isSerialControlled: true);
        await Ok(admin.PostJsonAsync($"/api/v1/master-data/materials/{serialMaterial}/status", new { status = "Active" }));
        var warehouse = await Org.FindAsync(admin, "RM01");
        var location = (await Ok(admin.PostJsonAsync(
            "/api/v1/organization/storage-locations",
            new { level = "StorageLocation", parentId = warehouse, code = "RWK-STORE", name = "RWK-STORE", storageLocationType = "Bin" })))
            .GetProperty("id").GetGuid();
        await Ok(admin.PostJsonAsync(
            "/api/v1/inventory/receipts",
            new { materialId = serialMaterial, storageLocationId = location, quantity = 1, serialNumbers = new[] { "RWK-S1" } }));

        var reported = await Ok(admin.PostJsonAsync(Rework, new { problemDescription = "Cracked housing", quantity = 1, serialNumber = "RWK-S1" }));
        var id = reported.GetProperty("id").GetGuid();
        var decided = await Ok(admin.PostJsonAsync($"{Rework}/{id}/decision", new { disposition = "Scrap", notes = "Cannot be repaired" }));
        decided.GetProperty("status").GetString().ShouldBe("Scrapped");

        var serials = await Ok(admin.GetAsync($"/api/v1/inventory/serial-numbers?materialId={serialMaterial}"));
        serials.GetProperty("items")[0].GetProperty("status").GetString().ShouldBe("Scrapped");
        var movements = await Ok(admin.GetAsync($"/api/v1/inventory/movements?materialId={serialMaterial}"));
        movements.EnumerateArray().Any(row => row.GetProperty("type").GetString() == "Scrap").ShouldBeTrue();
    }
}
