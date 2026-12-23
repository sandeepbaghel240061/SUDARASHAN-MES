using MES.Domain.ProcessEngine;
using MES.ProcessEngine;
using MES.ProcessEngine.Activities;
using MES.ProcessEngine.Engine;
using Microsoft.Extensions.DependencyInjection;

namespace MES.UnitTests.ProcessEngine;

public class ProcessSimulationTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static readonly ActivityLibrary Library = new(
        [new SetVariablesActivity(), new ConditionActivity(), new ApprovalActivity()]);

    private static ProcessGraph Graph(params ProcessNode[] nodes)
    {
        var graph = new ProcessGraph();
        graph.Nodes.AddRange(nodes);
        return graph;
    }

    private static ProcessNode Node(string id, string type, string name, params (string Name, string Value)[] settings)
    {
        var node = new ProcessNode { Id = id, Type = type, Name = name };
        foreach (var (settingName, value) in settings)
        {
            node.Settings[settingName] = value;
        }
        return node;
    }

    private static void Connect(ProcessGraph graph, string from, string to, string? outcome = null, string? condition = null, bool isDefault = false)
    {
        graph.Edges.Add(new ProcessEdge
        {
            Id = $"e{graph.Edges.Count + 1}",
            From = from,
            To = to,
            Outcome = outcome,
            Condition = condition,
            IsDefault = isDefault,
            Order = graph.Edges.Count + 1,
        });
    }

    private static Task<SimulationResultDto> RunAsync(
        ProcessGraph graph,
        Dictionary<string, object?>? inputs = null,
        Dictionary<string, string>? stepValues = null,
        IReadOnlyCollection<string>? breakpoints = null,
        bool stepByStep = false,
        DebugSessionDto? session = null)
    {
        var simulator = new ProcessSimulator(Library, new ServiceCollection().BuildServiceProvider(), _ => null);
        return simulator.RunAsync(
            graph,
            inputs ?? [],
            stepValues ?? [],
            breakpoints ?? [],
            stepByStep,
            session,
            "tester",
            Now,
            CancellationToken.None);
    }

    /// <summary>start → set total = good + scrap → condition total &gt; 10 → (true) set size = 'big' / (false) set size = 'small' → end.</summary>
    private static ProcessGraph SizeGraph()
    {
        var graph = Graph(
            Node("start", ActivityTypes.Start, "Start"),
            Node("sum", ActivityTypes.SetVariables, "Sum", ("assignments", "total = good + scrap")),
            Node("check", ActivityTypes.Condition, "Is it big", ("conditionExpression", "total > 10")),
            Node("big", ActivityTypes.SetVariables, "Big", ("assignments", "size = 'big'")),
            Node("small", ActivityTypes.SetVariables, "Small", ("assignments", "size = 'small'")),
            Node("end", ActivityTypes.End, "End"));
        graph.Variables.Add(new ProcessVariableDefinition { Name = "good", Type = ProcessVariableType.Number, Direction = ProcessVariableDirection.Input });
        graph.Variables.Add(new ProcessVariableDefinition { Name = "scrap", Type = ProcessVariableType.Number, Direction = ProcessVariableDirection.Input });
        graph.Variables.Add(new ProcessVariableDefinition { Name = "total", Type = ProcessVariableType.Number });
        graph.Variables.Add(new ProcessVariableDefinition { Name = "size", Type = ProcessVariableType.Text, Direction = ProcessVariableDirection.Output });
        Connect(graph, "start", "sum");
        Connect(graph, "sum", "check");
        Connect(graph, "check", "big", outcome: "true");
        Connect(graph, "check", "small", outcome: "false");
        Connect(graph, "big", "end");
        Connect(graph, "small", "end");
        return graph;
    }

    [Theory]
    [InlineData(8, 5, "big")]
    [InlineData(3, 2, "small")]
    public async Task A_condition_sends_the_run_down_the_matching_branch(int good, int scrap, string expectedSize)
    {
        var result = await RunAsync(SizeGraph(), new() { ["good"] = good, ["scrap"] = scrap });

        result.Status.ShouldBe(ProcessInstanceStatus.Completed);
        result.VariablesJson.ShouldContain($"\"size\":\"{expectedSize}\"");
        result.Steps.Select(step => step.NodeId).ShouldContain(expectedSize);
        result.Steps.Select(step => step.NodeId).ShouldNotContain(expectedSize == "big" ? "small" : "big");
    }

    [Fact]
    public async Task A_breakpoint_pauses_the_run_and_the_session_continues_from_there()
    {
        var graph = SizeGraph();
        var inputs = new Dictionary<string, object?> { ["good"] = 8, ["scrap"] = 5 };

        var paused = await RunAsync(graph, inputs, breakpoints: ["check"]);

        paused.PausedAtNodeId.ShouldBe("check");
        paused.Session.ShouldNotBeNull();
        paused.Steps.Select(step => step.NodeId).ShouldNotContain("check");
        paused.VariablesJson.ShouldContain("\"total\":13");

        var finished = await RunAsync(graph, inputs, breakpoints: ["check"], session: paused.Session);

        finished.Status.ShouldBe(ProcessInstanceStatus.Completed);
        finished.Steps.Select(step => step.NodeId).ShouldContain("check");
        finished.Steps.Min(step => step.Sequence).ShouldBe(paused.Steps.Max(step => step.Sequence) + 1);
    }

    [Fact]
    public async Task Step_by_step_pauses_before_every_step()
    {
        var graph = SizeGraph();
        var inputs = new Dictionary<string, object?> { ["good"] = 1, ["scrap"] = 1 };

        var result = await RunAsync(graph, inputs, stepByStep: true);
        var pauses = 0;
        while (result.Session is not null && pauses < 20)
        {
            pauses++;
            result = await RunAsync(graph, inputs, stepByStep: true, session: result.Session);
        }

        result.Status.ShouldBe(ProcessInstanceStatus.Completed);
        pauses.ShouldBeGreaterThan(3);
    }

    [Fact]
    public async Task An_approval_is_answered_by_the_tester_and_the_outcome_picks_the_branch()
    {
        var graph = Graph(
            Node("start", ActivityTypes.Start, "Start"),
            Node("approve", ActivityTypes.Approval, "Supervisor approves", ("title", "Approve"), ("role", "ProductionSupervisor")),
            Node("ok", ActivityTypes.SetVariables, "Approved", ("assignments", "result = 'go'")),
            Node("no", ActivityTypes.SetVariables, "Rejected", ("assignments", "result = 'stop'")),
            Node("end", ActivityTypes.End, "End"));
        graph.Variables.Add(new ProcessVariableDefinition { Name = "result", Type = ProcessVariableType.Text, Direction = ProcessVariableDirection.Output });
        Connect(graph, "start", "approve");
        Connect(graph, "approve", "ok", outcome: "approved");
        Connect(graph, "approve", "no", outcome: "rejected");
        Connect(graph, "ok", "end");
        Connect(graph, "no", "end");

        var approved = await RunAsync(graph);
        var rejected = await RunAsync(graph, stepValues: new() { ["approve"] = "rejected" });

        approved.VariablesJson.ShouldContain("\"result\":\"go\"");
        rejected.VariablesJson.ShouldContain("\"result\":\"stop\"");
    }

    [Fact]
    public async Task A_design_with_errors_is_not_simulated()
    {
        var graph = Graph(Node("start", ActivityTypes.Start, "Start"));

        var result = await RunAsync(graph);

        result.Status.ShouldBe(ProcessInstanceStatus.Failed);
        result.Issues.ShouldContain(issue => issue.Severity == "Error");
        result.Steps.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_missing_required_input_is_reported()
    {
        var graph = SizeGraph();
        graph.Variables.First(variable => variable.Name == "good").IsRequired = true;

        var exception = await Should.ThrowAsync<Exception>(() => RunAsync(graph, new() { ["scrap"] = 1 }));

        exception.Message.ShouldContain("good");
    }

    [Fact]
    public void Validation_flags_steps_that_are_listed_but_cannot_run()
    {
        var graph = Graph(
            Node("start", ActivityTypes.Start, "Start"),
            Node("script", ActivityTypes.CSharpScript, "Script"),
            Node("end", ActivityTypes.End, "End"));
        Connect(graph, "start", "script");
        Connect(graph, "script", "end");

        var issues = graph.Validate(Library);

        issues.ShouldContain(issue => issue.Severity == GraphIssueSeverity.Error && issue.NodeId == "script");
    }

    [Fact]
    public void Validation_flags_decisions_without_a_default_branch()
    {
        var graph = Graph(
            Node("start", ActivityTypes.Start, "Start"),
            Node("decide", ActivityTypes.Decision, "Decide"),
            Node("end", ActivityTypes.End, "End"));
        Connect(graph, "start", "decide");
        Connect(graph, "decide", "end", condition: "1 == 1");

        var messages = graph.Validate(Library).Select(issue => issue.Message).ToList();

        messages.ShouldContain(message => message.Contains("default branch"));
    }

    [Fact]
    public void Validation_flags_steps_that_cannot_be_reached_from_the_start()
    {
        var graph = Graph(
            Node("start", ActivityTypes.Start, "Start"),
            Node("end", ActivityTypes.End, "End"),
            Node("lost", ActivityTypes.SetVariables, "Lost", ("assignments", "x = 1")));
        Connect(graph, "start", "end");
        Connect(graph, "lost", "end");

        var messages = graph.Validate(Library).Select(issue => issue.Message).ToList();

        messages.ShouldContain(message => message.Contains("cannot be reached"));
    }
}
