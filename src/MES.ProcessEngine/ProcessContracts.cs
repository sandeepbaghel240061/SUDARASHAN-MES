using MES.Domain.ProcessEngine;
using MES.ProcessEngine.Activities;

namespace MES.ProcessEngine;

// ---- design -----------------------------------------------------------------------------------

public sealed record ProcessVersionSummaryDto(
    int VersionNumber,
    ProcessVersionStatus Status,
    string? ChangeNote,
    string LastEditedBy,
    string? ReleasedBy,
    DateTimeOffset? ReleasedAtUtc,
    string? ReleaseNote,
    bool IsActive);

public sealed record ProcessDefinitionDto(
    Guid Id,
    Guid Version,
    string Code,
    string Name,
    string? Description,
    string? Category,
    bool IsTemplate,
    Guid? PlantId,
    bool IsActive,
    int? ActiveVersionNumber,
    int LatestVersionNumber,
    bool HasDraft,
    IReadOnlyList<ProcessVersionSummaryDto> Versions);

public sealed record ProcessDefinitionFilter(string? Search, bool? IsTemplate, string? Category, bool IncludeInactive);

public sealed record CreateProcessRequest(
    string Code,
    string Name,
    string? Description,
    string? Category,
    bool IsTemplate,
    Guid? PlantId,
    /// <summary>Copy the design of the active (or latest) version of this process (for example a template); empty: a new design with start and end.</summary>
    string? CopyFromProcessCode,
    string? GraphJson);

public sealed record UpdateProcessRequest(
    string Name,
    string? Description,
    string? Category,
    bool IsTemplate,
    Guid? PlantId,
    Guid Version);

public sealed record ProcessGraphDto(
    string ProcessCode,
    int VersionNumber,
    ProcessVersionStatus Status,
    string GraphJson,
    string? ChangeNote,
    string LastEditedBy,
    Guid DefinitionVersion);

public sealed record SaveGraphRequest(string GraphJson, string? ChangeNote, Guid DefinitionVersion);

public sealed record GraphIssueDto(string Severity, string? NodeId, string Message);

public sealed record ValidationResultDto(bool IsValid, IReadOnlyList<GraphIssueDto> Issues);

public sealed record ReleaseRequest(string? ReleaseNote);

public sealed record RollbackRequest(string Reason);

public sealed record CreateDraftRequest(int? FromVersionNumber, string? ChangeNote);

public sealed record ActivitySettingDto(
    string Name,
    string Label,
    string Kind,
    bool IsRequired,
    string? Help,
    IReadOnlyList<string>? Choices,
    string? DefaultValue);

public sealed record ActivityDescriptorDto(
    string Type,
    string DisplayName,
    string Category,
    string Description,
    string Icon,
    IReadOnlyList<ActivitySettingDto> Settings,
    IReadOnlyList<string> Outcomes,
    bool IsExecutable,
    string? NotExecutableReason,
    bool IsCustom);

public sealed record ExpressionFunctionDto(string Name, string Usage, string Description);

public sealed record ExpressionCheckRequest(string Expression);

public sealed record ExpressionCheckDto(bool IsValid, string? Error, IReadOnlyList<string> Variables);

public sealed record ProcessTriggerDto(
    Guid Id,
    Guid Version,
    Guid ProcessDefinitionId,
    string ProcessCode,
    ProcessTriggerKind Kind,
    int? IntervalMinutes,
    string? DailyAtUtc,
    string? EventName,
    string? ConditionExpression,
    string? InputJson,
    bool IsActive,
    DateTimeOffset? NextRunAtUtc,
    DateTimeOffset? LastRunAtUtc,
    string? LastResult);

public sealed record TriggerRequest(
    ProcessTriggerKind Kind,
    int? IntervalMinutes,
    string? DailyAtUtc,
    string? EventName,
    string? ConditionExpression,
    string? InputJson);

// ---- simulation and debugging -----------------------------------------------------------------

public sealed record SimulateRequest(
    string GraphJson,
    /// <summary>Input variables, as text.</summary>
    Dictionary<string, string>? Inputs,
    /// <summary>
    /// What the tester answers at a step, by step id: "approved" / "rejected" for approvals and operations, the
    /// scanned or entered value for inputs and scans, the value read for machine reads and handshakes, the body
    /// for API calls, "received" or "timeout" for event waits.
    /// </summary>
    Dictionary<string, string>? StepValues,
    IReadOnlyList<string>? Breakpoints,
    /// <summary>Debugging: stop after every step.</summary>
    bool StepByStep,
    /// <summary>Debugging: continue a paused session (the state returned by the previous call).</summary>
    DebugSessionDto? Session,
    /// <summary>Conditional breakpoints by step id: pause only when the expression is true (the step must also be in Breakpoints).</summary>
    Dictionary<string, string>? BreakpointConditions = null);

