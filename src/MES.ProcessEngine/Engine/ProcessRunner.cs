using MES.Domain.Common;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;
using MES.ProcessEngine.Activities;

namespace MES.ProcessEngine.Engine;

/// <summary>Where a run creates the tasks its steps wait for: the database (real run) or memory (simulation).</summary>
internal interface IRunEnvironment
{
    Task<Guid> OpenTaskAsync(ProcessToken token, ProcessNode node, ProcessTaskData data, CancellationToken cancellationToken);
}

/// <summary>One executed step, as shown in the history and the debugger.</summary>
internal sealed record StepTrace(
    int Sequence,
    ProcessNode Node,
    ProcessStepOutcome Outcome,
    string? OutcomeName,
    string? Message,
    string? VariablesJson,
    int Attempt,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset FinishedAtUtc);

/// <summary>Everything a run needs: the design, the variables, the tokens and the identity of the instance.</summary>
internal sealed class RunRequest
{
    public required ProcessGraph Graph { get; init; }
    public required ExpressionScope Variables { get; init; }
    public required ProcessExecutionState State { get; init; }
    public required string InstanceNumber { get; init; }
    public Guid? InstanceId { get; init; }
    public required string ProcessCode { get; init; }
    public required string StartedBy { get; init; }
    public required string Actor { get; init; }
    public Guid? PlantId { get; init; }
    public string? BusinessKey { get; init; }
    public required DateTimeOffset Now { get; set; }
    public bool IsSimulation { get; init; }
    public IReadOnlyDictionary<string, string> SimulatedValues { get; init; } = new Dictionary<string, string>();
    public int MaximumSteps { get; init; } = 500;
    public int SubprocessDepth { get; init; }
    /// <summary>Sequence number of the first step this run records.</summary>
    public int FirstSequence { get; init; } = 1;
    public ISet<string> Breakpoints { get; init; } = new HashSet<string>();
    /// <summary>Conditional breakpoints: the runner only pauses at the step when the expression is true (step id to expression).</summary>
    public IReadOnlyDictionary<string, string> BreakpointConditions { get; init; } = new Dictionary<string, string>();
    /// <summary>Debugger: execute exactly one step, then pause.</summary>
    public bool StepOnce { get; init; }
    /// <summary>Debugger: do not stop at the breakpoint of this step the first time (it was the one paused at).</summary>
    public string? SkipBreakpointNodeId { get; init; }
    public required IRunEnvironment Environment { get; init; }
    public List<StepTrace> Trace { get; } = [];
    /// <summary>Record the variables after every step (simulation and debugging).</summary>
    public bool CaptureVariables { get; init; }
}

internal sealed record RunOutcome(
    ProcessInstanceStatus Status,
    int StepsExecuted,
    string? ErrorMessage,
    string? FailedNodeId,
    string? PausedAtNodeId);

/// <summary>
/// Executes a process: moves tokens along the connections of the design, runs the activity of each step, handles
/// decisions, parallel branches and joins, loops, retries and error paths, and stops when every token waits (for a
/// task), the process has ended, a step failed for good, a breakpoint was reached or too many steps ran. The same
/// runner serves real instances and the designer's simulation; the difference is only the environment and the
/// <see cref="ActivityContext.IsSimulation"/> flag.
/// </summary>
internal sealed class ProcessRunner(ActivityLibrary library, IServiceProvider services, IProcessHost host)
{
    private const int MaximumHandledErrors = 25;

    public async Task<RunOutcome> RunAsync(RunRequest request, CancellationToken cancellationToken)
    {
        var state = request.State;
        var stepsExecuted = 0;
        var skipBreakpointNodeId = request.SkipBreakpointNodeId;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var token = state.Tokens.FirstOrDefault(candidate => candidate.WaitingTaskId is null);
            if (token is null)
            {
                break;
            }
            var node = request.Graph.FindNode(token.NodeId);
            if (node is null)
            {
                return Failed(stepsExecuted, $"Step '{token.NodeId}' no longer exists in the process.", token.NodeId);
            }
            if (request.Breakpoints.Contains(node.Id) && skipBreakpointNodeId != node.Id && BreakpointConditionIsMet(request, node.Id))
            {
                return Paused(state, stepsExecuted, node.Id);
            }
            skipBreakpointNodeId = null;
            if (stepsExecuted >= request.MaximumSteps)
            {
                return Failed(
                    stepsExecuted,
                    $"The process ran {request.MaximumSteps} steps in one go and was stopped (possible endless loop).",
                    node.Id);
            }

            var startedAtUtc = request.Now;
            var attempt = token.FailedAttempts + 1;
            StepExecution execution;
            try
            {
                execution = await ExecuteStepAsync(request, token, node, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception) when (exception is not (OutOfMemoryException or StackOverflowException))
            {
                execution = await HandleFailureAsync(request, token, node, FailureText(exception), cancellationToken);
            }
            stepsExecuted++;
            request.Trace.Add(new StepTrace(
                request.FirstSequence + request.Trace.Count,
                node,
                execution.Outcome,
                execution.OutcomeName,
                execution.Message,
                request.CaptureVariables ? ProcessVariables.ToJson(request.Variables.Values) : null,
                attempt,
                startedAtUtc,
                request.Now));
            if (execution.Outcome == ProcessStepOutcome.Failed)
            {
                return Failed(stepsExecuted, execution.Message ?? "The step failed.", node.Id);
            }
            if (request.StepOnce)
            {
                var nextToken = state.Tokens.FirstOrDefault(candidate => candidate.WaitingTaskId is null);
                return nextToken is null
                    ? Finished(state, stepsExecuted)
                    : Paused(state, stepsExecuted, nextToken.NodeId);
            }
        }
        return Finished(state, stepsExecuted);
    }

