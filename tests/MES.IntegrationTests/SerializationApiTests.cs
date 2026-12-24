using System.Net;
using System.Text.Json;
using MES.Production;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MES.IntegrationTests;

/// <summary>Serial number schemes, defect level rules, one order one line, and no booking of units with open defects.</summary>
[Collection(nameof(ApiCollection))]
public class SerializationApiTests(MesApiFactory factory)
{
    private const string Serialization = "/api/v1/serialization";
    private const string Prod = "/api/v1/production";
    private const string Rework = "/api/v1/rework";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    [Fact]
    public async Task A_serial_scheme_gives_unique_numbers_and_the_defect_level_rule_decides_what_a_report_needs()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "ser.operator", "Operator");
        var operatorClient = await factory.LoginAsync("ser.operator", TestUsers.Password);
        var eachUnit = await ProductionApiTests.Unit(admin, "EA");
        var serialMaterial = await ProductionApiTests.Material(admin, "SER-UNIT", "FinishedGood", eachUnit, isLotControlled: false, isSerialControlled: true);
        var plainMaterial = await ProductionApiTests.Material(admin, "SER-PLAIN", "RawMaterial", eachUnit, isLotControlled: false);

        var scheme = new { pattern = "SN{YY}-{MATERIAL}-{SEQ}", sequenceLength = 4, startAt = 100, resetPolicy = "Yearly" };
        (await admin.PutJsonAsync($"{Serialization}/schemes/{plainMaterial}", scheme)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await admin.PutJsonAsync($"{Serialization}/schemes/{serialMaterial}", new { pattern = "NO-NUMBER", sequenceLength = 4, startAt = 1, resetPolicy = "Never" }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await operatorClient.PutJsonAsync($"{Serialization}/schemes/{serialMaterial}", scheme)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var saved = await Ok(admin.PutJsonAsync($"{Serialization}/schemes/{serialMaterial}", scheme));
        saved.GetProperty("example").GetString()!.ShouldEndWith("SER-UNIT-0100");

        var reserved = await Ok(admin.PostJsonAsync($"{Serialization}/schemes/{serialMaterial}/reserve", new { count = 3 }));
        var numbers = reserved.GetProperty("serialNumbers").EnumerateArray().Select(item => item.GetString()!).ToList();
        numbers.Count.ShouldBe(3);
        numbers.Distinct().Count().ShouldBe(3);
        numbers[0].ShouldEndWith("-0100");
        var second = await Ok(admin.PostJsonAsync($"{Serialization}/schemes/{serialMaterial}/reserve", new { count = 2 }));
        second.GetProperty("serialNumbers")[0].GetString().ShouldEndWith("-0103");
        var preview = await Ok(admin.GetAsync($"{Serialization}/schemes/{serialMaterial}/preview?count=2"));
        preview.GetProperty("serialNumbers")[0].GetString().ShouldEndWith("-0105");

        // defect level: with the rule Unit a defect report needs a serial number
        var plant = await Org.FindAsync(admin, "PUN1");
        (await admin.PostJsonAsync($"{Rework}", new { problemDescription = "Scratch", quantity = 1 })).StatusCode.ShouldBe(HttpStatusCode.Created);
        var rule = await Ok(admin.PutJsonAsync(
            $"{Serialization}/defect-granularity",
            new { scope = "Plant", scopeId = plant, granularity = "Order" }));
        try
        {
            // the rule only applies when the order (and so the plant) is known; here no order is given
            (await operatorClient.PostJsonAsync($"{Rework}", new { problemDescription = "No order", quantity = 1 })).StatusCode.ShouldBe(HttpStatusCode.Created);
            (await operatorClient.PutJsonAsync($"{Serialization}/defect-granularity", new { scope = "Plant", scopeId = plant, granularity = "Unit" }))
                .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
        finally
        {
            await admin.DeleteAsync($"{Serialization}/defect-granularity/{rule.GetProperty("id").GetGuid()}");
        }
        (await Ok(admin.GetAsync($"{Serialization}/defect-granularity"))).EnumerateArray().Any().ShouldBeFalse();
    }

    [Fact]
    public async Task One_order_has_one_line_and_open_defects_stop_the_booking_of_good_units()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "ser2.planner", "ProductionPlanner");
        await TestUsers.CreateAsync(admin, "ser2.super", "ProductionSupervisor");
        await TestUsers.CreateAsync(admin, "ser2.operator", "Operator");
        await TestUsers.CreateAsync(admin, "ser2.qa", "QualityManager");
        var planner = await factory.LoginAsync("ser2.planner", TestUsers.Password);
        var supervisor = await factory.LoginAsync("ser2.super", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("ser2.operator", TestUsers.Password);
        var qualityClient = await factory.LoginAsync("ser2.qa", TestUsers.Password);
        var (product, _, plant, workCenterId) = await ProductionApiTests.SetUpProductAsync(admin, qualityClient, "OL");
        var lineId = await Org.FindAsync(admin, "L1");

        var options = factory.Services.GetRequiredService<IOptions<ProductionOptions>>().Value;
        options.RequireProductionLine = true;
        try
        {
            // ---- one order, one line -----------------------------------------------------------------
            var withoutLine = await planner.PostJsonAsync($"{Prod}/orders", new { productId = product, plantId = plant, quantity = 10 });
            withoutLine.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await withoutLine.Content.ReadAsStringAsync()).ShouldContain("exactly one production line");

            options.RequireProductionLine = false;
            var lineless = await Ok(planner.PostJsonAsync($"{Prod}/orders", new { productId = product, plantId = plant, quantity = 10 }));
            options.RequireProductionLine = true;
            var linelessId = lineless.GetProperty("id").GetGuid();
            var cannotRelease = await planner.PostJsonAsync($"{Prod}/orders/{linelessId}/release", new { });
            cannotRelease.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            (await cannotRelease.Content.ReadAsStringAsync()).ShouldContain("no production line");
            (await planner.PostJsonAsync($"{Prod}/orders/{linelessId}/reschedule", new { plannedStart = DateTimeOffset.UtcNow, dueDate = DateTimeOffset.UtcNow.AddDays(3) }))
                .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

            var order = await Ok(planner.PostJsonAsync(
                $"{Prod}/orders", new { productId = product, plantId = plant, quantity = 10, productionLineId = lineId, release = true }));
            var orderId = order.GetProperty("id").GetGuid();
            var orderNumber = order.GetProperty("number").GetString();
            order.GetProperty("status").GetString().ShouldBe("Released");
            (await planner.PutJsonAsync($"{Prod}/orders/{orderId}/planning", new { priority = 5, productionLineId = (Guid?)null }))
                .StatusCode.ShouldBe(HttpStatusCode.BadRequest);

            // ---- no booking of units with open defects -----------------------------------------------
            var operation10 = order.GetProperty("operations").EnumerateArray()
                .Single(operation => operation.GetProperty("operationNumber").GetInt32() == 10).GetProperty("id").GetGuid();
            var machines = (await Ok(operatorClient.GetAsync($"{Prod}/work-centers?plantId={plant}"))).EnumerateArray()
                .Single(workCenter => workCenter.GetProperty("id").GetGuid() == workCenterId).GetProperty("machines");
            var machine = machines[0].GetProperty("id").GetGuid();
            await Ok(planner.PostJsonAsync($"{Prod}/operations/{operation10}/dispatch", new { machineId = machine, sequence = 10 }));
            await Ok(operatorClient.PostJsonAsync($"{Prod}/operations/{operation10}/start", new { machineId = machine }));

            // defect level Unit for this product: a defect report needs the serial number of the unit
            var unitRule = await Ok(admin.PutJsonAsync(
                $"{Serialization}/defect-granularity", new { scope = "Product", scopeId = product, granularity = "Unit" }));
            var withoutSerial = await operatorClient.PostJsonAsync(Rework, new { problemDescription = "Burr", quantity = 1, productionOrderNumber = orderNumber });
            withoutSerial.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await withoutSerial.Content.ReadAsStringAsync()).ShouldContain("per unit");
            await admin.DeleteAsync($"{Serialization}/defect-granularity/{unitRule.GetProperty("id").GetGuid()}");

            var defect = await Ok(operatorClient.PostJsonAsync(
                Rework, new { problemDescription = "Burr on 3 units", quantity = 3, productionOrderNumber = orderNumber }));
            var reworkId = defect.GetProperty("id").GetGuid();

            var tooMany = await operatorClient.PostJsonAsync($"{Prod}/operations/{operation10}/confirm", new { goodQuantity = 8 });
            tooMany.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            var message = await tooMany.Content.ReadAsStringAsync();
            message.ShouldContain(defect.GetProperty("number").GetString()!);
            await Ok(operatorClient.PostJsonAsync($"{Prod}/operations/{operation10}/confirm", new { goodQuantity = 7 }));

            // once the defect is scrapped it no longer blocks
            await Ok(supervisor.PostJsonAsync($"{Rework}/{reworkId}/decision", new { disposition = "Scrap", notes = "Burr cannot be removed" }));
            await Ok(operatorClient.PostJsonAsync($"{Prod}/operations/{operation10}/confirm", new { goodQuantity = 3 }));
        }
        finally
        {
            options.RequireProductionLine = false;
        }
    }
}
