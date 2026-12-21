using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>End-to-end checks of Phase 3 (process designer, workflow engine and business rules) through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class ProcessApiTests(MesApiFactory factory)
{
    private const string Processes = "/api/v1/processes";
    private const string Rules = "/api/v1/rules";
    private const string Production = "/api/v1/production";

    /// <summary>start → total = a + b → end, with two number inputs and one output.</summary>
    private static string SumGraph()
    {
        return JsonSerializer.Serialize(new
        {
            nodes = new object[]
            {
                new { id = "start", type = "start", name = "Start", x = 60, y = 60 },
                new { id = "sum", type = "set-variables", name = "Add", x = 260, y = 60, settings = new { assignments = "total = a + b" } },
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
        });
    }

    /// <summary>start → approval by a role → end.</summary>
    private static string ApprovalGraph(string role)
    {
        return JsonSerializer.Serialize(new
        {
            nodes = new object[]
            {
                new { id = "start", type = "start", name = "Start", x = 60, y = 60 },
                new { id = "approve", type = "approval", name = "Quality approves", x = 260, y = 60, settings = new { title = "Approve the deviation", role } },
                new { id = "end", type = "end", name = "End", x = 460, y = 60 },
            },
            edges = new object[]
            {
                new { id = "e1", from = "start", to = "approve", order = 1 },
                new { id = "e2", from = "approve", to = "end", order = 1 },
            },
            variables = Array.Empty<object>(),
        });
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

    /// <summary>Creates a process, saves the design as the designer and releases it as the second person.</summary>
    private static async Task ReleaseProcessAsync(HttpClient designer, HttpClient releaser, string code, string graphJson)
    {
        var created = await Ok(designer.PostJsonAsync($"{Processes}/definitions", new { code, name = code }));
        await Ok(designer.PutJsonAsync(
            $"{Processes}/definitions/{code}/graph",
            new { graphJson, definitionVersion = created.GetProperty("version").GetGuid() }));
        (await Ok(designer.GetAsync($"{Processes}/definitions/{code}/validation"))).GetProperty("isValid").GetBoolean().ShouldBeTrue();
        await Ok(releaser.PostJsonAsync($"{Processes}/definitions/{code}/versions/1/release", new { releaseNote = "first" }));
    }

    [Fact]
    public async Task A_process_is_designed_released_by_a_second_person_and_runs_to_completion()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "proc.designer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "proc.releaser", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "proc.operator", "Operator");
        var designer = await factory.LoginAsync("proc.designer", TestUsers.Password);
        var releaser = await factory.LoginAsync("proc.releaser", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("proc.operator", TestUsers.Password);

        // Operators can run processes but not design them.
        (await operatorClient.PostJsonAsync($"{Processes}/definitions", new { code = "IT-NOPE", name = "No" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // The palette lists the activities, including the ones that cannot run yet.
        var activities = (await Ok(designer.GetAsync($"{Processes}/activities"))).EnumerateArray().ToList();
        activities.ShouldContain(activity => activity.GetProperty("type").GetString() == "approval");
        activities.Single(activity => activity.GetProperty("type").GetString() == "csharp-script")
            .GetProperty("isExecutable").GetBoolean().ShouldBeFalse();

        var created = await Ok(designer.PostJsonAsync($"{Processes}/definitions", new { code = "IT-SUM", name = "Sum two numbers" }));
        await Ok(designer.PutJsonAsync(
            $"{Processes}/definitions/IT-SUM/graph",
            new { graphJson = SumGraph(), definitionVersion = created.GetProperty("version").GetGuid() }));
        (await Ok(designer.GetAsync($"{Processes}/definitions/IT-SUM/validation"))).GetProperty("isValid").GetBoolean().ShouldBeTrue();

        // Four eyes: the person who edited the design cannot release it, a second person can.
        (await designer.PostJsonAsync($"{Processes}/definitions/IT-SUM/versions/1/release", new { }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var released = await Ok(releaser.PostJsonAsync($"{Processes}/definitions/IT-SUM/versions/1/release", new { releaseNote = "ok" }));
        released.GetProperty("activeVersionNumber").GetInt32().ShouldBe(1);

        // A released version is frozen.
        var frozen = await designer.PutJsonAsync(
            $"{Processes}/definitions/IT-SUM/graph",
            new { graphJson = SumGraph(), definitionVersion = released.GetProperty("version").GetGuid() });
        frozen.IsSuccessStatusCode.ShouldBeFalse();

        // An operator starts it: required inputs are checked, the run completes with the output.
        (await operatorClient.PostJsonAsync($"{Processes}/instances", new { processCode = "IT-SUM", inputs = new { a = "4" } }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var instance = await Ok(operatorClient.PostJsonAsync(
            $"{Processes}/instances",
            new { processCode = "IT-SUM", businessKey = "ORDER-1", inputs = new { a = "4", b = "6" } }));
        instance.GetProperty("status").GetString().ShouldBe("Completed");
        instance.GetProperty("number").GetString()!.ShouldStartWith("PI-");

        var detail = await Ok(operatorClient.GetAsync($"{Processes}/instances/{instance.GetProperty("id").GetGuid()}"));
        detail.GetProperty("variablesJson").GetString()!.ShouldContain("\"total\":10");
        detail.GetProperty("steps").GetArrayLength().ShouldBeGreaterThanOrEqualTo(3);

        // The design can be simulated and debugged without saving anything.
        var simulation = await Ok(designer.PostJsonAsync(
            $"{Processes}/simulate",
            new { graphJson = SumGraph(), inputs = new { a = "1", b = "2" }, breakpoints = new[] { "sum" } }));
        simulation.GetProperty("pausedAtNodeId").GetString().ShouldBe("sum");
        simulation.GetProperty("session").ValueKind.ShouldBe(JsonValueKind.Object);
        var finished = await Ok(designer.PostJsonAsync(
            $"{Processes}/simulate",
            new { graphJson = SumGraph(), inputs = new { a = "1", b = "2" }, session = simulation.GetProperty("session") }));
        finished.GetProperty("status").GetString().ShouldBe("Completed");
        finished.GetProperty("variablesJson").GetString()!.ShouldContain("\"total\":3");

        // Expressions are checked in the designer.
        (await Ok(designer.PostJsonAsync($"{Processes}/expressions/check", new { expression = "a > " })))
            .GetProperty("isValid").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task An_approval_task_waits_for_the_role_and_the_starter_cannot_approve_it()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "appr.designer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "appr.releaser", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "appr.starter", "QualityManager");
        await TestUsers.CreateAsync(admin, "appr.other", "QualityManager");
        await TestUsers.CreateAsync(admin, "appr.operator", "Operator");
        var designer = await factory.LoginAsync("appr.designer", TestUsers.Password);
        var releaser = await factory.LoginAsync("appr.releaser", TestUsers.Password);
        var starter = await factory.LoginAsync("appr.starter", TestUsers.Password);
        var other = await factory.LoginAsync("appr.other", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("appr.operator", TestUsers.Password);
        await ReleaseProcessAsync(designer, releaser, "IT-APPROVE", ApprovalGraph("QualityManager"));

        var instance = await Ok(starter.PostJsonAsync($"{Processes}/instances", new { processCode = "IT-APPROVE" }));
        instance.GetProperty("status").GetString().ShouldBe("Waiting");
        var instanceId = instance.GetProperty("id").GetGuid();

        // Only people holding the role see the task.
        (await Ok(operatorClient.GetAsync($"{Processes}/tasks?mineOnly=true"))).GetArrayLength().ShouldBe(0);
        var tasks = (await Ok(other.GetAsync($"{Processes}/tasks?mineOnly=true"))).EnumerateArray().ToList();
        var task = tasks.Single(candidate => candidate.GetProperty("processInstanceId").GetGuid() == instanceId);
        var taskId = task.GetProperty("id").GetGuid();

        // The person who started the process may not approve it; someone else with the role may.
        (await operatorClient.PostJsonAsync($"{Processes}/tasks/{taskId}/decision", new { approve = true }))
            .IsSuccessStatusCode.ShouldBeFalse();
        (await starter.PostJsonAsync($"{Processes}/tasks/{taskId}/decision", new { approve = true }))
            .IsSuccessStatusCode.ShouldBeFalse();
        await Ok(other.PostJsonAsync($"{Processes}/tasks/{taskId}/decision", new { approve = true, comment = "fine" }));

        var finished = await Ok(starter.GetAsync($"{Processes}/instances/{instanceId}"));
        finished.GetProperty("instance").GetProperty("status").GetString().ShouldBe("Completed");
    }

    [Fact]
    public async Task A_blocking_rule_stops_an_operation_start_until_it_is_switched_off()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "rule.author", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "rule.reviewer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "rule.planner", "ProductionPlanner");
        await TestUsers.CreateAsync(admin, "rule.operator", "Operator");
        await TestUsers.CreateAsync(admin, "rule.qa", "QualityManager");
        var author = await factory.LoginAsync("rule.author", TestUsers.Password);
        var reviewer = await factory.LoginAsync("rule.reviewer", TestUsers.Password);
        var planner = await factory.LoginAsync("rule.planner", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("rule.operator", TestUsers.Password);
        var qualityClient = await factory.LoginAsync("rule.qa", TestUsers.Password);

        var (product, _, plant, _) = await ProductionApiTests.SetUpProductAsync(admin, qualityClient, "RL");
        var order = await Ok(planner.PostJsonAsync(
            $"{Production}/orders",
            new { productId = product, plantId = plant, quantity = 5, release = true }));
        var operationId = order.GetProperty("operations").EnumerateArray()
            .Single(operation => operation.GetProperty("operationNumber").GetInt32() == 10).GetProperty("id").GetGuid();

        // The catalogue tells the editor where rules act and which facts exist there.
        var triggerPoints = (await Ok(author.GetAsync($"{Rules}/trigger-points"))).EnumerateArray().ToList();
        triggerPoints.ShouldContain(point => point.GetProperty("code").GetString() == "production.operation.start");

        // A rule is a draft until a second person activates it; an invalid condition is refused.
        (await author.PostJsonAsync($"{Rules}", new
        {
            code = "IT-BLOCK",
            name = "Block start",
            triggerPoint = "production.operation.start",
            conditionExpression = "order.quantity >",
            action = "Block",
            message = "Not now",
            priority = 10,
        })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(author.PostJsonAsync($"{Rules}", new
        {
            code = "IT-BLOCK",
            name = "Block start",
            triggerPoint = "production.operation.start",
            conditionExpression = "order.quantity > 0",
            action = "Block",
            message = "Blocked for order {{order.number}}",
            priority = 10,
        }));
        (await author.PostAsync($"{Rules}/IT-BLOCK/activate", null)).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(reviewer.PostAsync($"{Rules}/IT-BLOCK/activate", null));

        var started = await operatorClient.PostJsonAsync($"{Production}/operations/{operationId}/start", new { });
        started.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await started.Content.ReadAsStringAsync()).ShouldContain("Blocked by business rule");
        (await started.Content.ReadAsStringAsync()).ShouldContain("Blocked for order PO-");

        var evaluations = (await Ok(author.GetAsync($"{Rules}/evaluations?ruleCode=IT-BLOCK"))).EnumerateArray().ToList();
        evaluations.ShouldNotBeEmpty();
        evaluations[0].GetProperty("action").GetString().ShouldBe("Block");

        await Ok(reviewer.PostAsync($"{Rules}/IT-BLOCK/deactivate", null));
        (await operatorClient.PostJsonAsync($"{Production}/operations/{operationId}/start", new { })).IsSuccessStatusCode.ShouldBeTrue();
    }
}
