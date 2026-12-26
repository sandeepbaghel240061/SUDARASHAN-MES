using MES.Domain.Machines;

namespace MES.MachineIntegration.Edge;

// Messages exchanged between an edge gateway and the MES (REST, JSON). The gateway authenticates every request with
// the header "X-Gateway-Key: <gateway id>.<secret>". Versioned with the API (/api/v1/edge).

/// <summary>HTTP header that carries the gateway key.</summary>
public static class EdgeProtocol
{
    public const string KeyHeader = "X-Gateway-Key";
    public const string ConfigurationPath = "api/v1/edge/configuration";
    public const string UploadPath = "api/v1/edge/upload";
}

/// <summary>Everything a gateway needs to run its connections (remote configuration).</summary>
public sealed record EdgeConfigurationDocument(
    Guid GatewayId,
    string GatewayCode,
    bool IsEnabled,
    int ConfigurationVersion,
    bool AllowSimulation,
    EdgeTransferSettings Transfer,
    IReadOnlyList<EdgeConnectionDefinition> Connections,
    /// <summary>Where the action groups of the gateway run. Only <c>Edge</c> makes the client run them.</summary>
    IntegratorExecutionMode IntegratorMode = IntegratorExecutionMode.Server,
    /// <summary>The action groups for the Machine Integrator client (empty unless the mode is Edge).</summary>
    IReadOnlyList<EdgeActionGroupDefinition>? ActionGroups = null);

/// <summary>An action group as the Machine Integrator client runs it.</summary>
public sealed record EdgeActionGroupDefinition(
    Guid GroupId,
    string Code,
    bool ExecuteOnStartup,
    bool ExecuteOnShutdown,
    bool ExecuteOnRefresh,
    int? IntervalSeconds,
    string? IntervalCondition,
    bool ExecuteOnPointChange,
    string? ChangeCondition,
    IReadOnlyList<EdgeActionPoint> Points,
    IReadOnlyList<EdgeActionDefinition> Actions);

/// <summary>A point of an action group, with the alias the formulas use.</summary>
public sealed record EdgeActionPoint(Guid TagId, string Alias, TagDataType DataType, bool IsTrigger);

public sealed record EdgeActionDefinition(
    Guid ActionId,
    string Code,
    int Sequence,
    ActionType Type,
    string? SynchronizationQueue,
    bool IsPersistent,
    int MaximumAttempts,
    int RetryDelaySeconds,
    string ParametersJson);

public sealed record EdgeTransferSettings(
    int UploadIntervalMilliseconds,
    int MaximumSamplesPerUpload,
    int ConfigurationCheckSeconds);

public sealed record EdgeConnectionDefinition(
    Guid ConnectionId,
    Guid MachineId,
    string Code,
    string MachineCode,
    MachineProtocol Protocol,
    string Endpoint,
    int? Port,
    string? OptionsJson,
    int PollingIntervalMilliseconds,
    int TimeoutMilliseconds,
    int ReconnectMinimumSeconds,
    int ReconnectMaximumSeconds,
    IReadOnlyList<EdgeTagDefinition> Tags);

/// <summary>A tag as the gateway sees it. The gateway converts raw values to engineering values and back.</summary>
public sealed record EdgeTagDefinition(
    Guid TagId,
    string Code,
    string Address,
    TagDataType DataType,
    TagAccess Access,
    decimal ScaleFactor,
    decimal Offset,
    decimal Deadband,
    /// <summary>Forward changes at once instead of waiting for the next upload (handshake triggers).</summary>
    bool IsUrgent,
    /// <summary>The point group of the tag (part of the alias used by action groups).</summary>
    string? PointGroup = null);

/// <summary>A batch of buffered values and the gateway's current health. BatchId makes retries idempotent.</summary>
public sealed record EdgeUpload(
    Guid BatchId,
    string? AgentVersion,
    string? HostName,
    int ConfigurationVersion,
    long BufferedSampleCount,
    long DroppedSampleCount,
    DateTimeOffset? OldestBufferedSampleUtc,
    IReadOnlyList<EdgeSample> Samples,
    IReadOnlyList<EdgeConnectionReport> Connections,
    IReadOnlyList<EdgeCommandResult> CommandResults,
    /// <summary>Finished action runs of the Machine Integrator client, for the history and monitor screens.</summary>
    IReadOnlyList<EdgeActionRunReport>? ActionRuns = null,
    /// <summary>Actions the client cannot carry out next to the machines (process, Andon); the MES runs them.</summary>
    IReadOnlyList<EdgeForwardedAction>? ForwardedActions = null);

/// <summary>A finished run of an action group action, carried out by the Machine Integrator client.</summary>
public sealed record EdgeActionRunReport(
    Guid RunId,
    Guid GroupId,
    Guid ActionId,
    string GroupCode,
    string ActionCode,
    int Sequence,
    ActionTrigger Trigger,
    Guid? TriggerTagId,
    string? QueueName,
    bool IsPersistent,
    int MaximumAttempts,
    string SnapshotJson,
    ActionExecutionStatus Status,
    int Attempts,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset CompletedAtUtc,
    string? Error,
    string? Result);

/// <summary>An action for the MES to carry out for the client. RunId makes a repeated request idempotent.</summary>
public sealed record EdgeForwardedAction(
    Guid RunId,
    Guid GroupId,
    Guid ActionId,
    int Sequence,
    ActionTrigger Trigger,
    Guid? TriggerTagId,
    string? QueueName,
    bool IsPersistent,
    int MaximumAttempts,
    string SnapshotJson,
    DateTimeOffset CreatedAtUtc);

public sealed record EdgeForwardedActionResult(Guid RunId, bool Succeeded, string? Error, string? Result);

/// <summary>One tag value in engineering units, with the time it was read at the machine.</summary>
public sealed record EdgeSample(Guid TagId, string Value, TagQuality Quality, DateTimeOffset TimestampUtc);

public sealed record EdgeConnectionReport(
    Guid ConnectionId,
    ConnectionState State,
    string? Error,
    int ReconnectCount,
    DateTimeOffset AtUtc);

public sealed record EdgeCommandResult(Guid CommandId, bool Succeeded, string? Error, DateTimeOffset AtUtc);

public sealed record EdgeUploadResponse(
    bool WasDuplicate,
    int ConfigurationVersion,
    IReadOnlyList<EdgeWriteCommand> WriteCommands,
    IReadOnlyList<EdgeForwardedActionResult>? ForwardedResults = null);

/// <summary>A value (engineering units) to write. Not executed after ExpiresAtUtc.</summary>
public sealed record EdgeWriteCommand(
    Guid CommandId,
    Guid ConnectionId,
    Guid TagId,
    string Value,
    DateTimeOffset ExpiresAtUtc);
