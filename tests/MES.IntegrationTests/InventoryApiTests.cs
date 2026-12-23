using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>End-to-end checks of Phase 6 (material and traceability) through the REST API against a real database.</summary>
[Collection(nameof(ApiCollection))]
public class InventoryApiTests(MesApiFactory factory)
{
    private const string Inventory = "/api/v1/inventory";
    private const string Production = "/api/v1/production";
    private const string Traceability = "/api/v1/traceability";

    [Fact]
    public async Task Receive_release_backflush_produce_trace_and_recall()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "inv.store", "StoreKeeper");
        await TestUsers.CreateAsync(admin, "inv.qa", "QualityManager");
        await TestUsers.CreateAsync(admin, "inv.operator", "Operator");
        var storeKeeper = await factory.LoginAsync("inv.store", TestUsers.Password);
        var qualityClient = await factory.LoginAsync("inv.qa", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("inv.operator", TestUsers.Password);

        var (product, steel, plant, _) = await ProductionApiTests.SetUpProductAsync(
            admin,
            qualityClient,
            "TRC",
            isLotControlled: true);
        // Only active materials can be received into stock.
        await Ok(admin.PostJsonAsync($"/api/v1/master-data/materials/{steel}/status", new { status = "Active" }));
        var finishedGood = (await Ok(admin.GetAsync($"/api/v1/master-data/products/{product}")))
            .GetProperty("materialId").GetGuid();
        await Ok(admin.PostJsonAsync($"/api/v1/master-data/materials/{finishedGood}/status", new { status = "Active" }));
        var warehouse = await Org.FindAsync(admin, "RM01");
        var storeLocation = await CreateLocationAsync(admin, warehouse, "TRC-STORE", "Bin");
        var lineSideLocation = await CreateLocationAsync(admin, warehouse, "TRC-LINE", "LineSide");

        // Goods receipt: lot A released on receipt (expires first), lot B stays in quarantine.
        var lotA = await Ok(storeKeeper.PostJsonAsync(
            $"{Inventory}/receipts",
            new
            {
                materialId = steel,
                storageLocationId = storeLocation,
                quantity = 6,
                lotNumber = "TRC-STEEL-A",
                expiresOn = DateTime.UtcNow.AddDays(30).ToString("yyyy-MM-dd"),
                releaseOnReceipt = true
            }));
        lotA.GetProperty("lotStatus").GetString().ShouldBe("Released");
        var lotAId = lotA.GetProperty("lotId").GetGuid();
        var lotB = await Ok(storeKeeper.PostJsonAsync(
            $"{Inventory}/receipts",
            new
            {
                materialId = steel,
                storageLocationId = storeLocation,
                quantity = 10,
                lotNumber = "TRC-STEEL-B",
                expiresOn = DateTime.UtcNow.AddDays(90).ToString("yyyy-MM-dd")
            }));
        lotB.GetProperty("lotStatus").GetString().ShouldBe("Quarantine");
        var lotBId = lotB.GetProperty("lotId").GetGuid();

        // A receipt needs a positive quantity.
        (await storeKeeper.PostJsonAsync(
            $"{Inventory}/receipts",
            new { materialId = steel, storageLocationId = storeLocation, quantity = 0 })).StatusCode
            .ShouldBe(HttpStatusCode.BadRequest);

        // Operators can move stock but cannot release lots (inventory.release).
        (await operatorClient.PostJsonAsync(
            $"{Inventory}/lots/{lotBId}/status",
            new { status = "Released", reason = "Looks fine" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // Move both lots to the line side. Moving more than is in stock is refused.
        (await storeKeeper.PostJsonAsync(
            $"{Inventory}/transfers",
            new { materialId = steel, lotId = lotAId, fromLocationId = storeLocation, toLocationId = lineSideLocation, quantity = 7 }))
            .IsSuccessStatusCode.ShouldBeFalse();
        await Ok(storeKeeper.PostJsonAsync(
            $"{Inventory}/transfers",
            new { materialId = steel, lotId = lotAId, fromLocationId = storeLocation, toLocationId = lineSideLocation, quantity = 6 }));
        await Ok(storeKeeper.PostJsonAsync(
            $"{Inventory}/transfers",
            new { materialId = steel, lotId = lotBId, fromLocationId = storeLocation, toLocationId = lineSideLocation, quantity = 10 }));
        var lineSideStock = await Ok(storeKeeper.GetAsync(
            $"{Inventory}/stock?storageLocationId={lineSideLocation}&pageSize=50"));
        lineSideStock.GetProperty("items").GetArrayLength().ShouldBe(2);

        var parameterId = (await Ok(admin.PostJsonAsync(
            "/api/v1/configuration/parameters",
            new
            {
                key = "inventory.backflush.mode",
                scope = "Plant",
                scopeId = plant,
                dataType = "String",
                value = "PostStock",
                description = "Backflush takes stock from line-side locations"
            }))).GetProperty("id").GetGuid();
        try
        {
            var order = await Ok(admin.PostJsonAsync(
                $"{Production}/orders",
                new { productId = product, plantId = plant, quantity = 5, release = true }));
            var orderId = order.GetProperty("id").GetGuid();
            var orderNumber = order.GetProperty("number").GetString();
            var operation10 = OperationId(order, 10);
            var operation20 = OperationId(order, 20);

            var material = await Ok(operatorClient.GetAsync($"{Production}/orders/{orderId}/material"));
            material.GetProperty("backflushMode").GetString().ShouldBe("PostStock");
            var steelComponent = material.GetProperty("components")[0];
            steelComponent.GetProperty("openQuantity").GetDecimal().ShouldBe(10m);
            steelComponent.GetProperty("usableLineSide").GetDecimal().ShouldBe(6m); // lot B is still in quarantine
            steelComponent.GetProperty("shortQuantity").GetDecimal().ShouldBe(4m);

            // Strict backflush: 10 steel needed, only 6 usable on the line side, so the confirmation is refused.
            await Ok(operatorClient.PostJsonAsync($"{Production}/operations/{operation10}/start", new { }));
            var refused = await operatorClient.PostJsonAsync(
                $"{Production}/operations/{operation10}/confirm",
                new { goodQuantity = 5, isFinal = true });
            refused.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await refused.Content.ReadAsStringAsync()).ShouldContain("line-side");

            // Quality releases lot B (a reason is required), then the confirmation backflushes A first (earlier expiry).
            (await qualityClient.PostJsonAsync(
                $"{Inventory}/lots/{lotBId}/status",
                new { status = "Released", reason = " " })).IsSuccessStatusCode.ShouldBeFalse();
            await Ok(qualityClient.PostJsonAsync(
                $"{Inventory}/lots/{lotBId}/status",
                new { status = "Released", reason = "Incoming inspection passed" }));
            await Ok(operatorClient.PostJsonAsync(
                $"{Production}/operations/{operation10}/confirm",
                new { goodQuantity = 5, isFinal = true }));
            (await Ok(storeKeeper.GetAsync($"{Inventory}/lots/{lotAId}")))
                .GetProperty("lot").GetProperty("quantityOnHand").GetDecimal().ShouldBe(0m);
            (await Ok(storeKeeper.GetAsync($"{Inventory}/lots/{lotBId}")))
                .GetProperty("lot").GetProperty("quantityOnHand").GetDecimal().ShouldBe(6m);
            var backflushes = (await Ok(storeKeeper.GetAsync(
                $"{Inventory}/movements?productionOrderId={orderId}"))).EnumerateArray().ToList();
            backflushes.Count.ShouldBe(2);
            backflushes.ShouldAllBe(movement => movement.GetProperty("type").GetString() == "Backflush");

            await Ok(operatorClient.PostJsonAsync($"{Production}/operations/{operation20}/start", new { }));
            await Ok(operatorClient.PostJsonAsync(
                $"{Production}/operations/{operation20}/confirm",
                new { goodQuantity = 5, isFinal = true }));

            // Output: receiving more than the good quantity is refused; 5 are received as a produced lot.
            (await operatorClient.PostJsonAsync(
                $"{Production}/orders/{orderId}/material/output",
                new { quantity = 6, storageLocationId = storeLocation })).IsSuccessStatusCode.ShouldBeFalse();
            var afterOutput = await Ok(operatorClient.PostJsonAsync(
                $"{Production}/orders/{orderId}/material/output",
                new { quantity = 5, storageLocationId = storeLocation }));
            var producedLot = afterOutput.GetProperty("output").GetProperty("lots")[0];
            producedLot.GetProperty("lotNumber").GetString().ShouldBe(orderNumber);
            producedLot.GetProperty("receivedQuantity").GetDecimal().ShouldBe(5m);
            var producedLotId = producedLot.GetProperty("lotId").GetGuid();

            // Backward trace of the finished lot reaches the order and both steel lots.
            var backward = await Ok(qualityClient.GetAsync($"{Traceability}/Lot/{producedLotId}/backward"));
            var backwardText = backward.GetRawText();
            backwardText.ShouldContain(orderNumber!);
            backwardText.ShouldContain("TRC-STEEL-A");
            backwardText.ShouldContain("TRC-STEEL-B");

            // Forward trace of steel lot A reaches the finished lot.
            var forward = await Ok(qualityClient.GetAsync($"{Traceability}/Lot/{lotAId}/forward"));
            forward.GetRawText().ShouldContain(producedLotId.ToString());

            var genealogy = await Ok(qualityClient.GetAsync($"{Traceability}/orders/{orderId}"));
            genealogy.GetProperty("consumed").GetArrayLength().ShouldBe(2);
            genealogy.GetProperty("produced").GetArrayLength().ShouldBe(1);

            var search = await Ok(qualityClient.GetAsync($"{Traceability}/search?text=TRC-STEEL-A"));
            search.EnumerateArray().ShouldContain(result => result.GetProperty("id").GetGuid() == lotAId);

            // Recall of steel lot A: the finished lot is affected; blocking holds it, but leaves lot B alone.
            var recall = await Ok(qualityClient.GetAsync($"{Traceability}/Lot/{lotAId}/recall"));
            recall.GetProperty("lots").EnumerateArray()
                .ShouldContain(lot => lot.GetProperty("lotId").GetGuid() == producedLotId);
            recall.GetProperty("orders").EnumerateArray()
                .ShouldContain(recallOrder => recallOrder.GetProperty("orderId").GetGuid() == orderId);
            (await operatorClient.PostJsonAsync(
                $"{Traceability}/recall/block",
                new { kind = "Lot", id = lotAId, reason = "Supplier recall" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            var blocked = await Ok(qualityClient.PostJsonAsync(
                $"{Traceability}/recall/block",
                new { kind = "Lot", id = lotAId, reason = "Supplier recall" }));
            blocked.GetProperty("lotsBlocked").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
            (await Ok(qualityClient.GetAsync($"{Inventory}/lots/{producedLotId}")))
                .GetProperty("lot").GetProperty("status").GetString().ShouldBe("Blocked");
            (await Ok(qualityClient.GetAsync($"{Inventory}/lots/{lotBId}")))
                .GetProperty("lot").GetProperty("status").GetString().ShouldBe("Released");

            // Stock counts post the difference as an adjustment.
            var adjustment = await Ok(storeKeeper.PostJsonAsync(
                $"{Inventory}/counts",
                new { materialId = steel, lotId = lotBId, storageLocationId = lineSideLocation, countedQuantity = 5, reason = "Cycle count" }));
            adjustment.GetProperty("type").GetString().ShouldBe("AdjustmentOut");
            adjustment.GetProperty("quantity").GetDecimal().ShouldBe(1m);
        }
        finally
        {
            await admin.DeleteAsync($"/api/v1/configuration/parameters/{parameterId}");
        }
    }

    private static async Task<Guid> CreateLocationAsync(HttpClient admin, Guid warehouseId, string code, string type)
    {
        return (await Ok(admin.PostJsonAsync(
            "/api/v1/organization/storage-locations",
            new
            {
                level = "StorageLocation",
                parentId = warehouseId,
                code,
                name = code,
                storageLocationType = type
            }))).GetProperty("id").GetGuid();
    }

    private static Guid OperationId(JsonElement order, int number)
    {
        return order
            .GetProperty("operations")
            .EnumerateArray()
            .Single(operation => operation.GetProperty("operationNumber").GetInt32() == number)
            .GetProperty("id")
            .GetGuid();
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
