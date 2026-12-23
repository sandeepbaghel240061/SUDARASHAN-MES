using System.Net;
using System.Text.Json;
using MES.Application.Abstractions;
using MES.Domain.Machines;
using Microsoft.Extensions.DependencyInjection;

namespace MES.IntegrationTests;

/// <summary>
/// The shared reason catalog through the REST API: pickers per context, validation in the owning module, the
/// quality rule that raises nonconformances, machine stop reasons, Pareto across modules and the legacy import.
/// </summary>
[Collection(nameof(ApiCollection))]
public class ReasonCodeApiTests(MesApiFactory factory)
{
    private const string Reasons = "/api/v1/reason-codes";
    private const string Prod = "/api/v1/production";
    private const string Quality = "/api/v1/quality";

    [Fact]
    public async Task Reasons_of_all_modules_share_one_catalog_that_quality_reads_and_the_pareto_ranks()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "rc.qa", "QualityManager");
        await TestUsers.CreateAsync(admin, "rc.operator", "Operator");
        await TestUsers.CreateAsync(admin, "rc.super", "ProductionSupervisor");
        await TestUsers.CreateAsync(admin, "rc.planner", "ProductionPlanner");
        var qa = await factory.LoginAsync("rc.qa", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("rc.operator", TestUsers.Password);
        var supervisor = await factory.LoginAsync("rc.super", TestUsers.Password);
        var planner = await factory.LoginAsync("rc.planner", TestUsers.Password);

        // The starter catalog is loaded with the demo data and loading it again changes nothing; operators may read it but not change it.
        (await operatorClient.PostAsync($"{Reasons}/seed-defaults", null)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var seeded = await Ok(qa.PostAsync($"{Reasons}/seed-defaults", null));
        seeded.GetProperty("created").GetInt32().ShouldBe(0);
        seeded.GetProperty("alreadyThere").GetInt32().ShouldBeGreaterThan(40);

        // A picker only offers codes that are allowed in its context.
        var scrapChoices = (await Ok(operatorClient.GetAsync($"{Reasons}/choices?context=ScrapReport"))).EnumerateArray().ToList();
        scrapChoices.ShouldContain(choice => choice.GetProperty("code").GetString() == "SCRAP-MATERIAL");
        scrapChoices.ShouldNotContain(choice => choice.GetProperty("code").GetString() == "DT-BREAKDOWN");
        scrapChoices.Single(choice => choice.GetProperty("code").GetString() == "SCRAP-MATERIAL")
            .GetProperty("path").GetString().ShouldBe("Scrap › Material defect found in production");

        // Own codes: duplicates, loops in the hierarchy, translations, retiring.
        var scrapGroup = await Ok(qa.GetAsync($"{Reasons}?search=SCRAP-OTHER"));
        var scrapParentId = scrapGroup.GetProperty("items")[0].GetProperty("parentId").GetGuid();
        var custom = await Ok(qa.PostJsonAsync(Reasons, new
        {
            code = "scrap-test-a",
            name = "Test reason",
            category = "Scrap",
            parentId = scrapParentId,
            contexts = new[] { "ScrapReport" },
            severity = "Minor",
            requiresComment = true,
        }));
        custom.GetProperty("code").GetString().ShouldBe("SCRAP-TEST-A");
        var customId = custom.GetProperty("id").GetGuid();
        (await qa.PostJsonAsync(Reasons, new { code = "SCRAP-TEST-A", name = "Again", category = "Scrap", contexts = new[] { "ScrapReport" }, severity = "Minor", requiresComment = false }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await qa.PutJsonAsync($"{Reasons}/{scrapParentId}", new
        {
            name = "Scrap",
            category = "Scrap",
            parentId = customId,
            contexts = new[] { "ScrapReport" },
            severity = "Major",
            requiresComment = false,
            qualityAction = "None",
            qualityMinimumQuantity = 0,
        })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var translated = await Ok(qa.PutJsonAsync($"{Reasons}/{customId}/translations", new { culture = "de", name = "Testgrund" }));
        translated.GetProperty("translations")[0].GetProperty("name").GetString().ShouldBe("Testgrund");
        var germanChoices = (await Ok(operatorClient.GetAsync($"{Reasons}/choices?context=ScrapReport&culture=de-DE"))).EnumerateArray().ToList();
        germanChoices.ShouldContain(choice => choice.GetProperty("name").GetString() == "Testgrund");
        await Ok(qa.PostJsonAsync($"{Reasons}/{customId}/active", new { isActive = false }));
        (await Ok(operatorClient.GetAsync($"{Reasons}/choices?context=ScrapReport"))).EnumerateArray()
            .ShouldNotContain(choice => choice.GetProperty("code").GetString() == "SCRAP-TEST-A");

        // Production: scrap with a code is checked against the catalog.
        var (product, _, plant, workCenterId) = await ProductionApiTests.SetUpProductAsync(admin, qa, "RC");
        var order = await Ok(planner.PostJsonAsync(
            $"{Prod}/orders",
            new { productId = product, plantId = plant, quantity = 50, priority = 3, release = true }));
        var orderId = order.GetProperty("id").GetGuid();
        var operation10 = order.GetProperty("operations").EnumerateArray()
            .Single(operation => operation.GetProperty("operationNumber").GetInt32() == 10).GetProperty("id").GetGuid();
        var machines = (await Ok(operatorClient.GetAsync($"{Prod}/work-centers?plantId={plant}"))).EnumerateArray()
            .Single(workCenter => workCenter.GetProperty("id").GetGuid() == workCenterId).GetProperty("machines");
        var machineId = machines[0].GetProperty("id").GetGuid();
        await Ok(planner.PostJsonAsync($"{Prod}/operations/{operation10}/dispatch", new { machineId, sequence = 10 }));
        await Ok(operatorClient.PostJsonAsync($"{Prod}/operations/{operation10}/start", new { machineId }));

        (await operatorClient.PostJsonAsync($"{Prod}/operations/{operation10}/confirm", new { goodQuantity = 1, scrapQuantity = 1, scrapReasonCode = "NO-SUCH-CODE" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await operatorClient.PostJsonAsync($"{Prod}/operations/{operation10}/confirm", new { goodQuantity = 1, scrapQuantity = 1, scrapReasonCode = "DT-BREAKDOWN" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await operatorClient.PostJsonAsync($"{Prod}/operations/{operation10}/confirm", new { goodQuantity = 1, scrapQuantity = 1, scrapReasonCode = "SCRAP-OTHER" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest); // this code needs a comment

        // The quality rule of SCRAP-MATERIAL raises one nonconformance; a second scrap adds to the open one.
        var firstReport = await Ok(operatorClient.PostJsonAsync(
            $"{Prod}/operations/{operation10}/confirm",
            new { goodQuantity = 5, scrapQuantity = 1, scrapReasonCode = "SCRAP-MATERIAL" }));
        firstReport.GetProperty("scrapQuantity").GetDecimal().ShouldBe(1m);
        await Ok(operatorClient.PostJsonAsync(
            $"{Prod}/operations/{operation10}/confirm",
            new { goodQuantity = 5, scrapQuantity = 2, scrapReasonCode = "SCRAP-MATERIAL", scrapReason = "cracked bars" }));
        var cases = await Ok(qa.GetAsync($"{Quality}/nonconformances?productionOrderId={orderId}"));
        cases.GetProperty("items").GetArrayLength().ShouldBe(1);
        var caseId = cases.GetProperty("items")[0].GetProperty("id").GetGuid();
        var caseDetail = await Ok(qa.GetAsync($"{Quality}/nonconformances/{caseId}"));
        caseDetail.GetProperty("nonconformance").GetProperty("affectedQuantity").GetDecimal().ShouldBe(3m);
        var orderDetail = await Ok(operatorClient.GetAsync($"{Prod}/orders/{orderId}"));
        orderDetail.GetProperty("confirmations").EnumerateArray()
            .ShouldContain(confirmation => confirmation.GetProperty("scrapReason").GetString() == "Material defect found in production: cracked bars");

        // Pause with a code, then hold with a code: the order keeps the code's name as its own reason text.
        (await operatorClient.PostJsonAsync($"{Prod}/operations/{operation10}/pause", new { reasonCode = "DT-BREAKDOWN" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest); // a machine stop code is not a pause reason
        await Ok(operatorClient.PostJsonAsync($"{Prod}/operations/{operation10}/pause", new { reasonCode = "HOLD-MATERIAL" }));
        (await supervisor.PostJsonAsync($"{Prod}/orders/{orderId}/hold", new { reasonCode = "SCRAP-MATERIAL" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest); // a scrap code is not a hold reason
        var held = await Ok(supervisor.PostJsonAsync($"{Prod}/orders/{orderId}/hold", new { reasonCode = "HOLD-QUALITY" }));
        held.GetProperty("statusReason").GetString().ShouldBe("Quality concern");
        await Ok(supervisor.PostAsync($"{Prod}/orders/{orderId}/resume", null));
        await Ok(operatorClient.PostAsync($"{Prod}/operations/{operation10}/resume", null));

        // A nonconformance reported by hand carries a code too.
        var reported = await Ok(qa.PostJsonAsync($"{Quality}/nonconformances", new
        {
            title = "Scratch found at final check",
            source = "FinalInspection",
            severity = "Minor",
            reasonCode = "DEF-SURFACE",
        }));
        var reportedId = reported.GetProperty("nonconformance").GetProperty("id").GetGuid();
        var byCase = await Ok(qa.GetAsync($"{Reasons}/usages?nonconformanceId={reportedId}"));
        byCase.GetProperty("items")[0].GetProperty("code").GetString().ShouldBe("DEF-SURFACE");

        // Machine stops: unexplained periods are listed; giving a reason counts the minutes and may raise a case.
        var stopId = await AddStopAsync(machineId);
        var unexplained = await Ok(operatorClient.GetAsync($"{Reasons}/downtime/periods?machineId={machineId}&onlyWithoutReason=true"));
        unexplained.EnumerateArray().ShouldContain(period => period.GetProperty("stateRecordId").GetGuid() == stopId);
        (await operatorClient.PostJsonAsync($"{Reasons}/downtime/assign", new { stateRecordId = stopId, reasonCode = "SCRAP-MATERIAL" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var explained = await Ok(operatorClient.PostJsonAsync($"{Reasons}/downtime/assign", new { stateRecordId = stopId, reasonCode = "DT-QUALITY", comment = "first piece rejected" }));
        explained.GetProperty("reasonCode").GetString().ShouldBe("DT-QUALITY");
        explained.GetProperty("minutes").GetDecimal().ShouldBe(45m);
        (await Ok(operatorClient.GetAsync($"{Reasons}/downtime/periods?machineId={machineId}&onlyWithoutReason=true"))).EnumerateArray()
            .ShouldNotContain(period => period.GetProperty("stateRecordId").GetGuid() == stopId);
        (await operatorClient.PostJsonAsync($"{Reasons}/downtime/assign", new { stateRecordId = stopId, reasonCode = "DT-BREAKDOWN" }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict); // its quality case already exists

        // Pareto across modules: scrap by quantity, stops by minutes, and the quality cases they raised.
        var scrapPareto = await Ok(qa.GetAsync($"{Reasons}/pareto?category=Scrap&measure=Quantity&machineId={machineId}"));
        scrapPareto.GetProperty("items")[0].GetProperty("code").GetString().ShouldBe("SCRAP-MATERIAL");
        scrapPareto.GetProperty("items")[0].GetProperty("value").GetDecimal().ShouldBe(3m);
        scrapPareto.GetProperty("items")[0].GetProperty("qualityCases").GetInt32().ShouldBe(2);
        var stopPareto = await Ok(qa.GetAsync($"{Reasons}/pareto?category=Downtime&measure=Minutes&machineId={machineId}"));
        stopPareto.GetProperty("items")[0].GetProperty("code").GetString().ShouldBe("DT-QUALITY");
        var grouped = await Ok(qa.GetAsync($"{Reasons}/pareto?category=Scrap&measure=Occurrences&groupByParent=true&machineId={machineId}"));
        grouped.GetProperty("items")[0].GetProperty("code").GetString().ShouldBe("SCRAP");
        var summary = (await Ok(qa.GetAsync($"{Reasons}/summary"))).EnumerateArray().ToList();
        summary.Select(item => item.GetProperty("module").GetString()).ShouldContain("Production");
        summary.Select(item => item.GetProperty("module").GetString()).ShouldContain("Machines");
        summary.Select(item => item.GetProperty("module").GetString()).ShouldContain("Quality");
        var withCase = await Ok(qa.GetAsync($"{Reasons}/usages?onlyWithQualityCase=true"));
        withCase.GetProperty("items").EnumerateArray()
            .ShouldAllBe(usage => usage.GetProperty("nonconformanceId").ValueKind == JsonValueKind.String);

        // Old free text: a report without a code is imported once into a retired code and an event.
        await Ok(operatorClient.PostJsonAsync(
            $"{Prod}/operations/{operation10}/confirm",
            new { goodQuantity = 5, scrapQuantity = 2, scrapReason = "Burr on edge" }));
        (await operatorClient.PostAsync($"{Reasons}/import/legacy-scrap", null)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var imported = await Ok(qa.PostAsync($"{Reasons}/import/legacy-scrap", null));
        imported.GetProperty("codesCreated").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
        imported.GetProperty("usagesCreated").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
        var importedAgain = await Ok(qa.PostAsync($"{Reasons}/import/legacy-scrap", null));
        importedAgain.GetProperty("usagesCreated").GetInt32().ShouldBe(0);
        importedAgain.GetProperty("alreadyImported").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
        var oldCode = await Ok(qa.GetAsync($"{Reasons}?search=BURR"));
        oldCode.GetProperty("items")[0].GetProperty("isActive").GetBoolean().ShouldBeFalse();
    }

    /// <summary>Adds a stopped period of 45 minutes to a machine and returns its id.</summary>
    private async Task<Guid> AddStopAsync(Guid machineId)
    {
        using var scope = factory.Services.CreateScope();
        var tenantScope = scope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
        var tenantId = (await tenantScope.ActiveTenantIdsAsync()).First();
        tenantScope.Enter(tenantId, "system:test");
        var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var start = DateTimeOffset.UtcNow.AddHours(-3);
        var stop = new MachineStateRecord(machineId, MachineState.Down, start);
        stop.Close(start.AddMinutes(45));
        dbContext.MachineStateRecords.Add(stop);
        await dbContext.SaveChangesAsync();
        return stop.Id;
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
