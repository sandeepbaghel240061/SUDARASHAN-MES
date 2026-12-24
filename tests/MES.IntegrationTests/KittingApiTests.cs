using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>Kits for production orders through the REST API: create from the order's components, pick, issue, permissions.</summary>
[Collection(nameof(ApiCollection))]
public class KittingApiTests(MesApiFactory factory)
{
    private const string Kits = "/api/v1/kits";
    private const string Inventory = "/api/v1/inventory";
    private const string Production = "/api/v1/production";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    [Fact]
    public async Task A_kit_is_created_picked_staged_and_issued_to_the_order()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "kit.store", "StoreKeeper");
        await TestUsers.CreateAsync(admin, "kit.qa", "QualityManager");
        await TestUsers.CreateAsync(admin, "kit.operator", "Operator");
        var storeKeeper = await factory.LoginAsync("kit.store", TestUsers.Password);
        var qualityClient = await factory.LoginAsync("kit.qa", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("kit.operator", TestUsers.Password);

        var (product, steel, plant, _) = await ProductionApiTests.SetUpProductAsync(admin, qualityClient, "KIT", isLotControlled: true);
        await Ok(admin.PostJsonAsync($"/api/v1/master-data/materials/{steel}/status", new { status = "Active" }));
        var warehouse = await Org.FindAsync(admin, "RM01");
        var storeLocation = (await Ok(admin.PostJsonAsync(
            "/api/v1/organization/storage-locations",
            new { level = "StorageLocation", parentId = warehouse, code = "KIT-STORE", name = "KIT-STORE", storageLocationType = "Bin" })))
            .GetProperty("id").GetGuid();
        var receipt = await Ok(storeKeeper.PostJsonAsync(
            $"{Inventory}/receipts",
            new { materialId = steel, storageLocationId = storeLocation, quantity = 20, lotNumber = "KIT-STEEL-A", releaseOnReceipt = true }));
        var lotId = receipt.GetProperty("lotId").GetGuid();

        var order = await Ok(admin.PostJsonAsync($"{Production}/orders", new { productId = product, plantId = plant, quantity = 5, release = true }));
        var orderNumber = order.GetProperty("number").GetString();

        // validation, permission
        (await storeKeeper.PostJsonAsync(Kits, new { productionOrderNumber = "NO-SUCH-ORDER" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await operatorClient.PostJsonAsync(Kits, new { productionOrderNumber = orderNumber })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var kit = await Ok(storeKeeper.PostJsonAsync(Kits, new { productionOrderNumber = orderNumber, stagingArea = "STAGE-1" }));
        var kitId = kit.GetProperty("id").GetGuid();
        kit.GetProperty("status").GetString().ShouldBe("Planned");
        var line = kit.GetProperty("lines")[0];
        line.GetProperty("materialCode").GetString().ShouldBe("KIT-STEEL");
        line.GetProperty("requiredQuantity").GetDecimal().ShouldBe(10m);
        var lineId = line.GetProperty("id").GetGuid();

        // a second open kit for the same order is refused
        (await storeKeeper.PostJsonAsync(Kits, new { productionOrderNumber = orderNumber })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // pick: lot is required, too much is refused, partial pick leaves the kit Picking
        (await storeKeeper.PostJsonAsync($"{Kits}/{kitId}/lines/{lineId}/pick", new { quantity = 4, storageLocationId = storeLocation }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await storeKeeper.PostJsonAsync($"{Kits}/{kitId}/lines/{lineId}/pick", new { quantity = 11, storageLocationId = storeLocation, lotId }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var partial = await Ok(storeKeeper.PostJsonAsync($"{Kits}/{kitId}/lines/{lineId}/pick", new { quantity = 4, storageLocationId = storeLocation, lotId }));
        partial.GetProperty("status").GetString().ShouldBe("Picking");
        partial.GetProperty("percentPicked").GetDecimal().ShouldBe(40m);
        (await storeKeeper.PostJsonAsync($"{Kits}/{kitId}/issue", new { })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var staged = await Ok(storeKeeper.PostJsonAsync($"{Kits}/{kitId}/lines/{lineId}/pick", new { quantity = 6, storageLocationId = storeLocation, lotId }));
        staged.GetProperty("status").GetString().ShouldBe("Staged");

        var issued = await Ok(storeKeeper.PostJsonAsync($"{Kits}/{kitId}/issue", new { }));
        issued.GetProperty("status").GetString().ShouldBe("Issued");

        var orderId = order.GetProperty("id").GetGuid();
        var material = await Ok(storeKeeper.GetAsync($"{Production}/orders/{orderId}/material"));
        material.GetProperty("components")[0].GetProperty("consumedQuantity").GetDecimal().ShouldBe(0m); // the steel is backflushed: staged with the kit, consumed by production

        var list = await Ok(operatorClient.GetAsync($"{Kits}?status=Issued"));
        list.GetProperty("items").EnumerateArray().Any(item => item.GetProperty("id").GetGuid() == kitId).ShouldBeTrue();
    }
}