    private static RunOutcome Finished(ProcessExecutionState state, int stepsExecuted)
    {
        var status = state.Tokens.Count == 0 ? ProcessInstanceStatus.Completed : ProcessInstanceStatus.Waiting;
        if (state.AbandonReason is not null)
        {
            status = ProcessInstanceStatus.Cancelled;
        }
        return new RunOutcome(status, stepsExecuted, null, null, null);
    }

    /// <summary>
    /// A breakpoint without a condition always pauses. With a condition it pauses only when the expression is true;
    /// an expression that cannot be evaluated pauses too, so the problem is seen.
    /// </summary>
    private static bool BreakpointConditionIsMet(RunRequest request, string nodeId)
    {
        if (!request.BreakpointConditions.TryGetValue(nodeId, out var conditionExpression) || string.IsNullOrWhiteSpace(conditionExpression))
        {
            return true;
        }
        try
        {
            return ExpressionValues.AsCondition(ExpressionEvaluator.Evaluate(conditionExpression, request.Variables), conditionExpression);
        }
        catch (DomainException)
        {
            return true;
        }
    }

    private static RunOutcome Paused(ProcessExecutionState state, int stepsExecuted, string nodeId)
    {
        return new RunOutcome(ProcessInstanceStatus.Running, stepsExecuted, null, null, nodeId);
    }

    private static RunOutcome Failed(int stepsExecuted, string message, string nodeId)
    {
        return new RunOutcome(ProcessInstanceStatus.Failed, stepsExecuted, message, nodeId, null);
    }

    private static string FailureText(Exception exception)
    {
        return exception is MES.Application.Common.ForbiddenException
            ? $"Not permitted: {exception.Message}"
            : exception.Message;
    }

    private sealed record StepExecution(ProcessStepOutcome Outcome, string? OutcomeName, string? Message);

    private static StepExecution Done(string? outcomeName, string? message)
    {
        return new StepExecution(ProcessStepOutcome.Completed, outcomeName, message);
    }

    // ---- one step -------------------------------------------------------------------------------

