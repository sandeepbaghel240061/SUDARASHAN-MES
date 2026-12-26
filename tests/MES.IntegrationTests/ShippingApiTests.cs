using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>Cartons, pallets and shipments through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class ShippingApiTests(MesApiFactory factory)
{
    private const string Shipping = "/api/v1/shipping";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    [Fact]
    public async Task Serials_are_packed_into_cartons_and_pallets_and_shipped_and_traced()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "shp.store", "StoreKeeper");
        await TestUsers.CreateAsync(admin, "shp.auditor", "Auditor");
        var storeKeeper = await factory.LoginAsync("shp.store", TestUsers.Password);
        var auditor = await factory.LoginAsync("shp.auditor", TestUsers.Password);

        var eachUnit = await ProductionApiTests.Unit(admin, "EA");
        var serialMaterial = await ProductionApiTests.Material(admin, "SHP-PUMP", "FinishedGood", eachUnit, isLotControlled: false, isSerialControlled: true);
        var plainMaterial = await ProductionApiTests.Material(admin, "SHP-BOLT", "RawMaterial", eachUnit, isLotControlled: false);
        await Ok(admin.PostJsonAsync($"/api/v1/master-data/materials/{serialMaterial}/status", new { status = "Active" }));
        await Ok(admin.PostJsonAsync($"/api/v1/master-data/materials/{plainMaterial}/status", new { status = "Active" }));
        var warehouse = await Org.FindAsync(admin, "RM01");
        var location = (await Ok(admin.PostJsonAsync(
            "/api/v1/organization/storage-locations",
            new { level = "StorageLocation", parentId = warehouse, code = "SHP-STORE", name = "SHP-STORE", storageLocationType = "Bin" })))
            .GetProperty("id").GetGuid();
        await Ok(storeKeeper.PostJsonAsync(
            "/api/v1/inventory/receipts",
            new { materialId = serialMaterial, storageLocationId = location, quantity = 3, serialNumbers = new[] { "SHP-1", "SHP-2", "SHP-3" } }));

        await Ok(storeKeeper.PostJsonAsync(
            "/api/v1/inventory/receipts",
            new { materialId = plainMaterial, storageLocationId = location, quantity = 25 }));

        // permission and validation
        (await auditor.PostJsonAsync($"{Shipping}/pack-units", new { kind = "Carton" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var carton = await Ok(storeKeeper.PostJsonAsync($"{Shipping}/pack-units", new { kind = "Carton" }));
        var cartonId = carton.GetProperty("id").GetGuid();
        carton.GetProperty("number").GetString()!.ShouldStartWith("HU-");
        (await storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{cartonId}/serials", new { serialNumber = "NOPE" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{cartonId}/close", new { })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        await Ok(storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{cartonId}/serials", new { serialNumber = "SHP-1" }));
        var packed = await Ok(storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{cartonId}/serials", new { serialNumber = "SHP-2" }));
        packed.GetProperty("totalUnits").GetInt32().ShouldBe(2);

        // a serial is in one handling unit only
        var second = await Ok(storeKeeper.PostJsonAsync($"{Shipping}/pack-units", new { kind = "Carton" }));
        var secondId = second.GetProperty("id").GetGuid();
        (await storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{secondId}/serials", new { serialNumber = "SHP-1" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        await Ok(storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{secondId}/serials", new { serialNumber = "SHP-3" }));
        // serial-controlled material is not packed as quantity
        (await storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{secondId}/quantity", new { materialCode = "SHP-PUMP", quantity = 1 })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        await Ok(storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{secondId}/quantity", new { materialCode = "SHP-BOLT", quantity = 20 }));

        await Ok(storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{cartonId}/close", new { }));
        await Ok(storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{secondId}/close", new { }));

        // pallet: open, cartons packed in, a carton cannot hold a pallet
        var pallet = await Ok(storeKeeper.PostJsonAsync($"{Shipping}/pack-units", new { kind = "Pallet" }));
        var palletId = pallet.GetProperty("id").GetGuid();
        (await storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{palletId}/pack-into", new { parentId = cartonId })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        await Ok(storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{cartonId}/pack-into", new { parentId = palletId }));
        var filled = await Ok(storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{secondId}/pack-into", new { parentId = palletId }));
        filled.GetProperty("children").GetArrayLength().ShouldBe(2);
        filled.GetProperty("totalUnits").GetInt32().ShouldBe(23);
        await Ok(storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{palletId}/close", new { }));

        // shipment
        var shipment = await Ok(storeKeeper.PostJsonAsync($"{Shipping}/shipments", new { carrier = "DHL", reference = "SO 4711" }));
        var shipmentId = shipment.GetProperty("id").GetGuid();
        (await storeKeeper.PostJsonAsync($"{Shipping}/shipments/{shipmentId}/ship", new { })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await storeKeeper.PostJsonAsync($"{Shipping}/shipments/{shipmentId}/units", new { packUnitId = cartonId })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(storeKeeper.PostJsonAsync($"{Shipping}/shipments/{shipmentId}/units", new { packUnitId = palletId }));
        var shipped = await Ok(storeKeeper.PostJsonAsync($"{Shipping}/shipments/{shipmentId}/ship", new { trackingNumber = "TRK-1" }));

        // Delivery note (HTML) and advance shipping notice (JSON) of the shipment.
        var deliveryNote = await storeKeeper.GetAsync($"{Shipping}/shipments/{shipmentId}/delivery-note");
        deliveryNote.StatusCode.ShouldBe(HttpStatusCode.OK);
        deliveryNote.Content.Headers.ContentType!.MediaType.ShouldBe("text/html");
        var deliveryNoteHtml = await deliveryNote.Content.ReadAsStringAsync();
        deliveryNoteHtml.ShouldContain("TRK-1");
        deliveryNoteHtml.ShouldContain("SHP-1");
        var notice = await Ok(storeKeeper.GetAsync($"{Shipping}/shipments/{shipmentId}/asn"));
        notice.GetProperty("trackingNumber").GetString().ShouldBe("TRK-1");
        notice.GetProperty("lines").GetArrayLength().ShouldBeGreaterThan(1);
        shipped.GetProperty("status").GetString().ShouldBe("Shipped");

        // Goods issue: the three serial numbers are marked Shipped, the bolts are down to 5 and the serial stock is gone.
        var shippedSerials = await Ok(storeKeeper.GetAsync($"/api/v1/inventory/serial-numbers?materialId={serialMaterial}"));
        shippedSerials.GetProperty("items").EnumerateArray().Count(row => row.GetProperty("status").GetString() == "Shipped").ShouldBe(3);
        var boltStock = await Ok(storeKeeper.GetAsync($"/api/v1/inventory/stock?materialId={plainMaterial}"));
        boltStock.GetProperty("items").EnumerateArray().Sum(row => row.GetProperty("quantity").GetDecimal()).ShouldBe(5m);
        var serialStock = await Ok(storeKeeper.GetAsync($"/api/v1/inventory/stock?materialId={serialMaterial}"));
        serialStock.GetProperty("items").EnumerateArray().Sum(row => row.GetProperty("quantity").GetDecimal()).ShouldBe(0m);
        shipped.GetProperty("totalUnits").GetInt32().ShouldBe(23);
        (await storeKeeper.PostJsonAsync($"{Shipping}/pack-units/{palletId}/cancel", new { })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var trace = await Ok(auditor.GetAsync($"{Shipping}/serials/SHP-1/trace"));
        trace.GetProperty("packUnitChain").GetArrayLength().ShouldBe(2);
        trace.GetProperty("shipmentNumber").GetString()!.ShouldStartWith("SHP-");
        trace.GetProperty("shipmentStatus").GetString().ShouldBe("Shipped");
    }
}
