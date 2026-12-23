using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>End-to-end checks of the electronic manufacturing records through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class ElectronicRecordApiTests(MesApiFactory factory)
{
    private const string Emr = "/api/v1/electronic-records";

    [Fact]
    public async Task A_report_is_recorded_signed_in_sequence_corrected_signed_again_and_closed()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "emr.engineer", "ManufacturingEngineer");
        await TestUsers.CreateAsync(admin, "emr.operator", "Operator");
        await TestUsers.CreateAsync(admin, "emr.supervisor", "ProductionSupervisor");
        await TestUsers.CreateAsync(admin, "emr.qm", "QualityManager");
        var engineer = await factory.LoginAsync("emr.engineer", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("emr.operator", TestUsers.Password);
        var supervisor = await factory.LoginAsync("emr.supervisor", TestUsers.Password);
        var qualityManager = await factory.LoginAsync("emr.qm", TestUsers.Password);

        // ---- design: only an engineer may design ----------------------------------------------------
        (await operatorClient.PostJsonAsync(
            $"{Emr}/signature-definitions",
            new { code = "EMR-SIG", enforceSequence = true })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var signatureDefinition = await Ok(engineer.PostJsonAsync(
            $"{Emr}/signature-definitions",
            new { code = "EMR-SIG", description = "Supervisor, then quality", enforceSequence = true }));
        var signatureDefinitionId = signatureDefinition.GetProperty("id").GetGuid();
        await Ok(engineer.PostJsonAsync(
            $"{Emr}/signature-definitions/{signatureDefinitionId}/steps",
            new { code = "SUPERVISOR", signatureClass = "Verification", roleName = "ProductionSupervisor", sequenceNumber = 1, timeline = "Inline", isBlocking = false }));
        (await engineer.PostJsonAsync(
            $"{Emr}/signature-definitions/{signatureDefinitionId}/steps",
            new { code = "BAD", signatureClass = "Approval", roleName = "QualityManager", sequenceNumber = 2, timeline = "Inline", isBlocking = true })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(engineer.PostJsonAsync(
            $"{Emr}/signature-definitions/{signatureDefinitionId}/steps",
            new { code = "QUALITY", signatureClass = "Approval", roleName = "QualityManager", sequenceNumber = 2, timeline = "Delayed", isBlocking = true }));

        var definition = await Ok(engineer.PostJsonAsync(
            $"{Emr}/definitions",
            new { code = "EMR-TEST", name = "Pressing record", keyNames = new[] { "WorkOrder", "Operation" }, retentionDays = 30 }));
        var definitionId = definition.GetProperty("id").GetGuid();
        (await engineer.PostJsonAsync(
            $"{Emr}/definitions",
            new { code = "EMR-TEST", name = "Duplicate", keyNames = new[] { "WorkOrder" } })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var withMeasure = await Ok(engineer.PostJsonAsync(
            $"{Emr}/definitions/{definitionId}/records",
            new { name = "Measure", breakdownCode = "1", exceptionOnly = false, signatureDefinitionId }));
        var measureId = withMeasure.GetProperty("records")[0].GetProperty("id").GetGuid();
        await Ok(engineer.PostJsonAsync(
            $"{Emr}/definitions/{definitionId}/records/{measureId}/fields",
            new { name = "Temperature", fieldType = "Decimal", allowNull = false, allowEdit = true }));
        await Ok(engineer.PostJsonAsync(
            $"{Emr}/definitions/{definitionId}/records/{measureId}/fields",
            new { name = "Note", fieldType = "String", allowNull = true, allowEdit = false }));
        var withFailure = await Ok(engineer.PostJsonAsync(
            $"{Emr}/definitions/{definitionId}/records",
            new { name = "Failure", breakdownCode = "1.1", exceptionOnly = true }));
        var failureId = withFailure.GetProperty("records")[1].GetProperty("id").GetGuid();
        await Ok(engineer.PostJsonAsync(
            $"{Emr}/definitions/{definitionId}/records/{failureId}/fields",
            new { name = "Reason", fieldType = "String", allowNull = false, allowEdit = false }));

        // ---- recording ------------------------------------------------------------------------------
        (await operatorClient.PostJsonAsync(
            $"{Emr}/reports",
            new { definitionCode = "EMR-TEST", keyValues = new { WorkOrder = "WO-1" } })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var report = await Ok(operatorClient.PostJsonAsync(
            $"{Emr}/reports",
            new { definitionCode = "EMR-TEST", keyValues = new { WorkOrder = "WO-1", Operation = "10" } }));
        var reportId = report.GetProperty("summary").GetProperty("id").GetGuid();
        report.GetProperty("summary").GetProperty("number").GetString()!.ShouldStartWith("EMR-");
        (await operatorClient.PostJsonAsync(
            $"{Emr}/reports",
            new { definitionCode = "EMR-TEST", keyValues = new { WorkOrder = "WO-1", Operation = "10" } })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // A definition with reports can no longer change.
        (await engineer.PostJsonAsync(
            $"{Emr}/definitions/{definitionId}/records",
            new { name = "Late", breakdownCode = "2" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // A record that is kept only for exceptions is skipped when no exception is reported.
        var skipped = await Ok(operatorClient.PostJsonAsync(
            $"{Emr}/reports/{reportId}/records",
            new { recordName = "Failure", values = new { Reason = "none" } }));
        skipped.GetProperty("saved").GetBoolean().ShouldBeFalse();

        (await operatorClient.PostJsonAsync(
            $"{Emr}/reports/{reportId}/records",
            new { recordName = "Measure", values = new { Temperature = "hot" } })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var saved = await Ok(operatorClient.PostJsonAsync(
            $"{Emr}/reports/{reportId}/records",
            new { recordName = "Measure", values = new { Temperature = "182.50" } }));
        saved.GetProperty("saved").GetBoolean().ShouldBeTrue();
        saved.GetProperty("blocksProduction").GetBoolean().ShouldBeTrue();
        saved.GetProperty("headerStatus").GetString().ShouldBe("Blocked");
        var recordId = saved.GetProperty("recordId").GetGuid();
        (await Ok(operatorClient.GetAsync($"{Emr}/reports/{reportId}/gate"))).GetProperty("canContinue").GetBoolean().ShouldBeFalse();

        // ---- signing --------------------------------------------------------------------------------
        var openReport = await Ok(operatorClient.GetAsync($"{Emr}/reports/{reportId}"));
        var signatures = openReport.GetProperty("records")[0].GetProperty("signatures");
        var supervisorSignatureId = signatures.EnumerateArray().First(item => item.GetProperty("stepCode").GetString() == "SUPERVISOR").GetProperty("id").GetGuid();
        var qualitySignatureId = signatures.EnumerateArray().First(item => item.GetProperty("stepCode").GetString() == "QUALITY").GetProperty("id").GetGuid();
        var signPath = $"{Emr}/reports/{reportId}/records/{recordId}/signatures";

        var mine = await Ok(supervisor.GetAsync($"{Emr}/reports/sign-off?onlyMine=true"));
        mine.EnumerateArray().Any(item => item.GetProperty("signatureId").GetGuid() == supervisorSignatureId).ShouldBeTrue();
        mine.EnumerateArray().Any(item => item.GetProperty("signatureId").GetGuid() == qualitySignatureId).ShouldBeFalse();

        (await operatorClient.PostJsonAsync($"{signPath}/{supervisorSignatureId}/sign", new { password = TestUsers.Password })).StatusCode
            .ShouldBe(HttpStatusCode.Forbidden);
        (await supervisor.PostJsonAsync($"{signPath}/{supervisorSignatureId}/sign", new { password = "wrong" })).StatusCode
            .ShouldBe(HttpStatusCode.BadRequest);
        (await qualityManager.PostJsonAsync($"{signPath}/{supervisorSignatureId}/sign", new { password = TestUsers.Password })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity); // wrong role
        (await qualityManager.PostJsonAsync($"{signPath}/{qualitySignatureId}/sign", new { password = TestUsers.Password })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity); // out of sequence

        var afterFirst = await Ok(supervisor.PostJsonAsync($"{signPath}/{supervisorSignatureId}/sign", new { password = TestUsers.Password, comment = "checked" }));
        afterFirst.GetProperty("summary").GetProperty("status").GetString().ShouldBe("Open");
        (await Ok(operatorClient.GetAsync($"{Emr}/reports/{reportId}/gate"))).GetProperty("canContinue").GetBoolean().ShouldBeTrue();

        // The quality signature is blocking: the report cannot be closed without it.
        (await supervisor.PostJsonAsync(
            $"{Emr}/reports/{reportId}/status",
            new { newStatus = "Closed", annotation = "done", password = TestUsers.Password })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(qualityManager.PostJsonAsync($"{signPath}/{qualitySignatureId}/sign", new { password = TestUsers.Password }));
        (await Ok(operatorClient.GetAsync($"{Emr}/reports/{reportId}/verify"))).GetProperty("isIntact").GetBoolean().ShouldBeTrue();

        // ---- correction asks for the signatures again ----------------------------------------------
        (await operatorClient.PostJsonAsync(
            $"{Emr}/reports/{reportId}/records/{recordId}/correct-value",
            new { fieldName = "Temperature", newValue = "181", reason = "typo", password = TestUsers.Password })).StatusCode
            .ShouldBe(HttpStatusCode.Forbidden);
        (await supervisor.PostJsonAsync(
            $"{Emr}/reports/{reportId}/records/{recordId}/correct-value",
            new { fieldName = "Note", newValue = "x", reason = "typo", password = TestUsers.Password })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity); // the field does not allow corrections
        var corrected = await Ok(supervisor.PostJsonAsync(
            $"{Emr}/reports/{reportId}/records/{recordId}/correct-value",
            new { fieldName = "Temperature", newValue = "181", reason = "Typing error", password = TestUsers.Password }));
        corrected.GetProperty("summary").GetProperty("status").GetString().ShouldBe("Blocked");
        corrected.GetProperty("summary").GetProperty("openSignatureCount").GetInt32().ShouldBe(2);
        corrected.GetProperty("records")[0].GetProperty("fields").EnumerateArray()
            .First(field => field.GetProperty("fieldName").GetString() == "Temperature").GetProperty("value").GetString().ShouldBe("181");
        (await Ok(operatorClient.GetAsync($"{Emr}/reports/{reportId}/verify"))).GetProperty("isIntact").GetBoolean().ShouldBeTrue();

        var againSignatures = corrected.GetProperty("records")[0].GetProperty("signatures").EnumerateArray()
            .Where(item => item.GetProperty("status").GetString() == "Pending").ToList();
        var supervisorAgain = againSignatures.First(item => item.GetProperty("roleName").GetString() == "ProductionSupervisor").GetProperty("id").GetGuid();
        var qualityAgain = againSignatures.First(item => item.GetProperty("roleName").GetString() == "QualityManager").GetProperty("id").GetGuid();
        await Ok(supervisor.PostJsonAsync($"{signPath}/{supervisorAgain}/sign", new { password = TestUsers.Password }));
        await Ok(qualityManager.PostJsonAsync($"{signPath}/{qualityAgain}/sign", new { password = TestUsers.Password }));

        // ---- annotation, exception record and closing ----------------------------------------------
        (await operatorClient.PostJsonAsync(
            $"{Emr}/reports/{reportId}/annotations",
            new { text = "Die changed", password = "wrong" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        await Ok(operatorClient.PostJsonAsync(
            $"{Emr}/reports/{reportId}/annotations",
            new { text = "Die changed", password = TestUsers.Password }));
        var failure = await Ok(operatorClient.PostJsonAsync(
            $"{Emr}/reports/{reportId}/records",
            new { recordName = "Failure", isException = true, values = new { Reason = "Crack" } }));
        failure.GetProperty("saved").GetBoolean().ShouldBeTrue();
        var exceptions = await Ok(operatorClient.GetAsync($"{Emr}/reports/exceptions"));
        exceptions.EnumerateArray().Any(item => item.GetProperty("headerId").GetGuid() == reportId).ShouldBeTrue();

        var closed = await Ok(supervisor.PostJsonAsync(
            $"{Emr}/reports/{reportId}/status",
            new { newStatus = "Closed", annotation = "Order finished", password = TestUsers.Password }));
        closed.GetProperty("summary").GetProperty("status").GetString().ShouldBe("Closed");
        closed.GetProperty("summary").GetProperty("retainUntilUtc").ValueKind.ShouldBe(JsonValueKind.String);
        (await supervisor.PostJsonAsync(
            $"{Emr}/reports/{reportId}/status",
            new { newStatus = "Open", annotation = "oops", password = TestUsers.Password })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Ok(operatorClient.GetAsync($"{Emr}/reports/{reportId}/verify"))).GetProperty("isIntact").GetBoolean().ShouldBeTrue();

        var preview = await operatorClient.GetAsync($"{Emr}/reports/{reportId}/preview");
        preview.StatusCode.ShouldBe(HttpStatusCode.OK);
        var html = await preview.Content.ReadAsStringAsync();
        html.ShouldContain("WorkOrder=WO-1");
        html.ShouldContain("emr.supervisor");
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
