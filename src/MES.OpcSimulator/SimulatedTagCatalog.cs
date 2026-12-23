namespace MES.OpcSimulator;

/// <summary>
/// The tags of the simulated machine (a press called Press1 on Line1). The node id of a tag is
/// <c>ns=2;s=Line1.Press1.{Group}.{Name}</c>; namespace index 2 is the first namespace after the server's own.
/// </summary>
public static class SimulatedTagCatalog
{
    public const string NamespaceUri = "urn:sudarashan-mes:opc-simulator";
    public const string LineName = "Line1";
    public const string MachineName = "Press1";

    /// <summary>Machine state values written to Status.State.</summary>
    public const int StateStopped = 0;
    public const int StateRunning = 1;
    public const int StateFault = 2;
    public const int StateIdle = 3;

    /// <summary>The node id text a client uses for a tag, for example ns=2;s=Line1.Press1.Counters.GoodCount.</summary>
    public static string NodeIdText(SimulatedTag tag)
    {
        return $"ns=2;s={LineName}.{MachineName}.{tag.FullName}";
    }

    public static IReadOnlyList<SimulatedTag> All { get; } = BuildCatalog();

    public static SimulatedTag Find(string fullName)
    {
        foreach (var tag in All)
        {
            if (string.Equals(tag.FullName, fullName, StringComparison.OrdinalIgnoreCase))
            {
                return tag;
            }
        }
        throw new KeyNotFoundException($"The simulator has no tag '{fullName}'.");
    }

    private static List<SimulatedTag> BuildCatalog()
    {
        return
        [
            // Status: what the machine reports about itself.
            new("Status", "State", SimulatedDataType.Int32, false, StateStopped, "0 Stopped, 1 Running, 2 Fault, 3 Idle"),
            new("Status", "Running", SimulatedDataType.Boolean, false, false, "True while the machine produces"),
            // The machine sets the text before it raises the flag (as a PLC program would).
            new("Status", "AlarmText", SimulatedDataType.String, false, string.Empty, "Text of the active alarm"),
            new("Status", "Alarm", SimulatedDataType.Boolean, false, false, "True while an alarm is active"),

            // Counters: production counts that only go up.
            new("Counters", "GoodCount", SimulatedDataType.UInt32, false, 0u, "Good parts produced"),
            new("Counters", "RejectCount", SimulatedDataType.UInt32, false, 0u, "Rejected parts"),
            new("Counters", "TotalCount", SimulatedDataType.UInt32, false, 0u, "All parts (good + reject)"),
            new("Counters", "CycleTimeSeconds", SimulatedDataType.Double, true, 2.0, "Seconds per part (writable: the simulated machine speed)"),

            // Process values: analog values that move.
            new("Process", "Temperature", SimulatedDataType.Double, false, 25.0, "Tool temperature in degrees Celsius"),
            new("Process", "Pressure", SimulatedDataType.Double, false, 0.0, "Hydraulic pressure in bar"),
            new("Process", "MotorSpeedRpm", SimulatedDataType.Double, false, 0.0, "Main motor speed"),
            new("Process", "Vibration", SimulatedDataType.Double, false, 0.0, "Vibration in mm/s"),

            // Setpoints: values the MES may change.
            new("Setpoints", "TemperatureSetpoint", SimulatedDataType.Double, true, 180.0, "Target tool temperature"),
            new("Setpoints", "SpeedSetpoint", SimulatedDataType.Int32, true, 1200, "Target motor speed"),
            new("Setpoints", "TemperatureHighLimit", SimulatedDataType.Double, true, 200.0, "Above this temperature the machine faults"),
            new("Setpoints", "RecipeNumber", SimulatedDataType.Int32, true, 1, "Active recipe, set by the MES"),

            // Commands and acknowledgements: handshakes with the MES.
            new("Commands", "StartCommand", SimulatedDataType.Boolean, true, false, "Write true to start; the machine resets it and raises CommandAck"),
            new("Commands", "StopCommand", SimulatedDataType.Boolean, true, false, "Write true to stop; the machine resets it and raises CommandAck"),
            new("Commands", "ResetCommand", SimulatedDataType.Boolean, true, false, "Write true to clear a fault; the machine resets it and raises CommandAck"),
            new("Commands", "CommandAck", SimulatedDataType.Int32, false, 0, "Counts every command the machine accepted"),
            new("Commands", "OperatorMessage", SimulatedDataType.String, true, string.Empty, "Text the MES shows on the machine panel"),
            new("Commands", "AndonLamp", SimulatedDataType.Int32, true, 1, "Stack light set by the MES: 0 off, 1 green, 2 yellow, 3 red"),
            new("Commands", "MesHeartbeat", SimulatedDataType.Int32, true, 0, "Counter the MES writes to show it is alive"),

            // Simulation control: only on the simulator, a real machine has no such tag.
            new("Simulation", "InjectFault", SimulatedDataType.Boolean, true, false, "Write true to make the machine fault (resets itself)"),
        ];
    }
}
