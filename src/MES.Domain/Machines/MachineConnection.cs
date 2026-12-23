using MES.Domain.Common;

namespace MES.Domain.Machines;

/// <summary>Values of a machine connection that can be changed.</summary>
public sealed record ConnectionSettings(
    string Name,
    MachineProtocol Protocol,
    string Endpoint,
    int? Port,
    string? OptionsJson,
    int PollingIntervalMilliseconds,
    int TimeoutMilliseconds,
    int ReconnectMinimumSeconds,
    int ReconnectMaximumSeconds,
    bool AutoReportProduction);

/// <summary>Values of a tag.</summary>
public sealed record TagSettings(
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
    string? PointGroup = null);

/// <summary>Values of an alarm rule.</summary>
public sealed record AlarmRuleSettings(
    string Code,
    Guid TagId,
    AlarmCondition Condition,
    string Threshold,
    AlarmSeverity Severity,
    string Message,
    bool RaiseAndon,
    AndonCategory AndonCategory,
    bool IsEnabled);

/// <summary>Values of a handshake rule.</summary>
public sealed record HandshakeSettings(
    string Code,
    Guid TriggerTagId,
    string TriggerValue,
    HandshakeAction Action,
    Guid AcknowledgeTagId,
    string SuccessValue,
    string FailureValue,
    bool IsEnabled);

/// <summary>
/// Connection from an edge gateway to one machine controller (aggregate root). It owns the tag list (address, data
/// type, access, scaling and the role of the signal for the MES), the alarm rules evaluated on tag values, and the
/// handshake rules that answer controller requests. Every change raises the gateway's configuration version so the
/// gateway reloads it.
/// </summary>
public class MachineConnection : TenantEntity
{
    private readonly List<MachineTag> _tags = [];
    private readonly List<AlarmRule> _alarmRules = [];
    private readonly List<HandshakeRule> _handshakes = [];

    private MachineConnection() { }

    public MachineConnection(Guid machineId, Guid edgeGatewayId, string code, ConnectionSettings settings)
    {
        MachineId = machineId;
        EdgeGatewayId = edgeGatewayId;
        Code = Guard.Code(code);
        Update(settings);
    }

    public Guid MachineId { get; private set; }
    public Guid EdgeGatewayId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public MachineProtocol Protocol { get; private set; }
    /// <summary>Host, URL or serial port, depending on the protocol.</summary>
    public string Endpoint { get; private set; } = default!;
    public int? Port { get; private set; }
    /// <summary>Protocol options as a JSON object (unit id, word order, credentials reference, security mode...).</summary>
    public string? OptionsJson { get; private set; }
    public int PollingIntervalMilliseconds { get; private set; }
    public int TimeoutMilliseconds { get; private set; }
    public int ReconnectMinimumSeconds { get; private set; }
    public int ReconnectMaximumSeconds { get; private set; }
    /// <summary>Report increments of the good and scrap counters on the operation running on the machine.</summary>
    public bool AutoReportProduction { get; private set; }
    public bool IsEnabled { get; private set; } = true;

    public IReadOnlyList<MachineTag> Tags => _tags;
    public IReadOnlyList<AlarmRule> AlarmRules => _alarmRules;
    public IReadOnlyList<HandshakeRule> Handshakes => _handshakes;

