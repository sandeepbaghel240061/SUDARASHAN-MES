using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>Energy meters, readings, emission factors and the summary through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class EnergyApiTests(MesApiFactory factory)
{
    private const string Energy = "/api/v1/energy";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    [Fact]
    public async Task Readings_give_consumption_and_the_summary_applies_the_emission_factor()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "nrg.operator", "Operator");
        var operatorClient = await factory.LoginAsync("nrg.operator", TestUsers.Password);

        (await operatorClient.PostJsonAsync($"{Energy}/meters", new { code = "NRG-EL-1", name = "Hall", energyType = "Electricity", uomCode = "KWH" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var meter = await Ok(admin.PostJsonAsync($"{Energy}/meters", new { code = "NRG-EL-1", name = "Hall", energyType = "Electricity", uomCode = "KWH" }));
        var meterId = meter.GetProperty("id").GetGuid();
        (await admin.PostJsonAsync($"{Energy}/meters", new { code = "NRG-EL-1", name = "Again", energyType = "Electricity", uomCode = "KWH" }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var baseTime = DateTimeOffset.UtcNow.AddDays(-2);
        await Ok(operatorClient.PostJsonAsync($"{Energy}/meters/{meterId}/readings", new { readingValue = 1000, readingAtUtc = baseTime }));
        var second = await Ok(operatorClient.PostJsonAsync($"{Energy}/meters/{meterId}/readings", new { readingValue = 1400, readingAtUtc = baseTime.AddHours(8), productionOrderNumber = "nrg-po-1" }));
        second.GetProperty("consumption").GetDecimal().ShouldBe(400m);
        (await operatorClient.PostJsonAsync($"{Energy}/meters/{meterId}/readings", new { readingValue = 10, readingAtUtc = baseTime.AddHours(9) }))
            .StatusCode.ShouldBe((HttpStatusCode)422);

        var before = await Ok(admin.GetAsync($"{Energy}/summary"));
        var electricityBefore = before.GetProperty("byEnergyType").EnumerateArray().First(row => row.GetProperty("energyType").GetString() == "Electricity");
        electricityBefore.GetProperty("emissionFactorMissing").GetBoolean().ShouldBeTrue();

        await Ok(admin.PostJsonAsync($"{Energy}/emission-factors", new { energyType = "Electricity", uomCode = "KWH", kilogramsCo2PerUnit = 0.5, validFromUtc = baseTime.AddDays(-1) }));
        var summary = await Ok(admin.GetAsync($"{Energy}/summary"));
        var electricity = summary.GetProperty("byEnergyType").EnumerateArray().First(row => row.GetProperty("energyType").GetString() == "Electricity");
        electricity.GetProperty("emissionFactorMissing").GetBoolean().ShouldBeFalse();
        var order = summary.GetProperty("byProductionOrder").EnumerateArray().First(row => row.GetProperty("productionOrderNumber").GetString() == "NRG-PO-1");
        order.GetProperty("consumption").GetDecimal().ShouldBe(400m);
        order.GetProperty("kilogramsCo2").GetDecimal().ShouldBe(200m);
        // The order does not exist as a production order here, so there are no good units and no per-unit figure.
        order.GetProperty("goodQuantity").GetDecimal().ShouldBe(0m);
        order.GetProperty("consumptionPerGoodUnit").ValueKind.ShouldBe(JsonValueKind.Null);

        var list = await Ok(operatorClient.GetAsync($"{Energy}/meters/{meterId}/readings"));
        list.GetProperty("items").GetArrayLength().ShouldBe(2);
    }
}
