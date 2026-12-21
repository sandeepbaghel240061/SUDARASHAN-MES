using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;
using MES.ProcessEngine.Activities;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.ProcessEngine.Engine;

/// <summary>
/// Runs real process instances: creates them, executes them with the <see cref="ProcessRunner"/>, stores the step
/// history, opens and completes tasks, starts subprocesses and delivers events. All changes are added to the
/// caller's unit of work (saved by the caller), so a process started from a business rule is saved together with the
/// action that triggered it. It also implements the launcher other modules use.
/// </summary>
internal sealed class ProcessRuntime(
    IApplicationDbContext dbContext,
    ActivityLibrary library,
    IClock clock,
    IServiceProvider services,
    ICurrentUser currentUser,
    IAuditTrail audit,
    IOptions<ProcessEngineOptions> options) : IProcessHost, IProcessLauncher
{
    private const string SystemActor = "system:process-engine";
    private const string NumberPrefix = "PI";

    private readonly HashSet<string> pendingNumbers = [];
    private readonly Dictionary<Guid, ProcessDefinition> loadedDefinitions = [];

    private IApplicationDbContext Db => dbContext;

    public bool IsAvailable => true;

    private string DefaultActor => currentUser.UserName ?? SystemActor;

    // ---- loading --------------------------------------------------------------------------------

    public async Task<ProcessDefinition> DefinitionAsync(Guid definitionId, CancellationToken cancellationToken)
    {
        if (loadedDefinitions.TryGetValue(definitionId, out var cached))
        {
            return cached;
        }
        var definition = await dbContext.ProcessDefinitions
            .Include(candidate => candidate.Versions)
            .FirstOrDefaultAsync(candidate => candidate.Id == definitionId, cancellationToken)
            ?? throw new NotFoundException("Process", definitionId);
        loadedDefinitions[definitionId] = definition;
        return definition;
    }

    public async Task<ProcessDefinition?> DefinitionByCodeAsync(string processCode, CancellationToken cancellationToken)
    {
        var code = processCode.Trim().ToUpperInvariant();
        var definition = await dbContext.ProcessDefinitions
            .Include(candidate => candidate.Versions)
            .FirstOrDefaultAsync(candidate => candidate.Code == code, cancellationToken);
        if (definition is not null)
        {
            loadedDefinitions[definition.Id] = definition;
        }
        return definition;
    }

    // ---- starting -------------------------------------------------------------------------------

    /// <summary>Starts the active version of the process and runs it until it waits or ends.</summary>
    public async Task<ProcessInstance> StartAsync(
        ProcessDefinition definition,
        IReadOnlyDictionary<string, object?> inputs,
        string? businessKey,
        Guid? plantId,
        Guid? parentInstanceId,
        Guid? triggerId,
        string actor,
        int subprocessDepth,
        CancellationToken cancellationToken)
    {
        if (!definition.IsActive)
        {
            throw new DomainException($"Process {definition.Code} is inactive.");
        }
        var version = definition.ActiveVersion
            ?? throw new DomainException($"Process {definition.Code} has no released version; release one first.");
        var graph = version.Graph();
        var variables = BuildStartingScope(graph, inputs, clock.UtcNow);
        var number = await NextNumberAsync(cancellationToken);
        var instance = new ProcessInstance(
            number,
            definition,
            version,
            businessKey,
            plantId,
            parentInstanceId,
            null,
            triggerId,
            clock.UtcNow,
            actor);
        var state = new ProcessExecutionState();
        state.Tokens.Add(new ProcessToken { NodeId = graph.StartNode().Id });
        instance.Apply(variables.Values, state, ProcessInstanceStatus.Running, 0, null, null, clock.UtcNow);
        dbContext.ProcessInstances.Add(instance);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ProcessInstance),
            instance.Id.ToString(),
            $"Process {definition.Code} v{version.VersionNumber} started as {number}" + (businessKey is null ? "" : $" for {businessKey}"));
        await RunAsync(instance, actor, null, subprocessDepth, cancellationToken);
        return instance;
    }

    /// <summary>The starting variables of a process: declared defaults, then the given inputs (checked and converted).</summary>
    public static ExpressionScope BuildStartingScope(ProcessGraph graph, IReadOnlyDictionary<string, object?> inputs, DateTimeOffset now)
    {
        var scope = new ExpressionScope(now);
        foreach (var variable in graph.Variables)
        {
            ProcessVariables.TryConvert(variable.DefaultValue, variable.Type, out var defaultValue);
            scope.Set(variable.Name, defaultValue);
        }
        foreach (var (name, value) in inputs)
        {
            var declared = graph.Variables.FirstOrDefault(variable => string.Equals(variable.Name, name, StringComparison.OrdinalIgnoreCase))
                ?? throw new DomainException($"The process has no variable '{name}'.");
            if (declared.Direction == ProcessVariableDirection.Local || declared.Direction == ProcessVariableDirection.Output)
            {
                throw new DomainException($"Variable '{name}' is not an input.");
            }
            scope.Set(declared.Name, ProcessVariables.Coerce(declared.Name, value, declared.Type));
        }
        foreach (var variable in graph.Variables.Where(variable => variable.IsRequired
            && variable.Direction is ProcessVariableDirection.Input or ProcessVariableDirection.InputOutput))
        {
            if (scope[variable.Name] is null)
            {
                throw new DomainException($"Input '{variable.Name}' is required.");
            }
        }
        return scope;
    }

    private async Task<string> NextNumberAsync(CancellationToken cancellationToken)
    {
        var stem = $"{NumberPrefix}-{clock.UtcNow:yyyy}-";
        var storedNumbers = await dbContext.ProcessInstances
            .IgnoreQueryFilters()
            .Where(instance => instance.Number.StartsWith(stem))
            .Select(instance => instance.Number)
            .ToListAsync(cancellationToken);
        var highest = 0;
        foreach (var number in storedNumbers.Concat(pendingNumbers))
        {
            if (number.StartsWith(stem, StringComparison.Ordinal) && int.TryParse(number[stem.Length..], out var parsed) && parsed > highest)
            {
                highest = parsed;
            }
        }
        var next = $"{stem}{highest + 1:00000}";
        pendingNumbers.Add(next);
        return next;
    }

    // ---- running --------------------------------------------------------------------------------

    /// <summary>Runs the instance until it waits, ends or fails, and stores the result.</summary>
    public async Task RunAsync(
        ProcessInstance instance,
        string actor,
        IReadOnlyDictionary<string, object?>? extraVariables,
        int subprocessDepth,
        CancellationToken cancellationToken)
    {
        instance.EnsureCanRun();
        var definition = await DefinitionAsync(instance.ProcessDefinitionId, cancellationToken);
        var graph = definition.GetVersion(instance.VersionNumber).Graph();
        var variables = new ExpressionScope(clock.UtcNow, instance.Variables());
        variables.Set("process.code", instance.ProcessCode);
        variables.Set("process.instance", instance.Number);
        variables.Set("process.startedBy", instance.StartedBy);
        variables.Set("process.businessKey", instance.BusinessKey);
        if (extraVariables is not null)
        {
            foreach (var (name, value) in extraVariables)
            {
                variables.Set(name, value);
            }
        }
        var request = new RunRequest
        {
            Graph = graph,
            Variables = variables,
            State = instance.State(),
            InstanceNumber = instance.Number,
            InstanceId = instance.Id,
            ProcessCode = instance.ProcessCode,
            StartedBy = instance.StartedBy,
            Actor = actor,
            PlantId = instance.PlantId,
            BusinessKey = instance.BusinessKey,
            Now = clock.UtcNow,
            MaximumSteps = Math.Max(10, options.Value.MaximumStepsPerRun),
            SubprocessDepth = subprocessDepth,
            FirstSequence = instance.StepCount + 1,
            Environment = new DatabaseRunEnvironment(this, instance, actor),
        };
        var runner = new ProcessRunner(library, services, this);
        var outcome = await runner.RunAsync(request, cancellationToken);

        foreach (var trace in request.Trace)
        {
            dbContext.ProcessStepRecords.Add(new ProcessStepRecord(
                instance.Id,
                trace.Sequence,
                trace.Node,
                trace.Outcome,
                trace.OutcomeName,
                trace.Message,
                trace.VariablesJson,
                trace.Attempt,
                trace.StartedAtUtc,
                trace.FinishedAtUtc,
                actor));
        }
        var abandonReason = request.State.AbandonReason;
        instance.Apply(
            variables.Values,
            request.State,
            abandonReason is not null ? ProcessInstanceStatus.Running : outcome.Status,
            outcome.StepsExecuted,
            outcome.ErrorMessage,
            outcome.FailedNodeId,
            clock.UtcNow);
        if (outcome.Status == ProcessInstanceStatus.Failed)
        {
            audit.Record(
                AuditAction.BusinessEvent,
                nameof(ProcessInstance),
                instance.Id.ToString(),
                $"Process instance {instance.Number} failed at step {outcome.FailedNodeId}: {outcome.ErrorMessage}");
        }
        if (request.State.EndedByStopStep)
        {
            // A Stop or Abandon step ended every path: tasks the other paths waited for are no longer needed.
            var openTasks = await dbContext.ProcessTasks
                .Where(task => task.ProcessInstanceId == instance.Id && task.Status == ProcessTaskStatus.Open)
                .ToListAsync(cancellationToken);
            foreach (var openTask in openTasks)
            {
                openTask.Cancel(clock.UtcNow, actor);
            }
        }
        if (abandonReason is not null)
        {
            instance.Cancel(abandonReason, clock.UtcNow, actor);
            audit.Record(
                AuditAction.BusinessEvent,
                nameof(ProcessInstance),
                instance.Id.ToString(),
                $"Process instance {instance.Number} abandoned by the process: {abandonReason}");
            // A parent waiting for this subprocess continues on its failure path.
            if (instance.ParentTaskId is { } parentTaskId)
            {
                var waitingParentTask = await dbContext.ProcessTasks.FindAsync([parentTaskId], cancellationToken);
                if (waitingParentTask is { Status: ProcessTaskStatus.Open })
                {
                    waitingParentTask.CompleteBySystem("failed", null, clock.UtcNow, SystemActor);
                    await ResumeAfterTaskAsync(waitingParentTask, null, actor, subprocessDepth, cancellationToken);
                }
            }
        }
        if (outcome.Status == ProcessInstanceStatus.Completed)
        {
            await CompleteParentTaskAsync(instance, graph, actor, subprocessDepth, cancellationToken);
        }
    }

    private async Task CompleteParentTaskAsync(
        ProcessInstance child,
        ProcessGraph childGraph,
        string actor,
        int subprocessDepth,
        CancellationToken cancellationToken)
    {
        if (child.ParentTaskId is not { } parentTaskId)
        {
            return;
        }
        var parentTask = await dbContext.ProcessTasks.FindAsync([parentTaskId], cancellationToken);
        if (parentTask is null || parentTask.Status != ProcessTaskStatus.Open)
        {
            return;
        }
        var outputs = OutputsOf(child.Variables(), childGraph);
        parentTask.CompleteBySystem("completed", null, clock.UtcNow, SystemActor);
        await ResumeAfterTaskAsync(parentTask, outputs, actor, subprocessDepth, cancellationToken);
    }

    /// <summary>The output variables (output and input/output) of a process.</summary>
    public static Dictionary<string, object?> OutputsOf(IReadOnlyDictionary<string, object?> variables, ProcessGraph graph)
    {
        var outputs = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var variable in graph.Variables.Where(variable =>
            variable.Direction is ProcessVariableDirection.Output or ProcessVariableDirection.InputOutput))
        {
            outputs[variable.Name] = variables.TryGetValue(variable.Name, out var value) ? value : null;
        }
        return outputs;
    }

    /// <summary>
    /// Continues the instance whose task was completed: the token that waited gets the task's outcome and the
    /// instance runs on (unless it is suspended or ended, when the result is kept for later).
    /// </summary>
    public async Task ResumeAfterTaskAsync(
        ProcessTask task,
        IReadOnlyDictionary<string, object?>? extraVariables,
        string actor,
        int subprocessDepth,
        CancellationToken cancellationToken)
    {
        var instance = await dbContext.ProcessInstances.FindAsync([task.ProcessInstanceId], cancellationToken)
            ?? throw new NotFoundException("Process instance", task.ProcessInstanceId);
        if (instance.IsFinished)
        {
            return;
        }
        var state = instance.State();
        if (!ProcessRunner.ResumeToken(state, task.Id, task.Outcome ?? "completed", task.ResultValue))
        {
            return;
        }
        instance.Apply(instance.Variables(), state, instance.Status, 0, instance.ErrorMessage, instance.FailedNodeId, clock.UtcNow);
        if (instance.Status is ProcessInstanceStatus.Running or ProcessInstanceStatus.Waiting)
        {
            await RunAsync(instance, actor, extraVariables, subprocessDepth, cancellationToken);
        }
    }

    // ---- environment: tasks ---------------------------------------------------------------------

    private sealed class DatabaseRunEnvironment(ProcessRuntime runtime, ProcessInstance instance, string actor) : IRunEnvironment
    {
        public async Task<Guid> OpenTaskAsync(
            ProcessToken token,
            ProcessNode node,
            ProcessTaskData data,
            CancellationToken cancellationToken)
        {
            var task = new ProcessTask(instance.Id, instance.Number, node.Id, token.Id, data, instance.StartedBy);
            runtime.Db.ProcessTasks.Add(task);
            if (data.ChildInstanceId is { } childInstanceId)
            {
                var child = await runtime.Db.ProcessInstances.FindAsync([childInstanceId], cancellationToken);
                child?.LinkToParentTask(task.Id);
            }
            return task.Id;
        }
    }

    // ---- subprocesses ---------------------------------------------------------------------------

    public async Task<SubprocessResult> StartSubprocessAsync(
        ActivityContext parentContext,
        string processCode,
        IReadOnlyDictionary<string, object?> inputs,
        CancellationToken cancellationToken)
    {
        var definition = await DefinitionByCodeAsync(processCode, cancellationToken);
        if (definition is null)
        {
            return new SubprocessResult(string.Empty, null, false, new Dictionary<string, object?>(), $"Process '{processCode}' does not exist.");
        }
        var child = await StartAsync(
            definition,
            inputs,
            parentContext.BusinessKey,
            parentContext.PlantId,
            parentContext.InstanceId,
            null,
            parentContext.Actor,
            parentContext.SubprocessDepth + 1,
            cancellationToken);
        if (child.Status == ProcessInstanceStatus.Failed)
        {
            return new SubprocessResult(child.Number, child.Id, false, new Dictionary<string, object?>(), $"Subprocess {child.Number} failed: {child.ErrorMessage}");
        }
        var childGraph = (await DefinitionAsync(child.ProcessDefinitionId, cancellationToken)).GetVersion(child.VersionNumber).Graph();
        var outputs = child.Status == ProcessInstanceStatus.Completed ? OutputsOf(child.Variables(), childGraph) : new Dictionary<string, object?>();
        return new SubprocessResult(child.Number, child.Id, child.Status == ProcessInstanceStatus.Completed, outputs, null);
    }

    // ---- launcher for other modules -------------------------------------------------------------

    public async Task<string> LaunchAsync(ProcessLaunchRequest request, CancellationToken cancellationToken = default)
    {
        var definition = await DefinitionByCodeAsync(request.ProcessCode, cancellationToken)
            ?? throw new DomainException($"Process '{request.ProcessCode}' does not exist.");
        // Only the facts the process declares as inputs are passed on; the others are ignored.
        var graph = (definition.ActiveVersion ?? throw new DomainException($"Process {definition.Code} has no released version.")).Graph();
        var inputs = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var variable in graph.Variables.Where(variable =>
            variable.Direction is ProcessVariableDirection.Input or ProcessVariableDirection.InputOutput))
        {
            if (request.Inputs.TryGetValue(variable.Name, out var value) && value is not null)
            {
                inputs[variable.Name] = value;
            }
        }
        var instance = await StartAsync(
            definition,
            inputs,
            request.BusinessKey,
            request.PlantId,
            null,
            null,
            DefaultActor,
            0,
            cancellationToken);
        return instance.Number;
    }

    // ---- events ---------------------------------------------------------------------------------

    public async Task<int> PublishEventAsync(
        string eventName,
        string? correlationKey,
        IReadOnlyDictionary<string, object?> data,
        CancellationToken cancellationToken = default)
    {
        var name = Guard.Required(eventName, "Event name", 100).ToLowerInvariant();
        var actor = DefaultActor;
        var eventVariables = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["event.name"] = name };
        if (correlationKey is not null)
        {
            eventVariables["event.key"] = correlationKey;
        }
        foreach (var (key, value) in data)
        {
            eventVariables[$"event.{key}"] = value;
        }
        var affected = 0;

        var waitingTasks = await dbContext.ProcessTasks
            .Where(task => task.Status == ProcessTaskStatus.Open && task.Kind == ProcessTaskKind.Event && task.EventName == name)
            .ToListAsync(cancellationToken);
        foreach (var task in waitingTasks.Where(task => task.CorrelationKey is null || task.CorrelationKey == correlationKey))
        {
            task.CompleteBySystem("received", null, clock.UtcNow, actor);
            await ResumeAfterTaskAsync(task, eventVariables, actor, 0, cancellationToken);
            affected++;
        }

        var triggers = await dbContext.ProcessTriggers
            .Where(trigger => trigger.IsActive && trigger.Kind == ProcessTriggerKind.Event && trigger.EventName == name)
            .ToListAsync(cancellationToken);
        foreach (var trigger in triggers)
        {
            if (trigger.ConditionExpression is not null)
            {
                var scope = new ExpressionScope(clock.UtcNow, eventVariables);
                if (!ExpressionValues.AsCondition(ExpressionEvaluator.Evaluate(trigger.ConditionExpression, scope), "trigger"))
                {
                    continue;
                }
            }
            if (await StartFromTriggerAsync(trigger, correlationKey, actor, cancellationToken))
            {
                affected++;
            }
        }
        return affected;
    }

    /// <summary>Starts the trigger's process. A failure is recorded on the trigger and does not stop other triggers.</summary>
    public async Task<bool> StartFromTriggerAsync(
        ProcessTrigger trigger,
        string? businessKey,
        string actor,
        CancellationToken cancellationToken)
    {
        try
        {
            var definition = await DefinitionAsync(trigger.ProcessDefinitionId, cancellationToken);
            var inputs = trigger.InputJson is null ? new Dictionary<string, object?>() : ProcessVariables.FromJson(trigger.InputJson);
            var instance = await StartAsync(definition, inputs, businessKey, null, null, trigger.Id, actor, 0, cancellationToken);
            trigger.RecordRun(clock.UtcNow, $"Started {instance.Number}: {instance.Status}");
            return true;
        }
        catch (Exception exception) when (exception is DomainException or NotFoundException)
        {
            trigger.RecordRun(clock.UtcNow, $"Not started: {exception.Message}");
            return false;
        }
    }
}
