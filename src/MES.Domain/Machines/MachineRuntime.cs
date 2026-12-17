using MES.Domain.Common;

namespace MES.Domain.Machines;

/// <summary>Last contact and health reported by an edge gateway (one row per gateway, same id).</summary>
public class EdgeGatewayStatus : Entity, ITenantScoped, IRuntimeRecord
{
    private EdgeGatewayStatus() { }

    public EdgeGatewayStatus(Guid edgeGatewayId)
    {
        Id = edgeGatewayId;
    }

    public Guid TenantId { get; set; }
    public DateTimeOffset? LastSeenAtUtc { get; private set; }
    public string? AgentVersion { get; private set; }
    public string? HostName { get; private set; }
    public int ReportedConfigurationVersion { get; private set; }
    /// <summary>Values waiting in the gateway's local buffer when it last reported.</summary>
    public long BufferedSampleCount { get; private set; }
    /// <summary>Values the gateway discarded because its buffer was full (since it started).</summary>
    public long DroppedSampleCount { get; private set; }
    public DateTimeOffset? OldestBufferedSampleUtc { get; private set; }

    public void RecordContact(
        DateTimeOffset atUtc,
        string? agentVersion,
        string? hostName,
        int configurationVersion,
        long bufferedSampleCount,
        long droppedSampleCount,
        DateTimeOffset? oldestBufferedSampleUtc)
    {
        LastSeenAtUtc = atUtc;
        AgentVersion = Truncate(agentVersion, 50);
        HostName = Truncate(hostName, 200);
        ReportedConfigurationVersion = configurationVersion;
        BufferedSampleCount = Math.Max(0, bufferedSampleCount);
        DroppedSampleCount = Math.Max(0, droppedSampleCount);
        OldestBufferedSampleUtc = oldestBufferedSampleUtc;
    }

    internal static string? Truncate(string? text, int maximumLength)
    {
        if (text is null)
        {
            return null;
        }
        if (text.Length <= maximumLength)
        {
            return text;
        }
        return text[..maximumLength];
    }
}

/// <summary>Communication state of a machine connection as reported by its gateway (same id as the connection).</summary>
public class ConnectionStatus : Entity, ITenantScoped, IRuntimeRecord
{
    private ConnectionStatus() { }

    public ConnectionStatus(Guid connectionId, Guid machineId)
    {
        Id = connectionId;
        MachineId = machineId;
    }

    public Guid TenantId { get; set; }
    public Guid MachineId { get; private set; }
    public ConnectionState State { get; private set; } = ConnectionState.Unknown;
    public DateTimeOffset? StateSinceUtc { get; private set; }
    public DateTimeOffset? LastConnectedAtUtc { get; private set; }
    public DateTimeOffset? LastDataAtUtc { get; private set; }
    public string? LastError { get; private set; }
    public int ReconnectCount { get; private set; }

    /// <summary>Applies a reported state. Returns true when the state changed.</summary>
    public bool Report(ConnectionState state, DateTimeOffset atUtc, string? error, int reconnectCount)
    {
        var changed = state != State;
        if (changed)
        {
            State = state;
            StateSinceUtc = atUtc;
        }
        if (state == ConnectionState.Connected)
        {
            LastConnectedAtUtc = atUtc;
        }
        LastError = EdgeGatewayStatus.Truncate(error, 1000);
        ReconnectCount = Math.Max(0, reconnectCount);
        return changed;
    }

    public void DataReceived(DateTimeOffset atUtc)
    {
        if (LastDataAtUtc is null || atUtc > LastDataAtUtc)
        {
            LastDataAtUtc = atUtc;
        }
    }
}

/// <summary>Latest value of a tag (same id as the tag).</summary>
public class TagSnapshot : Entity, ITenantScoped, IRuntimeRecord
{
    private TagSnapshot() { }

    public TagSnapshot(Guid tagId, Guid connectionId, Guid machineId)
    {
        Id = tagId;
        ConnectionId = connectionId;
        MachineId = machineId;
    }