    public void Update(ConnectionSettings settings)
    {
        var descriptor = ProtocolCatalog.Describe(settings.Protocol);
        if (!descriptor.IsImplemented)
        {
            throw new DomainException(
                $"Protocol {descriptor.Name} is planned and not implemented yet. Choose an implemented protocol.");
        }
        if (_tags.Count > 0 && settings.Protocol != Protocol)
        {
            throw new DomainException("The protocol cannot change while the connection has tags. Remove the tags first.");
        }
        Name = Guard.Required(settings.Name, "Name", 200);
        Protocol = settings.Protocol;
        Endpoint = Guard.Required(settings.Endpoint, "Endpoint", 300);
        if (settings.Port is { } port && (port < 1 || port > 65535))
        {
            throw new DomainException("Port must be between 1 and 65535.");
        }
        Port = settings.Port;
        OptionsJson = ValidateOptions(settings.OptionsJson);
        PollingIntervalMilliseconds = Range(settings.PollingIntervalMilliseconds, 50, 3_600_000, "Polling interval");
        TimeoutMilliseconds = Range(settings.TimeoutMilliseconds, 100, 120_000, "Timeout");
        ReconnectMinimumSeconds = Range(settings.ReconnectMinimumSeconds, 1, 3600, "Minimum reconnect delay");
        ReconnectMaximumSeconds = Range(settings.ReconnectMaximumSeconds, 1, 3600, "Maximum reconnect delay");
        if (ReconnectMaximumSeconds < ReconnectMinimumSeconds)
        {
            throw new DomainException("The maximum reconnect delay cannot be shorter than the minimum.");
        }
        AutoReportProduction = settings.AutoReportProduction;
    }

    public void Enable()
    {
        IsEnabled = true;
    }

    public void Disable()
    {
        IsEnabled = false;
    }

    public MachineTag AddTag(TagSettings settings)
    {
        var tag = new MachineTag(Id);
        _tags.Add(tag);
        try
        {
            ApplyTag(tag, settings);
        }
        catch
        {
            _tags.Remove(tag);
            throw;
        }
        return tag;
    }

    public MachineTag UpdateTag(Guid tagId, TagSettings settings)
    {
        var tag = GetTag(tagId);
        ApplyTag(tag, settings);
        return tag;
    }

    public void RemoveTag(Guid tagId)
    {
        var tag = GetTag(tagId);
        foreach (var alarmRule in _alarmRules)
        {
            if (alarmRule.TagId == tagId)
            {
                throw new DomainException($"Tag {tag.Code} is used by alarm rule {alarmRule.Code}. Remove the rule first.");
            }
        }
        foreach (var handshake in _handshakes)
        {
            if (handshake.TriggerTagId == tagId || handshake.AcknowledgeTagId == tagId)
            {
                throw new DomainException($"Tag {tag.Code} is used by handshake {handshake.Code}. Remove the handshake first.");
            }
        }
        _tags.Remove(tag);
    }

    public MachineTag GetTag(Guid tagId)
    {
        foreach (var tag in _tags)
        {
            if (tag.Id == tagId)
            {
                return tag;
            }
        }
        throw new DomainException($"Tag {tagId} does not belong to connection {Code}.");
    }

    public AlarmRule AddAlarmRule(AlarmRuleSettings settings)
    {
        var alarmRule = new AlarmRule(Id);
        _alarmRules.Add(alarmRule);
        try
        {
            ApplyAlarmRule(alarmRule, settings);
        }
        catch
        {
            _alarmRules.Remove(alarmRule);
            throw;
        }
        return alarmRule;
    }

    public AlarmRule UpdateAlarmRule(Guid alarmRuleId, AlarmRuleSettings settings)
    {
        var alarmRule = GetAlarmRule(alarmRuleId);
        ApplyAlarmRule(alarmRule, settings);
        return alarmRule;
    }

    public void RemoveAlarmRule(Guid alarmRuleId)
    {
        _alarmRules.Remove(GetAlarmRule(alarmRuleId));
    }

    public AlarmRule GetAlarmRule(Guid alarmRuleId)
    {
        foreach (var alarmRule in _alarmRules)
        {
            if (alarmRule.Id == alarmRuleId)
            {
                return alarmRule;
            }
        }
        throw new DomainException($"Alarm rule {alarmRuleId} does not belong to connection {Code}.");
    }

    public HandshakeRule AddHandshake(HandshakeSettings settings)
    {
        var handshake = new HandshakeRule(Id);
        _handshakes.Add(handshake);
        try
        {
            ApplyHandshake(handshake, settings);
        }
        catch
        {
            _handshakes.Remove(handshake);
            throw;
        }
        return handshake;
    }

