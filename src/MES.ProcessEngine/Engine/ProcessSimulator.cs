using MES.Domain.Common;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;
using MES.ProcessEngine.Activities;

namespace MES.ProcessEngine.Engine;

/// <summary>
/// Runs a process design in memory for the designer: simulation (run to the end with answers given by the tester)
/// and debugging (breakpoints, step by step, variable inspection). Waits are answered at once: approvals and
/// operations with "approved" unless the tester says otherwise, inputs and scans with the tester's value, timers by
/// moving the simulated clock, events with "received". Activities that would change anything outside the process
/// (stock, machines, API calls, notifications, nonconformances) only describe what they would do.
/// </summary>
internal sealed class ProcessSimulator(
    ActivityLibrary library,
    IServiceProvider services,
    Func<string, ProcessGraph?> subprocessGraphLookup)
{
    private const int MaximumSimulatedSteps = 2000;

    public async Task<SimulationResultDto> RunAsync(
        ProcessGraph graph,
        IReadOnlyDictionary<string, object?> inputs,
        IReadOnlyDictionary<string, string> stepValues,
        IReadOnlyCollection<string> breakpoints,
        bool stepByStep,
        DebugSessionDto? session,
        string actor,
        DateTimeOffset now,
        CancellationToken cancellationToken,
        IReadOnlyDictionary<string, string>? breakpointConditions = null)
    {
        var issues = graph.Validate(library)
            .Select(issue => new GraphIssueDto(issue.Severity.ToString(), issue.NodeId, issue.Message))
            .ToList();
        if (issues.Any(issue => issue.Severity == nameof(GraphIssueSeverity.Error)))
        {
            return new SimulationResultDto(
                ProcessInstanceStatus.Failed,
                [],
                "{}",
                "The design has errors; fix them before simulating.",
                null,
                null,
                null,
                issues);
        }

        ExpressionScope variables;
        ProcessExecutionState state;
        var virtualNow = now;
        var firstSequence = 1;
        string? skipBreakpointNodeId = null;
        if (session is null)
        {
            variables = ProcessRuntime.BuildStartingScope(graph, inputs, now);
            variables.Set("process.code", "SIMULATION");
            variables.Set("process.instance", "SIM-0001");
            variables.Set("process.startedBy", actor);
            state = new ProcessExecutionState();
            state.Tokens.Add(new ProcessToken { NodeId = graph.StartNode().Id });
        }
        else
        {
            variables = new ExpressionScope(session.VirtualNowUtc, ProcessVariables.FromJson(session.VariablesJson));
            state = ProcessExecutionState.FromJson(session.StateJson);
            virtualNow = session.VirtualNowUtc;
            firstSequence = session.NextSequence;
            skipBreakpointNodeId = session.PausedAtNodeId;
        }

        var environment = new SimulationEnvironment();
        var request = new RunRequest
        {
            Graph = graph,
            Variables = variables,
            State = state,
            InstanceNumber = "SIM-0001",
            ProcessCode = "SIMULATION",
            StartedBy = actor,
            Actor = actor,
            Now = virtualNow,
            IsSimulation = true,
            SimulatedValues = stepValues,
            MaximumSteps = MaximumSimulatedSteps,
            FirstSequence = firstSequence,
            Breakpoints = new HashSet<string>(breakpoints),
            BreakpointConditions = breakpointConditions ?? new Dictionary<string, string>(),
            StepOnce = stepByStep,
            SkipBreakpointNodeId = skipBreakpointNodeId,
            Environment = environment,
            CaptureVariables = true,
        };
        var host = new SimulationHost(this, stepValues, actor);
        var runner = new ProcessRunner(library, services, host);
        RunOutcome outcome;
        var totalSteps = 0;
        while (true)
        {
            outcome = await runner.RunAsync(request, cancellationToken);
            totalSteps += outcome.StepsExecuted;
            if (outcome.Status != ProcessInstanceStatus.Waiting || totalSteps >= MaximumSimulatedSteps)
            {
                break;
            }
            // Every token waits: answer the tasks and run on.
            var answered = false;
            foreach (var token in state.Tokens.Where(candidate => candidate.WaitingTaskId is not null).ToList())
            {
                if (environment.Tasks.TryGetValue(token.WaitingTaskId!.Value, out var waiting))
                {
                    AnswerTask(request, state, token, waiting, stepValues);
                    answered = true;
                }
            }
            if (!answered)
            {
                break;
            }
            // A pause requested before the wait applies to the next step as well.
            if (stepByStep)
            {
                var next = state.Tokens.FirstOrDefault(candidate => candidate.WaitingTaskId is null);
                if (next is not null)
                {
                    outcome = new RunOutcome(ProcessInstanceStatus.Running, outcome.StepsExecuted, null, null, next.NodeId);
                    break;
                }
            }
        }

        var steps = request.Trace
            .Select(trace => new SimulatedStepDto(
                trace.Sequence,
                trace.Node.Id,
                string.IsNullOrWhiteSpace(trace.Node.Name) ? trace.Node.Id : trace.Node.Name,
                trace.Node.Type,
                trace.Outcome.ToString(),
                trace.OutcomeName,
                trace.Message,
                trace.VariablesJson,
                trace.Attempt))
            .ToList();
        DebugSessionDto? nextSession = null;
        if (outcome.PausedAtNodeId is not null)
        {
            nextSession = new DebugSessionDto(
                state.ToJson(),
                ProcessVariables.ToJson(variables.Values),
                outcome.PausedAtNodeId,
                request.Now,
                firstSequence + request.Trace.Count);
        }
        return new SimulationResultDto(
            outcome.PausedAtNodeId is not null ? ProcessInstanceStatus.Running : outcome.Status,
            steps,
            ProcessVariables.ToJson(variables.Values),
            outcome.ErrorMessage,
            outcome.FailedNodeId,
            outcome.PausedAtNodeId,
            nextSession,
            issues);
    }

    /// <summary>Runs another process (by code) in memory and returns its outputs; used for subprocess steps.</summary>
    public async Task<SubprocessResult> RunSubprocessAsync(
        ActivityContext parentContext,
        string processCode,
        IReadOnlyDictionary<string, object?> inputs,
        IReadOnlyDictionary<string, string> stepValues,
        string actor,
        CancellationToken cancellationToken)
    {
        var childGraph = subprocessGraphLookup(processCode);
        if (childGraph is null)
        {
            return new SubprocessResult("SIM", null, false, new Dictionary<string, object?>(), $"Process '{processCode}' does not exist or has no design.");
        }
        var childSimulator = new ProcessSimulator(library, services, subprocessGraphLookup);
        var result = await childSimulator.RunAsync(
            childGraph,
            inputs,
            stepValues,
            [],
            false,
            null,
            actor,
            parentContext.Now,
            cancellationToken);
        if (result.Status != ProcessInstanceStatus.Completed)
        {
            return new SubprocessResult("SIM", null, false, new Dictionary<string, object?>(), $"Simulated subprocess {processCode} ended {result.Status}: {result.ErrorMessage}");
        }
        var outputs = ProcessRuntime.OutputsOf(ProcessVariables.FromJson(result.VariablesJson), childGraph);
        return new SubprocessResult("SIM", null, true, outputs, null);
    }

    private static void AnswerTask(
        RunRequest request,
        ProcessExecutionState state,
        ProcessToken token,
        ProcessTaskData task,
        IReadOnlyDictionary<string, string> stepValues)
    {
        stepValues.TryGetValue(token.NodeId, out var given);
        string outcome;
        string? value = null;
        switch (task.Kind)
        {
            case ProcessTaskKind.Approval:
                outcome = string.Equals(given, "rejected", StringComparison.OrdinalIgnoreCase) ? "rejected" : "approved";
                break;
            case ProcessTaskKind.Input:
                outcome = "entered";
                value = given ?? "SIMULATED";
                break;
            case ProcessTaskKind.Timer:
                outcome = "elapsed";
                if (task.DueAtUtc is { } dueAtUtc && dueAtUtc > request.Now)
                {
                    request.Now = dueAtUtc;
                }
                break;
            case ProcessTaskKind.Event:
                outcome = string.Equals(given, "timeout", StringComparison.OrdinalIgnoreCase) ? "timeout" : "received";
                break;
            default:
                outcome = "completed";
                break;
        }
        ProcessRunner.ResumeToken(state, token.WaitingTaskId!.Value, outcome, value);
    }

    private sealed class SimulationEnvironment : IRunEnvironment
    {
        public Dictionary<Guid, ProcessTaskData> Tasks { get; } = [];

        public Task<Guid> OpenTaskAsync(ProcessToken token, ProcessNode node, ProcessTaskData data, CancellationToken cancellationToken)
        {
            var taskId = Guid.CreateVersion7();
            Tasks[taskId] = data;
            return Task.FromResult(taskId);
        }
    }

    private sealed class SimulationHost(ProcessSimulator simulator, IReadOnlyDictionary<string, string> stepValues, string actor) : IProcessHost
    {
        public Task<SubprocessResult> StartSubprocessAsync(
            ActivityContext parentContext,
            string processCode,
            IReadOnlyDictionary<string, object?> inputs,
            CancellationToken cancellationToken)
        {
            return simulator.RunSubprocessAsync(parentContext, processCode, inputs, stepValues, actor, cancellationToken);
        }
    }
}
