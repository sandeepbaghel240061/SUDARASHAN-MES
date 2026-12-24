using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>Process Builder library features through the REST API: saved tests, search, where-used, packages, documentation.</summary>
[Collection(nameof(ApiCollection))]
public class ProcessLibraryApiTests(MesApiFactory factory)
{
    private const string Processes = "/api/v1/processes";

    /// <summary>start → total = a + b → end, with the given test cases stored in the design.</summary>
    private static string SumGraph(object[] testCases)
    {
        return JsonSerializer.Serialize(new
        {
            nodes = new object[]
            {
                new { id = "start", type = "start", name = "Start", x = 60, y = 60 },
                new { id = "sum", type = "set-variables", name = "Add the numbers", x = 260, y = 60, settings = new { assignments = "total = a + b" } },
                new { id = "end", type = "end", name = "End", x = 460, y = 60 },
            },
            edges = new object[]
            {
                new { id = "e1", from = "start", to = "sum", order = 1 },
                new { id = "e2", from = "sum", to = "end", order = 1 },
            },
            variables = new object[]
            {
                new { name = "a", type = "Number", direction = "Input", isRequired = true },
                new { name = "b", type = "Number", direction = "Input", isRequired = true },
                new { name = "total", type = "Number", direction = "Output" },
            },
            testCases,
        });
    }

    /// <summary>start → subprocess call of another process → end.</summary>
    private static string CallerGraph(string calledProcessCode)
    {
        return JsonSerializer.Serialize(new
        {
            nodes = new object[]
            {
                new { id = "start", type = "start", name = "Start", x = 60, y = 60 },
                new { id = "call", type = "subprocess", name = "Call the sum process", x = 260, y = 60, settings = new { processCode = calledProcessCode } },
                new { id = "end", type = "end", name = "End", x = 460, y = 60 },
            },
            edges = new object[]
            {
                new { id = "e1", from = "start", to = "call", order = 1 },
                new { id = "e2", from = "call", to = "end", order = 1 },
            },
            variables = Array.Empty<object>(),
        });
    }

    private static object TestCase(string id, string name, string expectedTotal)
    {
        return new
        {
            id,
            name,
            inputs = new Dictionary<string, string> { ["a"] = "2", ["b"] = "3" },
            expectedStatus = "Completed",
            expectedVariables = new Dictionary<string, string> { ["total"] = expectedTotal },
            expectedStepsVisited = new[] { "sum" },
        };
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

    private async Task<(HttpClient Designer, HttpClient Releaser)> SignInEngineersAsync(string prefix)
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, $"{prefix}.designer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, $"{prefix}.releaser", "ProcessEngineer");
        return (
            await factory.LoginAsync($"{prefix}.designer", TestUsers.Password),
            await factory.LoginAsync($"{prefix}.releaser", TestUsers.Password));
    }

    private static async Task SaveDraftAsync(HttpClient designer, string code, string graphJson)
    {
        var definition = await Ok(designer.GetAsync($"{Processes}/definitions/{code}"));
        await Ok(designer.PutJsonAsync(
            $"{Processes}/definitions/{code}/graph",
            new { graphJson, definitionVersion = definition.GetProperty("version").GetGuid() }));
    }

    [Fact]
    public async Task A_release_is_refused_while_a_saved_test_case_fails()
    {
        var (designer, releaser) = await SignInEngineersAsync("libtest");
        await Ok(designer.PostJsonAsync($"{Processes}/definitions", new { code = "LIB-TEST", name = "Library test" }));
        await SaveDraftAsync(
            designer,
            "LIB-TEST",
            SumGraph([TestCase("t1", "Adds two and three", "5"), TestCase("t2", "Wrong expectation", "99")]));

        var testRun = await Ok(designer.PostAsync($"{Processes}/definitions/LIB-TEST/tests/run", null));
        testRun.GetProperty("total").GetInt32().ShouldBe(2);
        testRun.GetProperty("passed").GetInt32().ShouldBe(1);
        testRun.GetProperty("failed").GetInt32().ShouldBe(1);

        var refused = await releaser.PostJsonAsync($"{Processes}/definitions/LIB-TEST/versions/1/release", new { releaseNote = "try" });
        refused.IsSuccessStatusCode.ShouldBeFalse();
        (await refused.Content.ReadAsStringAsync()).ShouldContain("test case");

        // Correct the expectation: the same release now works.
        await SaveDraftAsync(designer, "LIB-TEST", SumGraph([TestCase("t1", "Adds two and three", "5")]));
        await Ok(releaser.PostJsonAsync($"{Processes}/definitions/LIB-TEST/versions/1/release", new { releaseNote = "tests pass" }));
    }