    public Guid TenantId { get; set; }
    public Guid ConnectionId { get; private set; }
    public Guid MachineId { get; private set; }
    public string? Value { get; private set; }
    public decimal? NumericValue { get; private set; }
    public TagQuality Quality { get; private set; } = TagQuality.Bad;
    public DateTimeOffset? SourceTimestampUtc { get; private set; }
    public DateTimeOffset? ReceivedAtUtc { get; private set; }

    /// <summary>Stores a newer value. Older values (late arrivals from a buffer) are ignored; returns false then.</summary>
    public bool Update(string value, TagQuality quality, DateTimeOffset sourceTimestampUtc, DateTimeOffset receivedAtUtc)
    {
        if (SourceTimestampUtc is { } currentTimestamp && sourceTimestampUtc < currentTimestamp)
        {
            return false;
        }
        Value = EdgeGatewayStatus.Truncate(value, 1000);
        NumericValue = SignalProcessing.ParseNumber(value);
        Quality = quality;
        SourceTimestampUtc = sourceTimestampUtc;
        ReceivedAtUtc = receivedAtUtc;
        return true;
    }
}

/// <summary>One historical value of a historized tag.</summary>
public class TagSample : Entity, ITenantScoped, IRuntimeRecord
{
    private TagSample() { }

    public TagSample(Guid tagId, Guid machineId, string value, TagQuality quality, DateTimeOffset timestampUtc)
    {
        TagId = tagId;
        MachineId = machineId;
        Value = EdgeGatewayStatus.Truncate(value, 1000) ?? string.Empty;
        NumericValue = SignalProcessing.ParseNumber(value);
        Quality = quality;
        TimestampUtc = timestampUtc;
    }

    public Guid TenantId { get; set; }
    public Guid TagId { get; private set; }
    public Guid MachineId { get; private set; }
    public string Value { get; private set; } = default!;
    public decimal? NumericValue { get; private set; }
    public TagQuality Quality { get; private set; }
    public DateTimeOffset TimestampUtc { get; private set; }
}

/// <summary>Current state of a machine (same id as the machine) and the signals it was derived from.</summary>
public class MachineStatus : Entity, ITenantScoped, IRuntimeRecord
{
    private MachineStatus() { }

    public MachineStatus(Guid machineId)
    {
        Id = machineId;
    }

    public Guid TenantId { get; set; }
    public MachineState State { get; private set; } = MachineState.Unknown;
    public DateTimeOffset? StateSinceUtc { get; private set; }
    public bool IsConnected { get; private set; }
    public bool? IsRunning { get; private set; }
    public bool? HasFault { get; private set; }
    public bool? IsInSetup { get; private set; }
    public decimal? LastCycleTimeSeconds { get; private set; }
    public DateTimeOffset? LastCycleAtUtc { get; private set; }

    public void SetConnected(bool isConnected)
    {
        IsConnected = isConnected;
    }

    public void SetSignal(SignalRole role, bool value)
    {
        switch (role)
        {
            case SignalRole.Running:
                IsRunning = value;
                break;
            case SignalRole.Fault:
                HasFault = value;
                break;
            case SignalRole.Setup:
                IsInSetup = value;
                break;
        }
    }

    public void RecordCycle(decimal cycleTimeSeconds, DateTimeOffset atUtc)
    {
        LastCycleTimeSeconds = cycleTimeSeconds;
        LastCycleAtUtc = atUtc;
    }

    /// <summary>Recomputes the state. Returns the previous state when it changed, otherwise null.</summary>
    public MachineState? Recompute(DateTimeOffset atUtc)
    {
        var newState = SignalProcessing.DeriveState(IsConnected, IsRunning, HasFault, IsInSetup);
        if (newState == State && StateSinceUtc is not null)
        {
            return null;
        }
        var previousState = State;
        State = newState;
        StateSinceUtc = atUtc;
        return previousState;
    }
}

