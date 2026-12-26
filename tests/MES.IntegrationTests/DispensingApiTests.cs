using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>Weighing and dispensing of batch ingredients through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class DispensingApiTests(MesApiFactory factory)
{
    private const string Dispensing = "/api/v1/dispensing";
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
    public async Task An_ingredient_is_weighed_in_containers_checked_and_confirmed_by_a_second_person()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "dsp.engineer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "dsp.qa", "QualityManager");
        await TestUsers.CreateAsync(admin, "dsp.operator", "Operator");
        await TestUsers.CreateAsync(admin, "dsp.lead", "TeamLeader");
        await TestUsers.CreateAsync(admin, "dsp.store", "StoreKeeper");
        var engineer = await factory.LoginAsync("dsp.engineer", TestUsers.Password);
        var quality = await factory.LoginAsync("dsp.qa", TestUsers.Password);
        var worker = await factory.LoginAsync("dsp.operator", TestUsers.Password);
        var lead = await factory.LoginAsync("dsp.lead", TestUsers.Password);
        var store = await factory.LoginAsync("dsp.store", TestUsers.Password);

        var kilogram = await ProductionApiTests.Unit(admin, "KG");
        await ProductionApiTests.Material(admin, "DSP-JUICE", "FinishedGood", kilogram, isLotControlled: true);
        var flour = await ProductionApiTests.Material(admin, "DSP-FLOUR", "RawMaterial", kilogram, isLotControlled: true);
        await Ok(admin.PostJsonAsync($"/api/v1/master-data/materials/{flour}/status", new { status = "Active" }));

        // released stock lot of the ingredient (and one that is not released)
        var warehouse = await Org.FindAsync(admin, "RM01");
        var receiving = (await Ok(admin.PostJsonAsync("/api/v1/organization/storage-locations",
            new { level = "StorageLocation", parentId = warehouse, code = "DSP-RCV", name = "DSP-RCV", storageLocationType = "Staging" }))).GetProperty("id").GetGuid();
        var delivery = await Ok(store.PostJsonAsync("/api/v1/wms/deliveries", new
        {
            deliveryNumber = "DSP-D1",
            receivingLocationId = receiving,
            lines = new[] { new { materialId = flour, expectedQuantity = 100 } },
        }));
        var deliveryId = delivery.GetProperty("id").GetGuid();
        var lineId = delivery.GetProperty("lines")[0].GetProperty("id").GetGuid();
        await Ok(store.PostJsonAsync($"/api/v1/wms/deliveries/{deliveryId}/lines/{lineId}/receive", new { quantity = 40, lotNumber = "DSP-LOT-OK", releaseOnReceipt = true }));
        await Ok(store.PostJsonAsync($"/api/v1/wms/deliveries/{deliveryId}/lines/{lineId}/receive", new { quantity = 40, lotNumber = "DSP-LOT-HOLD" }));

        // recipe with 10 kg flour per 100 kg, tolerance 2 percent, and a running batch of 100
        var recipe = await Ok(engineer.PostJsonAsync(Recipes, new { code = "DSP-R1", revision = "A", name = "Juice", productMaterialCode = "DSP-JUICE", batchSize = 100 }));
        var recipeId = recipe.GetProperty("id").GetGuid();
        await Ok(engineer.PostJsonAsync($"{Recipes}/{recipeId}/ingredients", new { materialCode = "DSP-FLOUR", quantityPerBatch = 10, tolerancePercent = 2 }));
        await Ok(engineer.PostJsonAsync($"{Recipes}/{recipeId}/phases", new { name = "Mix" }));
        await Ok(quality.PostJsonAsync($"{Recipes}/{recipeId}/release", new { }));
        var batch = await Ok(worker.PostJsonAsync(Batches, new { recipeId, plannedQuantity = 100 }));
        var batchId = batch.GetProperty("id").GetGuid();
        var ingredientId = batch.GetProperty("ingredients")[0].GetProperty("id").GetGuid();

        // scales: only a manager maintains them; an uncalibrated scale is refused
        (await worker.PostJsonAsync($"{Dispensing}/scales", new { code = "SC-X", name = "X", unitCode = "kg", capacity = 10, resolution = 0.01, calibrationIntervalDays = 30 }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var scale = await Ok(engineer.PostJsonAsync($"{Dispensing}/scales", new { code = "SC-1", name = "Bench scale", unitCode = "kg", capacity = 10, resolution = 0.01, calibrationIntervalDays = 30 }));
        var scaleId = scale.GetProperty("id").GetGuid();
        var dispensePath = $"{Dispensing}/batches/{batchId}/ingredients/{ingredientId}/dispense";

        await Ok(worker.PostJsonAsync($"{Batches}/{batchId}/start", new { }));
        (await worker.PostJsonAsync(dispensePath, new { scaleId, lotNumber = "DSP-LOT-OK", tareWeight = 0.5, grossWeight = 6.5 }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(engineer.PostJsonAsync($"{Dispensing}/scales/{scaleId}/calibrate", new { }));

        // lot checks
        (await worker.PostJsonAsync(dispensePath, new { scaleId, lotNumber = "DSP-LOT-HOLD", tareWeight = 0.5, grossWeight = 6.5 }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await worker.PostJsonAsync(dispensePath, new { scaleId, lotNumber = "NO-SUCH-LOT", tareWeight = 0.5, grossWeight = 6.5 }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        // more than the scale can carry; gross below tare
        (await worker.PostJsonAsync(dispensePath, new { scaleId, lotNumber = "DSP-LOT-OK", tareWeight = 0.5, grossWeight = 50 }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await worker.PostJsonAsync(dispensePath, new { scaleId, lotNumber = "DSP-LOT-OK", tareWeight = 2, grossWeight = 1 }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // first container: 6.00 kg net
        var first = await Ok(worker.PostJsonAsync(dispensePath, new { scaleId, lotNumber = "DSP-LOT-OK", tareWeight = 0.5, grossWeight = 6.5 }));
        first.GetProperty("line").GetProperty("dispensedQuantity").GetDecimal().ShouldBe(6m);
        first.GetProperty("line").GetProperty("progress").GetString().ShouldBe("Partial");
        // too much: 6 + 5 = 11 is above the upper limit 10.2
        (await worker.PostJsonAsync(dispensePath, new { scaleId, lotNumber = "DSP-LOT-OK", tareWeight = 0.5, grossWeight = 5.5 }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        // completing now (6 is below 9.8) needs a deviation note
        (await worker.PostJsonAsync(dispensePath, new { scaleId, lotNumber = "DSP-LOT-OK", tareWeight = 0.5, grossWeight = 1, complete = true }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var second = await Ok(worker.PostJsonAsync(dispensePath, new { scaleId, lotNumber = "DSP-LOT-OK", tareWeight = 0.5, grossWeight = 4.45, complete = true }));
        second.GetProperty("line").GetProperty("dispensedQuantity").GetDecimal().ShouldBe(9.95m);
        second.GetProperty("line").GetProperty("progress").GetString().ShouldBe("Completed");
        (await worker.PostJsonAsync(dispensePath, new { scaleId, lotNumber = "DSP-LOT-OK", tareWeight = 0.5, grossWeight = 1 }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // the weighed material left the stock: 40 received, 9.95 weighed out of the released lot
        var stockAfter = await Ok(admin.GetAsync($"/api/v1/inventory/stock?materialId={flour}"));
        var releasedLotStock = stockAfter.GetProperty("items").EnumerateArray()
            .Where(item => item.GetProperty("lotNumber").GetString() == "DSP-LOT-OK")
            .Sum(item => item.GetProperty("quantity").GetDecimal());
        releasedLotStock.ShouldBe(30.05m);

        // the batch record carries the total and the lot
        var batchAfter = await Ok(worker.GetAsync($"{Batches}/{batchId}"));
        batchAfter.GetProperty("ingredients")[0].GetProperty("actualQuantity").GetDecimal().ShouldBe(9.95m);
        batchAfter.GetProperty("ingredients")[0].GetProperty("lotNumber").GetString().ShouldBe("DSP-LOT-OK");

        // four eyes: the person who weighed cannot confirm his own weighing; a team leader can
        var records = await Ok(lead.GetAsync($"{Dispensing}/batches/{batchId}/records"));
        records.GetArrayLength().ShouldBe(2);
        var recordId = records[0].GetProperty("id").GetGuid();
        (await worker.PostJsonAsync($"{Dispensing}/records/{recordId}/verify", new { })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var confirmed = await Ok(lead.PostJsonAsync($"{Dispensing}/records/{recordId}/verify", new { }));
        confirmed.GetProperty("verifiedBy").GetString().ShouldBe("dsp.lead");
        (await lead.PostJsonAsync($"{Dispensing}/records/{recordId}/verify", new { })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        var worklist = await Ok(lead.GetAsync($"{Dispensing}/batches/{batchId}"));
        worklist.GetProperty("lines")[0].GetProperty("unverifiedCount").GetInt32().ShouldBe(1);
    }
}