    [Fact]
    public async Task Search_where_used_documentation_and_packages_work_across_processes()
    {
        var (designer, releaser) = await SignInEngineersAsync("liblib");
        await Ok(designer.PostJsonAsync($"{Processes}/definitions", new { code = "LIB-SUM", name = "Sum numbers" }));
        await SaveDraftAsync(designer, "LIB-SUM", SumGraph([TestCase("t1", "Adds two and three", "5")]));
        await Ok(releaser.PostJsonAsync($"{Processes}/definitions/LIB-SUM/versions/1/release", new { releaseNote = "first" }));
        await Ok(designer.PostJsonAsync($"{Processes}/definitions", new { code = "LIB-CALLER", name = "Caller" }));
        await SaveDraftAsync(designer, "LIB-CALLER", CallerGraph("LIB-SUM"));

        // Search finds the step by its name and by a setting value.
        var byName = await Ok(designer.GetAsync($"{Processes}/search?text=Add%20the%20numbers"));
        byName.EnumerateArray().Any(hit => hit.GetProperty("processCode").GetString() == "LIB-SUM").ShouldBeTrue();
        var bySetting = await Ok(designer.GetAsync($"{Processes}/search?text=total%20%3D%20a"));
        bySetting.EnumerateArray().Any(hit => hit.GetProperty("matchedIn").GetString()!.StartsWith("Setting")).ShouldBeTrue();

        // Where used: the caller calls the sum process.
        var whereUsed = await Ok(designer.GetAsync($"{Processes}/definitions/LIB-SUM/where-used"));
        whereUsed.GetProperty("calledByProcesses").EnumerateArray()
            .Any(caller => caller.GetProperty("processCode").GetString() == "LIB-CALLER").ShouldBeTrue();
        var callerUsage = await Ok(designer.GetAsync($"{Processes}/definitions/LIB-CALLER/where-used"));
        callerUsage.GetProperty("callsProcesses").EnumerateArray().Select(code => code.GetString()).ShouldContain("LIB-SUM");

        // Documentation lists the steps.
        var documentationResponse = await designer.GetAsync($"{Processes}/definitions/LIB-SUM/documentation");
        documentationResponse.EnsureSuccessStatusCode();
        var documentation = await documentationResponse.Content.ReadAsStringAsync();
        documentation.ShouldContain("Add the numbers");
        documentation.ShouldContain("Test cases");

        // Export, import under a new code, and refuse a package that was changed by hand.
        var package = await Ok(designer.GetAsync($"{Processes}/definitions/LIB-SUM/package?version=1"));
        package.GetProperty("checksum").GetString().ShouldNotBeNullOrEmpty();
        var imported = await Ok(designer.PostJsonAsync(
            $"{Processes}/packages/import",
            new { package = JsonSerializer.Deserialize<object>(package.GetRawText()), newCode = "LIB-SUM-COPY" }));
        imported.GetProperty("createdProcess").GetBoolean().ShouldBeTrue();
        imported.GetProperty("processCode").GetString().ShouldBe("LIB-SUM-COPY");

        var tampered = package.GetRawText().Replace("Add the numbers", "Subtract the numbers");
        var tamperedResponse = await designer.PostJsonAsync(
            $"{Processes}/packages/import",
            new { package = JsonSerializer.Deserialize<object>(tampered), newCode = "LIB-SUM-BAD" });
        tamperedResponse.IsSuccessStatusCode.ShouldBeFalse();

        // A package of an existing process becomes a new draft version.
        var asNewVersion = await Ok(designer.PostJsonAsync(
            $"{Processes}/packages/import",
            new { package = JsonSerializer.Deserialize<object>(package.GetRawText()) }));
        asNewVersion.GetProperty("createdProcess").GetBoolean().ShouldBeFalse();
        asNewVersion.GetProperty("versionNumber").GetInt32().ShouldBe(2);
    }
}
