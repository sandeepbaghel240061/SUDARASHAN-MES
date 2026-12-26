using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>Time and labor, label printing and issue management through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class ShopSupportApiTests(MesApiFactory factory)
{
    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    [Fact]
    public async Task People_clock_in_and_out_and_a_supervisor_approves()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "tl.operator", "Operator");
        await TestUsers.CreateAsync(admin, "tl.boss", "ProductionSupervisor");
        var worker = await factory.LoginAsync("tl.operator", TestUsers.Password);
        var boss = await factory.LoginAsync("tl.boss", TestUsers.Password);

        var cleaning = await Ok(boss.PostJsonAsync("/api/v1/time-labor/activity-codes", new { code = "TL-CLEAN", name = "Cleaning", isProductive = false }));
        (await worker.PostJsonAsync("/api/v1/time-labor/activity-codes", new { code = "TL-X", name = "X", isProductive = true })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await worker.PostJsonAsync("/api/v1/time-labor/clock-in", new { })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await worker.PostJsonAsync("/api/v1/time-labor/clock-out", new { })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        await Ok(worker.PostJsonAsync("/api/v1/time-labor/clock-in", new { productionOrderNumber = "PO-TL-1" }));
        var switched = await Ok(worker.PostJsonAsync("/api/v1/time-labor/clock-in", new { activityCodeId = cleaning.GetProperty("id").GetGuid() }));
        switched.GetProperty("activityCode").GetString().ShouldBe("TL-CLEAN");
        var current = await Ok(worker.GetAsync("/api/v1/time-labor/current"));
        current.GetProperty("activityCode").GetString().ShouldBe("TL-CLEAN");
        var closed = await Ok(worker.PostJsonAsync("/api/v1/time-labor/clock-out", new { }));
        closed.GetProperty("status").GetString().ShouldBe("Closed");

        // the worker sees only their own records and cannot approve
        var own = await Ok(worker.GetAsync("/api/v1/time-labor/records"));
        own.GetProperty("items").EnumerateArray().All(record => record.GetProperty("userName").GetString() == "tl.operator").ShouldBeTrue();
        own.GetProperty("totalCount").GetInt32().ShouldBe(2);
        var recordId = closed.GetProperty("id").GetGuid();
        (await worker.PostJsonAsync($"/api/v1/time-labor/records/{recordId}/approve", new { })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        await Ok(boss.PostJsonAsync($"/api/v1/time-labor/records/{recordId}/approve", new { }));
        var sheet = await Ok(boss.GetAsync("/api/v1/time-labor/timesheet"));
        sheet.EnumerateArray().Any(row => row.GetProperty("userName").GetString() == "tl.operator" && row.GetProperty("recordCount").GetInt32() == 2).ShouldBeTrue();
    }

    [Fact]
    public async Task Labels_are_filled_from_the_lot_and_printed_to_the_log()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "lbl.store", "StoreKeeper");
        var store = await factory.LoginAsync("lbl.store", TestUsers.Password);

        var eachUnit = await ProductionApiTests.Unit(admin, "EA");
        var material = await ProductionApiTests.Material(admin, "LBL-PART", "RawMaterial", eachUnit, isLotControlled: true);
        await Ok(admin.PostJsonAsync($"/api/v1/master-data/materials/{material}/status", new { status = "Active" }));
        var warehouse = await Org.FindAsync(admin, "RM01");
        var location = (await Ok(admin.PostJsonAsync("/api/v1/organization/storage-locations",
            new { level = "StorageLocation", parentId = warehouse, code = "LBL-BIN", name = "LBL-BIN", storageLocationType = "Bin" }))).GetProperty("id").GetGuid();
        await Ok(store.PostJsonAsync("/api/v1/inventory/receipts", new { materialId = material, storageLocationId = location, quantity = 5, lotNumber = "LBL-LOT-1" }));

        await Ok(admin.PostJsonAsync("/api/v1/labels/printers", new { code = "LBL-SPOOL", name = "Spool only", language = "Zpl" }));
        (await admin.PostJsonAsync("/api/v1/labels/printers", new { code = "LBL-BAD", name = "No port", language = "Zpl", host = "10.0.0.9" })).IsSuccessStatusCode.ShouldBeFalse();
        (await admin.PostJsonAsync("/api/v1/labels/templates", new { code = "LBL-T0", name = "Bad", subject = "Lot", language = "Zpl", body = "{{Nonsense}}" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        await Ok(admin.PostJsonAsync("/api/v1/labels/templates", new { code = "LBL-LOT", name = "Lot label", subject = "Lot", language = "Zpl", body = "^XA^FD{{MaterialCode}} {{LotNumber}}^FS^XZ" }));

        var preview = await Ok(store.PostJsonAsync("/api/v1/labels/preview", new { templateCode = "LBL-LOT", subjectKey = "LBL-LOT-1" }));
        preview.GetProperty("content").GetString().ShouldBe("^XA^FDLBL-PART LBL-LOT-1^FS^XZ");
        (await store.PostJsonAsync("/api/v1/labels/preview", new { templateCode = "LBL-LOT", subjectKey = "NO-SUCH-LOT" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var job = await Ok(store.PostJsonAsync("/api/v1/labels/print", new { templateCode = "LBL-LOT", printerCode = "LBL-SPOOL", subjectKey = "LBL-LOT-1", copies = 2 }));
        job.GetProperty("status").GetString().ShouldBe("Spooled");
        job.GetProperty("copies").GetInt32().ShouldBe(2);
        var jobs = await Ok(store.GetAsync("/api/v1/labels/jobs"));
        jobs.GetProperty("items").EnumerateArray().Any(item => item.GetProperty("subjectKey").GetString() == "LBL-LOT-1").ShouldBeTrue();
    }

    [Fact]
    public async Task An_issue_is_reported_assigned_resolved_and_closed_by_somebody_else()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "iss.operator", "Operator");
        await TestUsers.CreateAsync(admin, "iss.boss", "ProductionSupervisor");
        var worker = await factory.LoginAsync("iss.operator", TestUsers.Password);
        var boss = await factory.LoginAsync("iss.boss", TestUsers.Password);

        var issue = await Ok(worker.PostJsonAsync("/api/v1/issues", new { title = "Filler leaks", category = "Equipment", severity = "Critical", equipmentCode = "FILLER-1" }));
        var id = issue.GetProperty("id").GetGuid();
        issue.GetProperty("status").GetString().ShouldBe("Open");
        (await worker.PostJsonAsync($"/api/v1/issues/{id}/assign", new { assignee = "iss.boss" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        await Ok(boss.PostJsonAsync($"/api/v1/issues/{id}/assign", new { assignee = "iss.boss" }));
        await Ok(worker.PostJsonAsync($"/api/v1/issues/{id}/comments", new { text = "Getting worse" }));
        (await boss.PostJsonAsync($"/api/v1/issues/{id}/close", new { })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(boss.PostJsonAsync($"/api/v1/issues/{id}/resolve", new { resolution = "Seal replaced" }));
        // the resolver cannot close their own fix
        (await boss.PostJsonAsync($"/api/v1/issues/{id}/close", new { })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var closed = await Ok(admin.PostJsonAsync($"/api/v1/issues/{id}/close", new { }));
        closed.GetProperty("status").GetString().ShouldBe("Closed");
        closed.GetProperty("comments").GetArrayLength().ShouldBe(2);

        var overview = await Ok(boss.GetAsync("/api/v1/issues/overview"));
        overview.GetProperty("open").GetInt32().ShouldBeGreaterThanOrEqualTo(0);
    }
}
