using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>Master recipes and batch records through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class RecipeApiTests(MesApiFactory factory)
{
    private const string Recipes = "/api/v1/recipes";
    private const string Batches = "/api/v1/batches";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    [Fact]
    public async Task A_recipe_is_released_and_a_batch_runs_with_deviation_through_to_completion()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "rcp.engineer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "rcp.operator", "Operator");
        await TestUsers.CreateAsync(admin, "rcp.qa", "QualityManager");
        var engineer = await factory.LoginAsync("rcp.engineer", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("rcp.operator", TestUsers.Password);
        var quality = await factory.LoginAsync("rcp.qa", TestUsers.Password);

        var kilogram = await ProductionApiTests.Unit(admin, "KG");
        await ProductionApiTests.Material(admin, "RCP-SYRUP", "FinishedGood", kilogram, isLotControlled: true);
        await ProductionApiTests.Material(admin, "RCP-SUGAR", "RawMaterial", kilogram, isLotControlled: true);

        // permissions and validation
        (await operatorClient.PostJsonAsync(Recipes, new { code = "RCP-1", revision = "A", name = "Syrup", productMaterialCode = "RCP-SYRUP", batchSize = 100 }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await engineer.PostJsonAsync(Recipes, new { code = "RCP-1", revision = "A", name = "Syrup", productMaterialCode = "NOPE", batchSize = 100 }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var recipe = await Ok(engineer.PostJsonAsync(Recipes, new { code = "RCP-1", revision = "A", name = "Syrup", productMaterialCode = "RCP-SYRUP", batchSize = 100 }));
        var recipeId = recipe.GetProperty("id").GetGuid();
        (await engineer.PostJsonAsync($"{Recipes}/{recipeId}/release", new { })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await quality.PostJsonAsync($"{Recipes}/{recipeId}/release", new { })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        await Ok(engineer.PostJsonAsync($"{Recipes}/{recipeId}/ingredients", new { materialCode = "RCP-SUGAR", quantityPerBatch = 40, tolerancePercent = 2 }));
        await Ok(engineer.PostJsonAsync($"{Recipes}/{recipeId}/phases", new { name = "Mix", instruction = "Mix until clear" }));
        await Ok(engineer.PostJsonAsync($"{Recipes}/{recipeId}/phases", new { name = "Heat" }));
        await Ok(engineer.PostJsonAsync($"{Recipes}/{recipeId}/parameters", new { phaseSequence = 2, name = "Temperature", unit = "C", target = 80, minimum = 78, maximum = 82, isCritical = true }));
        (await engineer.PostJsonAsync($"{Recipes}/{recipeId}/parameters", new { phaseSequence = 9, name = "X" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // a draft recipe cannot make a batch
        (await operatorClient.PostJsonAsync(Batches, new { recipeId, plannedQuantity = 200 })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(quality.PostJsonAsync($"{Recipes}/{recipeId}/release", new { }));
        (await engineer.PostJsonAsync($"{Recipes}/{recipeId}/phases", new { name = "Late" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var revision = await Ok(engineer.PostJsonAsync($"{Recipes}/{recipeId}/revisions", new { revision = "B" }));
        revision.GetProperty("status").GetString().ShouldBe("Draft");
        revision.GetProperty("phases").GetArrayLength().ShouldBe(2);

        // batch of 200 = twice the nominal size
        var batch = await Ok(operatorClient.PostJsonAsync(Batches, new { recipeId, plannedQuantity = 200, productionOrderNumber = "PO-X" }));
        var batchId = batch.GetProperty("id").GetGuid();
        batch.GetProperty("number").GetString()!.ShouldStartWith("BAT-");
        var ingredient = batch.GetProperty("ingredients")[0];
        ingredient.GetProperty("plannedQuantity").GetDecimal().ShouldBe(80m);
        var ingredientId = ingredient.GetProperty("id").GetGuid();

        (await operatorClient.PostJsonAsync($"{Batches}/{batchId}/phases/1/start", new { })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(operatorClient.PostJsonAsync($"{Batches}/{batchId}/start", new { }));
        (await operatorClient.PostJsonAsync($"{Batches}/{batchId}/ingredients/{ingredientId}/weigh", new { actualQuantity = 90, lotNumber = "SUGAR-1" }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(operatorClient.PostJsonAsync($"{Batches}/{batchId}/ingredients/{ingredientId}/weigh", new { actualQuantity = 80.4, lotNumber = "SUGAR-1" }));

        await Ok(operatorClient.PostJsonAsync($"{Batches}/{batchId}/phases/1/start", new { }));
        await Ok(operatorClient.PostJsonAsync($"{Batches}/{batchId}/phases/1/complete", new { }));
        (await operatorClient.PostJsonAsync($"{Batches}/{batchId}/phases/2/start", new { })).IsSuccessStatusCode.ShouldBeTrue();
        (await operatorClient.PostJsonAsync($"{Batches}/{batchId}/phases/2/complete", new { })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await operatorClient.PostJsonAsync($"{Batches}/{batchId}/phases/2/values", new { parameter = "Temperature", value = 90 })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var withDeviation = await Ok(operatorClient.PostJsonAsync($"{Batches}/{batchId}/phases/2/values", new { parameter = "Temperature", value = 90, deviationNote = "Heater overshoot" }));
        withDeviation.GetProperty("deviationCount").GetInt32().ShouldBe(1);
        await Ok(operatorClient.PostJsonAsync($"{Batches}/{batchId}/phases/2/complete", new { }));

        // Completing with a wrong password for the electronic signature is refused and the batch stays running.
        (await operatorClient.PostJsonAsync($"{Batches}/{batchId}/complete", new { actualQuantity = 196, productLotNumber = "SYR-0001", signaturePassword = "wrong-password" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var done = await Ok(operatorClient.PostJsonAsync($"{Batches}/{batchId}/complete", new { actualQuantity = 196, productLotNumber = "SYR-0001", signaturePassword = TestUsers.Password }));
        done.GetProperty("status").GetString().ShouldBe("Completed");
        done.GetProperty("deviationCount").GetInt32().ShouldBe(1);
        done.GetProperty("phases")[1].GetProperty("values")[0].GetProperty("inSpecification").GetBoolean().ShouldBeFalse();
        var list = await Ok(quality.GetAsync($"{Batches}?status=Completed"));
        list.GetProperty("items").EnumerateArray().Any(item => item.GetProperty("id").GetGuid() == batchId).ShouldBeTrue();
    }
}
