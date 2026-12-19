using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>End-to-end checks of Phase 7 (quality management) through the REST API against a real database.</summary>
[Collection(nameof(ApiCollection))]
public class QualityApiTests(MesApiFactory factory)
{
    private const string Quality = "/api/v1/quality";
    private const string Inventory = "/api/v1/inventory";
    private const string Production = "/api/v1/production";

    [Fact]
    public async Task Incoming_inspection_rejects_and_accepts_lots_and_feeds_nonconformance_capa_and_spc()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "qa.planner", "ManufacturingEngineer");
        await TestUsers.CreateAsync(admin, "qa.manager", "QualityManager");
        await TestUsers.CreateAsync(admin, "qa.inspector", "QualityInspector");
        await TestUsers.CreateAsync(admin, "qa.store", "StoreKeeper");
        var planner = await factory.LoginAsync("qa.planner", TestUsers.Password);
        var manager = await factory.LoginAsync("qa.manager", TestUsers.Password);
        var inspector = await factory.LoginAsync("qa.inspector", TestUsers.Password);
        var storeKeeper = await factory.LoginAsync("qa.store", TestUsers.Password);

        // Master data: a lot-controlled raw material and a store location.
        var eachUnit = await ProductionApiTests.Unit(admin, "EA");
        var shaft = await ProductionApiTests.Material(admin, "QA-SHAFT", "RawMaterial", eachUnit, isLotControlled: true);
        await Ok(admin.PostJsonAsync($"/api/v1/master-data/materials/{shaft}/status", new { status = "Active" }));
        var warehouse = await Org.FindAsync(admin, "RM01");
        var storeLocation = (await Ok(admin.PostJsonAsync(
            "/api/v1/organization/storage-locations",
            new { level = "StorageLocation", parentId = warehouse, code = "QA-STORE", name = "QA store", storageLocationType = "Bin" })))
            .GetProperty("id").GetGuid();

        // Quality setup: defect code and a sampling plan of three pieces, no defect accepted.
        var defectCode = (await Ok(manager.PostJsonAsync(
            $"{Quality}/defect-codes",
            new { code = "QA-OVERSIZE", name = "Oversize", category = "Dimensional", defaultSeverity = "Major" })))
            .GetProperty("id").GetGuid();
        var samplingPlan = (await Ok(manager.PostJsonAsync(
            $"{Quality}/sampling-plans",
            new { code = "QA-FIX3", name = "Three pieces", method = "FixedSampleSize", fixedSampleSize = 3, acceptanceNumber = 0 })))
            .GetProperty("id").GetGuid();
        var sample = await Ok(manager.GetAsync($"{Quality}/sampling-plans/{samplingPlan}/sample?lotQuantity=2"));
        sample.GetProperty("sampleSize").GetInt32().ShouldBe(2);

        // Inspectors cannot maintain plans.
        (await inspector.PostJsonAsync(
            $"{Quality}/plans",
            new { code = "QA-IP-X", name = "x", inspectionType = "Incoming", materialId = shaft })).StatusCode
            .ShouldBe(HttpStatusCode.Forbidden);

        // The engineer writes the incoming inspection plan; a quality manager releases it.
        var plan = await Ok(planner.PostJsonAsync(
            $"{Quality}/plans",
            new { code = "QA-IP-SHAFT", name = "Shaft incoming inspection", inspectionType = "Incoming", materialId = shaft }));
        var planId = plan.GetProperty("plan").GetProperty("id").GetGuid();
        await Ok(planner.PostJsonAsync(
            $"{Quality}/plans/{planId}/characteristics",
            new
            {
                name = "Diameter",
                type = "Variable",
                nominalValue = 10.0,
                lowerLimit = 9.9,
                upperLimit = 10.1,
                samplingPlanId = samplingPlan,
                severity = "Major",
                isMandatory = true,
                isSpcRelevant = true
            }));
        (await planner.PostJsonAsync($"{Quality}/plans/{planId}/release", new { })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var releasedPlan = await Ok(manager.PostJsonAsync($"{Quality}/plans/{planId}/release", new { }));
        releasedPlan.GetProperty("plan").GetProperty("status").GetString().ShouldBe("Released");

        // A quarantined receipt creates an inspection lot automatically; the lot cannot be released around it.
        var lotA = await ReceiveAsync(storeKeeper, shaft, storeLocation, "QA-LOT-A");
        var inspectionA = await SingleInspectionAsync(manager, lotA);
        inspectionA.GetProperty("status").GetString().ShouldBe("Open");
        inspectionA.GetProperty("inspectionType").GetString().ShouldBe("Incoming");
        (await manager.PostJsonAsync($"{Inventory}/lots/{lotA}/status", new { status = "Released", reason = "Looks fine" })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);

        // One oversize shaft fails the characteristic; the inspector cannot decide, the manager rejects.
        var inspectionAId = inspectionA.GetProperty("id").GetGuid();
        var detailA = await Ok(manager.GetAsync($"{Quality}/inspections/{inspectionAId}"));
        var resultA = detailA.GetProperty("results")[0];
        resultA.GetProperty("sampleSize").GetInt32().ShouldBe(3);
        var recordedA = await Ok(inspector.PostJsonAsync(
            $"{Quality}/inspections/{inspectionAId}/results/{resultA.GetProperty("id").GetGuid()}/measurements",
            new { values = new[] { 10.0, 10.3, 9.95 }, defectCodeId = defectCode, comment = "Shaft 2 oversize" }));
        recordedA.GetProperty("lot").GetProperty("verdict").GetString().ShouldBe("Fail");
        recordedA.GetProperty("results")[0].GetProperty("measurements").GetArrayLength().ShouldBe(3);
        (await inspector.PostJsonAsync($"{Quality}/inspections/{inspectionAId}/decision", new { decision = "Reject", reason = "x" })).StatusCode
            .ShouldBe(HttpStatusCode.Forbidden);
        (await manager.PostJsonAsync($"{Quality}/inspections/{inspectionAId}/decision", new { decision = "Accept" })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        var rejected = await Ok(manager.PostJsonAsync(
            $"{Quality}/inspections/{inspectionAId}/decision",
            new { decision = "Reject", reason = "Diameter oversize" }));
        rejected.GetProperty("lot").GetProperty("decision").GetString().ShouldBe("Reject");
        (await LotStatusAsync(manager, lotA)).ShouldBe("Rejected");
        var nonconformanceId = rejected.GetProperty("nonconformanceId").GetGuid();
        var nonconformance = await Ok(manager.GetAsync($"{Quality}/nonconformances/{nonconformanceId}"));
        nonconformance.GetProperty("nonconformance").GetProperty("source").GetString().ShouldBe("IncomingInspection");
        nonconformance.GetProperty("nonconformance").GetProperty("status").GetString().ShouldBe("Open");
        nonconformance.GetProperty("requiresCorrectiveAction").GetBoolean().ShouldBeTrue();

        // A good second delivery passes and its acceptance releases the lot.
        var lotB = await ReceiveAsync(storeKeeper, shaft, storeLocation, "QA-LOT-B");
        var inspectionBId = (await SingleInspectionAsync(manager, lotB)).GetProperty("id").GetGuid();
        var detailB = await Ok(manager.GetAsync($"{Quality}/inspections/{inspectionBId}"));
        var resultBId = detailB.GetProperty("results")[0].GetProperty("id").GetGuid();
        await Ok(inspector.PostJsonAsync(
            $"{Quality}/inspections/{inspectionBId}/results/{resultBId}/measurements",
            new { values = new[] { 10.02, 9.98, 10.0 } }));
        var accepted = await Ok(manager.PostJsonAsync($"{Quality}/inspections/{inspectionBId}/decision", new { decision = "Accept" }));
        accepted.GetProperty("lot").GetProperty("status").GetString().ShouldBe("Decided");
        (await LotStatusAsync(manager, lotB)).ShouldBe("Released");

        // The nonconformance: disposition, then a CAPA is required before it can be closed.
        await Ok(manager.PostJsonAsync(
            $"{Quality}/nonconformances/{nonconformanceId}/disposition",
            new { disposition = "ReturnToSupplier", reason = "Return the lot to the supplier" }));
        (await manager.PostJsonAsync($"{Quality}/nonconformances/{nonconformanceId}/close", new { comment = "Returned" })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        var capa = await Ok(manager.PostJsonAsync(
            $"{Quality}/capa",
            new
            {
                type = "Corrective",
                title = "Oversize shafts",
                owner = "qa.planner",
                dueDate = DateTime.UtcNow.AddDays(30).ToString("yyyy-MM-dd"),
                nonconformanceIds = new[] { nonconformanceId }
            }));
        capa.GetProperty("nonconformances").GetArrayLength().ShouldBe(1);
        var closed = await Ok(manager.PostJsonAsync($"{Quality}/nonconformances/{nonconformanceId}/close", new { comment = "Returned" }));
        closed.GetProperty("nonconformance").GetProperty("status").GetString().ShouldBe("Closed");

        // SPC: both inspections' measurements on one individuals chart.
        var options = await Ok(manager.GetAsync($"{Quality}/spc/characteristics?search=QA-IP-SHAFT"));
        var diameterOption = options.EnumerateArray().Single(option => option.GetProperty("kind").GetString() == "Plan");
        var analysis = await Ok(manager.GetAsync(
            $"{Quality}/spc?inspectionCharacteristicId={diameterOption.GetProperty("id").GetGuid()}"));
        analysis.GetProperty("valueCount").GetInt32().ShouldBe(6);
        analysis.GetProperty("variable").GetProperty("locationChart").GetProperty("points").GetArrayLength().ShouldBe(6);

        // Dashboard and the lot's quality history.
        var dashboard = await Ok(manager.GetAsync($"{Quality}/dashboard?periodDays=30"));
        dashboard.GetProperty("rejectedInPeriod").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
        var lotQuality = await Ok(manager.GetAsync($"{Quality}/inspections/by-lot/{lotA}"));
        lotQuality.GetProperty("nonconformances").GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task A_mandatory_routing_checkpoint_gates_the_operation_and_a_failure_opens_a_nonconformance()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "qcp.planner", "ProductionPlanner");
        await TestUsers.CreateAsync(admin, "qcp.operator", "Operator");
        await TestUsers.CreateAsync(admin, "qcp.qa", "QualityManager");
        var planner = await factory.LoginAsync("qcp.planner", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("qcp.operator", TestUsers.Password);
        var qualityClient = await factory.LoginAsync("qcp.qa", TestUsers.Password);
        var (product, _, plant, _) = await ProductionApiTests.SetUpProductAsync(
            admin,
            qualityClient,
            "QCP",
            withCheckpointOnFirstOperation: true);

        var order = await Ok(planner.PostJsonAsync(
            $"{Production}/orders",
            new { productId = product, plantId = plant, quantity = 5, release = true }));
        var orderId = order.GetProperty("id").GetGuid();
        var operation10 = order
            .GetProperty("operations")
            .EnumerateArray()
            .Single(operation => operation.GetProperty("operationNumber").GetInt32() == 10)
            .GetProperty("id")
            .GetGuid();
        await Ok(operatorClient.PostJsonAsync($"{Production}/operations/{operation10}/start", new { }));

        var checkpoints = await Ok(operatorClient.GetAsync($"{Production}/operations/{operation10}/checkpoints"));
        checkpoints.GetProperty("canFinish").GetBoolean().ShouldBeFalse();
        var checkpointId = checkpoints.GetProperty("checkpoints")[0].GetProperty("checkpointId").GetGuid();

        // The final report is refused while the mandatory check is missing.
        (await operatorClient.PostJsonAsync(
            $"{Production}/operations/{operation10}/confirm",
            new { goodQuantity = 5, isFinal = true })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // An out-of-tolerance result fails the check and opens an in-process nonconformance.
        var failed = await Ok(operatorClient.PostJsonAsync(
            $"{Production}/operations/{operation10}/checkpoints",
            new { checkpointId, value = 101.2 }));
        failed.GetProperty("checkpoints")[0].GetProperty("state").GetString().ShouldBe("Failed");
        var nonconformances = await Ok(qualityClient.GetAsync($"{Quality}/nonconformances?productionOrderId={orderId}"));
        nonconformances.GetProperty("items").GetArrayLength().ShouldBe(1);
        nonconformances.GetProperty("items")[0].GetProperty("source").GetString().ShouldBe("InProcess");
        (await operatorClient.PostJsonAsync($"{Production}/operations/{operation10}/complete", new { })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);

        // After correction a passing result releases the gate.
        var passed = await Ok(operatorClient.PostJsonAsync(
            $"{Production}/operations/{operation10}/checkpoints",
            new { checkpointId, value = 100.1 }));
        passed.GetProperty("canFinish").GetBoolean().ShouldBeTrue();
        await Ok(operatorClient.PostJsonAsync(
            $"{Production}/operations/{operation10}/confirm",
            new { goodQuantity = 5, isFinal = true }));
    }

    private static async Task<Guid> ReceiveAsync(HttpClient storeKeeper, Guid materialId, Guid locationId, string lotNumber)
    {
        var receipt = await Ok(storeKeeper.PostJsonAsync(
            $"{Inventory}/receipts",
            new { materialId, storageLocationId = locationId, quantity = 20, lotNumber }));
        receipt.GetProperty("lotStatus").GetString().ShouldBe("Quarantine");
        return receipt.GetProperty("lotId").GetGuid();
    }

    private static async Task<JsonElement> SingleInspectionAsync(HttpClient client, Guid lotId)
    {
        var lotQuality = await Ok(client.GetAsync($"{Quality}/inspections/by-lot/{lotId}"));
        var inspectionLots = lotQuality.GetProperty("inspectionLots");
        inspectionLots.GetArrayLength().ShouldBe(1);
        return inspectionLots[0];
    }

    private static async Task<string?> LotStatusAsync(HttpClient client, Guid lotId)
    {
        var lot = await Ok(client.GetAsync($"{Inventory}/lots/{lotId}"));
        return lot.GetProperty("lot").GetProperty("status").GetString();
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
