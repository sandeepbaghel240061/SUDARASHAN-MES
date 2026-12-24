using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>Developer-made tables, functions, operations and forms through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class CustomItemApiTests(MesApiFactory factory)
{
    private const string Custom = "/api/v1/custom";
    private const string Processes = "/api/v1/processes";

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

    private static async Task SaveAndPublishAsync(HttpClient designer, HttpClient publisher, string kind, string code, string name, object body)
    {
        await Ok(designer.PutJsonAsync($"{Custom}/items/{kind}/{code}", new { name, bodyJson = JsonSerializer.Serialize(body) }));
        // Four eyes: the last editor cannot publish.
        (await designer.PostAsync($"{Custom}/items/{kind}/{code}/publish", null)).StatusCode.ShouldBeOneOf(HttpStatusCode.UnprocessableEntity, HttpStatusCode.Forbidden);
        await Ok(publisher.PostAsync($"{Custom}/items/{kind}/{code}/publish", null));
    }

    [Fact]
    public async Task A_developer_builds_a_table_function_operation_and_form_and_a_process_uses_them()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "cust.designer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "cust.publisher", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "cust.viewer", "Auditor");
        var designer = await factory.LoginAsync("cust.designer", TestUsers.Password);
        var publisher = await factory.LoginAsync("cust.publisher", TestUsers.Password);

        // A table: columns with types, required and unique.
        await SaveAndPublishAsync(designer, publisher, "Table", "CT-LOG", "Order log", new
        {
            columns = new object[]
            {
                new { name = "orderNo", type = "Text", isRequired = true, isUnique = true },
                new { name = "quantity", type = "Number" },
                new { name = "note", type = "Text", maximumLength = 20 },
            },
        });

        // A bad definition is refused when it is saved.
        (await designer.PutJsonAsync($"{Custom}/items/Table/CT-BAD", new { name = "Bad", bodyJson = "{\"columns\":[{\"name\":\"1bad\"}]}" }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // A function with an example that is checked on publish.
        await SaveAndPublishAsync(designer, publisher, "Function", "CF-DOUBLE", "Double", new
        {
            parameters = new object[] { new { name = "x", type = "Number" } },
            expression = "x * 2",
            examples = new object[] { new { name = "four", arguments = new { x = "4" }, expected = "8" } },
        });
        var failingFunction = await designer.PutJsonAsync($"{Custom}/items/Function/CF-WRONG", new
        {
            name = "Wrong example",
            bodyJson = JsonSerializer.Serialize(new
            {
                parameters = new object[] { new { name = "x", type = "Number" } },
                expression = "x + 1",
                examples = new object[] { new { name = "bad", arguments = new { x = "1" }, expected = "5" } },
            }),
        });
        failingFunction.EnsureSuccessStatusCode();
        (await publisher.PostAsync($"{Custom}/items/Function/CF-WRONG/publish", null)).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // An operation: a setting, a function call, a table insert and two outcomes.
        await SaveAndPublishAsync(designer, publisher, "Operation", "CO-LOG-ORDER", "Log an order", new
        {
            settings = new object[] { new { name = "orderNo", label = "Order number", kind = "Text", isRequired = true } },
            outcomes = new[] { "done" },
            actions = new object[]
            {
                new { type = "CallFunction", target = "CF-DOUBLE", assignments = "x = quantity", resultVariable = "doubled" },
                new { type = "TableInsert", target = "CT-LOG", assignments = "orderNo = setting.orderNo\nquantity = doubled" },
            },
        });

        // A process with a custom operation step; the design check knows the operation's settings.
        var graph = JsonSerializer.Serialize(new
        {
            nodes = new object[]
            {
                new { id = "start", type = "start", name = "Start", x = 60, y = 60 },
                new { id = "log", type = "custom-operation", name = "Log it", x = 260, y = 60, settings = new Dictionary<string, string> { ["operationCode"] = "CO-LOG-ORDER", ["arg.orderNo"] = "SO-1" } },
                new { id = "end", type = "end", name = "End", x = 460, y = 60 },
            },
            edges = new object[]
            {
                new { id = "e1", from = "start", to = "log", order = 1 },
                new { id = "e2", from = "log", to = "end", order = 1 },
            },
            variables = new object[]
            {
                new { name = "quantity", type = "Number", direction = "Input", isRequired = true },
                new { name = "doubled", type = "Number", direction = "Output" },
            },
        });
        var created = await Ok(designer.PostJsonAsync($"{Processes}/definitions", new { code = "CUST-PROC", name = "Custom process" }));
        await Ok(designer.PutJsonAsync($"{Processes}/definitions/CUST-PROC/graph", new { graphJson = graph, definitionVersion = created.GetProperty("version").GetGuid() }));
        (await Ok(designer.GetAsync($"{Processes}/definitions/CUST-PROC/validation"))).GetProperty("isValid").GetBoolean().ShouldBeTrue();

        // A simulation does not write the row; a real run does.
        var simulation = await Ok(designer.PostJsonAsync($"{Processes}/simulate", new { graphJson = graph, inputs = new { quantity = "5" } }));
        simulation.GetProperty("status").GetString().ShouldBe("Completed");
        (await Ok(designer.GetAsync($"{Custom}/tables/CT-LOG/rows"))).GetProperty("total").GetInt32().ShouldBe(0);

        await Ok(publisher.PostJsonAsync($"{Processes}/definitions/CUST-PROC/versions/1/release", new { releaseNote = "go" }));
        var instance = await Ok(publisher.PostJsonAsync($"{Processes}/instances", new { processCode = "CUST-PROC", inputs = new { quantity = "5" } }));
        instance.GetProperty("status").GetString().ShouldBe("Completed");
        var rows = await Ok(designer.GetAsync($"{Custom}/tables/CT-LOG/rows"));
        rows.GetProperty("total").GetInt32().ShouldBe(1);
        rows.GetProperty("rows")[0].GetProperty("values").GetProperty("quantity").GetDecimal().ShouldBe(10m);

        // The unique column stops a second run with the same order number.
        var second = await publisher.PostJsonAsync($"{Processes}/instances", new { processCode = "CUST-PROC", inputs = new { quantity = "1" } });
        second.IsSuccessStatusCode.ShouldBeTrue();
        (await Ok(designer.GetAsync($"{Custom}/tables/CT-LOG/rows"))).GetProperty("total").GetInt32().ShouldBe(1);

        // The package of the process carries the operation with the table and function it uses.
        var package = await Ok(designer.GetAsync($"{Processes}/definitions/CUST-PROC/package"));
        var packagedItems = package.GetProperty("customItems").EnumerateArray()
            .Select(item => $"{item.GetProperty("kind").GetString()} {item.GetProperty("code").GetString()}")
            .ToList();
        packagedItems.ShouldBe(["Table CT-LOG", "Function CF-DOUBLE", "Operation CO-LOG-ORDER"], ignoreOrder: true);
        var imported = await Ok(designer.PostJsonAsync(
            $"{Processes}/packages/import",
            new { package = JsonSerializer.Deserialize<object>(package.GetRawText()), newCode = "CUST-PROC-COPY" }));
        imported.GetProperty("createdProcess").GetBoolean().ShouldBeTrue();
        // A changed custom item in the package is refused.
        var tampered = package.GetRawText().Replace("x * 2", "x * 3");
        (await designer.PostJsonAsync($"{Processes}/packages/import", new { package = JsonSerializer.Deserialize<object>(tampered), newCode = "CUST-PROC-BAD" }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // A process whose operation is missing is not valid.
        var missingGraph = graph.Replace("CO-LOG-ORDER", "CO-NOPE");
        var missing = await Ok(designer.PostJsonAsync($"{Processes}/validate", new { graphJson = missingGraph }));
        missing.GetProperty("isValid").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task Rows_forms_filters_and_table_changes_are_checked()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "cust2.designer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "cust2.publisher", "ProcessEngineer");
        var designer = await factory.LoginAsync("cust2.designer", TestUsers.Password);
        var publisher = await factory.LoginAsync("cust2.publisher", TestUsers.Password);

        await SaveAndPublishAsync(designer, publisher, "Table", "CT-VISITS", "Visits", new
        {
            columns = new object[]
            {
                new { name = "visitor", type = "Text", isRequired = true },
                new { name = "people", type = "Number", defaultValue = "1" },
                new { name = "badge", type = "Boolean" },
            },
        });
        await SaveAndPublishAsync(designer, publisher, "Form", "CFM-VISIT", "Register a visit", new
        {
            fields = new object[]
            {
                new { name = "visitor", label = "Visitor", kind = "Text", isRequired = true },
                new { name = "people", label = "People", kind = "Number" },
                new { name = "badge", label = "Badge issued", kind = "Boolean" },
            },
            submitKind = "Table",
            submitTarget = "CT-VISITS",
            successMessage = "Visit registered.",
        });

        // Submit the form: the row arrives with the default for the missing value.
        var submitted = await Ok(publisher.PostJsonAsync($"{Custom}/forms/CFM-VISIT/submit", new { values = new Dictionary<string, string?> { ["visitor"] = "Dana", ["badge"] = "true" } }));
        submitted.GetProperty("message").GetString().ShouldBe("Visit registered.");
        (await publisher.PostJsonAsync($"{Custom}/forms/CFM-VISIT/submit", new { values = new Dictionary<string, string?> { ["people"] = "3" } }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(publisher.PostJsonAsync($"{Custom}/forms/CFM-VISIT/submit", new { values = new Dictionary<string, string?> { ["visitor"] = "Eli", ["people"] = "4" } }));

        // Filter by column; change and delete a row.
        var danaRows = await Ok(publisher.GetAsync($"{Custom}/tables/CT-VISITS/rows?visitor=Dana"));
        danaRows.GetProperty("total").GetInt32().ShouldBe(1);
        var danaRow = danaRows.GetProperty("rows")[0];
        danaRow.GetProperty("values").GetProperty("people").GetDecimal().ShouldBe(1m);
        var rowId = danaRow.GetProperty("id").GetGuid();
        await Ok(publisher.PutJsonAsync($"{Custom}/tables/CT-VISITS/rows/{rowId}", new { values = new Dictionary<string, string?> { ["people"] = "2" } }));
        (await publisher.PutJsonAsync($"{Custom}/tables/CT-VISITS/rows/{rowId}", new { values = new Dictionary<string, string?> { ["nope"] = "x" } }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // With rows in the table, a published column cannot be removed.
        await Ok(designer.PutJsonAsync($"{Custom}/items/Table/CT-VISITS", new
        {
            name = "Visits",
            bodyJson = JsonSerializer.Serialize(new { columns = new object[] { new { name = "visitor", type = "Text", isRequired = true } } }),
        }));
        (await publisher.PostAsync($"{Custom}/items/Table/CT-VISITS/publish", null)).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(designer.PostAsync($"{Custom}/items/Table/CT-VISITS/discard-draft", null));

        // Archiving rows younger than a day moves nothing; deleting works.
        (await Ok(publisher.PostJsonAsync($"{Custom}/tables/CT-VISITS/archive", new { olderThanDays = 1 }))).GetProperty("archivedRows").GetInt32().ShouldBe(0);
        await Ok(publisher.DeleteAsync($"{Custom}/tables/CT-VISITS/rows/{rowId}"));
        (await Ok(publisher.GetAsync($"{Custom}/tables/CT-VISITS/rows"))).GetProperty("total").GetInt32().ShouldBe(1);

        // An unpublished item can be deleted, a published one only switched off.
        await Ok(designer.PutJsonAsync($"{Custom}/items/Function/CF-TEMP", new
        {
            name = "Temp",
            bodyJson = JsonSerializer.Serialize(new { parameters = new object[] { new { name = "x", type = "Number" } }, expression = "x" }),
        }));
        await Ok(designer.DeleteAsync($"{Custom}/items/Function/CF-TEMP"));
        (await designer.DeleteAsync($"{Custom}/items/Table/CT-VISITS")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }
}