    private async Task<StepExecution> ExecuteStepAsync(
        RunRequest request,
        ProcessToken token,
        ProcessNode node,
        CancellationToken cancellationToken)
    {
        var resumeOutcome = token.ResumeOutcome;
        var resumeValue = token.ResumeValue;
        token.ResumeOutcome = null;
        token.ResumeValue = null;

        // The task the step waited for is done and the step has nothing more to check: follow its outcome.
        if (resumeOutcome is not null && !token.ExecuteAgainOnResume)
        {
            token.FailedAttempts = 0;
            return Advance(request, token, node, resumeOutcome, $"task ended: {resumeOutcome}");
        }
        token.ExecuteAgainOnResume = false;

        switch (node.Type)
        {
            case ActivityTypes.Start:
                return Advance(request, token, node, null, "process started");
            case ActivityTypes.ExceptionHandler:
                return Advance(request, token, node, null, "exception handler ran");
            case ActivityTypes.End:
                request.State.Tokens.Remove(token);
                return Done(null, "end of path");
            case ActivityTypes.Stop:
                // Every other path is dropped: the whole process ends here.
                request.State.Tokens.Clear();
                request.State.EndedByStopStep = true;
                return Done(null, "process stopped");
            case ActivityTypes.Abandon:
                request.State.Tokens.Clear();
                request.State.EndedByStopStep = true;
                request.State.AbandonReason = node.Setting("reason") ?? "Abandoned by the process";
                return Done(null, $"process abandoned: {request.State.AbandonReason}");
            case ActivityTypes.GoBack:
            {
                var targetStepId = node.Setting("targetStepId");
                if (targetStepId is null || request.Graph.FindNode(targetStepId) is null)
                {
                    throw new DomainException($"Go-back step '{node.Name}' has no valid target step.");
                }
                token.NodeId = targetStepId;
                return Done(null, $"went back to step {targetStepId}");
            }
            case ActivityTypes.Decision:
                return Decide(request, token, node);
            case ActivityTypes.ParallelGateway:
                return Gateway(request, token, node);
            case ActivityTypes.Loop:
                return LoopStep(request, token, node);
        }

        var activity = library.FindActivity(node.Type)
            ?? throw new DomainException($"Activity type '{node.Type}' is not installed or cannot run.");
        var context = new ActivityContext
        {
            Node = node,
            Graph = request.Graph,
            Variables = request.Variables,
            InstanceNumber = request.InstanceNumber,
            InstanceId = request.InstanceId,
            ProcessCode = request.ProcessCode,
            StartedBy = request.StartedBy,
            Actor = request.Actor,
            PlantId = request.PlantId,
            BusinessKey = request.BusinessKey,
            Now = request.Now,
            IsSimulation = request.IsSimulation,
            SimulatedValues = request.SimulatedValues,
            Attempt = token.FailedAttempts + 1,
            ResumeOutcome = resumeOutcome,
            ResumeValue = resumeValue,
            SubprocessDepth = request.SubprocessDepth,
            Host = host,
            Services = services,
        };
        var result = await activity.ExecuteAsync(context, cancellationToken);
        switch (result.Kind)
        {
            case ActivityResultKind.Continue:
                token.FailedAttempts = 0;
                return Advance(request, token, node, result.Outcome, result.Message);
            case ActivityResultKind.Wait:
                token.WaitingTaskId = await request.Environment.OpenTaskAsync(token, node, result.Task!, cancellationToken);
                token.ExecuteAgainOnResume = result.ExecuteAgainOnResume;
                return new StepExecution(ProcessStepOutcome.Waiting, null, result.Message);
            default:
                return await HandleFailureAsync(request, token, node, result.Message ?? "The step failed.", cancellationToken);
        }
    }

    // ---- moving tokens --------------------------------------------------------------------------

    /// <summary>Moves the token along the connection that matches the outcome (or forks along all, for a gateway).</summary>
    private static StepExecution Advance(RunRequest request, ProcessToken token, ProcessNode node, string? outcome, string? message)
    {
        var connections = request.Graph.Outgoing(node.Id).Where(edge => !edge.IsErrorPath).ToList();
        List<ProcessEdge> chosen;
        if (node.Type == ActivityTypes.ParallelGateway)
        {
            chosen = connections;
        }
        else
        {
            var exact = outcome is null
                ? []
                : connections.Where(edge => string.Equals(edge.Outcome, outcome, StringComparison.OrdinalIgnoreCase)).ToList();
            var plain = connections.Where(edge => string.IsNullOrWhiteSpace(edge.Outcome)).ToList();
            chosen = exact.Count > 0 ? exact.Take(1).ToList() : plain.Take(1).ToList();
        }
        if (chosen.Count == 0)
        {
            throw new DomainException(outcome is null
                ? $"No connection leaves step '{node.Name}'."
                : $"No connection leaves step '{node.Name}' for the outcome '{outcome}'.");
        }
        MoveAlong(request.State, token, chosen);
        return Done(outcome, message);
    }

    private static void MoveAlong(ProcessExecutionState state, ProcessToken token, IReadOnlyList<ProcessEdge> edges)
    {
        token.NodeId = edges[0].To;
        token.ArrivedThroughEdgeId = edges[0].Id;
        token.FailedAttempts = 0;
        for (var index = 1; index < edges.Count; index++)
        {
            state.Tokens.Add(new ProcessToken { NodeId = edges[index].To, ArrivedThroughEdgeId = edges[index].Id });
        }
    }

    private static StepExecution Decide(RunRequest request, ProcessToken token, ProcessNode node)
    {
        var branches = request.Graph.Outgoing(node.Id).Where(edge => !edge.IsErrorPath).ToList();
        foreach (var branch in branches.Where(edge => !edge.IsDefault))
        {
            if (ExpressionValues.AsCondition(ExpressionEvaluator.Evaluate(branch.Condition!, request.Variables), branch.Condition!))
            {
                MoveAlong(request.State, token, [branch]);
                return Done(branch.Label, $"took branch '{branch.Label ?? branch.Condition}'");
            }
        }
        var defaultBranch = branches.FirstOrDefault(edge => edge.IsDefault)
            ?? throw new DomainException($"Decision '{node.Name}' has no default branch.");
        MoveAlong(request.State, token, [defaultBranch]);
        return Done(defaultBranch.Label, "took the default branch");
    }

