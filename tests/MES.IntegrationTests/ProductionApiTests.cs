using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>End-to-end checks of Phase 4 (production execution) through the REST API against a real database.</summary>
[Collection(nameof(ApiCollection))]
public class ProductionApiTests(MesApiFactory factory)
{
    private const string Eng = "/api/v1/engineering";
    private const string Prod = "/api/v1/production";

    [Fact]
    public async Task Order_lifecycle_from_creation_to_completion_with_dispatch_scheduling_and_reversal()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "prod.planner", "ProductionPlanner");
        await TestUsers.CreateAsync(admin, "prod.operator", "Operator");
        await TestUsers.CreateAsync(admin, "prod.super", "ProductionSupervisor");
        await TestUsers.CreateAsync(admin, "prod.qa", "QualityManager");
        var planner = await factory.LoginAsync("prod.planner", TestUsers.Password);
        var op = await factory.LoginAsync("prod.operator", TestUsers.Password);
        var sup = await factory.LoginAsync("prod.super", TestUsers.Password);
        var qa = await factory.LoginAsync("prod.qa", TestUsers.Password);

        var (product, steel, plant, wc) = await SetUpProductAsync(admin, qa, "PX");

        // The order source preview finds the released routing and BOM.
        var source = await Ok(planner.GetAsync($"{Prod}/orders/source?productId={product}&plantId={plant}&quantity=10"));
        source.GetProperty("routingId").ValueKind.ShouldBe(JsonValueKind.String);
        source.GetProperty("bomId").ValueKind.ShouldBe(JsonValueKind.String);

        // Operators cannot plan; planners create and release.
        (await op.PostJsonAsync($"{Prod}/orders", new { productId = product, plantId = plant, quantity = 10 })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var order = await Ok(planner.PostJsonAsync($"{Prod}/orders", new { productId = product, plantId = plant, quantity = 10, priority = 3, release = true }));
        var orderId = order.GetProperty("id").GetGuid();
        order.GetProperty("status").GetString().ShouldBe("Released");
        order.GetProperty("number").GetString()!.ShouldStartWith("PO-");
        order.GetProperty("components")[0].GetProperty("requiredQuantity").GetDecimal().ShouldBe(20m);
        var op10 = OperationId(order, 10);
        var op20 = OperationId(order, 20);

        // Dispatch list of the work center shows the first operation as ready.
        var list = (await Ok(op.GetAsync($"{Prod}/work-centers/{wc}/dispatch-list"))).EnumerateArray().ToList();
        list.ShouldContain(i => i.GetProperty("operationId").GetGuid() == op10 && i.GetProperty("status").GetString() == "Ready");
        var machines = (await Ok(op.GetAsync($"{Prod}/work-centers?plantId={plant}"))).EnumerateArray().Single(w => w.GetProperty("id").GetGuid() == wc).GetProperty("machines");
        var machine = machines[0].GetProperty("id").GetGuid();
        await Ok(planner.PostJsonAsync($"{Prod}/operations/{op10}/dispatch", new { machineId = machine, sequence = 10 }));

        // Finite schedule: preview does not save, apply does.
        var preview = await Ok(planner.PostJsonAsync($"{Prod}/schedule/preview", new { plantId = plant, mode = "Finite", rule = "Priority" }));
        preview.GetProperty("orders").EnumerateArray().ShouldContain(o => o.GetProperty("orderId").GetGuid() == orderId);
        (await Ok(planner.GetAsync($"{Prod}/orders/{orderId}"))).GetProperty("scheduledStart").ValueKind.ShouldBe(JsonValueKind.Null);
        await Ok(planner.PostJsonAsync($"{Prod}/schedule/apply", new { plantId = plant, mode = "Finite", rule = "EarliestDueDate" }));
        (await Ok(planner.GetAsync($"{Prod}/orders/{orderId}"))).GetProperty("scheduledStart").ValueKind.ShouldBe(JsonValueKind.String);

        // Execution: start, partial report with scrap, over-reporting rejected.
        await Ok(op.PostJsonAsync($"{Prod}/operations/{op10}/start", new { machineId = machine }));
        (await op.PostJsonAsync($"{Prod}/operations/{op10}/confirm", new { goodQuantity = 6, scrapQuantity = 1 })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var item = await Ok(op.PostJsonAsync($"{Prod}/operations/{op10}/confirm", new { goodQuantity = 6, scrapQuantity = 1, scrapReason = "Burr" }));
        item.GetProperty("goodQuantity").GetDecimal().ShouldBe(6m);
        (await op.PostJsonAsync($"{Prod}/operations/{op10}/confirm", new { goodQuantity = 4 })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var extra = await Ok(op.PostJsonAsync($"{Prod}/operations/{op10}/confirm", new { goodQuantity = 2 }));

        var detail = await Ok(op.GetAsync($"{Prod}/orders/{orderId}"));
        detail.GetProperty("status").GetString().ShouldBe("InProgress");
        detail.GetProperty("components")[0].GetProperty("consumedQuantity").GetDecimal().ShouldBe(18m); // 2 per unit × (6 + 1 + 2), backflushed
        var secondConfirmation = detail.GetProperty("confirmations").EnumerateArray().First(c => c.GetProperty("goodQuantity").GetDecimal() == 2m).GetProperty("id").GetGuid();

        // Only supervisors reverse confirmations.
        (await op.PostJsonAsync($"{Prod}/orders/{orderId}/confirmations/{secondConfirmation}/reverse", new { reason = "x" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var reversed = await Ok(sup.PostJsonAsync($"{Prod}/orders/{orderId}/confirmations/{secondConfirmation}/reverse", new { reason = "Counted twice" }));
        reversed.GetProperty("operations").EnumerateArray().Single(o => o.GetProperty("operationNumber").GetInt32() == 10).GetProperty("goodQuantity").GetDecimal().ShouldBe(6m);

        // WIP at the second operation, and split of the unprocessed quantity.
        var wip = (await Ok(op.GetAsync($"{Prod}/wip?plantId={plant}"))).EnumerateArray().Single(w => w.GetProperty("workCenterId").GetGuid() == wc);
        wip.GetProperty("items").EnumerateArray().ShouldContain(i => i.GetProperty("operationId").GetGuid() == op20 && i.GetProperty("wipQuantity").GetDecimal() == 6m);
        (await planner.PostJsonAsync($"{Prod}/orders/{orderId}/split", new { quantity = 4 })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var afterSplit = await Ok(planner.PostJsonAsync($"{Prod}/orders/{orderId}/split", new { quantity = 3 }));
        afterSplit.GetProperty("quantity").GetDecimal().ShouldBe(7m);
        var child = afterSplit.GetProperty("relatedOrders").EnumerateArray().Single(r => r.GetProperty("relation").GetString() == "Split off");
        child.GetProperty("quantity").GetDecimal().ShouldBe(3m);

        // Finish: op 10 final, op 20 final (with rework) → order completes automatically.
        await Ok(op.PostAsync($"{Prod}/operations/{op10}/complete", null));
        await Ok(op.PostJsonAsync($"{Prod}/operations/{op20}/start", new { }));
        await Ok(op.PostJsonAsync($"{Prod}/operations/{op20}/confirm", new { goodQuantity = 5, reworkQuantity = 1, isFinal = true, laborMinutes = 30 }));
        var done = await Ok(op.GetAsync($"{Prod}/orders/{orderId}"));
        done.GetProperty("status").GetString().ShouldBe("Completed");
        done.GetProperty("goodQuantity").GetDecimal().ShouldBe(5m);
        done.GetProperty("reworkOpenQuantity").GetDecimal().ShouldBe(1m);
        done.GetProperty("history").EnumerateArray().ShouldContain(e => e.GetProperty("kind").GetString() == "ConfirmationReversed");

        // No rework routing exists for the product, so a rework order is refused with an explanation.
        (await sup.PostJsonAsync($"{Prod}/orders/{orderId}/rework-orders", new { quantity = 1 })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        await Ok(sup.PostAsync($"{Prod}/orders/{orderId}/close", null));

        var history = await Ok(op.GetAsync($"{Prod}/history?orderId={orderId}"));
        history.GetProperty("totalCount").GetInt32().ShouldBe(4); // 2 reports + 1 reversal at op 10, 1 report at op 20
        var audit = await Ok(admin.GetAsync($"/api/v1/audit?entityId={orderId}"));
        audit.GetProperty("items").GetArrayLength().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Merge_hold_and_cancel_rules()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "prod.qa2", "QualityManager");
        var qa = await factory.LoginAsync("prod.qa2", TestUsers.Password);
        var (product, _, plant, wc) = await SetUpProductAsync(admin, qa, "PM");

        var a = (await Ok(admin.PostJsonAsync($"{Prod}/orders", new { productId = product, plantId = plant, quantity = 5, priority = 5 }))).GetProperty("id").GetGuid();
        var b = (await Ok(admin.PostJsonAsync($"{Prod}/orders", new { productId = product, plantId = plant, quantity = 3, priority = 2 }))).GetProperty("id").GetGuid();
        var batch = (await Ok(admin.PostJsonAsync($"{Prod}/orders", new { productId = product, plantId = plant, quantity = 2.5, mode = "Batch" })));
        batch.GetProperty("number").GetString()!.ShouldStartWith("BO-");
        batch.GetProperty("batchNumber").GetString().ShouldBe(batch.GetProperty("number").GetString());
        (await admin.PostJsonAsync($"{Prod}/orders", new { productId = product, plantId = plant, quantity = 2.5 })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // Different mode cannot be merged; same set-up can.
        (await admin.PostJsonAsync($"{Prod}/orders/{a}/merge", new { sourceOrderIds = new[] { batch.GetProperty("id").GetGuid() } })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var merged = await Ok(admin.PostJsonAsync($"{Prod}/orders/{a}/merge", new { sourceOrderIds = new[] { b } }));
        merged.GetProperty("quantity").GetDecimal().ShouldBe(8m);
        merged.GetProperty("priority").GetInt32().ShouldBe(2);
        (await Ok(admin.GetAsync($"{Prod}/orders/{b}"))).GetProperty("status").GetString().ShouldBe("Cancelled");

        // Hold blocks starting; cancel is refused once production started.
        await Ok(admin.PostAsync($"{Prod}/orders/{a}/release", null));
        await Ok(admin.PostJsonAsync($"{Prod}/orders/{a}/hold", new { reason = "Material quality alert" }));
        var op10 = OperationId(await Ok(admin.GetAsync($"{Prod}/orders/{a}")), 10);
        var blocked = await admin.PostJsonAsync($"{Prod}/operations/{op10}/start", new { });
        blocked.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await blocked.Content.ReadAsStringAsync()).ShouldContain("Material quality alert");
        await Ok(admin.PostAsync($"{Prod}/orders/{a}/resume", null));
        await Ok(admin.PostJsonAsync($"{Prod}/operations/{op10}/start", new { }));
        (await admin.PostJsonAsync($"{Prod}/orders/{a}/cancel", new { reason = "x" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        _ = wc;
    }

    // ---- helpers ------------------------------------------------------------------------------------

    /// <summary>Product with a released BOM (2 × steel per unit, backflushed at op 10) and a released two-step routing at work center WC10.</summary>
    private static async Task<(Guid Product, Guid Steel, Guid Plant, Guid WorkCenter)> SetUpProductAsync(HttpClient admin, HttpClient approver, string prefix)
    {
        var ea = await Unit(admin, "EA");
        var fg = await Material(admin, $"{prefix}-FG", "FinishedGood", ea);
        var steel = await Material(admin, $"{prefix}-STEEL", "RawMaterial", ea);
        var product = (await Ok(admin.PostJsonAsync("/api/v1/master-data/products", new { code = $"{prefix}-PROD", name = $"{prefix} product", baseUomId = ea, materialId = fg, industry = "General" })))
            .GetProperty("id").GetGuid();
        var plant = await Org.FindAsync(admin, "PUN1");
        var wc = await Org.FindAsync(admin, "WC10");

        var bom = await Ok(admin.PostJsonAsync($"{Eng}/boms", new { productId = product, usage = "Manufacturing", alternative = 1, name = "Std", baseQuantity = 1, baseUomId = ea, yieldPercent = 100 }));
        var bomId = bom.GetProperty("id").GetGuid();
        var bomRev = bom.GetProperty("revisions")[0].GetProperty("id").GetGuid();
        await Ok(admin.PutJsonAsync($"{Eng}/boms/{bomId}/revisions/{bomRev}", new { revisionCode = "A", changeDescription = "Initial" }));
        await Ok(admin.PostJsonAsync($"{Eng}/boms/{bomId}/revisions/{bomRev}/items", new { materialId = steel, quantity = 2, uomId = ea, operationNumber = 10, isBackflushed = true }));
        await Ok(admin.PostAsync($"{Eng}/boms/{bomId}/revisions/{bomRev}/submit", null));
        await Ok(approver.PostJsonAsync($"{Eng}/boms/{bomId}/revisions/{bomRev}/approve", new { comment = "ok" }));

        var routing = await Ok(admin.PostJsonAsync($"{Eng}/routings", new { code = $"{prefix}-RT", productId = product, type = "Standard", alternative = 1, name = "Main", plantId = plant }));
        var routingId = routing.GetProperty("id").GetGuid();
        var rev = routing.GetProperty("revisions")[0].GetProperty("id").GetGuid();
        var ops = $"{Eng}/routings/{routingId}/revisions/{rev}/operations";
        await Ok(admin.PostJsonAsync(ops, new { operationNumber = 10, name = "Cut", type = "Machining", workCenterId = wc, setupTimeSeconds = 600, cycleTimeSeconds = 60 }));
        await Ok(admin.PostJsonAsync(ops, new { operationNumber = 20, name = "Assemble", type = "Assembly", workCenterId = wc, cycleTimeSeconds = 120 }));
        await Ok(admin.PutJsonAsync($"{Eng}/routings/{routingId}/revisions/{rev}", new { revisionCode = "A", changeDescription = "Initial" }));
        await Ok(admin.PostAsync($"{Eng}/routings/{routingId}/revisions/{rev}/submit", null));
        await Ok(approver.PostJsonAsync($"{Eng}/routings/{routingId}/revisions/{rev}/approve", new { comment = "ok" }));
        return (product, steel, plant, wc);
    }

    private static Guid OperationId(JsonElement order, int number)
        => order.GetProperty("operations").EnumerateArray().Single(o => o.GetProperty("operationNumber").GetInt32() == number).GetProperty("id").GetGuid();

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
}
