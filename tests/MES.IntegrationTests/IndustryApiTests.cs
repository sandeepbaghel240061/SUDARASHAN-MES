using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>End-to-end checks of Phase 8 (automotive, pharmaceutical and electronics packages) through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class IndustryApiTests(MesApiFactory factory)
{
    private const string Automotive = "/api/v1/automotive";
    private const string Pharmaceutical = "/api/v1/pharmaceutical";
    private const string Electronics = "/api/v1/electronics";
    private const string Production = "/api/v1/production";

    [Fact]
    public async Task Fmea_is_released_only_with_actions_and_a_ppap_needs_a_different_person_to_decide()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "auto.engineer", "ManufacturingEngineer");
        await TestUsers.CreateAsync(admin, "auto.qm", "QualityManager");
        await TestUsers.CreateAsync(admin, "auto.operator", "Operator");
        var engineer = await factory.LoginAsync("auto.engineer", TestUsers.Password);
        var qualityManager = await factory.LoginAsync("auto.qm", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("auto.operator", TestUsers.Password);
        var (product, _, _, _) = await ProductionApiTests.SetUpProductAsync(admin, qualityManager, "AUT");

        // FMEA: operators cannot write; the engineer writes, the quality manager releases.
        (await operatorClient.PostJsonAsync(
            $"{Automotive}/fmea",
            new { code = "AUT-PFMEA", name = "Press line", type = "Process" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var created = await Ok(engineer.PostJsonAsync(
            $"{Automotive}/fmea",
            new { code = "AUT-PFMEA", name = "Press line", type = "Process", productId = product }));
        var fmeaId = created.GetProperty("study").GetProperty("id").GetGuid();
        (await engineer.PostJsonAsync(
            $"{Automotive}/fmea",
            new { code = "AUT-PFMEA", name = "Duplicate", type = "Process" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        (await engineer.PostJsonAsync(
            $"{Automotive}/fmea/{fmeaId}/lines",
            new { itemOrStep = "Press fit", failureMode = "Loose", severity = 11, occurrence = 3, detection = 3 })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        var withLine = await Ok(engineer.PostJsonAsync(
            $"{Automotive}/fmea/{fmeaId}/lines",
            new { itemOrStep = "Press fit", failureMode = "Bearing loose", effect = "Noise", severity = 8, occurrence = 6, detection = 6 }));
        var line = withLine.GetProperty("lines")[0];
        line.GetProperty("rpn").GetInt32().ShouldBe(288);
        line.GetProperty("priority").GetString().ShouldBe("High");
        var lineId = line.GetProperty("id").GetGuid();

        (await qualityManager.PostJsonAsync($"{Automotive}/fmea/{fmeaId}/release", new { })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(engineer.PostJsonAsync(
            $"{Automotive}/fmea/{fmeaId}/lines/{lineId}/plan-action",
            new { recommendedAction = "Add a press force monitor", responsible = "auto.engineer" }));
        (await engineer.PostJsonAsync($"{Automotive}/fmea/{fmeaId}/release", new { })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var released = await Ok(qualityManager.PostJsonAsync($"{Automotive}/fmea/{fmeaId}/release", new { }));
        released.GetProperty("study").GetProperty("status").GetString().ShouldBe("Released");

        // After release the action is completed and the remaining risk drops.
        var completed = await Ok(engineer.PostJsonAsync(
            $"{Automotive}/fmea/{fmeaId}/lines/{lineId}/complete-action",
            new { actionTaken = "Monitor installed", newSeverity = 8, newOccurrence = 2, newDetection = 3 }));
        completed.GetProperty("lines")[0].GetProperty("remainingRpn").GetInt32().ShouldBe(48);
        completed.GetProperty("lines")[0].GetProperty("remainingPriority").GetString().ShouldBe("Low");

        // PPAP level 1: only the warrant is required.
        var ppap = await Ok(engineer.PostJsonAsync(
            $"{Automotive}/ppap",
            new { productId = product, partRevision = "B", level = "Level1", reason = "NewPart" }));
        var ppapId = ppap.GetProperty("submission").GetProperty("id").GetGuid();
        ppap.GetProperty("submission").GetProperty("number").GetString()!.ShouldStartWith("PPAP-");
        ppap.GetProperty("elements").GetArrayLength().ShouldBe(18);
        (await engineer.PostJsonAsync($"{Automotive}/ppap/{ppapId}/submit", new { })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Ok(engineer.GetAsync($"{Automotive}/ppap/may-ship/{product}"))).GetProperty("mayShip").GetBoolean().ShouldBeFalse();

        // The process FMEA element links the released study.
        await Ok(engineer.PutJsonAsync(
            $"{Automotive}/ppap/{ppapId}/elements/ProcessFmea",
            new { status = "Provided", fmeaStudyId = fmeaId }));
        await Ok(engineer.PutJsonAsync(
            $"{Automotive}/ppap/{ppapId}/elements/PartSubmissionWarrant",
            new { status = "Provided", reference = "PSW-001" }));
        var submitted = await Ok(engineer.PostJsonAsync($"{Automotive}/ppap/{ppapId}/submit", new { }));
        submitted.GetProperty("submission").GetProperty("status").GetString().ShouldBe("Submitted");

        // A design FMEA cannot be linked to the process FMEA element; deciding needs the approve permission.
        (await engineer.PostJsonAsync($"{Automotive}/ppap/{ppapId}/decide", new { decision = "Approved" })).StatusCode
            .ShouldBe(HttpStatusCode.Forbidden);
        (await qualityManager.PostJsonAsync($"{Automotive}/ppap/{ppapId}/decide", new { decision = "Rejected" })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        var approved = await Ok(qualityManager.PostJsonAsync(
            $"{Automotive}/ppap/{ppapId}/decide",
            new { decision = "Approved", comment = "Customer accepted" }));
        approved.GetProperty("submission").GetProperty("status").GetString().ShouldBe("Approved");
        (await Ok(engineer.GetAsync($"{Automotive}/ppap/may-ship/{product}"))).GetProperty("mayShip").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task A_batch_is_released_by_a_different_person_with_a_signature_that_checks_the_password()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "pha.planner", "ProductionPlanner");
        await TestUsers.CreateAsync(admin, "pha.operator", "Operator");
        await TestUsers.CreateAsync(admin, "pha.reviewer", "QualityManager");
        await TestUsers.CreateAsync(admin, "pha.qp", "QualifiedPerson");
        var planner = await factory.LoginAsync("pha.planner", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("pha.operator", TestUsers.Password);
        var reviewer = await factory.LoginAsync("pha.reviewer", TestUsers.Password);
        var qualifiedPerson = await factory.LoginAsync("pha.qp", TestUsers.Password);
        var (product, _, plant, _) = await ProductionApiTests.SetUpProductAsync(admin, reviewer, "PHA");

        var order = await Ok(planner.PostJsonAsync(
            $"{Production}/orders",
            new { productId = product, plantId = plant, quantity = 5, release = true, batchNumber = "PHA-B1" }));
        var orderId = order.GetProperty("id").GetGuid();
        (await reviewer.PostJsonAsync($"{Pharmaceutical}/batch-reviews", new { productionOrderId = orderId })).StatusCode
            .ShouldBe(HttpStatusCode.Conflict); // not completed yet

        var operation10 = OperationId(order, 10);
        var operation20 = OperationId(order, 20);
        await Ok(operatorClient.PostJsonAsync($"{Production}/operations/{operation10}/start", new { }));
        await Ok(operatorClient.PostJsonAsync($"{Production}/operations/{operation10}/confirm", new { goodQuantity = 5, isFinal = true }));
        await Ok(operatorClient.PostJsonAsync($"{Production}/operations/{operation20}/start", new { }));
        await Ok(operatorClient.PostJsonAsync($"{Production}/operations/{operation20}/confirm", new { goodQuantity = 5, isFinal = true }));
        (await Ok(operatorClient.GetAsync($"{Production}/orders/{orderId}"))).GetProperty("status").GetString().ShouldBe("Completed");

        // A nonconformance on the order shows up as a problem in the review.
        await Ok(operatorClient.PostJsonAsync(
            "/api/v1/quality/nonconformances",
            new { title = "Scratch found", source = "InProcess", severity = "Minor", productionOrderId = orderId, plantId = plant }));
        (await operatorClient.PostJsonAsync($"{Pharmaceutical}/batch-reviews", new { productionOrderId = orderId })).StatusCode
            .ShouldBe(HttpStatusCode.Forbidden);
        var review = await Ok(reviewer.PostJsonAsync($"{Pharmaceutical}/batch-reviews", new { productionOrderId = orderId }));
        var reviewId = review.GetProperty("review").GetProperty("id").GetGuid();
        review.GetProperty("review").GetProperty("batchNumber").GetString().ShouldBe("PHA-B1");
        var items = review.GetProperty("items").EnumerateArray().ToList();
        items.Count(item => item.GetProperty("kind").GetString() == "Exception").ShouldBe(1);
        (await reviewer.PostJsonAsync($"{Pharmaceutical}/batch-reviews", new { productionOrderId = orderId })).StatusCode
            .ShouldBe(HttpStatusCode.Conflict);

        // The review cannot be completed with open items; settle them all.
        (await reviewer.PostJsonAsync($"{Pharmaceutical}/batch-reviews/{reviewId}/complete", new { })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        foreach (var item in items)
        {
            var isProblem = item.GetProperty("kind").GetString() == "Exception";
            await Ok(reviewer.PostJsonAsync(
                $"{Pharmaceutical}/batch-reviews/{reviewId}/items/{item.GetProperty("id").GetGuid()}",
                new { result = isProblem ? "Resolved" : "Conforming", comment = isProblem ? "Cosmetic, accepted by QA" : "Checked" }));
        }
        var ready = await Ok(reviewer.PostJsonAsync($"{Pharmaceutical}/batch-reviews/{reviewId}/complete", new { }));
        ready.GetProperty("review").GetProperty("status").GetString().ShouldBe("ReadyForRelease");

        // Release: the reviewer lacks the permission, a wrong password signs nothing, then the qualified person signs.
        (await reviewer.PostJsonAsync(
            $"{Pharmaceutical}/batch-reviews/{reviewId}/release",
            new { password = TestUsers.Password })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var wrongPassword = await qualifiedPerson.PostJsonAsync(
            $"{Pharmaceutical}/batch-reviews/{reviewId}/release",
            new { password = "Wrong#Password-1" });
        wrongPassword.IsSuccessStatusCode.ShouldBeFalse();
        (await Ok(qualifiedPerson.GetAsync($"{Pharmaceutical}/batch-reviews/{reviewId}")))
            .GetProperty("review").GetProperty("status").GetString().ShouldBe("ReadyForRelease");

        var released = await Ok(qualifiedPerson.PostJsonAsync(
            $"{Pharmaceutical}/batch-reviews/{reviewId}/release",
            new { password = TestUsers.Password, comment = "Released for distribution" }));
        released.GetProperty("review").GetProperty("status").GetString().ShouldBe("Released");
        released.GetProperty("decisionSignature").GetProperty("meaning").GetString().ShouldBe("Released");
        released.GetProperty("decisionSignature").GetProperty("signerUserName").GetString().ShouldBe("pha.qp");

        var verification = await Ok(qualifiedPerson.GetAsync($"{Pharmaceutical}/batch-reviews/{reviewId}/signatures"));
        verification.GetProperty("signatureCount").GetInt32().ShouldBe(1);
        verification.GetProperty("chainIntact").GetBoolean().ShouldBeTrue();
        verification.GetProperty("recordUnchangedSinceLastSignature").GetBoolean().ShouldBeTrue();

        // Final: nothing can be recorded or decided again.
        (await qualifiedPerson.PostJsonAsync(
            $"{Pharmaceutical}/batch-reviews/{reviewId}/reject",
            new { password = TestUsers.Password, comment = "Changed my mind" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Floor_life_and_solder_paste_rules_are_enforced()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "ele.engineer", "ManufacturingEngineer");
        await TestUsers.CreateAsync(admin, "ele.operator", "Operator");
        var engineer = await factory.LoginAsync("ele.engineer", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("ele.operator", TestUsers.Password);

        // Moisture sensitive reel: operators cannot register, level 6 needs the label time.
        (await operatorClient.PostJsonAsync(
            $"{Electronics}/moisture-items",
            new { code = "ELE-REEL-1", name = "BGA", level = "Level3" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await engineer.PostJsonAsync(
            $"{Electronics}/moisture-items",
            new { code = "ELE-REEL-6", name = "Level 6 part", level = "Level6" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var reel = await Ok(engineer.PostJsonAsync(
            $"{Electronics}/moisture-items",
            new { code = "ELE-REEL-1", name = "BGA 256", level = "Level3" }));
        var reelId = reel.GetProperty("id").GetGuid();
        reel.GetProperty("floorLifeHours").GetDecimal().ShouldBe(168m);
        reel.GetProperty("remainingHours").GetDecimal().ShouldBe(168m);

        // A sealed reel cannot be fed to a line; once opened it can, and the clock runs.
        (await Ok(operatorClient.GetAsync($"{Electronics}/moisture-items/check/ELE-REEL-1"))).GetProperty("isUsable").GetBoolean().ShouldBeFalse();
        var opened = await Ok(operatorClient.PostJsonAsync($"{Electronics}/moisture-items/{reelId}/open", new { }));
        opened.GetProperty("status").GetString().ShouldBe("Exposed");
        (await Ok(operatorClient.GetAsync($"{Electronics}/moisture-items/check/ELE-REEL-1"))).GetProperty("isUsable").GetBoolean().ShouldBeTrue();
        (await operatorClient.PostJsonAsync($"{Electronics}/moisture-items/{reelId}/open", new { })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var stored = await Ok(operatorClient.PostJsonAsync($"{Electronics}/moisture-items/{reelId}/store-dry", new { storageLocation = "Cabinet 2" }));
        stored.GetProperty("status").GetString().ShouldBe("DryStored");
        (await operatorClient.PostJsonAsync($"{Electronics}/moisture-items/{reelId}/bake", new { bakeHours = 2 })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        var baked = await Ok(operatorClient.PostJsonAsync($"{Electronics}/moisture-items/{reelId}/bake", new { bakeHours = 24, temperatureCelsius = 125 }));
        baked.GetProperty("bakeCount").GetInt32().ShouldBe(1);
        (await engineer.PostJsonAsync(
            $"{Electronics}/moisture-items",
            new { code = "ELE-REEL-1", name = "Duplicate", level = "Level2" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var list = await Ok(operatorClient.GetAsync($"{Electronics}/moisture-items?search=ELE-REEL"));
        list.GetProperty("items").GetArrayLength().ShouldBe(1);

        // Solder paste: opening before the warm-up time is refused; expired paste cannot be taken out.
        var jar = await Ok(engineer.PostJsonAsync(
            $"{Electronics}/solder-paste",
            new { code = "ELE-PASTE-1", supplierLotNumber = "SL-1", expiryDate = DateTime.UtcNow.AddMonths(3).ToString("yyyy-MM-dd") }));
        var jarId = jar.GetProperty("id").GetGuid();
        jar.GetProperty("status").GetString().ShouldBe("Refrigerated");
        (await operatorClient.PostJsonAsync($"{Electronics}/solder-paste/{jarId}/open", new { usedOn = "SMT-1" })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        var thawing = await Ok(operatorClient.PostJsonAsync($"{Electronics}/solder-paste/{jarId}/thaw", new { }));
        thawing.GetProperty("status").GetString().ShouldBe("Thawing");
        thawing.GetProperty("isReadyToOpen").GetBoolean().ShouldBeFalse();
        (await operatorClient.PostJsonAsync($"{Electronics}/solder-paste/{jarId}/open", new { usedOn = "SMT-1" })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Ok(operatorClient.GetAsync($"{Electronics}/solder-paste/check/ELE-PASTE-1"))).GetProperty("isUsable").GetBoolean().ShouldBeFalse();
        var discarded = await Ok(operatorClient.PostJsonAsync($"{Electronics}/solder-paste/{jarId}/discard", new { reason = "Not needed" }));
        discarded.GetProperty("status").GetString().ShouldBe("Discarded");
        (await operatorClient.PostJsonAsync($"{Electronics}/solder-paste/{jarId}/thaw", new { })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);

        var expired = await Ok(engineer.PostJsonAsync(
            $"{Electronics}/solder-paste",
            new { code = "ELE-PASTE-OLD", expiryDate = DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd") }));
        (await operatorClient.PostJsonAsync($"{Electronics}/solder-paste/{expired.GetProperty("id").GetGuid()}/thaw", new { })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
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
            var body = await response.Content.ReadAsStringAsync();
            throw new ShouldAssertException($"{(int)response.StatusCode} {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: {body}");
        }
        return await response.JsonAsync();
    }
}
