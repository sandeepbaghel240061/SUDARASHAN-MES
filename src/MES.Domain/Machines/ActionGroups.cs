using MES.Domain.Common;

namespace MES.Domain.Machines;

/// <summary>What an action does when its action group runs.</summary>
public enum ActionType
{
    /// <summary>Appends one line, built from a format with point macros, to a text file in the log directory.</summary>
    LogToFile = 1,
    /// <summary>Starts a published business process (workflow) and passes point values as its inputs.</summary>
    InvokeProcess = 2,
    /// <summary>Writes values, calculated by formulas, to writable machine points.</summary>
    WriteTags = 3,
    /// <summary>Raises an Andon call for a machine.</summary>
    RaiseAndon = 4,
}

/// <summary>The event that made an action group run.</summary>
public enum ActionTrigger
{
    Startup = 1,
    Shutdown = 2,
    /// <summary>The configuration of the gateway was refreshed from the MES.</summary>
    Refresh = 3,
    Interval = 4,
    PointChange = 5,
    /// <summary>A person ran the group on purpose (test run).</summary>
    Manual = 6,
}

public enum ActionExecutionStatus
{
    /// <summary>Waiting in the queue (or waiting for the next attempt after a failure).</summary>
    Pending = 1,
    Running = 2,
    Succeeded = 3,
    /// <summary>Failed on every allowed attempt.</summary>
    Failed = 4,
    /// <summary>Not carried out: expired in the queue, cancelled by a person, or its action was removed.</summary>
    Abandoned = 5,
}

/// <summary>Values of an action group that can be changed.</summary>
public sealed record ActionGroupSettings(
    string Code,
    string Name,
    string? Comment,
    bool IsEnabled,
    bool ExecuteOnStartup,
    bool ExecuteOnShutdown,
    bool ExecuteOnRefresh,
    int? IntervalSeconds,
    string? IntervalCondition,
    bool ExecuteOnPointChange,
    string? ChangeCondition);

/// <summary>A point that belongs to an action group, and whether a change of its value triggers the group.</summary>
public sealed record ActionGroupPointSettings(Guid TagId, bool IsTrigger);

/// <summary>Values of an action.</summary>
public sealed record ActionSettings(
    string Code,
    string Name,
    string? Comment,
    int Sequence,
    ActionType Type,
    string? SynchronizationQueue,
    bool IsPersistent,
    int MaximumAttempts,
    int RetryDelaySeconds,
    bool IsEnabled,
    string ParametersJson);

/// <summary>
/// An action group (aggregate root) of an edge gateway. It watches a set of points and runs its actions in sequence
/// when it is triggered: at start-up or shut-down of the integrator, after a configuration refresh, on an interval
/// (optionally only while a condition is true), or when a trigger point changes (optionally filtered by a condition).
/// Several triggers can be combined on one group.
/// </summary>
public class ActionGroup : TenantEntity
{
    public const int MinimumIntervalSeconds = 1;
    public const int MaximumIntervalSeconds = 86_400;

    private readonly List<ActionGroupPoint> _points = [];
    private readonly List<ActionDefinition> _actions = [];

    private ActionGroup() { }

    public ActionGroup(Guid edgeGatewayId, ActionGroupSettings settings)
    {
        EdgeGatewayId = edgeGatewayId;
        Code = Guard.Code(settings.Code);
        Update(settings);
    }

    public Guid EdgeGatewayId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Comment { get; private set; }
    public bool IsEnabled { get; private set; } = true;
    public bool ExecuteOnStartup { get; private set; }
    public bool ExecuteOnShutdown { get; private set; }
    public bool ExecuteOnRefresh { get; private set; }
    /// <summary>Run every this many seconds. Null when the group does not run on an interval.</summary>
    public int? IntervalSeconds { get; private set; }
    /// <summary>Formula that must be true for an interval run to happen. Null means always.</summary>
    public string? IntervalCondition { get; private set; }
    public bool ExecuteOnPointChange { get; private set; }
    /// <summary>Formula that must be true for a point-change run to happen. Null means always.</summary>
    public string? ChangeCondition { get; private set; }

