using MES.Domain.ProcessEngine;
using MES.ProcessEngine;
using MES.ProcessEngine.Activities;
using MES.ProcessEngine.Engine;
using Microsoft.Extensions.DependencyInjection;

namespace MES.UnitTests.ProcessEngine;

/// <summary>Saved test cases in the design and conditional breakpoints.</summary>
public class ProcessLibraryFeatureTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static readonly ActivityLibrary Library = new([new SetVariablesActivity()]);

    /// <summary>start → first (count = 5) → second (count = count + 1) → end.</summary>
    private static ProcessGraph CountGraph()
    {
        var graph = new ProcessGraph();
        graph.Nodes.Add(new ProcessNode { Id = "start", Type = ActivityTypes.Start, Name = "Start" });
        graph.Nodes.Add(new ProcessNode { Id = "first", Type = ActivityTypes.SetVariables, Name = "First", Settings = { ["assignments"] = "count = 5" } });
        graph.Nodes.Add(new ProcessNode { Id = "second", Type = ActivityTypes.SetVariables, Name = "Second", Settings = { ["assignments"] = "count = count + 1" } });
        graph.Nodes.Add(new ProcessNode { Id = "end", Type = ActivityTypes.End, Name = "End" });
        graph.Variables.Add(new ProcessVariableDefinition { Name = "count", Type = ProcessVariableType.Number });
        graph.Edges.Add(new ProcessEdge { Id = "e1", From = "start", To = "first", Order = 1 });
        graph.Edges.Add(new ProcessEdge { Id = "e2", From = "first", To = "second", Order = 1 });
        graph.Edges.Add(new ProcessEdge { Id = "e3", From = "second", To = "end", Order = 1 });
        return graph;
    }

    private static Task<SimulationResultDto> RunWithBreakpointAsync(string conditionExpression)
    {
        var simulator = new ProcessSimulator(Library, new ServiceCollection().BuildServiceProvider(), _ => null);
        return simulator.RunAsync(
            CountGraph(),
            new Dictionary<string, object?>(),
            new Dictionary<string, string>(),
            ["second"],
            false,
            null,
            "tester",
            Now,
            CancellationToken.None,
            new Dictionary<string, string> { ["second"] = conditionExpression });
    }

    [Fact]
    public async Task A_conditional_breakpoint_pauses_only_when_its_condition_is_true()
    {
        var pausedResult = await RunWithBreakpointAsync("count = 5");
        pausedResult.PausedAtNodeId.ShouldBe("second");

        var skippedResult = await RunWithBreakpointAsync("count = 99");
        skippedResult.PausedAtNodeId.ShouldBeNull();
        skippedResult.Status.ShouldBe(ProcessInstanceStatus.Completed);
    }

    [Fact]
    public void Test_cases_survive_a_round_trip_through_json()
    {
        var graph = CountGraph();
        graph.TestCases.Add(new ProcessTestCase
        {
            Id = "t1",
            Name = "Counts to six",
            ExpectedVariables = { ["count"] = "6" },
            ExpectedStepsVisited = ["second"],
        });

        var reloaded = ProcessGraph.FromJson(graph.ToJson());

        reloaded.TestCases.Count.ShouldBe(1);
        reloaded.TestCases[0].ExpectedVariables["COUNT"].ShouldBe("6");
        reloaded.TestCases[0].ExpectedStepsVisited.ShouldBe(["second"]);
    }

    [Fact]
    public void A_design_without_test_cases_in_its_json_still_loads()
    {
        var reloaded = ProcessGraph.FromJson("{\"nodes\":[],\"edges\":[],\"variables\":[]}");

        reloaded.TestCases.ShouldBeEmpty();
    }

    [Fact]
    public void Validation_warns_about_test_cases_that_refer_to_missing_steps_or_inputs()
    {
        var graph = CountGraph();
        graph.TestCases.Add(new ProcessTestCase
        {
            Id = "t1",
            Name = "Broken test",
            Inputs = { ["unknown"] = "1" },
            ExpectedStepsVisited = ["no-such-step"],
        });

        var issues = graph.Validate(Library);

        issues.Count(issue => issue.Severity == GraphIssueSeverity.Warning && issue.Message.Contains("Broken test")).ShouldBe(2);
        issues.ShouldNotContain(issue => issue.Severity == GraphIssueSeverity.Error);
    }

    [Fact]
    public void A_test_case_needs_its_own_id()
    {
        var graph = CountGraph();
        graph.TestCases.Add(new ProcessTestCase { Id = "same", Name = "One" });
        graph.TestCases.Add(new ProcessTestCase { Id = "same", Name = "Two" });

        var issues = graph.Validate(Library);

        issues.ShouldContain(issue => issue.Severity == GraphIssueSeverity.Error && issue.Message.Contains("needs its own id"));
    }
}
