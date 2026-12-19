using System.Text.Json;
using MES.Domain.Common;

namespace MES.Domain.ProcessEngine;

/// <summary>A point of execution in a running process. Parallel branches have one token each.</summary>
public sealed class ProcessToken
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..12];
    /// <summary>The step this token is about to execute (or waits in).</summary>
    public string NodeId { get; set; } = string.Empty;
    /// <summary>The connection the token arrived through (needed by joins).</summary>
    public string? ArrivedThroughEdgeId { get; set; }
    /// <summary>Set while the step waits for a task (approval, input, timer, event, subprocess).</summary>
    public Guid? WaitingTaskId { get; set; }
    /// <summary>Failed attempts of the current step.</summary>
    public int FailedAttempts { get; set; }
    /// <summary>When the task completed: the outcome the step ends with (for example "approved").</summary>
    public string? ResumeOutcome { get; set; }
    /// <summary>The value (scan, input) of the completed task.</summary>
    public string? ResumeValue { get; set; }
    /// <summary>The step is executed again when the task completes (retry after a failure, polling).</summary>
    public bool ExecuteAgainOnResume { get; set; }
}

/// <summary>Where the tokens of an instance are, which joins have partial arrivals and how often loops ran.</summary>
public sealed class ProcessExecutionState
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public List<ProcessToken> Tokens { get; set; } = [];
    /// <summary>Per joining parallel gateway: the incoming connections already arrived.</summary>
    public Dictionary<string, List<string>> JoinArrivals { get; set; } = [];
    public Dictionary<string, int> LoopCounters { get; set; } = [];
    /// <summary>Set when a Stop or Abandon step ended the whole process: other paths were dropped.</summary>
    public bool EndedByStopStep { get; set; }
    /// <summary>Set by an Abandon step: the process ends as cancelled with this reason.</summary>
    public string? AbandonReason { get; set; }

    public static ProcessExecutionState FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new ProcessExecutionState();
        }
        return JsonSerializer.Deserialize<ProcessExecutionState>(json, SerializerOptions) ?? new ProcessExecutionState();
    }

    public string ToJson() => JsonSerializer.Serialize(this, SerializerOptions);
}

/// <summary>
/// One run of a released process version. It holds the variables and the execution state, and moves through
/// Running → Waiting ⇄ Running → Completed, or ends Failed (retry possible) or Cancelled. Instances are
/// numbered PI-yyyy-00001. The steps it ran are kept as <see cref="ProcessStepRecord"/>s.
/// </summary>
public class ProcessInstance : Entity, ITenantScoped, IVersioned
{
    private ProcessInstance() { }

    public ProcessInstance(
        string number,
        ProcessDefinition definition,
        ProcessDefinitionVersion version,
        string? businessKey,
        Guid? plantId,
        Guid? parentInstanceId,
        Guid? parentTaskId,
        Guid? triggerId,
        DateTimeOffset now,
        string actor)
    {
        if (version.Status == ProcessVersionStatus.Draft)
        {
            throw new DomainException($"Version {version.VersionNumber} of process {definition.Code} is a draft; release it first.");
        }
        Number = Guard.Code(number, "Instance number");
        ProcessDefinitionId = definition.Id;
        ProcessCode = definition.Code;
        ProcessName = definition.Name;
        ProcessDefinitionVersionId = version.Id;
        VersionNumber = version.VersionNumber;
        BusinessKey = Guard.Optional(businessKey, "Business key", 200);
        PlantId = plantId ?? definition.PlantId;
        ParentInstanceId = parentInstanceId;
        ParentTaskId = parentTaskId;
        TriggerId = triggerId;
        Status = ProcessInstanceStatus.Running;
        StartedBy = Guard.Required(actor, "Started by", 256);
        StartedAtUtc = now;
        LastActivityAtUtc = now;
        VariablesJson = "{}";
        StateJson = new ProcessExecutionState().ToJson();
    }

