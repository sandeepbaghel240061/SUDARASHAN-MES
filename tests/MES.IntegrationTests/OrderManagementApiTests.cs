using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>
/// End-to-end checks of order management: readiness check and guarded release, priority, reschedule, reopen, bulk
/// actions and the archive of finished orders in the historical database.
/// </summary>
[Collection(nameof(ApiCollection))]
public class OrderManagementApiTests(MesApiFactory factory)
{
    private const string Prod = "/api/v1/production";

    [Fact]
    public async Task Readiness_priority_reschedule_reopen_and_bulk_actions()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "om.planner", "ProductionPlanner");
        await TestUsers.CreateAsync(admin, "om.operator", "Operator");
        await TestUsers.CreateAsync(admin, "om.super", "ProductionSupervisor");
        await TestUsers.CreateAsync(admin, "om.qa", "QualityManager");
        var planner = await factory.LoginAsync("om.planner", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("om.operator", TestUsers.Password);
        var supervisor = await factory.LoginAsync("om.super", TestUsers.Password);
        var qualityClient = await factory.LoginAsync("om.qa", TestUsers.Password);
        var (product, _, plant, _) = await ProductionApiTests.SetUpProductAsync(admin, qualityClient, "OM");

        var order = await Ok(planner.PostJsonAsync(
            $"{Prod}/orders",
            new { productId = product, plantId = plant, quantity = 10, priority = 5 }));
        var orderId = order.GetProperty("id").GetGuid();

        // No stock: a material warning, but the order can be released. When material availability is required, it cannot.
        var readiness = await Ok(planner.GetAsync($"{Prod}/orders/{orderId}/readiness"));
        readiness.GetProperty("canRelease").GetBoolean().ShouldBeTrue();
        readiness.GetProperty("items").EnumerateArray().ShouldContain(
            item => item.GetProperty("category").GetString() == "Material"
                && item.GetProperty("severity").GetString() == "Warning");
        var strictReadiness = await Ok(planner.GetAsync($"{Prod}/orders/{orderId}/readiness?requireMaterial=true"));
        strictReadiness.GetProperty("canRelease").GetBoolean().ShouldBeFalse();
        strictReadiness.GetProperty("blockingCount").GetInt32().ShouldBeGreaterThan(0);

        // The planner cannot override; the supervisor can, with a reason, and the reason is kept in the history.
        var refused = await planner.PostJsonAsync($"{Prod}/orders/{orderId}/release", new { requireMaterialAvailability = true });
        refused.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await refused.Content.ReadAsStringAsync()).ShouldContain("not ready for release");
        (await planner.PostJsonAsync(
            $"{Prod}/orders/{orderId}/release",
            new { requireMaterialAvailability = true, overrideReason = "Steel arrives tonight" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var released = await Ok(supervisor.PostJsonAsync(
            $"{Prod}/orders/{orderId}/release",
            new { requireMaterialAvailability = true, overrideReason = "Steel arrives tonight" }));
        released.GetProperty("status").GetString().ShouldBe("Released");
        HistoryMessages(released).ShouldContain(message => message.Contains("Steel arrives tonight"));

        // An order created in the MES is an MES order and its dates stay editable; the list can filter by source.
        released.GetProperty("source").GetString().ShouldBe("Mes");
        (await Ok(planner.GetAsync($"{Prod}/orders?source=Mes&search={released.GetProperty("number").GetString()}")))
            .GetProperty("totalCount").GetInt32().ShouldBe(1);
        (await Ok(planner.GetAsync($"{Prod}/orders?source=Erp&search={released.GetProperty("number").GetString()}")))
            .GetProperty("totalCount").GetInt32().ShouldBe(0);

        // Priority and dates.
        var reprioritised = await Ok(planner.PostJsonAsync($"{Prod}/orders/{orderId}/priority", new { priority = 2 }));
        reprioritised.GetProperty("priority").GetInt32().ShouldBe(2);
        (await planner.PostJsonAsync($"{Prod}/orders/{orderId}/priority", new { priority = 12 }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var plannedStart = DateTimeOffset.UtcNow.AddDays(2);
        var dueDate = DateTimeOffset.UtcNow.AddDays(6);
        var rescheduled = await Ok(planner.PostJsonAsync(
            $"{Prod}/orders/{orderId}/reschedule",
            new { plannedStart, dueDate, reason = "Customer moved the delivery" }));
        rescheduled.GetProperty("dueDate").GetDateTimeOffset().ShouldBe(dueDate, TimeSpan.FromSeconds(1));
        HistoryMessages(rescheduled).ShouldContain(message => message.Contains("Customer moved the delivery"));
        (await planner.PostJsonAsync(
            $"{Prod}/orders/{orderId}/reschedule",
            new { plannedStart = dueDate, dueDate = plannedStart })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // Produce everything, complete, then reopen (supervisor only, with a reason).
        var operation10 = OperationId(rescheduled, 10);
        var operation20 = OperationId(rescheduled, 20);
        await Ok(operatorClient.PostJsonAsync($"{Prod}/operations/{operation10}/start", new { }));
        await Ok(operatorClient.PostJsonAsync($"{Prod}/operations/{operation10}/confirm", new { goodQuantity = 10 }));
        await Ok(operatorClient.PostAsync($"{Prod}/operations/{operation10}/complete", null));
        await Ok(operatorClient.PostJsonAsync($"{Prod}/operations/{operation20}/start", new { }));
        var completed = await Ok(operatorClient.PostJsonAsync(
            $"{Prod}/operations/{operation20}/confirm",
            new { goodQuantity = 10, isFinal = true }));
        completed.GetProperty("goodQuantity").GetDecimal().ShouldBe(10m);
        (await Ok(planner.GetAsync($"{Prod}/orders/{orderId}"))).GetProperty("status").GetString().ShouldBe("Completed");

        (await planner.PostJsonAsync($"{Prod}/orders/{orderId}/reopen", new { reason = "More units needed" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await supervisor.PostJsonAsync($"{Prod}/orders/{orderId}/reopen", new { reason = " " }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var reopened = await Ok(supervisor.PostJsonAsync($"{Prod}/orders/{orderId}/reopen", new { reason = "More units needed" }));
        reopened.GetProperty("status").GetString().ShouldBe("InProgress");
        HistoryMessages(reopened).ShouldContain(message => message.Contains("More units needed"));

        // Bulk: two Created orders are released, the reopened order cannot be released again, and the failure is reported.
        var secondOrderId = (await Ok(planner.PostJsonAsync(
            $"{Prod}/orders", new { productId = product, plantId = plant, quantity = 3 }))).GetProperty("id").GetGuid();
        var thirdOrderId = (await Ok(planner.PostJsonAsync(
            $"{Prod}/orders", new { productId = product, plantId = plant, quantity = 4 }))).GetProperty("id").GetGuid();
        var bulk = await Ok(planner.PostJsonAsync(
            $"{Prod}/orders/bulk",
            new { orderIds = new[] { secondOrderId, thirdOrderId, orderId }, action = "Release" }));
        bulk.GetProperty("succeededCount").GetInt32().ShouldBe(2);
        bulk.GetProperty("failedCount").GetInt32().ShouldBe(1);
        bulk.GetProperty("results").EnumerateArray().Single(result => !result.GetProperty("succeeded").GetBoolean())
            .GetProperty("orderId").GetGuid().ShouldBe(orderId);
        var bulkPriority = await Ok(planner.PostJsonAsync(
            $"{Prod}/orders/bulk",
            new { orderIds = new[] { secondOrderId, thirdOrderId }, action = "SetPriority", priority = 1 }));
        bulkPriority.GetProperty("succeededCount").GetInt32().ShouldBe(2);
        (await Ok(planner.GetAsync($"{Prod}/orders/{thirdOrderId}"))).GetProperty("priority").GetInt32().ShouldBe(1);
        (await planner.PostJsonAsync($"{Prod}/orders/bulk", new { orderIds = Array.Empty<Guid>(), action = "Release" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        // An operator may not plan: every order is reported as failed, none is changed.
        var operatorBulk = await Ok(operatorClient.PostJsonAsync(
            $"{Prod}/orders/bulk",
            new { orderIds = new[] { secondOrderId }, action = "Hold", reason = "Not allowed" }));
        operatorBulk.GetProperty("failedCount").GetInt32().ShouldBe(1);
        (await Ok(planner.GetAsync($"{Prod}/orders/{secondOrderId}"))).GetProperty("status").GetString().ShouldBe("Released");
    }

    [Fact]
    public async Task Release_is_blocked_while_the_planned_machine_is_down_unless_a_supervisor_overrides()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "om2.planner", "ProductionPlanner");
        await TestUsers.CreateAsync(admin, "om2.super", "ProductionSupervisor");
        await TestUsers.CreateAsync(admin, "om2.qa", "QualityManager");
        var planner = await factory.LoginAsync("om2.planner", TestUsers.Password);
        var supervisor = await factory.LoginAsync("om2.super", TestUsers.Password);
        var qualityClient = await factory.LoginAsync("om2.qa", TestUsers.Password);
        var plantId = await Org.FindAsync(admin, "PUN1");
        Guid machineId = Guid.Empty;
        var (product, _, plant, _) = await ProductionApiTests.SetUpProductAsync(
            admin,
            qualityClient,
            "OB",
            machineOnFirstOperation: async workCenterId =>
            {
                machineId = (await Ok(admin.PostJsonAsync(
                    "/api/v1/organization/machines",
                    new { parentId = workCenterId, code = "OM-PRESS", name = "Order test press" }))).GetProperty("id").GetGuid();
                return machineId;
            });
        var equipmentId = (await Ok(admin.PostJsonAsync(
            "/api/v1/engineering/equipment",
            new { code = "OM-PRESS-EQ", name = "Order test press", @class = "Machine", plantId, machineId })))
            .GetProperty("id").GetGuid();
        var orderId = (await Ok(planner.PostJsonAsync(
            $"{Prod}/orders", new { productId = product, plantId = plant, quantity = 5 }))).GetProperty("id").GetGuid();
        (await Ok(planner.GetAsync($"{Prod}/orders/{orderId}/readiness"))).GetProperty("canRelease").GetBoolean().ShouldBeTrue();

        // A breakdown puts the equipment of the machine down.
        var breakdown = await Ok(admin.PostJsonAsync(
            "/api/v1/maintenance/work-orders",
            new { type = "Breakdown", priority = "Emergency", title = "Press down", equipmentId, failureStartedAtUtc = DateTimeOffset.UtcNow.AddHours(-1) }));
        var readiness = await Ok(planner.GetAsync($"{Prod}/orders/{orderId}/readiness"));
        readiness.GetProperty("canRelease").GetBoolean().ShouldBeFalse();
        readiness.GetProperty("items").EnumerateArray().ShouldContain(
            item => item.GetProperty("severity").GetString() == "Blocking"
                && item.GetProperty("message").GetString()!.Contains("OM-PRESS-EQ"));
        var refused = await planner.PostAsync($"{Prod}/orders/{orderId}/release", null);
        refused.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await refused.Content.ReadAsStringAsync()).ShouldContain("OM-PRESS-EQ");

        var released = await Ok(supervisor.PostJsonAsync(
            $"{Prod}/orders/{orderId}/release",
            new { overrideReason = "Using the spare tooling" }));
        released.GetProperty("status").GetString().ShouldBe("Released");
        HistoryMessages(released).ShouldContain(message => message.Contains("Using the spare tooling"));

        // Repair the press again so the machine of the shared work center is usable by the other tests.
        var breakdownId = breakdown.GetProperty("workOrder").GetProperty("id").GetGuid();
        await Ok(admin.PostJsonAsync($"/api/v1/maintenance/work-orders/{breakdownId}/start", new { }));
        await Ok(admin.PostJsonAsync($"/api/v1/maintenance/work-orders/{breakdownId}/complete", new { failureCode = "HYD", cause = "Seal leaking", remedy = "Seal replaced" }));
    }

    [Fact]
    public async Task Finished_orders_are_copied_to_the_historical_database_and_leave_the_live_list()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "om3.planner", "ProductionPlanner");
        await TestUsers.CreateAsync(admin, "om3.super", "ProductionSupervisor");
        await TestUsers.CreateAsync(admin, "om3.qa", "QualityManager");
        var planner = await factory.LoginAsync("om3.planner", TestUsers.Password);
        var supervisor = await factory.LoginAsync("om3.super", TestUsers.Password);
        var qualityClient = await factory.LoginAsync("om3.qa", TestUsers.Password);
        var (product, _, plant, _) = await ProductionApiTests.SetUpProductAsync(admin, qualityClient, "OA");

        var order = await Ok(planner.PostJsonAsync(
            $"{Prod}/orders",
            new { productId = product, plantId = plant, quantity = 7, externalReference = "ERP-ARCHIVE-77" }));
        var orderId = order.GetProperty("id").GetGuid();
        var orderNumber = order.GetProperty("number").GetString()!;
        await Ok(planner.PostJsonAsync($"{Prod}/orders/{orderId}/cancel", new { reason = "Customer cancelled" }));

        (await planner.PostJsonAsync($"{Prod}/orders/archive/run", new { olderThanDays = 0 }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var run = await Ok(supervisor.PostJsonAsync($"{Prod}/orders/archive/run", new { olderThanDays = 0 }));
        run.GetProperty("archiveConfigured").GetBoolean().ShouldBeTrue();
        run.GetProperty("archivedCount").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
        run.GetProperty("failedCount").GetInt32().ShouldBe(0);

        // The live list no longer shows it (unless asked), the order itself is still there and marked in its history.
        (await Ok(planner.GetAsync($"{Prod}/orders?search={orderNumber}"))).GetProperty("totalCount").GetInt32().ShouldBe(0);
        (await Ok(planner.GetAsync($"{Prod}/orders?search={orderNumber}&includeArchived=true")))
            .GetProperty("totalCount").GetInt32().ShouldBe(1);
        var live = await Ok(planner.GetAsync($"{Prod}/orders/{orderId}"));
        live.GetProperty("status").GetString().ShouldBe("Cancelled");
        live.GetProperty("history").EnumerateArray().ShouldContain(
            historyEvent => historyEvent.GetProperty("kind").GetString() == "Archived");

        // The archive finds it by number or ERP reference and returns the complete order.
        var found = await Ok(planner.GetAsync($"{Prod}/orders/archive?search=ERP-ARCHIVE-77"));
        found.GetProperty("totalCount").GetInt32().ShouldBe(1);
        found.GetProperty("items")[0].GetProperty("number").GetString().ShouldBe(orderNumber);
        var archived = await Ok(planner.GetAsync($"{Prod}/orders/archive/{orderId}"));
        archived.GetProperty("summary").GetProperty("status").GetString().ShouldBe("Cancelled");
        archived.GetProperty("order").GetProperty("number").GetString().ShouldBe(orderNumber);
        archived.GetProperty("order").GetProperty("operations").GetArrayLength().ShouldBe(2);
        (await planner.GetAsync($"{Prod}/orders/archive/{Guid.NewGuid()}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // A second run has nothing left to archive for this order.
        var secondRun = await Ok(supervisor.PostJsonAsync($"{Prod}/orders/archive/run", new { olderThanDays = 0 }));
        (await Ok(planner.GetAsync($"{Prod}/orders/archive?search={orderNumber}"))).GetProperty("totalCount").GetInt32().ShouldBe(1);
        _ = secondRun;
    }

    private static IEnumerable<string> HistoryMessages(JsonElement order)
    {
        return order.GetProperty("history").EnumerateArray().Select(historyEvent => historyEvent.GetProperty("message").GetString()!);
    }

    private static Guid OperationId(JsonElement order, int number)
    {
        return order.GetProperty("operations").EnumerateArray()
            .Single(operation => operation.GetProperty("operationNumber").GetInt32() == number)
            .GetProperty("id").GetGuid();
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
}
