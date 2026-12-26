using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>A protected process design can be changed only by the user who protected it.</summary>
[Collection(nameof(ApiCollection))]
public class ProcessProtectionApiTests(MesApiFactory factory)
{
    private const string Processes = "/api/v1/processes";

    private static string Graph(string? protectedBy)
    {
        return JsonSerializer.Serialize(new
        {
            protectedBy,
            designStatus = "Prototype",
            nodes = new object[]
            {
                new { id = "start", type = "start", name = "Start", x = 60, y = 60 },
                new { id = "end", type = "end", name = "End", x = 260, y = 60 },
            },
            edges = new object[] { new { id = "e1", from = "start", to = "end", order = 1 } },
            variables = Array.Empty<object>(),
        });
    }

    [Fact]
    public async Task Only_the_user_who_protected_a_design_can_change_it()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "prot.first", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "prot.second", "ProcessEngineer");
        var first = await factory.LoginAsync("prot.first", TestUsers.Password);
        var second = await factory.LoginAsync("prot.second", TestUsers.Password);

        var created = await first.PostJsonAsync($"{Processes}/definitions", new { code = "IT-PROTECT", name = "Protect" });
        created.EnsureSuccessStatusCode();
        var version = (await created.JsonAsync()).GetProperty("version").GetGuid();

        var protectedSave = await first.PutJsonAsync($"{Processes}/definitions/IT-PROTECT/graph",
            new { graphJson = Graph("prot.first"), definitionVersion = version });
        protectedSave.EnsureSuccessStatusCode();
        var newVersion = (await protectedSave.JsonAsync()).GetProperty("definitionVersion").GetGuid();

        var blocked = await second.PutJsonAsync($"{Processes}/definitions/IT-PROTECT/graph",
            new { graphJson = Graph(null), definitionVersion = newVersion });
        blocked.StatusCode.ShouldNotBe(HttpStatusCode.OK);
        (await blocked.Content.ReadAsStringAsync()).ShouldContain("protected by prot.first");

        // The owner can remove the protection again.
        var unprotected = await first.PutJsonAsync($"{Processes}/definitions/IT-PROTECT/graph",
            new { graphJson = Graph(null), definitionVersion = newVersion });
        unprotected.EnsureSuccessStatusCode();
    }
}