    public IReadOnlyList<ActionGroupPoint> Points => _points;
    public IReadOnlyList<ActionDefinition> Actions => _actions;

    public void Update(ActionGroupSettings settings)
    {
        Name = Guard.Required(settings.Name, "Name", 200);
        Comment = Guard.Optional(settings.Comment, "Comment", 1000);
        IsEnabled = settings.IsEnabled;
        ExecuteOnStartup = settings.ExecuteOnStartup;
        ExecuteOnShutdown = settings.ExecuteOnShutdown;
        ExecuteOnRefresh = settings.ExecuteOnRefresh;
        if (settings.IntervalSeconds is { } intervalSeconds)
        {
            if (intervalSeconds < MinimumIntervalSeconds || intervalSeconds > MaximumIntervalSeconds)
            {
                throw new DomainException(
                    $"The interval must be between {MinimumIntervalSeconds} and {MaximumIntervalSeconds} seconds.");
            }
        }
        IntervalSeconds = settings.IntervalSeconds;
        IntervalCondition = Guard.Optional(settings.IntervalCondition, "Interval condition", 1000);
        if (IntervalSeconds is null && IntervalCondition is not null)
        {
            throw new DomainException("An interval condition needs an interval.");
        }
        ExecuteOnPointChange = settings.ExecuteOnPointChange;
        ChangeCondition = Guard.Optional(settings.ChangeCondition, "Change condition", 1000);
        if (!ExecuteOnPointChange && ChangeCondition is not null)
        {
            throw new DomainException("A change condition needs 'run on point change' to be switched on.");
        }
    }

    public bool HasAnyTrigger =>
        ExecuteOnStartup || ExecuteOnShutdown || ExecuteOnRefresh || IntervalSeconds is not null || ExecuteOnPointChange;

    /// <summary>Replaces the point list. At least one trigger point is needed when the group runs on point change.</summary>
    public void SetPoints(IReadOnlyList<ActionGroupPointSettings> pointSettings)
    {
        var seenTagIds = new HashSet<Guid>();
        foreach (var pointSetting in pointSettings)
        {
            if (!seenTagIds.Add(pointSetting.TagId))
            {
                throw new DomainException("A point can be added to an action group only once.");
            }
        }
        if (ExecuteOnPointChange && !pointSettings.Any(pointSetting => pointSetting.IsTrigger))
        {
            throw new DomainException("A group that runs on point change needs at least one trigger point.");
        }

        // Keep the rows of points that stay, remove the others and add the new ones.
        var pointsToRemove = new List<ActionGroupPoint>();
        foreach (var existingPoint in _points)
        {
            var stays = pointSettings.FirstOrDefault(pointSetting => pointSetting.TagId == existingPoint.TagId);
            if (stays is null)
            {
                pointsToRemove.Add(existingPoint);
            }
            else
            {
                existingPoint.SetTrigger(stays.IsTrigger);
            }
        }
        foreach (var pointToRemove in pointsToRemove)
        {
            _points.Remove(pointToRemove);
        }
        foreach (var pointSetting in pointSettings)
        {
            if (!_points.Any(existingPoint => existingPoint.TagId == pointSetting.TagId))
            {
                _points.Add(new ActionGroupPoint(Id, pointSetting.TagId, pointSetting.IsTrigger));
            }
        }
    }

    public ActionDefinition AddAction(ActionSettings settings)
    {
        var action = new ActionDefinition(Id);
        _actions.Add(action);
        try
        {
            ApplyAction(action, settings);
        }
        catch
        {
            _actions.Remove(action);
            throw;
        }
        return action;
    }

    public ActionDefinition UpdateAction(Guid actionId, ActionSettings settings)
    {
        var action = GetAction(actionId);
        ApplyAction(action, settings);
        return action;
    }

    public void RemoveAction(Guid actionId)
    {
        _actions.Remove(GetAction(actionId));
    }

