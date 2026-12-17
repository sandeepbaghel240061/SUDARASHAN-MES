using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

[Collection(nameof(ApiCollection))]
public class AuthenticationTests(MesApiFactory factory)
{
    [Fact]
    public async Task Health_is_public_but_api_requires_a_token()
    {
        var anonymous = factory.CreateClient();
        (await anonymous.GetAsync("/health")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await anonymous.GetAsync("/api/v1/organization/tree")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Wrong_password_is_rejected_and_recorded()
    {
        var response = await factory
            .CreateClient()
            .PostJsonAsync("/api/v1/auth/login", new { userName = "admin", password = "wrong-password" });
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        var admin = await factory.LoginAsync();
        var history = await (await admin.GetAsync("/api/v1/users/login-history?pageSize=50")).JsonAsync();
        history
            .GetProperty("items")
            .EnumerateArray()
            .Any(jsonElement => jsonElement.GetProperty("result").GetString() == "InvalidCredentials")
            .ShouldBeTrue();
    }

    [Fact]
    public async Task Account_locks_after_repeated_failures()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "lock.me", "Operator");
        var anonymousUser = factory.CreateClient();
        for (var index = 0; index < 3; index++)
        {
            await anonymousUser.PostJsonAsync("/api/v1/auth/login", new { userName = "lock.me", password = "nope" });
        }

        var correct = await anonymousUser.PostJsonAsync(
            "/api/v1/auth/login",
            new { userName = "lock.me", password = TestUsers.Password });
        correct.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await correct.Content.ReadAsStringAsync()).ShouldContain("locked", Case.Insensitive);
    }

    [Fact]
    public async Task Logout_revokes_the_session_immediately()
    {
        var client = await factory.LoginAsync();
        (await client.GetAsync("/api/v1/auth/me")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.PostAsync("/api/v1/auth/logout", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.GetAsync("/api/v1/auth/me")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Deactivating_a_user_ends_their_sessions()
    {
        var admin = await factory.LoginAsync();
        var userId = await TestUsers.CreateAsync(admin, "leaver", "Operator");
        var leaver = await factory.LoginAsync("leaver", TestUsers.Password);
        (await leaver.GetAsync("/api/v1/organization/tree")).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await admin.PostAsync($"/api/v1/users/{userId}/deactivate", null)).EnsureSuccessStatusCode();
        (await leaver.GetAsync("/api/v1/organization/tree")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}

[Collection(nameof(ApiCollection))]
public class AuthorizationTests(MesApiFactory factory)
{
    [Fact]
    public async Task Auditor_can_read_but_not_change()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "auditor.one", "Auditor");
        var auditor = await factory.LoginAsync("auditor.one", TestUsers.Password);

        (await auditor.GetAsync("/api/v1/audit?pageSize=5")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await auditor.GetAsync("/api/v1/organization/tree")).StatusCode.ShouldBe(HttpStatusCode.OK);
        var create = await auditor.PostJsonAsync(
            "/api/v1/organization/companies",
            new { level = "Company", code = "NOPE", name = "Nope" });
        create.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Operator_cannot_read_the_audit_trail_or_users()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "operator.one", "Operator");
        var operatorClient = await factory.LoginAsync("operator.one", TestUsers.Password);
        (await operatorClient.GetAsync("/api/v1/audit")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await operatorClient.GetAsync("/api/v1/users")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await operatorClient.GetAsync("/api/v1/master-data/units")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}

[Collection(nameof(ApiCollection))]
public class OrganizationTests(MesApiFactory factory)
{
    [Fact]
    public async Task Hierarchy_rules_are_enforced()
    {
        var admin = await factory.LoginAsync();
        var plant = await Org.FindAsync(admin, "PUN1");

        // Duplicate code under the same parent.
        var duplicate = await admin.PostJsonAsync(
            "/api/v1/organization/factories",
            new { level = "Factory", parentId = plant, code = "F1", name = "Again" });
        duplicate.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // Invalid code format.
        var bad = await admin.PostJsonAsync(
            "/api/v1/organization/factories",
            new { level = "Factory", parentId = plant, code = "bad code!", name = "Bad" });
        bad.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // A unit with children cannot be deleted or deactivated.
        (await admin.DeleteAsync($"/api/v1/organization/plants/{plant}")).IsSuccessStatusCode.ShouldBeFalse();
        (await admin.PostAsync(
            $"/api/v1/organization/plants/{plant}/deactivate",
            null)).IsSuccessStatusCode.ShouldBeFalse();

        // A new factory can be created, then deleted while empty.
        var created = await admin.PostJsonAsync(
            "/api/v1/organization/factories",
            new { level = "Factory", parentId = plant, code = "F9", name = "Temporary" });
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var id = (await created.JsonAsync()).GetProperty("id").GetGuid();
        (await admin.DeleteAsync($"/api/v1/organization/factories/{id}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Changes_are_written_to_the_audit_trail()
    {
        var admin = await factory.LoginAsync();
        var plant = await Org.FindAsync(admin, "PUN1");
        var created = await admin.PostJsonAsync(
            "/api/v1/organization/departments",
            new { level = "Department", parentId = plant, code = "QA", name = "Quality" });
        created.EnsureSuccessStatusCode();
        var id = (await created.JsonAsync()).GetProperty("id").GetString();

        var audit = await (await admin.GetAsync($"/api/v1/audit?entityId={id}")).JsonAsync();
        var entries = audit.GetProperty("items").EnumerateArray().ToList();
        entries.ShouldNotBeEmpty();
        entries[0].GetProperty("action").GetString().ShouldBe("Created");
        entries[0].GetProperty("userName").GetString().ShouldBe("admin");
    }
}

[Collection(nameof(ApiCollection))]
public class MasterDataAndConfigurationTests(MesApiFactory factory)
{
    [Fact]
    public async Task Units_convert_through_chained_conversions()
    {
        var admin = await factory.LoginAsync();
        var result = await (await admin.GetAsync(
            "/api/v1/master-data/units/convert?quantity=2500&from=MG&to=KG")).JsonAsync();
        result.GetRawText().ShouldContain("0.0025");
    }

    [Fact]
    public async Task Product_revision_needs_a_second_person_to_approve()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "quality.one", "QualityManager");
        var quality = await factory.LoginAsync("quality.one", TestUsers.Password);

        var units = await (await admin.GetAsync("/api/v1/master-data/units?search=EA")).JsonAsync();
        var eachUnitId = units
            .GetProperty("items")
            .EnumerateArray()
            .First(jsonElement => jsonElement.GetProperty("code").GetString() == "EA")
            .GetProperty("id")
            .GetGuid();

        var product = await (await admin.PostJsonAsync("/api/v1/master-data/products",
            new { code = "PUMP-01", name = "Pump", baseUomId = eachUnitId, industry = "General" })).JsonAsync();
        var productId = product.GetProperty("id").GetGuid();
        var withRev = await (await admin.PostJsonAsync($"/api/v1/master-data/products/{productId}/revisions",
            new { revisionCode = "A", changeDescription = "Initial design" })).JsonAsync();
        var revisionId = withRev.GetProperty("revisions")[0].GetProperty("id").GetGuid();

        (await admin.PostAsync(
            $"/api/v1/master-data/products/{productId}/revisions/{revisionId}/submit",
            null)).EnsureSuccessStatusCode();

        var self = await admin.PostJsonAsync(
            $"/api/v1/master-data/products/{productId}/revisions/{revisionId}/approve",
            new { comment = "self" });
        self.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        var approved = await quality.PostJsonAsync(
            $"/api/v1/master-data/products/{productId}/revisions/{revisionId}/approve",
            new { comment = "ok" });
        approved.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await approved.JsonAsync()).GetProperty("revisions")[0].GetProperty("status").GetString().ShouldBe("Released");
    }

    [Fact]
    public async Task Current_shift_uses_plant_time_zone_across_midnight()
    {
        var admin = await factory.LoginAsync();
        var plant = await Org.FindAsync(admin, "PUN1");
        // 20:00 UTC = 01:30 next day in Asia/Kolkata -> night shift that started the previous day.
        var current = await (await admin.GetAsync(
            $"/api/v1/configuration/shifts/current?plantId={plant}&at=2026-12-16T20:00:00Z")).JsonAsync();
        current
            .GetProperty("shift")
            .GetProperty("code")
            .GetString()
            .ShouldBe("C");
        current.GetProperty("productionDate").GetString().ShouldBe("2026-12-16");
    }

    [Fact]
    public async Task Invalid_parameter_value_is_rejected()
    {
        var admin = await factory.LoginAsync();
        var httpResponseMessage = await admin.PostJsonAsync("/api/v1/configuration/parameters",
            new { key = "test.integer", scope = "Global", dataType = "Integer", value = "twelve" });
        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }
}

internal static class TestUsers
{
    public const string Password = "Test#User-12345";

    public static async Task<Guid> CreateAsync(HttpClient admin, string userName, string role)
    {
        var response = await admin.PostJsonAsync("/api/v1/users", new
        {
            userName, email = $"{userName}@example.test", displayName = userName, password = Password,
            roles = new[] { role }, mustChangePassword = false,
        });
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(await response.Content.ReadAsStringAsync());
        }
        return (await response.JsonAsync()).GetProperty("id").GetGuid();
    }
}

internal static class Org
{
    public static async Task<Guid> FindAsync(HttpClient client, string code)
    {
        var tree = await (await client.GetAsync("/api/v1/organization/tree")).JsonAsync();
        return Find(tree.EnumerateArray(), code) ?? throw new InvalidOperationException($"{code} not found");
    }

    private static Guid? Find(IEnumerable<JsonElement> nodes, string code)
    {
        foreach (var jsonElement in nodes)
        {
            if (jsonElement.GetProperty("code").GetString() == code)
            {
                return jsonElement.GetProperty("id").GetGuid();
            }
            if (Find(jsonElement.GetProperty("children").EnumerateArray(), code) is { } id)
            {
                return id;
            }
        }
        return null;
    }
}
