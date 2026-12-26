using MES.Domain.Machines;

namespace MES.MachineIntegration.Services;

// ---- configuration -----------------------------------------------------------------------------

public sealed record ProtocolDto(
    MachineProtocol Protocol,
    string Name,
    bool IsImplemented,
    bool IsSimulation,
    bool IsAllowed,
    string EndpointHelp,
    string AddressHelp);

public sealed record GatewayRequest(
    Guid PlantId,
    string Code,
    string Name,
    string? Description,
    Guid? Version = null,
    IntegratorExecutionMode IntegratorMode = IntegratorExecutionMode.Server);

public sealed record GatewayDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    Guid PlantId,
    string PlantCode,
    bool IsEnabled,
    bool HasKey,
    DateTimeOffset? KeyIssuedAtUtc,
    int ConfigurationVersion,
    int? ReportedConfigurationVersion,
    DateTimeOffset? LastSeenAtUtc,
    bool IsOnline,
    string? AgentVersion,
    string? HostName,
    long BufferedSampleCount,
    long DroppedSampleCount,
    DateTimeOffset? OldestBufferedSampleUtc,
    int ConnectionCount,
    Guid Version,
    IntegratorExecutionMode IntegratorMode = IntegratorExecutionMode.Server);

/// <summary>A newly issued gateway key. It is shown once and only its hash is stored.</summary>
public sealed record GatewayKeyDto(Guid GatewayId, string GatewayCode, string Key, string Instructions);

public sealed record ConnectionRequest(
    Guid MachineId,
    Guid EdgeGatewayId,
    string Code,
    string Name,
    MachineProtocol Protocol,
    string Endpoint,
    int? Port = null,
    string? OptionsJson = null,
    int PollingIntervalMilliseconds = 1000,
    int TimeoutMilliseconds = 3000,
    int ReconnectMinimumSeconds = 2,
    int ReconnectMaximumSeconds = 60,
    bool AutoReportProduction = false,
    Guid? Version = null);

public sealed record ConnectionSummaryDto(
    Guid Id,
    string Code,
    string Name,
    Guid MachineId,
    string MachineCode,
    string MachineName,
    Guid EdgeGatewayId,
    string GatewayCode,
    MachineProtocol Protocol,
    string Endpoint,
    int? Port,
    bool IsEnabled,
    bool AutoReportProduction,
    ConnectionState State,
    DateTimeOffset? StateSinceUtc,
    DateTimeOffset? LastDataAtUtc,
    string? LastError,
    int ReconnectCount,
    int TagCount);

public sealed record TagRequest(
    string Code,
    string Name,
    string Address,
    TagDataType DataType,
    TagAccess Access = TagAccess.Read,
    SignalRole Role = SignalRole.None,
    decimal ScaleFactor = 1,
    decimal Offset = 0,
    decimal Deadband = 0,
    string? EngineeringUnit = null,
    bool IsHistorized = false,
    bool IsEnabled = true,
    string? PointGroup = null);

public sealed record TagDto(
    Guid Id,
    string Code,
    string Name,
    string Address,
    TagDataType DataType,
    TagAccess Access,
    SignalRole Role,
    decimal ScaleFactor,
    decimal Offset,
    decimal Deadband,
    string? EngineeringUnit,
    bool IsHistorized,
    bool IsEnabled,
    string? Value,
    TagQuality? Quality,
    DateTimeOffset? ValueTimestampUtc,
    string? PointGroup = null);

public sealed record AlarmRuleRequest(
    string Code,
    Guid TagId,
    AlarmCondition Condition,
    string Threshold,
    AlarmSeverity Severity,
    string Message,
    bool RaiseAndon = false,
    AndonCategory AndonCategory = AndonCategory.Maintenance,
    bool IsEnabled = true);

public sealed record AlarmRuleDto(
    Guid Id,
    string Code,
    Guid TagId,
    string TagCode,
    AlarmCondition Condition,
    string Threshold,
    AlarmSeverity Severity,
    string Message,
    bool RaiseAndon,
    AndonCategory AndonCategory,
    bool IsEnabled);

public sealed record HandshakeRequest(
    string Code,
    Guid TriggerTagId,
    string TriggerValue,
    HandshakeAction Action,
    Guid AcknowledgeTagId,
    string SuccessValue,
    string FailureValue,
    bool IsEnabled = true);

public sealed record HandshakeDto(
    Guid Id,
    string Code,
    Guid TriggerTagId,
    string TriggerTagCode,
    string TriggerValue,
    HandshakeAction Action,
    Guid AcknowledgeTagId,
    string AcknowledgeTagCode,
    string SuccessValue,
    string FailureValue,
    bool IsEnabled);

public sealed record ConnectionDto(
    ConnectionSummaryDto Summary,
    string? OptionsJson,
    int PollingIntervalMilliseconds,
    int TimeoutMilliseconds,
    int ReconnectMinimumSeconds,
    int ReconnectMaximumSeconds,
    IReadOnlyList<TagDto> Tags,
    IReadOnlyList<AlarmRuleDto> AlarmRules,
    IReadOnlyList<HandshakeDto> Handshakes,
    Guid Version);

public sealed record MachineOptionDto(Guid Id, string Code, string Name, Guid WorkCenterId, string WorkCenterCode, Guid PlantId);

// ---- monitoring --------------------------------------------------------------------------------