    public HandshakeRule UpdateHandshake(Guid handshakeId, HandshakeSettings settings)
    {
        var handshake = GetHandshake(handshakeId);
        ApplyHandshake(handshake, settings);
        return handshake;
    }

    public void RemoveHandshake(Guid handshakeId)
    {
        _handshakes.Remove(GetHandshake(handshakeId));
    }

    public HandshakeRule GetHandshake(Guid handshakeId)
    {
        foreach (var handshake in _handshakes)
        {
            if (handshake.Id == handshakeId)
            {
                return handshake;
            }
        }
        throw new DomainException($"Handshake {handshakeId} does not belong to connection {Code}.");
    }

    private void ApplyTag(MachineTag tag, TagSettings settings)
    {
        var code = Guard.Code(settings.Code, "Tag code");
        foreach (var otherTag in _tags)
        {
            if (otherTag != tag && otherTag.Code == code)
            {
                throw new DomainException($"Tag code {code} is already used on connection {Code}.");
            }
        }
        if (settings.Role != SignalRole.None)
        {
            foreach (var otherTag in _tags)
            {
                if (otherTag != tag && otherTag.Role == settings.Role)
                {
                    throw new DomainException(
                        $"Tag {otherTag.Code} already has the role {settings.Role}. A role can be given to one tag per connection.");
                }
            }
        }
        ValidateRoleDataType(settings.Role, settings.DataType);
        if (settings.Role != SignalRole.None && settings.Access == TagAccess.Write)
        {
            throw new DomainException("A tag with a role must be readable.");
        }
        var address = TagAddress.Validate(Protocol, settings.Address, settings.DataType, settings.Access);
        if (settings.ScaleFactor == 0)
        {
            throw new DomainException("Scale factor cannot be zero.");
        }
        tag.Apply(
            code,
            Guard.Required(settings.Name, "Tag name", 200),
            address,
            settings.DataType,
            settings.Access,
            settings.Role,
            settings.ScaleFactor,
            settings.Offset,
            Guard.NonNegative(settings.Deadband, "Deadband"),
            Guard.Optional(settings.EngineeringUnit, "Engineering unit", 20),
            settings.IsHistorized,
            settings.IsEnabled,
            ValidatePointGroup(settings.PointGroup));
    }

    /// <summary>A point group is a folder name inside the connection; it becomes part of the point alias.</summary>
    private static string? ValidatePointGroup(string? pointGroup)
    {
        var name = Guard.Optional(pointGroup, "Point group", 50);
        if (name is null)
        {
            return null;
        }
        if (name.IndexOfAny(['\\', '{', '}']) >= 0)
        {
            throw new DomainException("A point group name cannot contain \\, { or }.");
        }
        return name;
    }

    private static void ValidateRoleDataType(SignalRole role, TagDataType dataType)
    {
        switch (role)
        {
            case SignalRole.Running:
            case SignalRole.Fault:
            case SignalRole.Setup:
                if (dataType == TagDataType.String)
                {
                    throw new DomainException($"A {role} tag must be Boolean or numeric (non-zero means true).");
                }
                break;
            case SignalRole.GoodCount:
            case SignalRole.ScrapCount:
                var isWholeNumber = dataType is TagDataType.Int16 or TagDataType.UInt16 or TagDataType.Int32
                    or TagDataType.UInt32 or TagDataType.Int64;
                if (!isWholeNumber)
                {
                    throw new DomainException($"A {role} tag must be a whole-number counter (Int16 to Int64).");
                }
                break;
            case SignalRole.CycleTimeSeconds:
                if (dataType is TagDataType.Boolean or TagDataType.String)
                {
                    throw new DomainException("A cycle-time tag must be numeric.");
                }
                break;
        }
    }