    public Guid TenantId { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public string Number { get; private set; } = default!;
    public Guid ProcessDefinitionId { get; private set; }
    public string ProcessCode { get; private set; } = default!;
    public string ProcessName { get; private set; } = default!;
    public Guid ProcessDefinitionVersionId { get; private set; }
    public int VersionNumber { get; private set; }
    public ProcessInstanceStatus Status { get; private set; }
    /// <summary>What the instance is about, for example an order number or serial number.</summary>
    public string? BusinessKey { get; private set; }
    public Guid? PlantId { get; private set; }
    public Guid? ParentInstanceId { get; private set; }
    /// <summary>The subprocess task of the parent that waits for this instance.</summary>
    public Guid? ParentTaskId { get; private set; }
    public Guid? TriggerId { get; private set; }
    public string VariablesJson { get; private set; } = default!;
    public string StateJson { get; private set; } = default!;
    public string StartedBy { get; private set; } = default!;
    public DateTimeOffset StartedAtUtc { get; private set; }
    public DateTimeOffset LastActivityAtUtc { get; private set; }
    public DateTimeOffset? FinishedAtUtc { get; private set; }
    public string? ErrorMessage { get; private set; }
    public string? FailedNodeId { get; private set; }
    public int StepCount { get; private set; }
    public string? CancelledBy { get; private set; }
    public string? CancelReason { get; private set; }

    public bool IsFinished => Status is ProcessInstanceStatus.Completed or ProcessInstanceStatus.Cancelled;

    public Dictionary<string, object?> Variables() => ProcessVariables.FromJson(VariablesJson);

    public ProcessExecutionState State() => ProcessExecutionState.FromJson(StateJson);

    /// <summary>Stores the result of an execution run.</summary>
    public void Apply(
        IReadOnlyDictionary<string, object?> variables,
        ProcessExecutionState state,
        ProcessInstanceStatus status,
        int stepsExecuted,
        string? errorMessage,
        string? failedNodeId,
        DateTimeOffset now)
    {
        if (IsFinished)
        {
            throw new DomainException($"Process instance {Number} is {Status}.");
        }
        VariablesJson = ProcessVariables.ToJson(variables);
        StateJson = state.ToJson();
        Status = status;
        StepCount += stepsExecuted;
        LastActivityAtUtc = now;
        ErrorMessage = errorMessage is { Length: > 2000 } ? errorMessage[..2000] : errorMessage;
        FailedNodeId = failedNodeId;
        if (status is ProcessInstanceStatus.Completed)
        {
            FinishedAtUtc = now;
        }
    }

    public void EnsureCanRun()
    {
        if (Status is ProcessInstanceStatus.Running or ProcessInstanceStatus.Waiting)
        {
            return;
        }
        throw new DomainException($"Process instance {Number} is {Status}.");
    }

    public void Cancel(string reason, DateTimeOffset now, string actor)
    {
        if (IsFinished)
        {
            throw new DomainException($"Process instance {Number} is already {Status}.");
        }
        CancelReason = Guard.Required(reason, "Reason", 500);
        CancelledBy = actor;
        Status = ProcessInstanceStatus.Cancelled;
        FinishedAtUtc = now;
        LastActivityAtUtc = now;
    }

    /// <summary>Links a subprocess instance to the task of its parent that waits for it.</summary>
    public void LinkToParentTask(Guid parentTaskId)
    {
        ParentTaskId = parentTaskId;
    }

    public void Suspend(DateTimeOffset now)
    {
        if (Status is not (ProcessInstanceStatus.Running or ProcessInstanceStatus.Waiting))
        {
            throw new DomainException($"Process instance {Number} is {Status} and cannot be suspended.");
        }
        Status = ProcessInstanceStatus.Suspended;
        LastActivityAtUtc = now;
    }

    /// <summary>Lets a suspended or failed instance run again. A failed step is executed again.</summary>
    public void Reactivate(DateTimeOffset now)
    {
        if (Status is not (ProcessInstanceStatus.Suspended or ProcessInstanceStatus.Failed))
        {
            throw new DomainException($"Process instance {Number} is {Status}; only suspended or failed instances can be resumed.");
        }
        Status = ProcessInstanceStatus.Running;
        ErrorMessage = null;
        FailedNodeId = null;
        LastActivityAtUtc = now;
    }
}

/// <summary>One executed step of an instance: the immutable execution history (also used by the debugger).</summary>
public class ProcessStepRecord : Entity, ITenantScoped
{
    private ProcessStepRecord() { }

    public ProcessStepRecord(
        Guid processInstanceId,
        int sequence,
        ProcessNode node,
        ProcessStepOutcome outcome,
        string? outcomeName,
        string? message,
        string? variablesJson,
        int attempt,
        DateTimeOffset startedAtUtc,
        DateTimeOffset finishedAtUtc,
        string actor)
    {
        ProcessInstanceId = processInstanceId;
        Sequence = sequence;
        NodeId = node.Id;
        NodeName = Truncate(string.IsNullOrWhiteSpace(node.Name) ? node.Id : node.Name, 200)!;
        ActivityType = Truncate(node.Type, 100)!;
        Outcome = outcome;
        OutcomeName = Truncate(outcomeName, 100);
        Message = Truncate(message, 2000);
        VariablesJson = variablesJson;
        Attempt = attempt;
        StartedAtUtc = startedAtUtc;
        FinishedAtUtc = finishedAtUtc;
        Actor = Truncate(actor, 256)!;
    }

    public Guid TenantId { get; set; }
    public Guid ProcessInstanceId { get; private set; }
    public int Sequence { get; private set; }
    public string NodeId { get; private set; } = default!;
    public string NodeName { get; private set; } = default!;
    public string ActivityType { get; private set; } = default!;
    public ProcessStepOutcome Outcome { get; private set; }
    public string? OutcomeName { get; private set; }
    public string? Message { get; private set; }
    /// <summary>The variables after the step (for the variable inspector).</summary>
    public string? VariablesJson { get; private set; }
    public int Attempt { get; private set; }
    public DateTimeOffset StartedAtUtc { get; private set; }
    public DateTimeOffset FinishedAtUtc { get; private set; }
    public string Actor { get; private set; } = default!;

    private static string? Truncate(string? text, int maximumLength)
    {
        return text is { } value && value.Length > maximumLength ? value[..maximumLength] : text;
    }
}
