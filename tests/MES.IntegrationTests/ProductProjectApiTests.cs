using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>A whole product set up in one call and run through an order with unit serial numbers.</summary>
[Collection(nameof(ApiCollection))]
public class ProductProjectApiTests(MesApiFactory factory)
{
    private const string Projects = "/api/v1/product-projects";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    [Fact]
    public async Task The_sample_pump_project_is_created_and_one_order_runs_through_with_unique_unit_numbers()
    {
        var admin = await factory.LoginAsync();
        var template = await Ok(admin.GetAsync($"{Projects}/template?productCode=PP-PUMP"));
        template.GetProperty("components").GetArrayLength().ShouldBe(5);

        var project = await Ok(admin.PostJsonAsync(Projects, template));
        project.GetProperty("isSerialized").GetBoolean().ShouldBeTrue();
        project.GetProperty("serialExample").GetString().ShouldNotBeNullOrEmpty();

        // the same code cannot be used twice
        (await admin.PostJsonAsync(Projects, template)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var list = await Ok(admin.GetAsync(Projects));
        var summary = list.EnumerateArray().Single(item => item.GetProperty("productCode").GetString() == "PP-PUMP");
        summary.GetProperty("hasReleasedBom").GetBoolean().ShouldBeTrue();
        summary.GetProperty("hasReleasedRouting").GetBoolean().ShouldBeTrue();

        var productId = project.GetProperty("productId").GetGuid();
        var firstRun = await Ok(admin.PostJsonAsync($"{Projects}/walkthrough", new { productId, quantity = 3 }));
        firstRun.GetProperty("finalStatus").GetString().ShouldBe("Completed");
        var firstNumbers = firstRun.GetProperty("serialNumbers").EnumerateArray().Select(item => item.GetString()!).ToList();
        firstNumbers.Count.ShouldBe(3);

        var secondRun = await Ok(admin.PostJsonAsync($"{Projects}/walkthrough", new { productId, quantity = 2 }));
        var secondNumbers = secondRun.GetProperty("serialNumbers").EnumerateArray().Select(item => item.GetString()!).ToList();
        firstNumbers.Concat(secondNumbers).Distinct().Count().ShouldBe(5);
    }

    [Fact]
    public async Task A_product_that_is_not_serialized_runs_with_quantities_only()
    {
        var admin = await factory.LoginAsync();
        var template = await Ok(admin.GetAsync($"{Projects}/template?productCode=PP-PLAIN"));
        var request = JsonSerializer.SerializeToNode(template)!.AsObject();
        request["isSerialized"] = false;
        var project = await Ok(admin.PostJsonAsync(Projects, request));
        project.GetProperty("serialExample").ValueKind.ShouldBe(JsonValueKind.Null);
        var run = await Ok(admin.PostJsonAsync($"{Projects}/walkthrough", new { productId = project.GetProperty("productId").GetGuid(), quantity = 4 }));
        run.GetProperty("serialNumbers").GetArrayLength().ShouldBe(0);
        run.GetProperty("finalStatus").GetString().ShouldBe("Completed");
    }

    [Fact]
    public async Task Operators_cannot_create_projects()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "pp.operator", "Operator");
        var operatorClient = await factory.LoginAsync("pp.operator", TestUsers.Password);
        var template = await Ok(admin.GetAsync($"{Projects}/template?productCode=PP-DENIED"));
        (await operatorClient.PostJsonAsync(Projects, template)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
