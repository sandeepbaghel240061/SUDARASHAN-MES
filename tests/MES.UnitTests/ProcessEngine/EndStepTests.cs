using MES.Domain.ProcessEngine;
using MES.ProcessEngine;
using MES.ProcessEngine.Activities;
using MES.ProcessEngine.Engine;
using Microsoft.Extensions.DependencyInjection;

namespace MES.UnitTests.ProcessEngine;

public class EndStepTests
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

    [Fact]
    public async Task A_stop_step_ends_the_whole_process_and_drops_the_other_paths()
    {
        var graph = Graph(
            Node("start", ActivityTypes.Start, "Start"),
            Node("fork", ActivityTypes.ParallelGateway, "Fork"),
            Node("halt", ActivityTypes.Stop, "Stop here"),
            Node("other", ActivityTypes.SetVariables, "Other path", ("assignments", "x = 1")),
            Node("end", ActivityTypes.End, "End"));
        Connect(graph, "start", "fork");
        Connect(graph, "fork", "halt");
        Connect(graph, "fork", "other");
        Connect(graph, "other", "end");

        var result = await RunAsync(graph);

        result.Status.ShouldBe(ProcessInstanceStatus.Completed);
        result.Steps.Select(step => step.NodeId).ShouldNotContain("other");
        result.Steps.Select(step => step.NodeId).ShouldNotContain("end");
    }

    [Fact]
    public async Task An_abandon_step_ends_the_process_as_cancelled()
    {
        var graph = Graph(
            Node("start", ActivityTypes.Start, "Start"),
            Node("quit", ActivityTypes.Abandon, "Give up", ("reason", "Customer cancelled")));
        Connect(graph, "start", "quit");

        var result = await RunAsync(graph);

        result.Status.ShouldBe(ProcessInstanceStatus.Cancelled);
        result.Steps.Last().Message!.ShouldContain("Customer cancelled");
    }

    [Fact]
    public async Task A_go_back_step_repeats_an_earlier_step_until_the_decision_leaves_the_loop()
    {
        var graph = Graph(
            Node("start", ActivityTypes.Start, "Start"),
            Node("count", ActivityTypes.SetVariables, "Count", ("assignments", "n = n + 1")),
            Node("check", ActivityTypes.Condition, "Enough", ("conditionExpression", "n >= 3")),
            Node("again", ActivityTypes.GoBack, "Again", ("targetStepId", "count")),
            Node("end", ActivityTypes.End, "End"));
        graph.Variables.Add(new ProcessVariableDefinition { Name = "n", Type = ProcessVariableType.Number, DefaultValue = "0" });
        Connect(graph, "start", "count");
        Connect(graph, "count", "check");
        Connect(graph, "check", "end", outcome: "true");
        Connect(graph, "check", "again", outcome: "false");

        var result = await RunAsync(graph);

        result.Status.ShouldBe(ProcessInstanceStatus.Completed);
        result.Steps.Count(step => step.NodeId == "count").ShouldBe(3);
        result.VariablesJson.ShouldContain("\"n\":3");
    }

    [Fact]
    public void A_process_can_end_with_an_abandon_step_and_a_go_back_step_needs_a_target()
    {
        var graph = Graph(
            Node("start", ActivityTypes.Start, "Start"),
            Node("back", ActivityTypes.GoBack, "Back", ("targetStepId", "missing")),
            Node("quit", ActivityTypes.Abandon, "Quit"));
        Connect(graph, "start", "back");
        Connect(graph, "start", "quit");

        var messages = graph.Validate(Library).Select(issue => issue.Message).ToList();

        messages.ShouldNotContain("A process needs at least one end step (End, Stop or Abandon).");
        messages.ShouldContain(message => message.Contains("needs a target step that exists"));
    }
}
