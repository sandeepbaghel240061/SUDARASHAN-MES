using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>Supplier corrective actions and scorecards through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class SupplierQualityApiTests(MesApiFactory factory)
{
    private const string Quality = "/api/v1/supplier-quality";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    [Fact]
    public async Task A_corrective_action_runs_from_request_to_closing_and_the_scorecard_is_available()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "sq.quality", "QualityManager");
        await TestUsers.CreateAsync(admin, "sq.operator", "Operator");
        var quality = await factory.LoginAsync("sq.quality", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("sq.operator", TestUsers.Password);
        await Ok(admin.PostJsonAsync("/api/v1/master-data/suppliers", new { code = "SQ-SUP-1", name = "Steel Works" }));

        var due = DateTimeOffset.UtcNow.AddDays(14);
        (await operatorClient.PostJsonAsync($"{Quality}/scars", new { supplierCode = "SQ-SUP-1", title = "Burrs", dueAtUtc = due }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await quality.PostJsonAsync($"{Quality}/scars", new { supplierCode = "NOPE", title = "Burrs", dueAtUtc = due }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var scar = await Ok(quality.PostJsonAsync($"{Quality}/scars", new { supplierCode = "sq-sup-1", title = "Burrs on housings", dueAtUtc = due }));
        var scarId = scar.GetProperty("id").GetGuid();
        scar.GetProperty("number").GetString()!.ShouldStartWith("SCAR-");

        (await quality.PostJsonAsync($"{Quality}/scars/{scarId}/close", new { wasEffective = true }))
            .StatusCode.ShouldBe((HttpStatusCode)422);
        await Ok(quality.PostJsonAsync($"{Quality}/scars/{scarId}/response", new { rootCause = "Worn tool", supplierAction = "Tool replaced" }));
        var closed = await Ok(quality.PostJsonAsync($"{Quality}/scars/{scarId}/close", new { wasEffective = true }));
        closed.GetProperty("status").GetString().ShouldBe("Closed");

        var card = await Ok(quality.GetAsync($"{Quality}/scorecards/SQ-SUP-1"));
        card.GetProperty("rating").GetString().ShouldBe("A");
        card.GetProperty("openCorrectiveActions").GetInt32().ShouldBe(0);
        var all = await Ok(quality.GetAsync($"{Quality}/scorecards"));
        all.EnumerateArray().Any(row => row.GetProperty("supplierCode").GetString() == "SQ-SUP-1").ShouldBeTrue();
    }
}