    public ActionDefinition GetAction(Guid actionId)
    {
        foreach (var action in _actions)
        {
            if (action.Id == actionId)
            {
                return action;
            }
        }
        throw new DomainException($"Action {actionId} does not belong to action group {Code}.");
    }

    private void ApplyAction(ActionDefinition action, ActionSettings settings)
    {
        var code = Guard.Code(settings.Code, "Action code");
        foreach (var otherAction in _actions)
        {
            if (otherAction != action && otherAction.Code == code)
            {
                throw new DomainException($"Action code {code} is already used in action group {Code}.");
            }
        }
        if (settings.MaximumAttempts < 1 || settings.MaximumAttempts > ActionDefinition.MaximumAttemptsLimit)
        {
            throw new DomainException(
                $"Attempts must be between 1 and {ActionDefinition.MaximumAttemptsLimit}.");
        }
        if (settings.RetryDelaySeconds < 0 || settings.RetryDelaySeconds > 3600)
        {
            throw new DomainException("The retry delay must be between 0 and 3600 seconds.");
        }
        action.Apply(
            code,
            Guard.Required(settings.Name, "Action name", 200),
            Guard.Optional(settings.Comment, "Comment", 1000),
            settings.Sequence,
            settings.Type,
            NormalizeQueueName(settings.SynchronizationQueue),
            settings.IsPersistent,
            settings.MaximumAttempts,
            settings.RetryDelaySeconds,
            settings.IsEnabled,
            Guard.Required(settings.ParametersJson, "Action parameters", 4000));
    }

    private static string? NormalizeQueueName(string? queueName)
    {
        var trimmed = Guard.Optional(queueName, "Synchronization queue", 50);
        if (trimmed is null)
        {
            return null;
        }
        return trimmed.ToUpperInvariant();
    }
}

public class ActionGroupPoint : AuditableEntity
{
    private ActionGroupPoint() { }

    internal ActionGroupPoint(Guid actionGroupId, Guid tagId, bool isTrigger)
    {
        ActionGroupId = actionGroupId;
        TagId = tagId;
        IsTrigger = isTrigger;
    }

    public Guid ActionGroupId { get; private set; }
    public Guid TagId { get; private set; }
    /// <summary>A change of this point's value runs the group (when the group runs on point change).</summary>
    public bool IsTrigger { get; private set; }

    internal void SetTrigger(bool isTrigger)
    {
        IsTrigger = isTrigger;
    }
}

public class ActionDefinition : AuditableEntity
{
    public const int MaximumAttemptsLimit = 20;

    private ActionDefinition() { }

    internal ActionDefinition(Guid actionGroupId)
    {
        ActionGroupId = actionGroupId;
    }

    public Guid ActionGroupId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Comment { get; private set; }
    /// <summary>Actions of one group run in ascending sequence.</summary>
    public int Sequence { get; private set; }
    public ActionType Type { get; private set; }
    /// <summary>
    /// Actions with the same queue name (in any group of the tenant) run one at a time in the order they were
    /// raised. Without a queue name the action runs independently of other actions.
    /// </summary>
    public string? SynchronizationQueue { get; private set; }
    /// <summary>
    /// Persistent actions wait in the queue however long it takes. Other actions are dropped when they have waited
    /// longer than the configured expiry (for example while the processor was stopped).
    /// </summary>
    public bool IsPersistent { get; private set; }
    public int MaximumAttempts { get; private set; } = 1;
    public int RetryDelaySeconds { get; private set; }
    public bool IsEnabled { get; private set; } = true;
    /// <summary>Settings of the action type, as JSON (see the parameter records in the machine integration module).</summary>
    public string ParametersJson { get; private set; } = "{}";

    /// <summary>Stores the parameters after they were checked and normalized by the integrator service.</summary>
    public void SetNormalizedParameters(string parametersJson)
    {
        ParametersJson = Guard.Required(parametersJson, "Action parameters", 4000);
    }

