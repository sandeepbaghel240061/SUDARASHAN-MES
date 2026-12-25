using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>The capacity planning view through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class CapacityLoadApiTests(MesApiFactory factory)
{
    private const string Prod = "/api/v1/production";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    [Fact]
    public async Task Open_operations_show_up_as_unscheduled_load_and_then_on_days_after_scheduling()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "cap.planner", "ProductionPlanner");
        await TestUsers.CreateAsync(admin, "cap.qa", "QualityManager");
        var planner = await factory.LoginAsync("cap.planner", TestUsers.Password);
        var quality = await factory.LoginAsync("cap.qa", TestUsers.Password);
        var (product, _, plant, workCenterId) = await ProductionApiTests.SetUpProductAsync(admin, quality, "CAP");

        (await planner.GetAsync($"{Prod}/schedule/capacity-load?plantId={plant}&days=0")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await planner.GetAsync($"{Prod}/schedule/capacity-load?plantId={Guid.NewGuid()}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        await Ok(planner.PostJsonAsync($"{Prod}/orders", new { productId = product, plantId = plant, quantity = 10, release = true }));
        var before = await Ok(planner.GetAsync($"{Prod}/schedule/capacity-load?plantId={plant}&days=7"));
        var workCenterBefore = before.GetProperty("workCenters").EnumerateArray().Single(row => row.GetProperty("workCenterId").GetGuid() == workCenterId);
        workCenterBefore.GetProperty("unscheduledMinutes").GetDecimal().ShouldBeGreaterThan(0m);
        workCenterBefore.GetProperty("days").GetArrayLength().ShouldBe(7);

        await Ok(planner.PostJsonAsync($"{Prod}/schedule/apply", new { plantId = plant, mode = "Finite", rule = "Priority" }));
        var after = await Ok(planner.GetAsync($"{Prod}/schedule/capacity-load?plantId={plant}&days=7"));
        var workCenterAfter = after.GetProperty("workCenters").EnumerateArray().Single(row => row.GetProperty("workCenterId").GetGuid() == workCenterId);
        workCenterAfter.GetProperty("unscheduledMinutes").GetDecimal().ShouldBe(0m);
        (workCenterAfter.GetProperty("totalLoadMinutes").GetDecimal() + workCenterAfter.GetProperty("beyondHorizonMinutes").GetDecimal())
            .ShouldBeGreaterThan(0m);
    }
}
