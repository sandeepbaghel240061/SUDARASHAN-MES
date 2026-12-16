using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>End-to-end checks of Phase 2 (product engineering) through the REST API against a real database.</summary>
[Collection(nameof(ApiCollection))]
public class EngineeringApiTests(MesApiFactory factory)
{
    private const string Api = "/api/v1/engineering";

    [Fact]
    public async Task Multi_level_bom_release_explosion_where_used_and_change_order()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "eng.designer", "ManufacturingEngineer");
        await TestUsers.CreateAsync(admin, "eng.qa1", "QualityManager");
        await TestUsers.CreateAsync(admin, "eng.qa2", "QualityManager");
        var engineer = await factory.LoginAsync("eng.designer", TestUsers.Password);
        var qa1 = await factory.LoginAsync("eng.qa1", TestUsers.Password);
        var qa2 = await factory.LoginAsync("eng.qa2", TestUsers.Password);

        var ea = await Unit(admin, "EA");
        var kg = await Unit(admin, "KG");
        var g = await Unit(admin, "G");

        var fgMat = await Material(admin, "ENG-FG-01", "FinishedGood", ea);
        var sfMat = await Material(admin, "ENG-SF-01", "SemiFinished", ea);
        var steel = await Material(admin, "ENG-STEEL", "RawMaterial", kg);
        var bolt = await Material(admin, "ENG-BOLT", "Component", ea);
        var pump = await Product(admin, "ENG-PUMP", fgMat, ea);
        var housing = await Product(admin, "ENG-HOUSING", sfMat, ea);

        // Sub-assembly BOM: 250 g of steel per housing (line unit differs from the material's KG base unit).
        var (housingBom, housingRevA) = await NewBom(engineer, housing, ea);
        await Ok(engineer.PostJsonAsync($"{Api}/boms/{housingBom}/revisions/{housingRevA}/items", new { materialId = steel, quantity = 250, uomId = g }));
        await Ok(engineer.PostAsync($"{Api}/boms/{housingBom}/revisions/{housingRevA}/submit", null));
        (await engineer.PostJsonAsync($"{Api}/boms/{housingBom}/revisions/{housingRevA}/approve", new { comment = "self" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden); // engineers cannot approve at all
        var adminApproval = await admin.PostJsonAsync($"{Api}/boms/{housingBom}/revisions/{housingRevA}/approve", new { comment = "x" });
        adminApproval.IsSuccessStatusCode.ShouldBeTrue(); // admin did not submit, so segregation of duties allows it

        // Top-level BOM: 2 housings and 4 bolts per pump.
        var (pumpBom, pumpRevA) = await NewBom(engineer, pump, ea);
        await Ok(engineer.PostJsonAsync($"{Api}/boms/{pumpBom}/revisions/{pumpRevA}/items", new { materialId = sfMat, quantity = 2, uomId = ea }));
        var detail = await Ok(engineer.PostJsonAsync($"{Api}/boms/{pumpBom}/revisions/{pumpRevA}/items", new { materialId = bolt, quantity = 4, uomId = ea, scrapPercent = 5 }));
        detail.GetProperty("items")[0].GetProperty("hasOwnBom").GetBoolean().ShouldBeTrue();
        (await engineer.PostJsonAsync($"{Api}/boms/{pumpBom}/revisions/{pumpRevA}/items", new { materialId = fgMat, quantity = 1, uomId = ea })).IsSuccessStatusCode.ShouldBeTrue();
        var validation = await Ok(engineer.GetAsync($"{Api}/boms/{pumpBom}/revisions/{pumpRevA}/validation"));
        validation.GetProperty("issues").EnumerateArray().ShouldContain(i => i.GetProperty("severity").GetString() == "Error");
        (await engineer.PostAsync($"{Api}/boms/{pumpBom}/revisions/{pumpRevA}/submit", null)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var selfLine = (await Ok(engineer.GetAsync($"{Api}/boms/{pumpBom}/revisions/{pumpRevA}"))).GetProperty("items").EnumerateArray()
            .First(i => i.GetProperty("materialId").GetGuid() == fgMat).GetProperty("id").GetGuid();
        await Ok(engineer.DeleteAsync($"{Api}/boms/{pumpBom}/revisions/{pumpRevA}/items/{selfLine}"));
        await Ok(engineer.PostAsync($"{Api}/boms/{pumpBom}/revisions/{pumpRevA}/submit", null));
        await Ok(qa1.PostJsonAsync($"{Api}/boms/{pumpBom}/revisions/{pumpRevA}/approve", new { comment = "ok" }));

        // Explosion for 3 pumps: 6 housings → 1500 g steel; 4 × 3 × 1.05 bolts.
        var explosion = await Ok(engineer.PostJsonAsync($"{Api}/boms/{pumpBom}/explode", new { quantity = 3 }));
        var req = explosion.GetProperty("requirements").EnumerateArray().ToList();
        req.Single(r => r.GetProperty("materialCode").GetString() == "ENG-STEEL").GetProperty("quantity").GetDecimal().ShouldBe(1500m);
        req.Single(r => r.GetProperty("materialCode").GetString() == "ENG-BOLT").GetProperty("quantity").GetDecimal().ShouldBe(12.6m);
        req.Single(r => r.GetProperty("materialCode").GetString() == "ENG-SF-01").GetProperty("isMadeInHouse").GetBoolean().ShouldBeTrue();
        explosion.GetProperty("lines").EnumerateArray().ShouldContain(l => l.GetProperty("path").GetString() == "10/10" && l.GetProperty("level").GetInt32() == 2);

        // Where-used follows the structure upwards.
        var whereUsed = (await Ok(engineer.GetAsync($"{Api}/materials/{steel}/where-used"))).EnumerateArray().ToList();
        whereUsed.ShouldContain(w => w.GetProperty("level").GetInt32() == 1 && w.GetProperty("productCode").GetString() == "ENG-HOUSING");
        whereUsed.ShouldContain(w => w.GetProperty("level").GetInt32() == 2 && w.GetProperty("productCode").GetString() == "ENG-PUMP");

        // Change order: revision B raises the bolt count, approved in two steps by two different people.
        var bomWithB = await Ok(engineer.PostJsonAsync($"{Api}/boms/{pumpBom}/revisions", new { revisionCode = "B", changeDescription = "Six bolts" }));
        var revB = bomWithB.GetProperty("revisions").EnumerateArray().Single(r => r.GetProperty("revisionCode").GetString() == "B").GetProperty("id").GetGuid();
        var revBDetail = await Ok(engineer.GetAsync($"{Api}/boms/{pumpBom}/revisions/{revB}"));
        var boltLine = revBDetail.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("materialId").GetGuid() == bolt);
        await Ok(engineer.PutJsonAsync($"{Api}/boms/{pumpBom}/revisions/{revB}/items/{boltLine.GetProperty("id").GetGuid()}",
            new { itemNumber = boltLine.GetProperty("itemNumber").GetInt32(), materialId = bolt, quantity = 6, uomId = ea, scrapPercent = 5 }));

        var co = await Ok(engineer.PostJsonAsync($"{Api}/change-orders", new
        {
            title = "Six bolts on the pump", description = "Vibration test failed with four bolts.", reason = "QualityIssue", priority = "High",
        }));
        var coId = co.GetProperty("id").GetGuid();
        co.GetProperty("number").GetString().ShouldStartWith("ECO-");
        co.GetProperty("approvals").GetArrayLength().ShouldBe(2);
        await Ok(engineer.PostJsonAsync($"{Api}/change-orders/{coId}/items", new { objectType = "BomRevision", objectId = pumpBom, revisionId = revB }));
        (await engineer.PostAsync($"{Api}/boms/{pumpBom}/revisions/{revB}/submit", null)).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(engineer.PostAsync($"{Api}/change-orders/{coId}/submit", null));

        await Ok(qa1.PostJsonAsync($"{Api}/change-orders/{coId}/approve", new { comment = "Engineering ok" }));
        (await qa1.PostJsonAsync($"{Api}/change-orders/{coId}/approve", new { comment = "again" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var approved = await Ok(qa2.PostJsonAsync($"{Api}/change-orders/{coId}/approve", new { comment = "Quality ok" }));
        approved.GetProperty("status").GetString().ShouldBe("Approved");

        (await engineer.PostJsonAsync($"{Api}/change-orders/{coId}/implement", new { })).StatusCode.ShouldBe(HttpStatusCode.Forbidden); // releasing needs engineering.approve
        var implemented = await Ok(admin.PostJsonAsync($"{Api}/change-orders/{coId}/implement", new { }));
        implemented.GetProperty("status").GetString().ShouldBe("Implemented");
        implemented.GetProperty("noticeNumber").GetString().ShouldStartWith("ECN-");

        var bom = await Ok(engineer.GetAsync($"{Api}/boms/{pumpBom}"));
        var revs = bom.GetProperty("revisions").EnumerateArray().ToDictionary(r => r.GetProperty("revisionCode").GetString()!, r => r.GetProperty("status").GetString());
        revs["A"].ShouldBe("Superseded");
        revs["B"].ShouldBe("Released");

        var notices = await Ok(engineer.GetAsync($"{Api}/change-orders/notices"));
        notices.GetProperty("items").EnumerateArray().ShouldContain(n => n.GetProperty("id").GetGuid() == coId);

        var compare = await Ok(engineer.GetAsync($"{Api}/boms/compare?left={pumpRevA}&right={revB}"));
        compare.GetRawText().ShouldContain("Quantity");

        var audit = await (await admin.GetAsync($"/api/v1/audit?entityId={coId}")).JsonAsync();
        audit.GetProperty("items").GetArrayLength().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Routing_with_parallel_operations_schedule_and_selection()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "route.qa", "QualityManager");
        var qa = await factory.LoginAsync("route.qa", TestUsers.Password);
        var ea = await Unit(admin, "EA");
        var mat = await Material(admin, "RT-FG-01", "FinishedGood", ea);
        var product = await Product(admin, "RT-PROD", mat, ea);
        var plant = await Org.FindAsync(admin, "PUN1");

        var routing = await Ok(admin.PostJsonAsync($"{Api}/routings", new { code = "RT-01", productId = product, type = "Standard", alternative = 1, name = "Main", plantId = plant }));
        var routingId = routing.GetProperty("id").GetGuid();
        var rev = routing.GetProperty("revisions")[0].GetProperty("id").GetGuid();
        var ops = $"{Api}/routings/{routingId}/revisions/{rev}/operations";
        await Ok(admin.PostJsonAsync(ops, new { operationNumber = 10, name = "Prepare", type = "Processing", setupTimeSeconds = 300, cycleTimeSeconds = 10 }));
        await Ok(admin.PostJsonAsync(ops, new { operationNumber = 20, name = "Machine", type = "Machining", cycleTimeSeconds = 60 }));
        await Ok(admin.PostJsonAsync(ops, new { operationNumber = 30, name = "Sub-assemble", type = "Assembly", cycleTimeSeconds = 30 }));
        var last = await Ok(admin.PostJsonAsync(ops, new { operationNumber = 40, name = "Final test", type = "Test", cycleTimeSeconds = 20 }));
        var op40 = last.GetProperty("operations").EnumerateArray().Single(o => o.GetProperty("operationNumber").GetInt32() == 40).GetProperty("id").GetGuid();
        await Ok(admin.PostJsonAsync($"{ops}/{op40}/checkpoints", new { characteristic = "Leak rate", type = "Variable", nominalValue = 0, lowerLimit = 0, upperLimit = 0.5 }));
        foreach (var (p, s) in new[] { (10, 20), (10, 30), (20, 40), (30, 40) })
            await Ok(admin.PostJsonAsync($"{Api}/routings/{routingId}/revisions/{rev}/links", new { predecessorNumber = p, successorNumber = s }));
        (await admin.PostJsonAsync($"{Api}/routings/{routingId}/revisions/{rev}/links", new { predecessorNumber = 40, successorNumber = 10 }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        var schedule = await Ok(admin.GetAsync($"{Api}/routings/{routingId}/revisions/{rev}/schedule?quantity=10"));
        schedule.GetProperty("leadTimeSeconds").GetDecimal().ShouldBe(400m + 600m + 200m);
        schedule.GetProperty("bottleneckOperation").GetInt32().ShouldBe(20);

        await Ok(admin.PutJsonAsync($"{Api}/routings/{routingId}/revisions/{rev}", new { revisionCode = "A", changeDescription = "Initial routing" }));
        await Ok(admin.PostAsync($"{Api}/routings/{routingId}/revisions/{rev}/submit", null));
        await Ok(qa.PostJsonAsync($"{Api}/routings/{routingId}/revisions/{rev}/approve", new { comment = "ok" }));

        var selection = await Ok(admin.PostJsonAsync($"{Api}/routings/select", new { productId = product, plantId = plant }));
        selection.GetProperty("routingCode").GetString().ShouldBe("RT-01");
        var elsewhere = await Ok(admin.PostJsonAsync($"{Api}/routings/select", new { productId = product, plantId = Guid.NewGuid() }));
        elsewhere.GetProperty("routingId").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Equipment_resources_and_permissions()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "eng.operator", "Operator");
        var op = await factory.LoginAsync("eng.operator", TestUsers.Password);
        var plant = await Org.FindAsync(admin, "PUN1");

        var cell = await Ok(admin.PostJsonAsync($"{Api}/equipment", new { code = "CELL-01", name = "Robot cell", @class = "Other", plantId = plant }));
        var robot = await Ok(admin.PostJsonAsync($"{Api}/equipment", new
        {
            code = "ROB-01", name = "Welding robot", @class = "Robot", plantId = plant, parentEquipmentId = cell.GetProperty("id").GetGuid(),
            properties = new[] { new { name = "Payload", value = "20", unit = "kg" } },
        }));
        robot.GetProperty("parentCode").GetString().ShouldBe("CELL-01");
        (await admin.PutJsonAsync($"{Api}/equipment/{cell.GetProperty("id").GetGuid()}", new
        {
            code = "CELL-01", name = "Robot cell", @class = "Other", plantId = plant, parentEquipmentId = robot.GetProperty("id").GetGuid(),
            version = cell.GetProperty("version").GetGuid(),
        })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        var resource = await Ok(admin.PostJsonAsync($"{Api}/resources", new
        {
            code = "WELD-GRP", name = "Welding robots", type = "Machine", plantId = plant, units = 2, hoursPerDay = 16, efficiencyPercent = 90, costRatePerHour = 1200, currencyCode = "INR",
        }));
        resource.GetProperty("capacityHoursPerDay").GetDecimal().ShouldBe(28.8m);

        foreach (var kind in new[] { "plants", "lines", "workcenters", "machines", "resources", "equipment", "tools", "operations", "products", "units" })
            (await Ok(admin.GetAsync($"{Api}/lookups/{kind}"))).ValueKind.ShouldBe(JsonValueKind.Array);
        (await Ok(admin.GetAsync($"{Api}/lookups/equipment?parentId={plant}"))).EnumerateArray().Select(e => e.GetProperty("code").GetString()).ShouldBe(["CELL-01", "ROB-01"]);

        (await op.GetAsync($"{Api}/boms")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await op.GetAsync($"{Api}/equipment")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await op.PostJsonAsync($"{Api}/resources", new { code = "X", name = "X", type = "Labor", plantId = plant })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    // ---- helpers ------------------------------------------------------------------------------------

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"{(int)response.StatusCode} {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: {await response.Content.ReadAsStringAsync()}");
        return response.StatusCode == HttpStatusCode.NoContent ? default : await response.JsonAsync();
    }

    private static async Task<Guid> Unit(HttpClient client, string code)
    {
        var units = await Ok(client.GetAsync($"/api/v1/master-data/units?search={code}&pageSize=100"));
        return units.GetProperty("items").EnumerateArray().First(u => u.GetProperty("code").GetString() == code).GetProperty("id").GetGuid();
    }

    private static async Task<Guid> Material(HttpClient client, string code, string type, Guid uom)
        => (await Ok(client.PostJsonAsync("/api/v1/master-data/materials",
            new { code, name = code, type, baseUomId = uom, isLotControlled = false, isSerialControlled = false }))).GetProperty("id").GetGuid();

    private static async Task<Guid> Product(HttpClient client, string code, Guid materialId, Guid uom)
        => (await Ok(client.PostJsonAsync("/api/v1/master-data/products",
            new { code, name = code, baseUomId = uom, materialId, industry = "General" }))).GetProperty("id").GetGuid();

    private static async Task<(Guid Bom, Guid Revision)> NewBom(HttpClient client, Guid productId, Guid uom)
    {
        var bom = await Ok(client.PostJsonAsync($"{Api}/boms", new
        {
            productId, usage = "Manufacturing", alternative = 1, name = "Standard", baseQuantity = 1, baseUomId = uom, yieldPercent = 100,
        }));
        var id = bom.GetProperty("id").GetGuid();
        var rev = bom.GetProperty("revisions")[0].GetProperty("id").GetGuid();
        await Ok(client.PutJsonAsync($"{Api}/boms/{id}/revisions/{rev}", new { revisionCode = "A", changeDescription = "Initial structure" }));
        return (id, rev);
    }
}