    internal void Apply(
        string code,
        string name,
        string? comment,
        int sequence,
        ActionType type,
        string? synchronizationQueue,
        bool isPersistent,
        int maximumAttempts,
        int retryDelaySeconds,
        bool isEnabled,
        string parametersJson)
    {
        Code = code;
        Name = name;
        Comment = comment;
        Sequence = sequence;
        Type = type;
        SynchronizationQueue = synchronizationQueue;
        IsPersistent = isPersistent;
        MaximumAttempts = maximumAttempts;
        RetryDelaySeconds = retryDelaySeconds;
        IsEnabled = isEnabled;
        ParametersJson = parametersJson;
    }
}

/// <summary>
/// One run of one action, created when its group was triggered. It carries a snapshot of the group's point values
/// taken at trigger time, so a retry works on the same data. It is the queue, the log and the monitoring record at
/// once. Finished rows older than the retention period move to the historical database (ODS).
/// </summary>
public class ActionExecution : Entity, ITenantScoped, IRuntimeRecord
{
    private ActionExecution() { }

    public ActionExecution(
        Guid edgeGatewayId,
        Guid actionGroupId,
        Guid actionId,
        string actionCode,
        string groupCode,
        int sequence,
        ActionTrigger trigger,
        Guid? triggerTagId,
        string? queueName,
        bool isPersistent,
        int maximumAttempts,
        string snapshotJson,
        DateTimeOffset createdAtUtc)
    {
        EdgeGatewayId = edgeGatewayId;
        ActionGroupId = actionGroupId;
        ActionId = actionId;
        ActionCode = actionCode;
        GroupCode = groupCode;
        Sequence = sequence;
        Trigger = trigger;
        TriggerTagId = triggerTagId;
        QueueName = queueName;
        IsPersistent = isPersistent;
        MaximumAttempts = maximumAttempts;
        SnapshotJson = snapshotJson;
        CreatedAtUtc = createdAtUtc;
        NextAttemptAtUtc = createdAtUtc;
        Status = ActionExecutionStatus.Pending;
    }

    /// <summary>
    /// A finished run that was carried out by a Machine Integrator client (edge gateway). The run keeps the id the
    /// client gave it, so a report that is sent twice is recognised.
    /// </summary>
    public static ActionExecution FromEdgeReport(
        Guid runId,
        Guid edgeGatewayId,
        Guid actionGroupId,
        Guid actionId,
        string actionCode,
        string groupCode,
        int sequence,
        ActionTrigger trigger,
        Guid? triggerTagId,
        string? queueName,
        bool isPersistent,
        int maximumAttempts,
        string snapshotJson,
        ActionExecutionStatus finalStatus,
        int attempts,
        DateTimeOffset createdAtUtc,
        DateTimeOffset? startedAtUtc,
        DateTimeOffset completedAtUtc,
        string? error,
        string? result)
    {
        if (finalStatus is not (ActionExecutionStatus.Succeeded or ActionExecutionStatus.Failed or ActionExecutionStatus.Abandoned))
        {
            throw new DomainException("A reported run must be finished.");
        }
        var execution = new ActionExecution(
            edgeGatewayId,
            actionGroupId,
            actionId,
            actionCode,
            groupCode,
            sequence,
            trigger,
            triggerTagId,
            queueName,
            isPersistent,
            maximumAttempts,
            snapshotJson,
            createdAtUtc);
        execution.Id = runId;
        execution.Status = finalStatus;
        execution.Attempts = Math.Max(0, attempts);
        execution.StartedAtUtc = startedAtUtc;
        execution.CompletedAtUtc = completedAtUtc;
        execution.Error = EdgeGatewayStatus.Truncate(error, 1000);
        execution.Result = EdgeGatewayStatus.Truncate(result, 500);
        return execution;
    }

