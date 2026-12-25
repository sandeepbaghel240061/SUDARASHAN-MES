using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>
/// Role- and user-based visibility of the organization, and the Company, Plant, Factory pick of the header.
/// </summary>
[Collection(nameof(ApiCollection))]
public class OrganizationVisibilityApiTests(MesApiFactory factory)
{
    private const string Organization = "/api/v1/organization";
    private const string Access = "/api/v1/organization-access";
    private const string WorkingContext = "/api/v1/working-context";

    [Fact]
    public async Task A_user_sees_and_changes_only_the_units_given_to_them_and_the_header_pick_narrows_it_further()
    {
        var admin = await factory.LoginAsync();
        var company = await CreateUnitAsync(admin, "companies", new { level = "Company", code = "VIS-CO", name = "Visibility company", legalName = "Visibility company", countryCode = "IN", currencyCode = "INR", timeZoneId = "UTC" });
        var plantA = await CreateUnitAsync(admin, "plants", new { level = "Plant", parentId = company, code = "VIS-A", name = "Plant A", timeZoneId = "UTC", countryCode = "IN" });
        var plantB = await CreateUnitAsync(admin, "plants", new { level = "Plant", parentId = company, code = "VIS-B", name = "Plant B", timeZoneId = "UTC", countryCode = "IN" });
        var factoryA1 = await CreateUnitAsync(admin, "factories", new { level = "Factory", parentId = plantA, code = "VIS-A1", name = "Factory A1" });
        var factoryA2 = await CreateUnitAsync(admin, "factories", new { level = "Factory", parentId = plantA, code = "VIS-A2", name = "Factory A2" });
        var factoryB1 = await CreateUnitAsync(admin, "factories", new { level = "Factory", parentId = plantB, code = "VIS-B1", name = "Factory B1" });

        var userId = await TestUsers.CreateAsync(admin, "vis.manager", "PlantManager");
        var manager = await factory.LoginAsync("vis.manager", TestUsers.Password);

        // Without any grant nothing is hidden, so nobody is locked out.
        Codes(await Ok(manager.GetAsync($"{Organization}/tree"))).ShouldContain("VIS-B1");
        (await Ok(manager.GetAsync($"{Access}/mine"))).GetProperty("isRestricted").GetBoolean().ShouldBeFalse();

        // Only people who may manage access can give access.
        (await manager.PutJsonAsync($"{Access}/users/{userId}", new { units = new[] { new { level = "Plant", unitId = plantA } } }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var saved = await Ok(admin.PutJsonAsync($"{Access}/users/{userId}", new { units = new[] { new { level = "Plant", unitId = plantA } } }));
        saved.GetArrayLength().ShouldBe(1);

        // The manager now sees plant A with its factories and the path above it, but nothing of plant B.
        var tree = Codes(await Ok(manager.GetAsync($"{Organization}/tree")));
        tree.ShouldContain("VIS-CO");
        tree.ShouldContain("VIS-A");
        tree.ShouldContain("VIS-A1");
        tree.ShouldNotContain("VIS-B");
        tree.ShouldNotContain("VIS-B1");
        (await manager.GetAsync($"{Organization}/plants/{plantB}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var plantList = (await Ok(manager.GetAsync($"{Organization}/plants?pageSize=100"))).GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("code").GetString()).ToList();
        plantList.ShouldContain("VIS-A");
        plantList.ShouldNotContain("VIS-B");

        // Changes are limited the same way, and nothing can be added above the granted unit.
        (await manager.PostJsonAsync($"{Organization}/factories", new { level = "Factory", parentId = plantB, code = "VIS-B2", name = "Not allowed" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await manager.PostJsonAsync($"{Organization}/companies", new { level = "Company", code = "VIS-NEW", name = "New company" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await manager.PostJsonAsync($"{Organization}/factories", new { level = "Factory", parentId = plantA, code = "VIS-A3", name = "Allowed" }))
            .IsSuccessStatusCode.ShouldBeTrue();
        (await manager.DeleteAsync($"{Organization}/factories/{factoryB1}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // The picker offers only what the user may see.
        var mine = await Ok(manager.GetAsync(WorkingContext));
        mine.GetProperty("isRestrictedByRole").GetBoolean().ShouldBeTrue();
        mine.GetProperty("plants").EnumerateArray().Select(item => item.GetProperty("code").GetString()).ShouldBe(["VIS-A"]);
        var refused = await manager.PutJsonAsync(WorkingContext, new { plantId = plantB });
        (await refused.Content.ReadAsStringAsync()).ShouldContain("not available", Case.Insensitive);
        refused.IsSuccessStatusCode.ShouldBeFalse();

        // Picking a factory narrows the tree to it (plus the path above).
        await Ok(manager.PutJsonAsync(WorkingContext, new { factoryId = factoryA1 }));
        var narrowed = Codes(await Ok(manager.GetAsync($"{Organization}/tree")));
        narrowed.ShouldContain("VIS-A1");
        narrowed.ShouldNotContain("VIS-A2");
        await Ok(manager.PutJsonAsync(WorkingContext, new { }));
        Codes(await Ok(manager.GetAsync($"{Organization}/tree"))).ShouldContain("VIS-A2");

        // An administrator is never restricted by grants, but can narrow the view with the header pick.
        Codes(await Ok(admin.GetAsync($"{Organization}/tree"))).ShouldContain("VIS-B1");
        await Ok(admin.PutJsonAsync(WorkingContext, new { plantId = plantB }));
        var adminNarrowed = Codes(await Ok(admin.GetAsync($"{Organization}/tree")));
        adminNarrowed.ShouldContain("VIS-B1");
        adminNarrowed.ShouldNotContain("VIS-A1");
        await Ok(admin.PutJsonAsync(WorkingContext, new { }));
        Codes(await Ok(admin.GetAsync($"{Organization}/tree"))).ShouldContain("VIS-A1");

        // Removing the grants removes the restriction.
        await Ok(admin.PutJsonAsync($"{Access}/users/{userId}", new { units = Array.Empty<object>() }));
        Codes(await Ok(manager.GetAsync($"{Organization}/tree"))).ShouldContain("VIS-B1");
        _ = factoryA2;
    }

    private static async Task<Guid> CreateUnitAsync(HttpClient client, string route, object body)
    {
        var response = await client.PostJsonAsync($"{Organization}/{route}", body);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(await response.Content.ReadAsStringAsync());
        }
        return (await response.JsonAsync()).GetProperty("id").GetGuid();
    }

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        }
        return await response.JsonAsync();
    }

    private static List<string?> Codes(JsonElement tree)
    {
        var codes = new List<string?>();
        void Walk(JsonElement nodes)
        {
            foreach (var node in nodes.EnumerateArray())
            {
                codes.Add(node.GetProperty("code").GetString());
                Walk(node.GetProperty("children"));
            }
        }
        Walk(tree);
        return codes;
    }
}
