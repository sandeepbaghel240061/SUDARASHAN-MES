namespace MES.OpcSimulator.Provisioning;

/// <summary>Names and addresses used by the demo setup. Everything is prefixed so it is clearly the simulation.</summary>
public sealed class OpcDemoSettings
{
    public const string GatewayCode = "GW-OPC-SIM";
    public const string ConnectionCode = "OPC-SIM";
    public const string MachineCode = "SIM-PRESS-1";
    public const string ProcessCode = "SIM-PART-MILESTONE";

    /// <summary>OPC UA endpoint the edge gateway connects to. Inside docker compose this is the simulator service.</summary>
    public string OpcEndpoint { get; set; } = "opc.tcp://localhost:4840/SudarashanSimulator";

    /// <summary>
    /// Code of the work center that gets the simulated machine. Empty: the work center of the first machine the MES
    /// knows, or the first work center.
    /// </summary>
    public string? WorkCenterCode { get; set; }

    /// <summary>How often the gateway reads the simulator.</summary>
    public int PollingIntervalMilliseconds { get; set; } = 500;
}

/// <summary>What the setup created or found, so a person (or a test) can continue with it.</summary>
public sealed class OpcDemoResult
{
    public Guid PlantId { get; set; }
    public Guid MachineId { get; set; }
    public Guid GatewayId { get; set; }
    public Guid ConnectionId { get; set; }
    public string? GatewayKey { get; set; }
    public Dictionary<string, Guid> TagIdsByCode { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, Guid> ActionGroupIdsByCode { get; } = new(StringComparer.OrdinalIgnoreCase);
    public bool ProcessReleased { get; set; }
    public List<string> Messages { get; } = new();
}