    private void ApplyAlarmRule(AlarmRule alarmRule, AlarmRuleSettings settings)
    {
        var code = Guard.Code(settings.Code, "Alarm code");
        foreach (var otherRule in _alarmRules)
        {
            if (otherRule != alarmRule && otherRule.Code == code)
            {
                throw new DomainException($"Alarm code {code} is already used on connection {Code}.");
            }
        }
        var tag = GetTag(settings.TagId);
        if (tag.Access == TagAccess.Write)
        {
            throw new DomainException($"Tag {tag.Code} is write-only and cannot raise alarms.");
        }
        var threshold = Guard.Required(settings.Threshold, "Threshold", 100);
        var isOrderingCondition = settings.Condition is AlarmCondition.GreaterThan or AlarmCondition.GreaterOrEqual
            or AlarmCondition.LessThan or AlarmCondition.LessOrEqual;
        if (isOrderingCondition && SignalProcessing.ParseNumber(threshold) is null)
        {
            throw new DomainException($"Condition {settings.Condition} needs a numeric threshold.");
        }
        alarmRule.Apply(
            code,
            tag.Id,
            settings.Condition,
            threshold,
            settings.Severity,
            Guard.Required(settings.Message, "Alarm message", 500),
            settings.RaiseAndon,
            settings.AndonCategory,
            settings.IsEnabled);
    }

    private void ApplyHandshake(HandshakeRule handshake, HandshakeSettings settings)
    {
        var code = Guard.Code(settings.Code, "Handshake code");
        foreach (var otherHandshake in _handshakes)
        {
            if (otherHandshake != handshake && otherHandshake.Code == code)
            {
                throw new DomainException($"Handshake code {code} is already used on connection {Code}.");
            }
        }
        var triggerTag = GetTag(settings.TriggerTagId);
        var acknowledgeTag = GetTag(settings.AcknowledgeTagId);
        if (triggerTag.Access == TagAccess.Write)
        {
            throw new DomainException($"Trigger tag {triggerTag.Code} must be readable.");
        }
        if (acknowledgeTag.Access == TagAccess.Read)
        {
            throw new DomainException($"Acknowledge tag {acknowledgeTag.Code} must be writable.");
        }
        if (triggerTag.Id == acknowledgeTag.Id)
        {
            throw new DomainException("The trigger and acknowledge tags must be different.");
        }
        handshake.Apply(
            code,
            triggerTag.Id,
            Guard.Required(settings.TriggerValue, "Trigger value", 100),
            settings.Action,
            acknowledgeTag.Id,
            Guard.Required(settings.SuccessValue, "Success value", 100),
            Guard.Required(settings.FailureValue, "Failure value", 100),
            settings.IsEnabled);
    }

    private static int Range(int value, int minimum, int maximum, string field)
    {
        if (value < minimum || value > maximum)
        {
            throw new DomainException($"{field} must be between {minimum} and {maximum}.");
        }
        return value;
    }

    private static string? ValidateOptions(string? optionsJson)
    {
        var text = Guard.Optional(optionsJson, "Options", 4000);
        if (text is null)
        {
            return null;
        }
        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object)
            {
                throw new DomainException("Options must be a JSON object.");
            }
        }
        catch (System.Text.Json.JsonException exception)
        {
            throw new DomainException($"Options are not valid JSON: {exception.Message}");
        }
        return text;
    }
}

/// <summary>A controller variable read or written through the connection.</summary>
public class MachineTag : AuditableEntity
{
    private MachineTag() { }

    internal MachineTag(Guid connectionId)
    {
        ConnectionId = connectionId;
    }

    public Guid ConnectionId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string Address { get; private set; } = default!;
    public TagDataType DataType { get; private set; }
    public TagAccess Access { get; private set; }
    public SignalRole Role { get; private set; }
    /// <summary>Engineering value = raw value × scale factor + offset.</summary>
    public decimal ScaleFactor { get; private set; } = 1;
    public decimal Offset { get; private set; }
    /// <summary>Numeric changes smaller than this are not forwarded by the gateway.</summary>
    public decimal Deadband { get; private set; }
    public string? EngineeringUnit { get; private set; }
    /// <summary>Keep every received value in the history table (otherwise only the latest value is kept).</summary>
    public bool IsHistorized { get; private set; }
    public bool IsEnabled { get; private set; } = true;
    /// <summary>Optional folder of the point inside the connection. The point alias is Connection\Group\Point.</summary>
    public string? PointGroup { get; private set; }

