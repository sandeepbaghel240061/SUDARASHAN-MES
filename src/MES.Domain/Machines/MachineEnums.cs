namespace MES.Domain.Machines;

/// <summary>Communication protocol of a machine connection.</summary>
public enum MachineProtocol
{
    OpcUa = 1,
    Mqtt = 2,
    ModbusTcp = 3,
    /// <summary>Modbus RTU over a serial port, or over TCP through a serial device server.</summary>
    ModbusRtu = 4,
    /// <summary>HTTP polling of a JSON document.</summary>
    Rest = 5,
    /// <summary>Generated values for development and test environments only.</summary>
    Simulator = 6,
    SiemensS7 = 20,
    EtherNetIp = 21,
    Profinet = 22,
    IpcCfx = 23,
    Hermes = 24,
    SecsGem = 25,
    WebSocket = 26,
}

public enum TagDataType
{
    Boolean = 1,
    Int16 = 2,
    UInt16 = 3,
    Int32 = 4,
    UInt32 = 5,
    Int64 = 6,
    Float32 = 7,
    Float64 = 8,
    String = 9,
}

public enum TagAccess
{
    Read = 1,
    Write = 2,
    ReadWrite = 3,
}

/// <summary>What a tag means to the MES. Roles drive machine state, production counting and cycle time.</summary>
public enum SignalRole
{
    None = 0,
    /// <summary>True while the machine is producing.</summary>
    Running = 1,
    /// <summary>True while the machine is stopped by a fault.</summary>
    Fault = 2,
    /// <summary>True while the machine is in setup / changeover.</summary>
    Setup = 3,
    /// <summary>Counter of good parts (increments are reported as good production).</summary>
    GoodCount = 4,
    /// <summary>Counter of rejected parts (increments are reported as scrap).</summary>
    ScrapCount = 5,
    /// <summary>Duration of the last machine cycle, in seconds.</summary>
    CycleTimeSeconds = 6,
    /// <summary>Value that changes regularly while the controller is alive.</summary>
    Heartbeat = 7,
}

public enum TagQuality
{
    Good = 1,
    Uncertain = 2,
    Bad = 3,
}

public enum ConnectionState
{
    Unknown = 0,
    Connecting = 1,
    Connected = 2,
    Disconnected = 3,
    Faulted = 4,
    Disabled = 5,
}

public enum MachineState
{
    Unknown = 0,
    Running = 1,
    Idle = 2,
    Setup = 3,
    Down = 4,
    Offline = 5,
}

public enum AlarmCondition
{
    Equal = 1,
    NotEqual = 2,
    GreaterThan = 3,
    GreaterOrEqual = 4,
    LessThan = 5,
    LessOrEqual = 6,
}

public enum AlarmSeverity
{
    Information = 1,
    Warning = 2,
    Critical = 3,
}

/// <summary>What the MES does when a handshake trigger arrives from the controller.</summary>
public enum HandshakeAction
{
    /// <summary>Succeeds when an operation is running on the machine (interlock before the cycle starts).</summary>
    ValidateRunningOperation = 1,
    /// <summary>Reports one good part on the running operation.</summary>
    ConfirmGoodPart = 2,
    /// <summary>Reports one scrapped part on the running operation.</summary>
    ConfirmScrapPart = 3,
}

public enum WriteCommandStatus
{
    Pending = 1,
    Sent = 2,
    Succeeded = 3,
    Failed = 4,
    Expired = 5,
}

public enum MachineEventKind
{
    Connection = 1,
    State = 2,
    Alarm = 3,
    Production = 4,
    Handshake = 5,
    Write = 6,
    /// <summary>Something done by a Machine Integrator action (for example a value written to a machine).</summary>
    Integrator = 7,
}

public enum AndonCategory
{
    Production = 1,
    Maintenance = 2,
    Quality = 3,
    Material = 4,
    Safety = 5,
    Other = 6,
}

public enum AndonStatus
{
    Open = 1,
    Acknowledged = 2,
    Resolved = 3,
}

public enum AndonSource
{
    Operator = 1,
    MachineAlarm = 2,
    /// <summary>Raised by a Machine Integrator action.</summary>
    Integrator = 3,
}

/// <summary>
/// Marks high-volume runtime rows (live values, samples, statuses). They are not copied into the audit trail;
/// business actions on them are recorded explicitly.
/// </summary>
public interface IRuntimeRecord;