/// <summary>A period during which a machine was in one state (the basis for downtime and availability).</summary>
public class MachineStateRecord : Entity, ITenantScoped, IRuntimeRecord
{
    private MachineStateRecord() { }

    public MachineStateRecord(Guid machineId, MachineState state, DateTimeOffset startUtc)
    {
        MachineId = machineId;
        State = state;
        StartUtc = startUtc;
    }

    public Guid TenantId { get; set; }
    public Guid MachineId { get; private set; }
    public MachineState State { get; private set; }
    public DateTimeOffset StartUtc { get; private set; }
    public DateTimeOffset? EndUtc { get; private set; }

    public void Close(DateTimeOffset endUtc)
    {
        if (EndUtc is not null)
        {
            return;
        }
        if (endUtc < StartUtc)
        {
            endUtc = StartUtc;
        }
        EndUtc = endUtc;
    }

    /// <summary>Minutes of this period that fall inside [fromUtc, toUtc]; an open period runs until toUtc.</summary>
    public double MinutesWithin(DateTimeOffset fromUtc, DateTimeOffset toUtc)
    {
        var periodStart = StartUtc > fromUtc ? StartUtc : fromUtc;
        var periodEndValue = EndUtc ?? toUtc;
        var periodEnd = periodEndValue < toUtc ? periodEndValue : toUtc;
        if (periodEnd <= periodStart)
        {
            return 0;
        }
        return (periodEnd - periodStart).TotalMinutes;
    }
}

/// <summary>An occurrence of an alarm rule on a machine.</summary>
public class MachineAlarm : Entity, ITenantScoped, IRuntimeRecord
{
    private MachineAlarm() { }

    public MachineAlarm(AlarmRule alarmRule, Guid machineId, string triggerValue, DateTimeOffset raisedAtUtc)
    {
        AlarmRuleId = alarmRule.Id;
        ConnectionId = alarmRule.ConnectionId;
        MachineId = machineId;
        Code = alarmRule.Code;
        Message = alarmRule.Message;
        Severity = alarmRule.Severity;
        TriggerValue = EdgeGatewayStatus.Truncate(triggerValue, 100) ?? string.Empty;
        RaisedAtUtc = raisedAtUtc;
    }

    public Guid TenantId { get; set; }
    public Guid AlarmRuleId { get; private set; }
    public Guid ConnectionId { get; private set; }
    public Guid MachineId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Message { get; private set; } = default!;
    public AlarmSeverity Severity { get; private set; }
    public string TriggerValue { get; private set; } = default!;
    public DateTimeOffset RaisedAtUtc { get; private set; }
    public DateTimeOffset? ClearedAtUtc { get; private set; }
    public DateTimeOffset? AcknowledgedAtUtc { get; private set; }
    public string? AcknowledgedBy { get; private set; }
    public Guid? AndonCallId { get; private set; }

    public bool IsActive => ClearedAtUtc is null;

    public void Clear(DateTimeOffset atUtc)
    {
        if (ClearedAtUtc is null)
        {
            ClearedAtUtc = atUtc;
        }
    }

    public void Acknowledge(string actor, DateTimeOffset atUtc)
    {
        if (AcknowledgedAtUtc is not null)
        {
            throw new DomainException($"Alarm {Code} was already acknowledged by {AcknowledgedBy}.");
        }
        AcknowledgedBy = Guard.Required(actor, "Actor", 256);
        AcknowledgedAtUtc = atUtc;
    }

    public void LinkAndonCall(Guid andonCallId)
    {
        AndonCallId = andonCallId;
    }
}

/// <summary>Entry of the machine event log (connection changes, state changes, alarms, counts, handshakes, writes).</summary>
public class MachineEvent : Entity, ITenantScoped, IRuntimeRecord
{
    private MachineEvent() { }