    internal void Apply(
        string code,
        string name,
        string address,
        TagDataType dataType,
        TagAccess access,
        SignalRole role,
        decimal scaleFactor,
        decimal offset,
        decimal deadband,
        string? engineeringUnit,
        bool isHistorized,
        bool isEnabled,
        string? pointGroup)
    {
        Code = code;
        Name = name;
        Address = address;
        DataType = dataType;
        Access = access;
        Role = role;
        ScaleFactor = scaleFactor;
        Offset = offset;
        Deadband = deadband;
        EngineeringUnit = engineeringUnit;
        IsHistorized = isHistorized;
        IsEnabled = isEnabled;
        PointGroup = pointGroup;
    }

    public bool IsReadable => Access is TagAccess.Read or TagAccess.ReadWrite;
    public bool IsWritable => Access is TagAccess.Write or TagAccess.ReadWrite;
}

/// <summary>Raises a machine alarm while a tag value meets a condition; clears it when it no longer does.</summary>
public class AlarmRule : AuditableEntity
{
    private AlarmRule() { }

    internal AlarmRule(Guid connectionId)
    {
        ConnectionId = connectionId;
    }

    public Guid ConnectionId { get; private set; }
    public string Code { get; private set; } = default!;
    public Guid TagId { get; private set; }
    public AlarmCondition Condition { get; private set; }
    public string Threshold { get; private set; } = default!;
    public AlarmSeverity Severity { get; private set; }
    public string Message { get; private set; } = default!;
    /// <summary>Also raise an Andon call when the alarm becomes active.</summary>
    public bool RaiseAndon { get; private set; }
    public AndonCategory AndonCategory { get; private set; }
    public bool IsEnabled { get; private set; } = true;

    internal void Apply(
        string code,
        Guid tagId,
        AlarmCondition condition,
        string threshold,
        AlarmSeverity severity,
        string message,
        bool raiseAndon,
        AndonCategory andonCategory,
        bool isEnabled)
    {
        Code = code;
        TagId = tagId;
        Condition = condition;
        Threshold = threshold;
        Severity = severity;
        Message = message;
        RaiseAndon = raiseAndon;
        AndonCategory = andonCategory;
        IsEnabled = isEnabled;
    }

    public bool IsMetBy(string value)
    {
        return SignalProcessing.Evaluate(Condition, value, Threshold);
    }
}

/// <summary>
/// Request / acknowledge exchange with a controller: when the trigger tag takes the trigger value, the MES performs
/// the action and writes the success or failure value to the acknowledge tag. The controller decides what to do with
/// the answer; the MES never replaces safety logic.
/// </summary>
public class HandshakeRule : AuditableEntity
{
    private HandshakeRule() { }

    internal HandshakeRule(Guid connectionId)
    {
        ConnectionId = connectionId;
    }

    public Guid ConnectionId { get; private set; }
    public string Code { get; private set; } = default!;
    public Guid TriggerTagId { get; private set; }
    public string TriggerValue { get; private set; } = default!;
    public HandshakeAction Action { get; private set; }
    public Guid AcknowledgeTagId { get; private set; }
    public string SuccessValue { get; private set; } = default!;
    public string FailureValue { get; private set; } = default!;
    public bool IsEnabled { get; private set; } = true;

    internal void Apply(
        string code,
        Guid triggerTagId,
        string triggerValue,
        HandshakeAction action,
        Guid acknowledgeTagId,
        string successValue,
        string failureValue,
        bool isEnabled)
    {
        Code = code;
        TriggerTagId = triggerTagId;
        TriggerValue = triggerValue;
        Action = action;
        AcknowledgeTagId = acknowledgeTagId;
        SuccessValue = successValue;
        FailureValue = failureValue;
        IsEnabled = isEnabled;
    }

    public bool IsTriggeredBy(string value)
    {
        return SignalProcessing.Evaluate(AlarmCondition.Equal, value, TriggerValue);
    }
}
