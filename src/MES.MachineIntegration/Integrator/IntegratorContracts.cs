using MES.Domain.Machines;

namespace MES.MachineIntegration.Integrator;

// ---- configuration -----------------------------------------------------------------------------

public sealed record ActionGroupPointRequest(Guid TagId, bool IsTrigger);

public sealed record ActionGroupRequest(
    Guid EdgeGatewayId,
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
    string? ChangeCondition,
    IReadOnlyList<ActionGroupPointRequest> Points,
    Guid? Version = null);

public sealed record ActionRequest(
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

public sealed record ActionGroupPointDto(
    Guid TagId,
    string Alias,
    string ConnectionCode,
    string TagCode,
    TagDataType DataType,
    bool IsTrigger);

public sealed record ActionDto(
    Guid Id,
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

public sealed record ActionGroupSummaryDto(
    Guid Id,
    string Code,
    string Name,
    Guid EdgeGatewayId,
    string GatewayCode,
    bool IsEnabled,
    string Triggers,
    int PointCount,
    int ActionCount,
    DateTimeOffset? LastTriggeredAtUtc,
    long TriggerCount,
    int PendingCount,
    int FailedCount);

public sealed record ActionGroupDto(
    ActionGroupSummaryDto Summary,
    string? Comment,
    bool ExecuteOnStartup,
    bool ExecuteOnShutdown,
    bool ExecuteOnRefresh,
    int? IntervalSeconds,
    string? IntervalCondition,
    bool ExecuteOnPointChange,
    string? ChangeCondition,
    IReadOnlyList<ActionGroupPointDto> Points,
    IReadOnlyList<ActionDto> Actions,
    ActionTrigger? LastTrigger,
    long ConditionFalseCount,
    string? LastConditionError,
    Guid Version);

/// <summary>A point that can be added to an action group of a gateway.</summary>
public sealed record PointOptionDto(
    Guid TagId,
    string Alias,
    string ConnectionCode,
    string TagCode,
    string Name,
    TagDataType DataType,
    TagAccess Access,
    bool IsEnabled);

public sealed record TestFormulaRequest(Guid EdgeGatewayId, string Formula, Dictionary<string, string>? Overrides = null);

public sealed record TestFormulaResult(
    bool IsValid,
    string? Error,
    string? Result,
    string? ResultType,
    IReadOnlyList<string> PointAliases,
    IReadOnlyList<TestedPointDto> Points);

public sealed record TestedPointDto(string Alias, string? Value, TagQuality? Quality, bool Found, bool WasOverridden);

/// <summary>An action group configuration that can be exported from one gateway and imported into another.</summary>
public sealed record ActionGroupExportDocument(
    int FormatVersion,
    string GatewayCode,
    DateTimeOffset ExportedAtUtc,
    IReadOnlyList<ExportedActionGroup> ActionGroups);

public sealed record ExportedActionGroup(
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
    string? ChangeCondition,
    IReadOnlyList<ExportedPoint> Points,
    IReadOnlyList<ActionRequest> Actions);

public sealed record ExportedPoint(string Alias, bool IsTrigger);

public sealed record ImportActionGroupsResult(
    int Imported,
    int Skipped,
    IReadOnlyList<string> Messages);

// ---- monitoring --------------------------------------------------------------------------------

public sealed record ActionExecutionDto(
    Guid Id,
    Guid ActionGroupId,
    string GroupCode,
    Guid ActionId,
    string ActionCode,
    ActionTrigger Trigger,
    string? QueueName,
    bool IsPersistent,
    ActionExecutionStatus Status,
    int Attempts,
    int MaximumAttempts,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset NextAttemptAtUtc,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? Error,
    string? Result);

public sealed record ActionExecutionFilter(
    Guid? ActionGroupId = null,
    Guid? GatewayId = null,
    ActionExecutionStatus? Status = null,
    int Take = 200);

/// <summary>One node of the integrator tree: gateway, connection (data source), point group, point, action group, action.</summary>
public sealed record IntegratorNodeDto(
    string Kind,
    Guid Id,
    string Label,
    string? Detail,
    string Status,
    IReadOnlyList<IntegratorNodeDto> Children);

public sealed record IntegratorSummaryDto(
    int ActionGroupCount,
    int EnabledActionGroupCount,
    int PendingExecutionCount,
    int RunningExecutionCount,
    int FailedLastDayCount,
    int SucceededLastDayCount,
    DateTimeOffset? OldestPendingAtUtc);

/// <summary>Count of action runs in one status, for the queue overview.</summary>
public sealed record ActionQueueStatusCountDto(ActionExecutionStatus Status, int Count);

/// <summary>Waiting and running runs of one synchronization queue (an empty name is the unqueued runs).</summary>
public sealed record ActionQueueDepthDto(
    string QueueName,
    int PendingCount,
    int RunningCount,
    DateTimeOffset? OldestPendingAtUtc);

/// <summary>Counts of action runs for one action group.</summary>
public sealed record ActionGroupQueueCountDto(
    Guid ActionGroupId,
    string GroupCode,
    int PendingCount,
    int FailedCount);

/// <summary>Overview of the action queue: totals per status, per queue and per group, and the newest run.</summary>
public sealed record ActionQueueStatisticsDto(
    int TotalCount,
    IReadOnlyList<ActionQueueStatusCountDto> ByStatus,
    IReadOnlyList<ActionQueueDepthDto> ByQueue,
    IReadOnlyList<ActionGroupQueueCountDto> ByGroup,
    ActionExecutionDto? LastAdded);

/// <summary>Which runs a bulk retry or a purge applies to.</summary>
public sealed record ActionQueueScope(
    Guid? ActionGroupId = null,
    Guid? GatewayId = null,
    string? QueueName = null);

/// <summary>Removes runs from the queue. Finished runs are removed once older than the given age.</summary>
public sealed record PurgeActionQueueRequest(
    Guid? ActionGroupId = null,
    Guid? GatewayId = null,
    string? QueueName = null,
    bool IncludeFinished = true,
    bool IncludePending = false,
    int FinishedOlderThanMinutes = 0);

public sealed record ActionQueueBulkResultDto(int AffectedCount);

public enum IntegratorEventStatus
{
    Ok = 1,
    Info = 2,
    Error = 3,
}

/// <summary>One line of the event log of an action group: what happened to a run, and when.</summary>
public sealed record IntegratorEventDto(
    DateTimeOffset TimestampUtc,
    IntegratorEventStatus Status,
    string Event,
    string GroupCode,
    string ActionCode,
    string Description,
    Guid RunId);

public sealed record IntegratorEventFilter(
    Guid? ActionGroupId = null,
    Guid? GatewayId = null,
    IntegratorEventStatus? Status = null,
    string? Text = null,
    DateTimeOffset? FromUtc = null,
    DateTimeOffset? ToUtc = null,
    bool OldestFirst = false,
    int Take = 200);