/// <summary>The state of a paused debug session; the client sends it back to continue.</summary>
public sealed record DebugSessionDto(
    string StateJson,
    string VariablesJson,
    string PausedAtNodeId,
    DateTimeOffset VirtualNowUtc,
    int NextSequence);

public sealed record SimulatedStepDto(
    int Sequence,
    string NodeId,
    string NodeName,
    string ActivityType,
    string Outcome,
    string? OutcomeName,
    string? Message,
    string? VariablesJson,
    int Attempt);

public sealed record SimulationResultDto(
    ProcessInstanceStatus Status,
    IReadOnlyList<SimulatedStepDto> Steps,
    string VariablesJson,
    string? ErrorMessage,
    string? FailedNodeId,
    string? PausedAtNodeId,
    DebugSessionDto? Session,
    IReadOnlyList<GraphIssueDto> Issues);

// ---- execution --------------------------------------------------------------------------------

public sealed record StartProcessRequest(
    string ProcessCode,
    string? BusinessKey,
    Guid? PlantId,
    Dictionary<string, string>? Inputs);

public sealed record ProcessInstanceDto(
    Guid Id,
    string Number,
    string ProcessCode,
    string ProcessName,
    int VersionNumber,
    ProcessInstanceStatus Status,
    string? BusinessKey,
    Guid? PlantId,
    Guid? ParentInstanceId,
    string StartedBy,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset LastActivityAtUtc,
    DateTimeOffset? FinishedAtUtc,
    string? ErrorMessage,
    string? FailedNodeId,
    int StepCount,
    IReadOnlyList<string> WaitingAtNodeIds);

public sealed record ProcessInstanceDetailDto(
    ProcessInstanceDto Instance,
    string GraphJson,
    string VariablesJson,
    IReadOnlyList<ProcessStepDto> Steps,
    IReadOnlyList<ProcessTaskDto> Tasks,
    bool StepsAreFromArchive);

public sealed record ProcessStepDto(
    int Sequence,
    string NodeId,
    string NodeName,
    string ActivityType,
    string Outcome,
    string? OutcomeName,
    string? Message,
    int Attempt,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset FinishedAtUtc,
    string Actor);

public sealed record InstanceFilter(
    string? ProcessCode,
    ProcessInstanceStatus? Status,
    string? BusinessKey,
    DateTimeOffset? FromUtc,
    int Take);

public sealed record CancelInstanceRequest(string Reason);

public sealed record ProcessTaskDto(
    Guid Id,
    Guid ProcessInstanceId,
    string InstanceNumber,
    string NodeId,
    ProcessTaskKind Kind,
    ProcessTaskStatus Status,
    string Title,
    string? Instructions,
    string? AssignedRole,
    string? InputVariable,
    string? InputPattern,
    DateTimeOffset? DueAtUtc,
    bool IsOverdue,
    DateTimeOffset CreatedAtUtc,
    string? EventName,
    string? CorrelationKey,
    string? Outcome,
    string? ResultValue,
    string? Comment,
    string? CompletedBy,
    DateTimeOffset? CompletedAtUtc);

public sealed record TaskFilter(bool MineOnly, ProcessTaskStatus? Status, ProcessTaskKind? Kind, Guid? ProcessInstanceId, int Take);

public sealed record DecideTaskRequest(bool Approve, string? Comment);

public sealed record SubmitInputRequest(string Value, string? Comment);

public sealed record PublishEventRequest(string EventName, string? CorrelationKey, Dictionary<string, string>? Data);

public sealed record PublishEventResultDto(int InstancesAffected);

public sealed record ProcessDashboardDto(
    int Running,
    int Waiting,
    int Failed,
    int Suspended,
    int CompletedToday,
    int OpenTasks,
    int OverdueTasks,
    IReadOnlyList<ProcessInstanceDto> RecentFailures);

internal static class ProcessMapping
{
    public static ActivityDescriptorDto ToDto(ActivityDescriptor descriptor)
    {
        return new ActivityDescriptorDto(
            descriptor.Type,
            descriptor.DisplayName,
            descriptor.Category,
            descriptor.Description,
            descriptor.Icon,
            descriptor.Settings
                .Select(setting => new ActivitySettingDto(
                    setting.Name,
                    setting.Label,
                    setting.Kind.ToString(),
                    setting.IsRequired,
                    setting.Help,
                    setting.Choices,
                    setting.DefaultValue))
                .ToList(),
            descriptor.Outcomes,
            descriptor.IsExecutable,
            descriptor.NotExecutableReason,
            descriptor.IsCustom);
    }
}
