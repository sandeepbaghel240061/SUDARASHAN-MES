using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>Controlled documents through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class DocumentControlApiTests(MesApiFactory factory)
{
    private const string Documents = "/api/v1/documents";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    [Fact]
    public async Task A_document_is_approved_by_someone_else_and_acknowledged_by_an_operator()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "doc.engineer", "ManufacturingEngineer");
        await TestUsers.CreateAsync(admin, "doc.qa", "QualityManager");
        await TestUsers.CreateAsync(admin, "doc.operator", "Operator");
        var engineer = await factory.LoginAsync("doc.engineer", TestUsers.Password);
        var quality = await factory.LoginAsync("doc.qa", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("doc.operator", TestUsers.Password);

        (await operatorClient.PostJsonAsync(Documents, new { code = "DOC-SOP-1", title = "Cleaning", category = "StandardOperatingProcedure", requiresAcknowledgement = true, contentReference = "//x", changeSummary = "First" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var created = await Ok(engineer.PostJsonAsync(Documents, new { code = "doc-sop-1", title = "Cleaning", category = "StandardOperatingProcedure", requiresAcknowledgement = true, reviewIntervalMonths = 12, contentReference = "//docs/sop-1.pdf", changeSummary = "First issue" }));
        var documentId = created.GetProperty("id").GetGuid();
        (await engineer.PostJsonAsync(Documents, new { code = "DOC-SOP-1", title = "Again", category = "Other", contentReference = "//x", changeSummary = "x" }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // not effective yet: nothing to acknowledge, cannot approve before review
        (await operatorClient.PostJsonAsync($"{Documents}/{documentId}/acknowledge", new { })).StatusCode.ShouldBe((HttpStatusCode)422);
        (await quality.PostJsonAsync($"{Documents}/{documentId}/revisions/1/approve", new { })).StatusCode.ShouldBe((HttpStatusCode)422);
        await Ok(engineer.PostJsonAsync($"{Documents}/{documentId}/revisions/1/submit", new { }));
        (await engineer.PostJsonAsync($"{Documents}/{documentId}/revisions/1/approve", new { })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var effective = await Ok(quality.PostJsonAsync($"{Documents}/{documentId}/revisions/1/approve", new { }));
        effective.GetProperty("effectiveRevisionNumber").GetInt32().ShouldBe(1);
        effective.GetProperty("nextReviewDueUtc").ValueKind.ShouldNotBe(JsonValueKind.Null);

        var pending = await Ok(operatorClient.GetAsync($"{Documents}/pending-acknowledgements"));
        pending.EnumerateArray().Any(row => row.GetProperty("documentCode").GetString() == "DOC-SOP-1").ShouldBeTrue();
        await Ok(operatorClient.PostJsonAsync($"{Documents}/{documentId}/acknowledge", new { }));
        (await operatorClient.PostJsonAsync($"{Documents}/{documentId}/acknowledge", new { })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var pendingAfter = await Ok(operatorClient.GetAsync($"{Documents}/pending-acknowledgements"));
        pendingAfter.EnumerateArray().Any(row => row.GetProperty("documentCode").GetString() == "DOC-SOP-1").ShouldBeFalse();
        var acknowledgements = await Ok(quality.GetAsync($"{Documents}/{documentId}/acknowledgements"));
        acknowledgements.GetArrayLength().ShouldBe(1);

        // revision 2 supersedes revision 1 once approved, and then must be acknowledged again
        await Ok(engineer.PostJsonAsync($"{Documents}/{documentId}/revisions", new { contentReference = "//docs/sop-1-v2.pdf", changeSummary = "Step 4 changed" }));
        await Ok(engineer.PostJsonAsync($"{Documents}/{documentId}/revisions/2/submit", new { }));
        // An electronic signature needs the approver's own password; a wrong one changes nothing.
        (await quality.PostJsonAsync($"{Documents}/{documentId}/revisions/2/approve", new { password = "wrong-password" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var second = await Ok(quality.PostJsonAsync($"{Documents}/{documentId}/revisions/2/approve", new { password = TestUsers.Password, comment = "Reviewed against the drawing" }));
        second.GetProperty("revisions").EnumerateArray().First().GetProperty("status").GetString().ShouldBe("Superseded");
        var pendingAgain = await Ok(operatorClient.GetAsync($"{Documents}/pending-acknowledgements"));
        pendingAgain.EnumerateArray().Any(row => row.GetProperty("documentCode").GetString() == "DOC-SOP-1" && row.GetProperty("revisionNumber").GetInt32() == 2).ShouldBeTrue();
    }
}
