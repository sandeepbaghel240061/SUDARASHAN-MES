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
    IReadOnlyList<EdgeConnectionDefinition> Connections);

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
    bool IsUrgent);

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
    IReadOnlyList<EdgeCommandResult> CommandResults);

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
    IReadOnlyList<EdgeWriteCommand> WriteCommands);

/// <summary>A value (engineering units) to write. Not executed after ExpiresAtUtc.</summary>
public sealed record EdgeWriteCommand(
    Guid CommandId,
    Guid ConnectionId,
    Guid TagId,
    string Value,
    DateTimeOffset ExpiresAtUtc);
