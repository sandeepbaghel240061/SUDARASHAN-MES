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
        var operatorClient = await factory.LoginAsync("prod.operator", TestUsers.Password);
        var supervisor = await factory.LoginAsync("prod.super", TestUsers.Password);
        var qualityClient = await factory.LoginAsync("prod.qa", TestUsers.Password);

        var (product, steel, plant, workCenterId) = await SetUpProductAsync(admin, qualityClient, "PX");

        // The order source preview finds the released routing and BOM.
        var source = await Ok(
            planner.GetAsync($"{Prod}/orders/source?productId={product}&plantId={plant}&quantity=10"));
        source.GetProperty("routingId").ValueKind.ShouldBe(JsonValueKind.String);
        source.GetProperty("bomId").ValueKind.ShouldBe(JsonValueKind.String);

        // Operators cannot plan; planners create and release.
        (await operatorClient.PostJsonAsync(
            $"{Prod}/orders",
            new { productId = product, plantId = plant, quantity = 10 })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var order = await Ok(planner.PostJsonAsync(
            $"{Prod}/orders",
            new { productId = product, plantId = plant, quantity = 10, priority = 3, release = true }));
        var orderId = order.GetProperty("id").GetGuid();
        order.GetProperty("status").GetString().ShouldBe("Released");
        order.GetProperty("number").GetString()!.ShouldStartWith("PO-");
        order.GetProperty("components")[0].GetProperty("requiredQuantity").GetDecimal().ShouldBe(20m);
        var operation10 = OperationId(order, 10);
        var operation20 = OperationId(order, 20);

        // Dispatch list of the work center shows the first operation as ready.
        var list = (await Ok(
            operatorClient.GetAsync($"{Prod}/work-centers/{workCenterId}/dispatch-list"))).EnumerateArray().ToList();
        list.ShouldContain(jsonElement => jsonElement.GetProperty("operationId").GetGuid() == operation10
            && jsonElement.GetProperty("status").GetString() == "Ready");
        var machines = (await Ok(operatorClient.GetAsync($"{Prod}/work-centers?plantId={plant}"))).EnumerateArray()
            .Single(jsonElement => jsonElement.GetProperty("id").GetGuid() == workCenterId)
            .GetProperty("machines");
        var machine = machines[0].GetProperty("id").GetGuid();
        await Ok(planner.PostJsonAsync(
            $"{Prod}/operations/{operation10}/dispatch",
            new { machineId = machine, sequence = 10 }));

        // Finite schedule: preview does not save, apply does.
        var preview = await Ok(planner.PostJsonAsync(
            $"{Prod}/schedule/preview",
            new { plantId = plant, mode = "Finite", rule = "Priority" }));
        preview
            .GetProperty("orders")
            .EnumerateArray()
            .ShouldContain(jsonElement => jsonElement.GetProperty("orderId").GetGuid() == orderId);
        (await Ok(planner.GetAsync($"{Prod}/orders/{orderId}"))).GetProperty("scheduledStart").ValueKind.ShouldBe(JsonValueKind.Null);
        await Ok(planner.PostJsonAsync(
            $"{Prod}/schedule/apply",
            new { plantId = plant, mode = "Finite", rule = "EarliestDueDate" }));
        (await Ok(planner.GetAsync($"{Prod}/orders/{orderId}"))).GetProperty("scheduledStart").ValueKind.ShouldBe(JsonValueKind.String);

        // Execution: start, partial report with scrap, over-reporting rejected.
        await Ok(operatorClient.PostJsonAsync($"{Prod}/operations/{operation10}/start", new { machineId = machine }));
        (await operatorClient.PostJsonAsync(
            $"{Prod}/operations/{operation10}/confirm",
            new { goodQuantity = 6, scrapQuantity = 1 })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var item = await Ok(operatorClient.PostJsonAsync(
            $"{Prod}/operations/{operation10}/confirm",
            new { goodQuantity = 6, scrapQuantity = 1, scrapReason = "Burr" }));
        item.GetProperty("goodQuantity").GetDecimal().ShouldBe(6m);
        (await operatorClient.PostJsonAsync(
            $"{Prod}/operations/{operation10}/confirm",
            new { goodQuantity = 4 })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var extra = await Ok(operatorClient.PostJsonAsync(
            $"{Prod}/operations/{operation10}/confirm",
            new { goodQuantity = 2 }));

        var detail = await Ok(operatorClient.GetAsync($"{Prod}/orders/{orderId}"));
        detail.GetProperty("status").GetString().ShouldBe("InProgress");
        detail.GetProperty("components")[0]
            .GetProperty("consumedQuantity")
            .GetDecimal()
            .ShouldBe(18m); // 2 per unit × (6 + 1 + 2), backflushed
        var secondConfirmation = detail
            .GetProperty("confirmations")
            .EnumerateArray()
            .First(jsonElement => jsonElement.GetProperty("goodQuantity").GetDecimal() == 2m)
            .GetProperty("id")
            .GetGuid();

        // Only supervisors reverse confirmations.
        (await operatorClient.PostJsonAsync(
            $"{Prod}/orders/{orderId}/confirmations/{secondConfirmation}/reverse",
            new { reason = "x" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var reversed = await Ok(supervisor.PostJsonAsync(
            $"{Prod}/orders/{orderId}/confirmations/{secondConfirmation}/reverse",
            new { reason = "Counted twice" }));
        reversed
            .GetProperty("operations")
            .EnumerateArray()
            .Single(jsonElement => jsonElement.GetProperty("operationNumber").GetInt32() == 10)
            .GetProperty("goodQuantity")
            .GetDecimal()
            .ShouldBe(6m);

        // WIP at the second operation, and split of the unprocessed quantity.
        var workInProgress = (await Ok(
            operatorClient.GetAsync($"{Prod}/wip?plantId={plant}"))).EnumerateArray().Single(
                jsonElement => jsonElement
            .GetProperty("workCenterId")
            .GetGuid() == workCenterId);
        workInProgress
            .GetProperty("items")
            .EnumerateArray()
            .ShouldContain(jsonElement => jsonElement.GetProperty("operationId").GetGuid() == operation20
                && jsonElement.GetProperty("wipQuantity").GetDecimal() == 6m);
        (await planner.PostJsonAsync(
            $"{Prod}/orders/{orderId}/split",
            new { quantity = 4 })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var afterSplit = await Ok(planner.PostJsonAsync($"{Prod}/orders/{orderId}/split", new { quantity = 3 }));
        afterSplit.GetProperty("quantity").GetDecimal().ShouldBe(7m);
        var child = afterSplit
            .GetProperty("relatedOrders")
            .EnumerateArray()
            .Single(jsonElement => jsonElement.GetProperty("relation").GetString() == "Split off");
        child.GetProperty("quantity").GetDecimal().ShouldBe(3m);

        // Finish: op 10 final, op 20 final (with rework) → order completes automatically.
        await Ok(operatorClient.PostAsync($"{Prod}/operations/{operation10}/complete", null));
        await Ok(operatorClient.PostJsonAsync($"{Prod}/operations/{operation20}/start", new { }));
        await Ok(operatorClient.PostJsonAsync(
            $"{Prod}/operations/{operation20}/confirm",
            new { goodQuantity = 5, reworkQuantity = 1, isFinal = true, laborMinutes = 30 }));
        var done = await Ok(operatorClient.GetAsync($"{Prod}/orders/{orderId}"));
        done.GetProperty("status").GetString().ShouldBe("Completed");
        done.GetProperty("goodQuantity").GetDecimal().ShouldBe(5m);
        done.GetProperty("reworkOpenQuantity").GetDecimal().ShouldBe(1m);
        done
            .GetProperty("history")
            .EnumerateArray()
            .ShouldContain(jsonElement => jsonElement.GetProperty("kind").GetString() == "ConfirmationReversed");

        // No rework routing exists for the product, so a rework order is refused with an explanation.
        (await supervisor.PostJsonAsync(
            $"{Prod}/orders/{orderId}/rework-orders",
            new { quantity = 1 })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        await Ok(supervisor.PostAsync($"{Prod}/orders/{orderId}/close", null));

        var history = await Ok(operatorClient.GetAsync($"{Prod}/history?orderId={orderId}"));
        history.GetProperty("totalCount").GetInt32().ShouldBe(4); // 2 reports + 1 reversal at op 10, 1 report at op 20
        var audit = await Ok(admin.GetAsync($"/api/v1/audit?entityId={orderId}"));
        audit.GetProperty("items").GetArrayLength().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Merge_hold_and_cancel_rules()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "prod.qa2", "QualityManager");
        var qualityClient = await factory.LoginAsync("prod.qa2", TestUsers.Password);
        var (product, _, plant, workCenterId) = await SetUpProductAsync(admin, qualityClient, "PM");

        var firstOrderId = (await Ok(admin.PostJsonAsync(
            $"{Prod}/orders",
            new { productId = product, plantId = plant, quantity = 5, priority = 5 }))).GetProperty("id").GetGuid();
        var secondOrderId = (await Ok(admin.PostJsonAsync(
            $"{Prod}/orders",
            new { productId = product, plantId = plant, quantity = 3, priority = 2 }))).GetProperty("id").GetGuid();
        var batch = (await Ok(admin.PostJsonAsync(
            $"{Prod}/orders",
            new { productId = product, plantId = plant, quantity = 2.5, mode = "Batch" })));
        batch.GetProperty("number").GetString()!.ShouldStartWith("BO-");
        batch.GetProperty("batchNumber").GetString().ShouldBe(batch.GetProperty("number").GetString());
        (await admin.PostJsonAsync(
            $"{Prod}/orders",
            new
            {
                productId = product,
                plantId = plant,
                quantity = 2.5
            })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // Different mode cannot be merged; same set-up can.
        (await admin.PostJsonAsync(
            $"{Prod}/orders/{firstOrderId}/merge",
            new { sourceOrderIds = new[] { batch
                .GetProperty("id")
                .GetGuid() } })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var merged = await Ok(admin.PostJsonAsync(
            $"{Prod}/orders/{firstOrderId}/merge",
            new { sourceOrderIds = new[] { secondOrderId } }));
        merged.GetProperty("quantity").GetDecimal().ShouldBe(8m);
        merged.GetProperty("priority").GetInt32().ShouldBe(2);
        (await Ok(admin.GetAsync($"{Prod}/orders/{secondOrderId}"))).GetProperty("status")
            .GetString()
            .ShouldBe("Cancelled");

        // Hold blocks starting; cancel is refused once production started.
        await Ok(admin.PostAsync($"{Prod}/orders/{firstOrderId}/release", null));
        await Ok(admin.PostJsonAsync($"{Prod}/orders/{firstOrderId}/hold", new { reason = "Material quality alert" }));
        var operation10 = OperationId(await Ok(admin.GetAsync($"{Prod}/orders/{firstOrderId}")), 10);
        var blocked = await admin.PostJsonAsync($"{Prod}/operations/{operation10}/start", new { });
        blocked.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await blocked.Content.ReadAsStringAsync()).ShouldContain("Material quality alert");
        await Ok(admin.PostAsync($"{Prod}/orders/{firstOrderId}/resume", null));
        await Ok(admin.PostJsonAsync($"{Prod}/operations/{operation10}/start", new { }));
        (await admin.PostJsonAsync(
            $"{Prod}/orders/{firstOrderId}/cancel",
            new { reason = "x" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        _ = workCenterId;
    }

    // ---- helpers ------------------------------------------------------------------------------------

    /// <summary>Product with a released BOM (2 × steel per unit, backflushed at op 10) and a released two-step routing at work center WC10.</summary>
    internal static async Task<(Guid Product, Guid Steel, Guid Plant, Guid WorkCenter)> SetUpProductAsync(
        HttpClient admin,
        HttpClient approver,
        string prefix,
        bool isLotControlled = false,
        bool withCheckpointOnFirstOperation = false,
        string? skillCodeOnFirstOperation = null,
        Func<Guid, Task<Guid?>>? machineOnFirstOperation = null)
    {
        var eachUnitId = await Unit(admin, "EA");
        var finishedGood = await Material(admin, $"{prefix}-FG", "FinishedGood", eachUnitId, isLotControlled);
        var steel = await Material(admin, $"{prefix}-STEEL", "RawMaterial", eachUnitId, isLotControlled);
        var product = (await Ok(admin.PostJsonAsync(
            "/api/v1/master-data/products",
            new
            {
                code = $"{prefix}-PROD",
                name = $"{prefix} product",
                baseUomId = eachUnitId,
                materialId = finishedGood,
                industry = "General"
            })))
            .GetProperty("id").GetGuid();
        var plant = await Org.FindAsync(admin, "PUN1");
        var otherWorkCenterId = await Org.FindAsync(admin, "WC10");
        var firstOperationMachineId = machineOnFirstOperation is null ? null : await machineOnFirstOperation(otherWorkCenterId);

        var bom = await Ok(admin.PostJsonAsync(
            $"{Eng}/boms",
            new
            {
                productId = product,
                usage = "Manufacturing",
                alternative = 1,
                name = "Std",
                baseQuantity = 1,
                baseUomId = eachUnitId,
                yieldPercent = 100
            }));
        var bomId = bom.GetProperty("id").GetGuid();
        var bomRevisionId = bom.GetProperty("revisions")[0].GetProperty("id").GetGuid();
        await Ok(admin.PutJsonAsync(
            $"{Eng}/boms/{bomId}/revisions/{bomRevisionId}",
            new { revisionCode = "A", changeDescription = "Initial" }));
        await Ok(admin.PostJsonAsync(
            $"{Eng}/boms/{bomId}/revisions/{bomRevisionId}/items",
            new { materialId = steel, quantity = 2, uomId = eachUnitId, operationNumber = 10, isBackflushed = true }));
        await Ok(admin.PostAsync($"{Eng}/boms/{bomId}/revisions/{bomRevisionId}/submit", null));
        await Ok(approver.PostJsonAsync(
            $"{Eng}/boms/{bomId}/revisions/{bomRevisionId}/approve",
            new { comment = "ok" }));

        var routing = await Ok(admin.PostJsonAsync(
            $"{Eng}/routings",
            new
            {
                code = $"{prefix}-RT",
                productId = product,
                type = "Standard",
                alternative = 1,
                name = "Main",
                plantId = plant
            }));
        var routingId = routing.GetProperty("id").GetGuid();
        var revisionId = routing.GetProperty("revisions")[0].GetProperty("id").GetGuid();
        var operationsUrl = $"{Eng}/routings/{routingId}/revisions/{revisionId}/operations";
        var revisionWithFirstOperation = await Ok(admin.PostJsonAsync(
            operationsUrl,
            new
            {
                operationNumber = 10,
                name = "Cut",
                type = "Machining",
                workCenterId = otherWorkCenterId,
                setupTimeSeconds = 600,
                cycleTimeSeconds = 60,
                skillCode = skillCodeOnFirstOperation,
                machineId = firstOperationMachineId
            }));
        if (withCheckpointOnFirstOperation)
        {
            // A mandatory measured check that blocks the completion of operation 10 (Phase 7 quality gate).
            var firstRoutingOperationId = OperationId(revisionWithFirstOperation, 10);
            await Ok(admin.PostJsonAsync(
                $"{operationsUrl}/{firstRoutingOperationId}/checkpoints",
                new { characteristic = "Cut length", type = "Variable", nominalValue = 100, lowerLimit = 99.5, upperLimit = 100.5 }));
        }
        await Ok(admin.PostJsonAsync(
            operationsUrl,
            new
            {
                operationNumber = 20,
                name = "Assemble",
                type = "Assembly",
                workCenterId = otherWorkCenterId,
                cycleTimeSeconds = 120
            }));
        await Ok(admin.PutJsonAsync(
            $"{Eng}/routings/{routingId}/revisions/{revisionId}",
            new { revisionCode = "A", changeDescription = "Initial" }));
        await Ok(admin.PostAsync($"{Eng}/routings/{routingId}/revisions/{revisionId}/submit", null));
        await Ok(approver.PostJsonAsync(
            $"{Eng}/routings/{routingId}/revisions/{revisionId}/approve",
            new { comment = "ok" }));
        return (product, steel, plant, otherWorkCenterId);
    }

    private static Guid OperationId(JsonElement order, int number)
    {
        return order
            .GetProperty("operations")
            .EnumerateArray()
            .Single(jsonElement => jsonElement.GetProperty("operationNumber").GetInt32() == number)
            .GetProperty("id")
            .GetGuid();
    }

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"{(int)response.StatusCode} {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: {await response.Content.ReadAsStringAsync()}");
        }
        return response.StatusCode == HttpStatusCode.NoContent ? default : await response.JsonAsync();
    }

    internal static async Task<Guid> Unit(HttpClient client, string code)
    {
        var units = await Ok(client.GetAsync($"/api/v1/master-data/units?search={code}&pageSize=100"));
        return units
            .GetProperty("items")
            .EnumerateArray()
            .First(jsonElement => jsonElement.GetProperty("code").GetString() == code)
            .GetProperty("id")
            .GetGuid();
    }

    internal static async Task<Guid> Material(
        HttpClient client,
        string code,
        string type,
        Guid unitOfMeasureId,
        bool isLotControlled,
        bool isSerialControlled = false)
    {
        return (await Ok(client.PostJsonAsync("/api/v1/master-data/materials",
                new
                {
                    code,
                    name = code,
                    type,
                    baseUomId = unitOfMeasureId,
                    isLotControlled,
                    isSerialControlled
                }))).GetProperty("id").GetGuid();
    }
}