public sealed record MachineOverviewDto(
    Guid MachineId,
    string Code,
    string Name,
    Guid WorkCenterId,
    string WorkCenterCode,
    Guid PlantId,
    Guid? ProductionLineId,
    MachineState State,
    DateTimeOffset? StateSinceUtc,
    bool IsConnected,
    bool HasConnection,
    decimal? LastCycleTimeSeconds,
    int ActiveAlarmCount,
    AlarmSeverity? HighestActiveSeverity,
    string? RunningOrderNumber,
    int? RunningOperationNumber,
    DateTimeOffset? LastDataAtUtc);

public sealed record TagValueDto(
    Guid TagId,
    Guid ConnectionId,
    string Code,
    string Name,
    string? Value,
    decimal? NumericValue,
    TagQuality? Quality,
    DateTimeOffset? SourceTimestampUtc,
    string? EngineeringUnit,
    SignalRole Role,
    bool IsWritable,
    bool IsHistorized);

public sealed record TagHistoryPointDto(DateTimeOffset TimestampUtc, string Value, decimal? NumericValue, TagQuality Quality);

public sealed record MachineAlarmDto(
    Guid Id,
    Guid MachineId,
    string MachineCode,
    string Code,
    string Message,
    AlarmSeverity Severity,
    string TriggerValue,
    DateTimeOffset RaisedAtUtc,
    DateTimeOffset? ClearedAtUtc,
    DateTimeOffset? AcknowledgedAtUtc,
    string? AcknowledgedBy,
    Guid? AndonCallId);

public sealed record MachineEventDto(
    Guid Id,
    Guid MachineId,
    string MachineCode,
    MachineEventKind Kind,
    string Message,
    DateTimeOffset OccurredAtUtc);

public sealed record StatePeriodDto(MachineState State, DateTimeOffset StartUtc, DateTimeOffset? EndUtc, double Minutes);

public sealed record MachineDetailDto(
    MachineOverviewDto Overview,
    IReadOnlyList<ConnectionSummaryDto> Connections,
    IReadOnlyList<TagValueDto> Values,
    IReadOnlyList<MachineAlarmDto> ActiveAlarms,
    IReadOnlyList<MachineEventDto> RecentEvents,
    IReadOnlyList<StatePeriodDto> StateHistory,
    IReadOnlyList<WriteCommandDto> RecentWrites);

public sealed record WriteTagRequest(string Value, string Reason);

public sealed record WriteCommandDto(
    Guid Id,
    Guid TagId,
    string TagCode,
    string Value,
    string Reason,
    WriteCommandStatus Status,
    string RequestedBy,
    DateTimeOffset RequestedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? Error);

public sealed record AlarmFilter(Guid? MachineId = null, bool ActiveOnly = false, int Take = 200);

// ---- Andon -------------------------------------------------------------------------------------

public sealed record RaiseAndonRequest(
    AndonCategory Category,
    string Message,
    Guid? PlantId = null,
    Guid? ProductionLineId = null,
    Guid? WorkCenterId = null,
    Guid? MachineId = null);

public sealed record ResolveAndonRequest(string Resolution);

public sealed record AndonCallDto(
    Guid Id,
    string Number,
    Guid PlantId,
    string PlantCode,
    Guid? ProductionLineId,
    string? LineCode,
    Guid? WorkCenterId,
    string? WorkCenterCode,
    Guid? MachineId,
    string? MachineCode,
    AndonCategory Category,
    AndonSource Source,
    string Message,
    AndonStatus Status,
    int EscalationLevel,
    string RaisedBy,
    DateTimeOffset RaisedAtUtc,
    string? AcknowledgedBy,
    DateTimeOffset? AcknowledgedAtUtc,
    string? ResolvedBy,
    DateTimeOffset? ResolvedAtUtc,
    string? Resolution,
    double ResponseMinutes,
    Guid Version);

public sealed record AndonFilter(Guid? PlantId = null, Guid? ProductionLineId = null, bool OpenOnly = true, int Take = 200);

public sealed record AndonRuleRequest(
    Guid? PlantId,
    AndonCategory Category,
    int Level,
    int AfterMinutes,
    string RoleName,
    bool NotifyByEmail,
    bool IsActive = true);

public sealed record AndonRuleDto(
    Guid Id,
    Guid? PlantId,
    string? PlantCode,
    AndonCategory Category,
    int Level,
    int AfterMinutes,
    string RoleName,
    bool NotifyByEmail,
    bool IsActive);

/// <summary>One work center on the Andon board, for the current shift (or the last 8 hours without a shift).</summary>
public sealed record AndonStationDto(
    Guid WorkCenterId,
    string Code,
    string Name,
    MachineState State,
    IReadOnlyList<MachineOverviewDto> Machines,
    decimal TargetQuantity,
    decimal GoodQuantity,
    decimal ScrapQuantity,
    double DowntimeMinutes,
    decimal? LastCycleTimeSeconds,
    decimal? StandardCycleTimeSeconds,
    double? TaktTimeSeconds,
    double Availability,
    double Performance,
    double Quality,
    double Oee,
    string? RunningOrderNumber,
    int OpenCallCount);

public sealed record AndonBoardDto(
    Guid ProductionLineId,
    string LineCode,
    string LineName,
    Guid PlantId,
    string? ShiftName,
    DateTimeOffset PeriodStartUtc,
    DateTimeOffset PeriodEndUtc,
    decimal TargetQuantity,
    decimal GoodQuantity,
    decimal ScrapQuantity,
    double DowntimeMinutes,
    double Oee,
    IReadOnlyList<AndonStationDto> Stations,
    IReadOnlyList<AndonCallDto> OpenCalls);

public sealed record LineOptionDto(Guid Id, string Code, string Name, Guid PlantId, string PlantCode);
