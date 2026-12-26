using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>Receiving, putaway, replenishment and cycle counting through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class WmsApiTests(MesApiFactory factory)
{
    private const string Wms = "/api/v1/wms";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    private static async Task<Guid> Location(HttpClient admin, Guid warehouse, string code, string type)
    {
        return (await Ok(admin.PostJsonAsync(
                "/api/v1/organization/storage-locations",
                new { level = "StorageLocation", parentId = warehouse, code, name = code, storageLocationType = type })))
            .GetProperty("id").GetGuid();
    }

    private static async Task<decimal> QuantityAt(HttpClient client, Guid location, Guid material)
    {
        var stock = await Ok(client.GetAsync($"/api/v1/inventory/stock?storageLocationId={location}&materialId={material}"));
        var items = stock.GetProperty("items").EnumerateArray().ToList();
        return items.Sum(item => item.GetProperty("quantity").GetDecimal());
    }

    [Fact]
    public async Task Delivery_is_received_put_away_replenished_and_counted()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "wms.store", "StoreKeeper");
        await TestUsers.CreateAsync(admin, "wms.manager", "PlantManager");
        await TestUsers.CreateAsync(admin, "wms.auditor", "Auditor");
        var storeKeeper = await factory.LoginAsync("wms.store", TestUsers.Password);
        var manager = await factory.LoginAsync("wms.manager", TestUsers.Password);
        var auditor = await factory.LoginAsync("wms.auditor", TestUsers.Password);

        var eachUnit = await ProductionApiTests.Unit(admin, "EA");
        var material = await ProductionApiTests.Material(admin, "WMS-SCREW", "RawMaterial", eachUnit, isLotControlled: true);
        await Ok(admin.PostJsonAsync($"/api/v1/master-data/materials/{material}/status", new { status = "Active" }));
        var warehouse = await Org.FindAsync(admin, "RM01");
        var receiving = await Location(admin, warehouse, "WMS-RCV", "Staging");
        var bin = await Location(admin, warehouse, "WMS-BIN1", "Bin");
        var lineSide = await Location(admin, warehouse, "WMS-LS", "LineSide");

        // read-only users can look but not work
        (await auditor.GetAsync($"{Wms}/overview")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // announce a delivery
        var delivery = await Ok(storeKeeper.PostJsonAsync($"{Wms}/deliveries", new
        {
            deliveryNumber = "WMS-D1",
            receivingLocationId = receiving,
            supplierName = "Acme",
            lines = new[] { new { materialId = material, expectedQuantity = 100 } },
        }));
        var deliveryId = delivery.GetProperty("id").GetGuid();
        var lineId = delivery.GetProperty("lines")[0].GetProperty("id").GetGuid();
        (await storeKeeper.PostJsonAsync($"{Wms}/deliveries", new { deliveryNumber = "WMS-D1", receivingLocationId = receiving, lines = new[] { new { materialId = material, expectedQuantity = 1 } } }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // a putaway rule sends the material to the bin
        await Ok(storeKeeper.PostJsonAsync($"{Wms}/putaway-rules", new { materialId = material, storageLocationId = bin, priority = 1 }));

        var received = await Ok(storeKeeper.PostJsonAsync($"{Wms}/deliveries/{deliveryId}/lines/{lineId}/receive",
            new { quantity = 60, lotNumber = "WMS-LOT-1", releaseOnReceipt = true }));
        received.GetProperty("delivery").GetProperty("status").GetString().ShouldBe("PartiallyReceived");
        var putaway = received.GetProperty("putawayTask");
        putaway.GetProperty("toLocationCode").GetString().ShouldBe("WMS-BIN1");
        (await QuantityAt(storeKeeper, receiving, material)).ShouldBe(60);

        // more than expected is refused
        (await storeKeeper.PostJsonAsync($"{Wms}/deliveries/{deliveryId}/lines/{lineId}/receive", new { quantity = 50, lotNumber = "WMS-LOT-2" }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // do the putaway
        var taskId = putaway.GetProperty("id").GetGuid();
        await Ok(storeKeeper.PostJsonAsync($"{Wms}/tasks/{taskId}/claim", new { }));
        var done = await Ok(storeKeeper.PostJsonAsync($"{Wms}/tasks/{taskId}/complete", new { }));
        done.GetProperty("status").GetString().ShouldBe("Completed");
        (await QuantityAt(storeKeeper, bin, material)).ShouldBe(60);
        (await QuantityAt(storeKeeper, receiving, material)).ShouldBe(0);
        (await storeKeeper.PostJsonAsync($"{Wms}/tasks/{taskId}/complete", new { })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // replenishment keeps the line-side location filled
        await Ok(storeKeeper.PostJsonAsync($"{Wms}/replenishment/rules", new { materialId = material, targetLocationId = lineSide, minimumQuantity = 10, maximumQuantity = 40 }));
        var run = await Ok(storeKeeper.PostJsonAsync($"{Wms}/replenishment/run", new { }));
        run.GetArrayLength().ShouldBe(1);
        run[0].GetProperty("quantityPlanned").GetDecimal().ShouldBe(40);
        (await Ok(storeKeeper.PostJsonAsync($"{Wms}/replenishment/run", new { }))).GetArrayLength().ShouldBe(0); // already on the way
        var open = await Ok(storeKeeper.GetAsync($"{Wms}/tasks?type=Replenishment&onlyOpen=true"));
        var replenishTask = open.GetProperty("items").EnumerateArray().Single(task => task.GetProperty("toLocationCode").GetString() == "WMS-LS");
        await Ok(storeKeeper.PostJsonAsync($"{Wms}/tasks/{replenishTask.GetProperty("id").GetGuid()}/complete", new { }));
        (await QuantityAt(storeKeeper, lineSide, material)).ShouldBe(40);
        (await QuantityAt(storeKeeper, bin, material)).ShouldBe(20);

        // cycle count of the bin: blind for the counter, posted by someone else
        var locations = await Ok(admin.GetAsync("/api/v1/inventory/locations"));
        var plantId = locations.EnumerateArray().First(location => location.GetProperty("id").GetGuid() == bin).GetProperty("plantId").GetGuid();
        var count = await Ok(storeKeeper.PostJsonAsync($"{Wms}/counts", new { plantId, storageLocationId = bin, isBlind = true, tolerancePercent = 2 }));
        var countId = count.GetProperty("summary").GetProperty("id").GetGuid();
        var countLine = count.GetProperty("lines")[0];
        countLine.GetProperty("bookQuantity").ValueKind.ShouldBe(JsonValueKind.Null); // blind
        var counted = await Ok(storeKeeper.PostJsonAsync($"{Wms}/counts/{countId}/lines/{countLine.GetProperty("id").GetGuid()}/count", new { countedQuantity = 18 }));
        counted.GetProperty("summary").GetProperty("countedLineCount").GetInt32().ShouldBe(1);
        (await storeKeeper.PostJsonAsync($"{Wms}/counts/{countId}/post", new { })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        await Ok(storeKeeper.PostJsonAsync($"{Wms}/counts/{countId}/submit", new { }));
        (await manager.PostJsonAsync($"{Wms}/counts/{countId}/post", new { })).IsSuccessStatusCode.ShouldBeTrue();
        (await QuantityAt(storeKeeper, bin, material)).ShouldBe(18);
        var posted = await Ok(storeKeeper.GetAsync($"{Wms}/counts/{countId}"));
        posted.GetProperty("summary").GetProperty("status").GetString().ShouldBe("Posted");
        posted.GetProperty("lines")[0].GetProperty("difference").GetDecimal().ShouldBe(-2);
    }
}
