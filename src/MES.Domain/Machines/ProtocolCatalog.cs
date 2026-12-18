namespace MES.Domain.Machines;

/// <summary>Description of one protocol: whether the edge gateway implements it and how tag addresses look.</summary>
public sealed record ProtocolDescriptor(
    MachineProtocol Protocol,
    string Name,
    bool IsImplemented,
    bool IsSimulation,
    string EndpointHelp,
    string AddressHelp);

/// <summary>
/// The protocols the platform knows. Only implemented protocols can be used for a connection; the others are listed
/// so the road map is visible, and are rejected when a connection is saved.
/// </summary>
public static class ProtocolCatalog
{
    public static IReadOnlyList<ProtocolDescriptor> All { get; } =
    [
        new(
            MachineProtocol.OpcUa,
            "OPC UA",
            true,
            false,
            "Server URL, for example opc.tcp://192.168.1.20:4840",
            "Node id, for example ns=2;s=Line1.Press.GoodCount or ns=3;i=1001"),
        new(
            MachineProtocol.Mqtt,
            "MQTT",
            true,
            false,
            "Broker host name or IP address; port in the Port field (1883, or 8883 with TLS)",
            "Topic, optionally with a JSON property after '#': plant/line1/press/state#running"),
        new(
            MachineProtocol.ModbusTcp,
            "Modbus TCP",
            true,
            false,
            "Device IP address or host name; port in the Port field (normally 502)",
            "Table and zero-based offset: coil:0, discrete:4, holding:100, input:7"),
        new(
            MachineProtocol.ModbusRtu,
            "Modbus RTU",
            true,
            false,
            "Serial port (COM3 or /dev/ttyUSB0), or host name of a serial device server with the Port field set",
            "Table and zero-based offset: coil:0, discrete:4, holding:100, input:7"),
        new(
            MachineProtocol.Rest,
            "REST (HTTP JSON polling)",
            true,
            false,
            "Base URL of the device or service, for example http://192.168.1.30/api",
            "Relative path and JSON property path: status#machine.running"),
        new(
            MachineProtocol.Simulator,
            "Simulator (development and test only)",
            true,
            true,
            "Any text; no device is contacted",
            "Signal name: running, fault, setup, good-count, scrap-count, cycle-time, heartbeat, temperature"),
        new(MachineProtocol.SiemensS7, "Siemens S7", false, false, "Planned", "Planned"),
        new(MachineProtocol.EtherNetIp, "EtherNet/IP (Allen-Bradley)", false, false, "Planned", "Planned"),
        new(MachineProtocol.Profinet, "PROFINET", false, false, "Planned", "Planned"),
        new(MachineProtocol.IpcCfx, "IPC-CFX", false, false, "Planned", "Planned"),
        new(MachineProtocol.Hermes, "Hermes (IPC-HERMES-9852)", false, false, "Planned", "Planned"),
        new(MachineProtocol.SecsGem, "SECS/GEM", false, false, "Planned", "Planned"),
        new(MachineProtocol.WebSocket, "WebSocket", false, false, "Planned", "Planned"),
    ];

    public static ProtocolDescriptor Describe(MachineProtocol protocol)
    {
        foreach (var descriptor in All)
        {
            if (descriptor.Protocol == protocol)
            {
                return descriptor;
            }
        }
        throw new ArgumentOutOfRangeException(nameof(protocol), protocol, "Unknown protocol.");
    }
}