    public MachineEvent(Guid machineId, Guid? connectionId, MachineEventKind kind, string message, DateTimeOffset occurredAtUtc)
    {
        MachineId = machineId;
        ConnectionId = connectionId;
        Kind = kind;
        Message = EdgeGatewayStatus.Truncate(message, 1000) ?? string.Empty;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid TenantId { get; set; }
    public Guid MachineId { get; private set; }
    public Guid? ConnectionId { get; private set; }
    public MachineEventKind Kind { get; private set; }
    public string Message { get; private set; } = default!;
    public DateTimeOffset OccurredAtUtc { get; private set; }
}

/// <summary>A value to write to a tag, queued for the gateway that runs the connection.</summary>
public class TagWriteCommand : Entity, ITenantScoped, IRuntimeRecord
{
    private TagWriteCommand() { }

    public TagWriteCommand(
        Guid edgeGatewayId,
        Guid connectionId,
        Guid machineId,
        Guid tagId,
        string value,
        string reason,
        string requestedBy,
        DateTimeOffset requestedAtUtc,
        TimeSpan timeToLive)
    {
        EdgeGatewayId = edgeGatewayId;
        ConnectionId = connectionId;
        MachineId = machineId;
        TagId = tagId;
        Value = Guard.Required(value, "Value", 1000);
        Reason = Guard.Required(reason, "Reason", 500);
        RequestedBy = Guard.Required(requestedBy, "Requested by", 256);
        RequestedAtUtc = requestedAtUtc;
        ExpiresAtUtc = requestedAtUtc + timeToLive;
        Status = WriteCommandStatus.Pending;
    }

    public Guid TenantId { get; set; }
    public Guid EdgeGatewayId { get; private set; }
    public Guid ConnectionId { get; private set; }
    public Guid MachineId { get; private set; }
    public Guid TagId { get; private set; }
    public string Value { get; private set; } = default!;
    public string Reason { get; private set; } = default!;
    public string RequestedBy { get; private set; } = default!;
    public DateTimeOffset RequestedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public WriteCommandStatus Status { get; private set; }
    public DateTimeOffset? SentAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public string? Error { get; private set; }

    public bool IsOpen => Status is WriteCommandStatus.Pending or WriteCommandStatus.Sent;

    public void MarkSent(DateTimeOffset atUtc)
    {
        if (Status == WriteCommandStatus.Pending)
        {
            Status = WriteCommandStatus.Sent;
            SentAtUtc = atUtc;
        }
    }

    public void Complete(bool succeeded, string? error, DateTimeOffset atUtc)
    {
        if (!IsOpen)
        {
            return;
        }
        if (succeeded)
        {
            Status = WriteCommandStatus.Succeeded;
        }
        else
        {
            Status = WriteCommandStatus.Failed;
        }
        Error = EdgeGatewayStatus.Truncate(error, 1000);
        CompletedAtUtc = atUtc;
    }

    /// <summary>A command not carried out before it expires is never executed (a late write could be unsafe).</summary>
    public bool ExpireIfDue(DateTimeOffset nowUtc)
    {
        if (IsOpen && nowUtc >= ExpiresAtUtc)
        {
            Status = WriteCommandStatus.Expired;
            CompletedAtUtc = nowUtc;
            return true;
        }
        return false;
    }
}

/// <summary>Records that a gateway upload was processed, so a retried upload is not counted twice.</summary>
public class EdgeBatchReceipt : Entity, ITenantScoped, IRuntimeRecord
{
    private EdgeBatchReceipt() { }

    public EdgeBatchReceipt(Guid edgeGatewayId, Guid batchId, int sampleCount, DateTimeOffset receivedAtUtc)
    {
        EdgeGatewayId = edgeGatewayId;
        BatchId = batchId;
        SampleCount = sampleCount;
        ReceivedAtUtc = receivedAtUtc;
    }

    public Guid TenantId { get; set; }
    public Guid EdgeGatewayId { get; private set; }
    public Guid BatchId { get; private set; }
    public int SampleCount { get; private set; }
    public DateTimeOffset ReceivedAtUtc { get; private set; }
}
