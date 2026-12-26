using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>Operations cockpit, containment cases and compliance reports through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class OperationsApiTests(MesApiFactory factory)
{
    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    [Fact]
    public async Task A_containment_case_blocks_the_lot_and_closes_when_all_actions_are_done()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "ops.store", "StoreKeeper");
        await TestUsers.CreateAsync(admin, "ops.quality", "QualityManager");
        await TestUsers.CreateAsync(admin, "ops.operator", "Operator");
        await TestUsers.CreateAsync(admin, "ops.auditor", "Auditor");
        var store = await factory.LoginAsync("ops.store", TestUsers.Password);
        var quality = await factory.LoginAsync("ops.quality", TestUsers.Password);
        var worker = await factory.LoginAsync("ops.operator", TestUsers.Password);
        var auditor = await factory.LoginAsync("ops.auditor", TestUsers.Password);

        var kilogram = await ProductionApiTests.Unit(admin, "KG");
        var resin = await ProductionApiTests.Material(admin, "OPS-RESIN", "RawMaterial", kilogram, isLotControlled: true);
        await Ok(admin.PostJsonAsync($"/api/v1/master-data/materials/{resin}/status", new { status = "Active" }));
        var warehouse = await Org.FindAsync(admin, "RM01");
        var receiving = (await Ok(admin.PostJsonAsync("/api/v1/organization/storage-locations",
            new { level = "StorageLocation", parentId = warehouse, code = "OPS-RCV", name = "OPS-RCV", storageLocationType = "Staging" }))).GetProperty("id").GetGuid();
        var delivery = await Ok(store.PostJsonAsync("/api/v1/wms/deliveries", new
        {
            deliveryNumber = "OPS-D1",
            receivingLocationId = receiving,
            lines = new[] { new { materialId = resin, expectedQuantity = 50 } },
        }));
        var deliveryId = delivery.GetProperty("id").GetGuid();
        var lineId = delivery.GetProperty("lines")[0].GetProperty("id").GetGuid();
        await Ok(store.PostJsonAsync($"/api/v1/wms/deliveries/{deliveryId}/lines/{lineId}/receive", new { quantity = 20, lotNumber = "OPS-LOT-1", releaseOnReceipt = true }));

        // the operator may look at the cockpit but not open cases
        (await worker.PostJsonAsync("/api/v1/containment", new { title = "x", reason = "y" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var cockpit = await Ok(worker.GetAsync("/api/v1/cockpit"));
        cockpit.GetProperty("tiles").GetArrayLength().ShouldBeGreaterThan(0);

        var created = await Ok(quality.PostJsonAsync("/api/v1/containment", new { title = "Suspect resin", reason = "Contamination found", materialCode = "OPS-RESIN", lotNumber = "OPS-LOT-1" }));
        var caseId = created.GetProperty("id").GetGuid();
        created.GetProperty("status").GetString().ShouldBe("Open");
        created.GetProperty("actions").GetArrayLength().ShouldBe(1);
        var blockActionId = created.GetProperty("actions")[0].GetProperty("id").GetGuid();

        // closing is refused while actions are open
        (await quality.PostJsonAsync($"/api/v1/containment/{caseId}/close", new { note = "done" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var inspect = await Ok(quality.PostJsonAsync($"/api/v1/containment/{caseId}/actions", new { kind = "Inspect", description = "Inspect the line", assignedTo = "ops.operator" }));
        inspect.GetProperty("actions").GetArrayLength().ShouldBe(2);

        var blocked = await Ok(quality.PostJsonAsync($"/api/v1/containment/{caseId}/actions/{blockActionId}/complete", new { }));
        blocked.GetProperty("actions").EnumerateArray().First(action => action.GetProperty("id").GetGuid() == blockActionId).GetProperty("resultNote").GetString().ShouldContain("blocked");
        var lots = await Ok(quality.GetAsync($"/api/v1/inventory/lots?materialId={resin}"));
        lots.GetProperty("items").EnumerateArray().First(lot => lot.GetProperty("lotNumber").GetString() == "OPS-LOT-1").GetProperty("status").GetString().ShouldBe("Blocked");

        var inspectId = inspect.GetProperty("actions").EnumerateArray().First(action => action.GetProperty("kind").GetString() == "Inspect").GetProperty("id").GetGuid();
        var contained = await Ok(quality.PostJsonAsync($"/api/v1/containment/{caseId}/actions/{inspectId}/complete", new { resultNote = "clean" }));
        contained.GetProperty("status").GetString().ShouldBe("Contained");
        var closed = await Ok(quality.PostJsonAsync($"/api/v1/containment/{caseId}/close", new { note = "Lot blocked, line inspected" }));
        closed.GetProperty("status").GetString().ShouldBe("Closed");
        (await quality.PostJsonAsync($"/api/v1/containment/{caseId}/actions", new { kind = "Other", description = "late" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // compliance reports for the auditor only
        (await worker.GetAsync("/api/v1/compliance/part11")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var part11 = await Ok(auditor.GetAsync("/api/v1/compliance/part11"));
        part11.GetProperty("auditEntries").GetInt32().ShouldBeGreaterThan(0);
        part11.GetProperty("signatureChain").GetProperty("isIntact").GetBoolean().ShouldBeTrue();
        part11.GetProperty("findings").GetArrayLength().ShouldBeGreaterThan(0);
        var subject = await Ok(auditor.GetAsync("/api/v1/compliance/data-subject?userName=ops.quality"));
        subject.GetProperty("auditTrailTotal").GetInt32().ShouldBeGreaterThan(0);
        subject.GetProperty("recordsHoldingTheName").EnumerateArray().First(row => row.GetProperty("name").GetString() == "Containment cases opened").GetProperty("count").GetInt32().ShouldBe(1);
        (await auditor.GetAsync("/api/v1/compliance/data-subject?userName=")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