    public Guid TenantId { get; set; }
    public Guid EdgeGatewayId { get; private set; }
    public Guid ActionGroupId { get; private set; }
    public Guid ActionId { get; private set; }
    public string ActionCode { get; private set; } = default!;
    public string GroupCode { get; private set; } = default!;
    /// <summary>Sequence of the action in its group; runs of one trigger are processed in this order.</summary>
    public int Sequence { get; private set; }
    public ActionTrigger Trigger { get; private set; }
    public Guid? TriggerTagId { get; private set; }
    public string? QueueName { get; private set; }
    public bool IsPersistent { get; private set; }
    public int MaximumAttempts { get; private set; }
    public string SnapshotJson { get; private set; } = "{}";
    public ActionExecutionStatus Status { get; private set; }
    public int Attempts { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset NextAttemptAtUtc { get; private set; }
    public DateTimeOffset? StartedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public string? Error { get; private set; }
    /// <summary>Short outcome text of the last successful attempt (for example the process instance number).</summary>
    public string? Result { get; private set; }

    public bool IsFinished => Status is ActionExecutionStatus.Succeeded or ActionExecutionStatus.Failed
        or ActionExecutionStatus.Abandoned;

    public void Start(DateTimeOffset atUtc)
    {
        Status = ActionExecutionStatus.Running;
        Attempts = Attempts + 1;
        StartedAtUtc = atUtc;
    }

    public void Succeed(DateTimeOffset atUtc, string? result)
    {
        Status = ActionExecutionStatus.Succeeded;
        CompletedAtUtc = atUtc;
        Error = null;
        Result = EdgeGatewayStatus.Truncate(result, 500);
    }

    /// <summary>Records a failed attempt. The action is tried again later unless all attempts were used.</summary>
    public void Fail(DateTimeOffset atUtc, string error, int retryDelaySeconds)
    {
        Error = EdgeGatewayStatus.Truncate(error, 1000);
        if (Attempts >= MaximumAttempts)
        {
            Status = ActionExecutionStatus.Failed;
            CompletedAtUtc = atUtc;
            return;
        }
        Status = ActionExecutionStatus.Pending;
        NextAttemptAtUtc = atUtc.AddSeconds(retryDelaySeconds);
    }

    public void Abandon(DateTimeOffset atUtc, string reason)
    {
        Status = ActionExecutionStatus.Abandoned;
        CompletedAtUtc = atUtc;
        Error = EdgeGatewayStatus.Truncate(reason, 1000);
    }

    /// <summary>Puts a failed or abandoned run back in the queue with a fresh set of attempts.</summary>
    public void Requeue(DateTimeOffset atUtc)
    {
        Status = ActionExecutionStatus.Pending;
        Attempts = 0;
        NextAttemptAtUtc = atUtc;
        CompletedAtUtc = null;
        StartedAtUtc = null;
        Error = null;
    }
}

/// <summary>Run-time bookkeeping of an action group (same id as the group).</summary>
public class ActionGroupState : Entity, ITenantScoped, IRuntimeRecord
{
    private ActionGroupState() { }

    public ActionGroupState(Guid actionGroupId)
    {
        Id = actionGroupId;
    }

    public Guid TenantId { get; set; }
    public DateTimeOffset? LastIntervalCheckUtc { get; private set; }
    public DateTimeOffset? LastTriggeredAtUtc { get; private set; }
    public ActionTrigger? LastTrigger { get; private set; }
    public long TriggerCount { get; private set; }
    /// <summary>How often a trigger fired but the condition was false, so nothing ran.</summary>
    public long ConditionFalseCount { get; private set; }
    public string? LastConditionError { get; private set; }

    public void IntervalChecked(DateTimeOffset atUtc)
    {
        LastIntervalCheckUtc = atUtc;
    }

    public void Triggered(DateTimeOffset atUtc, ActionTrigger trigger)
    {
        LastTriggeredAtUtc = atUtc;
        LastTrigger = trigger;
        TriggerCount = TriggerCount + 1;
        LastConditionError = null;
    }

    public void ConditionWasFalse()
    {
        ConditionFalseCount = ConditionFalseCount + 1;
    }

    public void ConditionFailed(string error)
    {
        LastConditionError = EdgeGatewayStatus.Truncate(error, 500);
    }
}