    private static StepExecution Gateway(RunRequest request, ProcessToken token, ProcessNode node)
    {
        var incoming = request.Graph.Incoming(node.Id);
        if (incoming.Count > 1)
        {
            if (!request.State.JoinArrivals.TryGetValue(node.Id, out var arrivals))
            {
                arrivals = [];
                request.State.JoinArrivals[node.Id] = arrivals;
            }
            if (token.ArrivedThroughEdgeId is { } edgeId && !arrivals.Contains(edgeId))
            {
                arrivals.Add(edgeId);
            }
            if (arrivals.Count < incoming.Count)
            {
                request.State.Tokens.Remove(token);
                return Done(null, $"join: {arrivals.Count} of {incoming.Count} branches arrived");
            }
            request.State.JoinArrivals.Remove(node.Id);
        }
        return Advance(request, token, node, null, incoming.Count > 1 ? "join complete" : "split");
    }

    private static StepExecution LoopStep(RunRequest request, ProcessToken token, ProcessNode node)
    {
        request.State.LoopCounters.TryGetValue(node.Id, out var counter);
        var maximumIterations = ExpressionValues.TryNumber(node.Setting("maximumIterations"), out var parsedMaximum)
            ? (int)Math.Clamp(parsedMaximum, 1, 10000)
            : 100;
        var repeat = counter < maximumIterations
            && ExpressionValues.AsCondition(
                ExpressionEvaluator.Evaluate(node.Setting("whileExpression") ?? "false", request.Variables),
                "loop");
        if (repeat)
        {
            counter++;
            request.State.LoopCounters[node.Id] = counter;
            request.Variables.Set("process.loopCount", (decimal)counter);
            return Advance(request, token, node, "repeat", $"repeat #{counter}");
        }
        request.State.LoopCounters.Remove(node.Id);
        request.Variables.Set("process.loopCount", (decimal)counter);
        return Advance(request, token, node, "done", counter >= maximumIterations && counter > 0 ? "loop limit reached" : "loop done");
    }

    // ---- failures -------------------------------------------------------------------------------

    private async Task<StepExecution> HandleFailureAsync(
        RunRequest request,
        ProcessToken token,
        ProcessNode node,
        string message,
        CancellationToken cancellationToken)
    {
        token.FailedAttempts++;
        if (token.FailedAttempts <= node.MaximumRetries)
        {
            var dueAtUtc = request.Now.AddSeconds(Math.Max(0, node.RetryDelaySeconds));
            var retryTimer = new ProcessTaskData(
                ProcessTaskKind.Timer,
                $"Retry {node.Name} ({token.FailedAttempts}/{node.MaximumRetries})",
                message,
                null,
                null,
                null,
                dueAtUtc,
                null,
                null,
                null,
                null,
                null,
                false);
            token.WaitingTaskId = await request.Environment.OpenTaskAsync(token, node, retryTimer, cancellationToken);
            token.ExecuteAgainOnResume = true;
            return new StepExecution(ProcessStepOutcome.Retrying, null, $"{message} (retry {token.FailedAttempts} of {node.MaximumRetries} at {dueAtUtc:u})");
        }

        request.Variables.Set("error.message", message);
        request.Variables.Set("error.step", node.Name);
        request.Variables.Set("error.activity", node.Type);
        var handledErrors = ExpressionValues.TryNumber(request.Variables["process.errorCount"], out var errorCount) ? errorCount : 0;
        request.Variables.Set("process.errorCount", handledErrors + 1);
        if (handledErrors < MaximumHandledErrors)
        {
            var errorPath = request.Graph.Outgoing(node.Id).FirstOrDefault(edge => edge.IsErrorPath);
            if (errorPath is not null)
            {
                MoveAlong(request.State, token, [errorPath]);
                return new StepExecution(ProcessStepOutcome.Handled, "error", $"{message} (took the error path)");
            }
            var handler = request.Graph.ExceptionHandlerNode();
            if (handler is not null && node.Type != ActivityTypes.ExceptionHandler)
            {
                token.NodeId = handler.Id;
                token.ArrivedThroughEdgeId = null;
                token.FailedAttempts = 0;
                return new StepExecution(ProcessStepOutcome.Handled, "error", $"{message} (handed to the exception handler)");
            }
        }
        // Nothing handles it: the instance fails. The token stays on the step so the step can be retried.
        token.FailedAttempts = 0;
        return new StepExecution(ProcessStepOutcome.Failed, null, message);
    }

    // ---- task completion ------------------------------------------------------------------------

    /// <summary>Releases the token that waited for the task, with the task's outcome. Returns false when no token waits for it.</summary>
    public static bool ResumeToken(ProcessExecutionState state, Guid taskId, string outcome, string? value)
    {
        var token = state.Tokens.FirstOrDefault(candidate => candidate.WaitingTaskId == taskId);
        if (token is null)
        {
            return false;
        }
        token.WaitingTaskId = null;
        token.ResumeOutcome = outcome;
        token.ResumeValue = value;
        return true;
    }
}
