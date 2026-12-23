namespace MES.OpcSimulator.Provisioning;

/// <summary>One action of a demo action group.</summary>
public sealed record DemoAction(
    string Code,
    string Name,
    int Sequence,
    string Type,
    object Parameters,
    string? SynchronizationQueue = null,
    bool IsPersistent = false,
    int MaximumAttempts = 3,
    int RetryDelaySeconds = 2);

/// <summary>One demo action group: what to watch, when to run and what to do.</summary>
public sealed record DemoActionGroup(
    string Code,
    string Name,
    string Comment,
    IReadOnlyList<string> PointTagCodes,
    IReadOnlyList<string> TriggerTagCodes,
    bool ExecuteOnStartup,
    bool ExecuteOnShutdown,
    bool ExecuteOnRefresh,
    int? IntervalSeconds,
    string? IntervalCondition,
    bool ExecuteOnPointChange,
    string? ChangeCondition,
    IReadOnlyList<DemoAction> Actions);

/// <summary>
/// The demo action groups. Together they use every trigger (start-up, shut-down, refresh, interval, interval with a
/// formula, point change, point change with a formula, manual) and every action type (log to file, invoke process,
/// write points, raise Andon), plus synchronization queues, persistence and retries.
/// </summary>
public static class OpcDemoActionGroups
{
    private static readonly string[] NoTriggers = [];

    /// <summary>The macro that reads a point, for example {OPC-SIM\Counters\GoodCount}.</summary>
    public static string Point(string tagCode)
    {
        var tag = SimulatedTagCatalog.Find(FullNameOf(tagCode));
        return $"{{{OpcDemoSettings.ConnectionCode}\\{tag.Group}\\{tag.Name}}}";
    }

    /// <summary>The same with a property, for example {OPC-SIM\Status\State.Previous}.</summary>
    public static string Point(string tagCode, string property)
    {
        var tag = SimulatedTagCatalog.Find(FullNameOf(tagCode));
        return $"{{{OpcDemoSettings.ConnectionCode}\\{tag.Group}\\{tag.Name}.{property}}}";
    }

    /// <summary>The alias of a point, as used by Write points actions.</summary>
    public static string Alias(string tagCode)
    {
        var tag = SimulatedTagCatalog.Find(FullNameOf(tagCode));
        return $"{OpcDemoSettings.ConnectionCode}\\{tag.Group}\\{tag.Name}";
    }

    private static string FullNameOf(string tagCode)
    {
        foreach (var tag in SimulatedTagCatalog.All)
        {
            if (string.Equals(tag.Name, tagCode, StringComparison.OrdinalIgnoreCase))
            {
                return tag.FullName;
            }
        }
        throw new KeyNotFoundException($"The simulator has no tag '{tagCode}'.");
    }

    private static object WriteParameters(string reason, params (string TagCode, string ValueFormula)[] assignments)
    {
        return new
        {
            assignments = assignments
                .Select(assignment => new { pointAlias = Alias(assignment.TagCode), valueFormula = assignment.ValueFormula })
                .ToList(),
            reason,
        };
    }

    private static object LogParameters(string fileName, string format)
    {
        return new { fileName, format };
    }

    public static IReadOnlyList<DemoActionGroup> Build(Guid machineId)
    {
        var commandQueue = "SIM-COMMANDS";
        var groups = new List<DemoActionGroup>();

        // 1. Start-up, shut-down and refresh triggers: tell the machine panel the MES is connected.
        groups.Add(new DemoActionGroup(
            "SIM-LIFECYCLE",
            "MES connects (start-up, shut-down, refresh)",
            "Runs when the action processor starts or stops and when the gateway configuration is refreshed.",
            ["State", "GoodCount", "OperatorMessage"],
            NoTriggers,
            ExecuteOnStartup: true,
            ExecuteOnShutdown: true,
            ExecuteOnRefresh: true,
            IntervalSeconds: null,
            IntervalCondition: null,
            ExecuteOnPointChange: false,
            ChangeCondition: null,
            Actions:
            [
                new DemoAction("LOG", "Log lifecycle event", 10, "LogToFile",
                    LogParameters("sim-lifecycle.log", $"lifecycle: state={Point("State")} good={Point("GoodCount")}")),
                new DemoAction("MESSAGE", "Show message on machine panel", 20, "WriteTags",
                    WriteParameters("MES connected", ("OperatorMessage", "'MES connected'")),
                    SynchronizationQueue: commandQueue),
            ]));

        // 2. Interval trigger: heartbeat counter written to the machine every 10 seconds.
        groups.Add(new DemoActionGroup(
            "SIM-HEARTBEAT",
            "MES heartbeat (interval)",
            "Every 10 seconds: log the counters and write a growing heartbeat number to the machine.",
            ["MesHeartbeat", "GoodCount", "RejectCount", "Temperature"],
            NoTriggers,
            false, false, false,
            IntervalSeconds: 10,
            IntervalCondition: null,
            ExecuteOnPointChange: false,
            ChangeCondition: null,
            Actions:
            [
                new DemoAction("LOG", "Log counters", 10, "LogToFile",
                    LogParameters(
                        "sim-heartbeat.log",
                        $"good={Point("GoodCount")} reject={Point("RejectCount")} temperature={Point("Temperature")} heartbeat={Point("MesHeartbeat")}")),
                new DemoAction("BEAT", "Write heartbeat", 20, "WriteTags",
                    WriteParameters("MES heartbeat", ("MesHeartbeat", $"Number({Point("MesHeartbeat")}) + 1")),
                    SynchronizationQueue: commandQueue),
            ]));

        // 3. Interval trigger with a formula: only while the press warms up.
        groups.Add(new DemoActionGroup(
            "SIM-WARMUP",
            "Warm-up indication (interval with formula)",
            "Every 5 seconds, but only while the machine runs and is more than 20 degrees below its set-point.",
            ["State", "Temperature", "TemperatureSetpoint", "AndonLamp"],
            NoTriggers,
            false, false, false,
            IntervalSeconds: 5,
            IntervalCondition: $"{Point("State")} == 1 && {Point("Temperature")} < {Point("TemperatureSetpoint")} - 20",
            ExecuteOnPointChange: false,
            ChangeCondition: null,
            Actions:
            [
                new DemoAction("LOG", "Log warm-up", 10, "LogToFile",
                    LogParameters("sim-warmup.log", $"warming up: {Point("Temperature")} of {Point("TemperatureSetpoint")}")),
                new DemoAction("LAMP", "Yellow stack light", 20, "WriteTags",
                    WriteParameters("Warm-up", ("AndonLamp", "2")),
                    SynchronizationQueue: commandQueue),
            ]));

        // 4. Point change with a formula: every tenth good part starts a business process.
        groups.Add(new DemoActionGroup(
            "SIM-PART-MILESTONE",
            "Every 10th good part (point change with formula)",
            "Runs when the good counter changes and is a multiple of 10: logs it and starts the demo process.",
            ["GoodCount", "Running"],
            TriggerTagCodes: ["GoodCount"],
            ExecuteOnStartup: false,
            ExecuteOnShutdown: false,
            ExecuteOnRefresh: false,
            IntervalSeconds: null,
            IntervalCondition: null,
            ExecuteOnPointChange: true,
            ChangeCondition: $"{Point("Running")} == true && Number({Point("GoodCount")}) % 10 == 0",
            Actions:
            [
                new DemoAction("LOG", "Log milestone", 10, "LogToFile",
                    LogParameters("sim-milestones.log", $"milestone: {Point("GoodCount")} good parts (was {Point("GoodCount", "Previous")})")),
                new DemoAction("PROCESS", "Start milestone process", 20, "InvokeProcess",
                    new
                    {
                        processCode = OpcDemoSettings.ProcessCode,
                        businessKeyTemplate = $"MILESTONE-{Point("GoodCount")}",
                        inputs = new Dictionary<string, string> { ["goodCount"] = Point("GoodCount") },
                    },
                    SynchronizationQueue: "SIM-PROCESS",
                    IsPersistent: true,
                    MaximumAttempts: 5,
                    RetryDelaySeconds: 5),
            ]));

        // 5. Point change with a formula: an alarm raises Andon and lights the red lamp.
        groups.Add(new DemoActionGroup(
            "SIM-FAULT",
            "Machine fault (point change with formula)",
            "When an alarm text appears: raise a maintenance Andon call, red stack light, message on the panel.",
            ["Alarm", "AlarmText", "State", "AndonLamp", "OperatorMessage"],
            // The trigger is the alarm TEXT: it changes together with the flag, and the Machine Integrator applies the
            // samples of one upload in time order, so the flag is already known when the text triggers.
            TriggerTagCodes: ["AlarmText"],
            ExecuteOnStartup: false,
            ExecuteOnShutdown: false,
            ExecuteOnRefresh: false,
            IntervalSeconds: null,
            IntervalCondition: null,
            ExecuteOnPointChange: true,
            ChangeCondition: $"{Point("Alarm")} == true && Len({Point("AlarmText")}) > 0",
            Actions:
            [
                new DemoAction("ANDON", "Raise maintenance Andon", 10, "RaiseAndon",
                    new
                    {
                        machineId,
                        category = "Maintenance",
                        messageTemplate = $"Press 1 fault: {Point("AlarmText")}",
                    },
                    IsPersistent: true),
                new DemoAction("LAMP", "Red stack light and message", 20, "WriteTags",
                    WriteParameters(
                        "Machine fault",
                        ("AndonLamp", "3"),
                        ("OperatorMessage", "'FAULT - maintenance called'")),
                    SynchronizationQueue: commandQueue,
                    IsPersistent: true),
                new DemoAction("LOG", "Log fault", 30, "LogToFile",
                    LogParameters("sim-faults.log", $"FAULT {Point("AlarmText")} state={Point("State")}")),
            ]));

        groups.Add(new DemoActionGroup(
            "SIM-FAULT-CLEARED",
            "Fault cleared (point change with formula)",
            "When the alarm goes away: green stack light and a message on the panel.",
            ["Alarm", "AndonLamp", "OperatorMessage"],
            TriggerTagCodes: ["Alarm"],
            ExecuteOnStartup: false,
            ExecuteOnShutdown: false,
            ExecuteOnRefresh: false,
            IntervalSeconds: null,
            IntervalCondition: null,
            ExecuteOnPointChange: true,
            ChangeCondition: $"{Point("Alarm")} == false && {Point("Alarm", "Previous")} == true",
            Actions:
            [
                new DemoAction("LAMP", "Green stack light and message", 10, "WriteTags",
                    WriteParameters(
                        "Fault cleared",
                        ("AndonLamp", "1"),
                        ("OperatorMessage", "'Fault cleared'")),
                    SynchronizationQueue: commandQueue,
                    IsPersistent: true),
            ]));

        // 6. Plain point change trigger: log every state change.
        groups.Add(new DemoActionGroup(
            "SIM-STATE-LOG",
            "State changes (point change)",
            "Logs every change of the machine state with the previous state.",
            ["State"],
            TriggerTagCodes: ["State"],
            ExecuteOnStartup: false,
            ExecuteOnShutdown: false,
            ExecuteOnRefresh: false,
            IntervalSeconds: null,
            IntervalCondition: null,
            ExecuteOnPointChange: true,
            ChangeCondition: null,
            Actions:
            [
                new DemoAction("LOG", "Log state change", 10, "LogToFile",
                    LogParameters("sim-states.log", $"state {Point("State", "Previous")} -> {Point("State")}")),
            ]));

        // 7. Manual groups: commands to the machine. Run them from the portal (Run now) or the API.
        groups.Add(new DemoActionGroup(
            "SIM-CMD-START",
            "Command: start machine (manual)",
            "Run now: writes StartCommand = true. The simulator starts, resets the command and raises CommandAck.",
            ["StartCommand", "CommandAck", "State"],
            NoTriggers,
            false, false, false, null, null, false, null,
            Actions:
            [
                new DemoAction("START", "Write start command", 10, "WriteTags",
                    WriteParameters("Start from MES", ("StartCommand", "true")),
                    SynchronizationQueue: commandQueue,
                    IsPersistent: true,
                    MaximumAttempts: 5),
            ]));
        groups.Add(new DemoActionGroup(
            "SIM-CMD-STOP",
            "Command: stop machine (manual)",
            "Run now: writes StopCommand = true.",
            ["StopCommand", "CommandAck", "State"],
            NoTriggers,
            false, false, false, null, null, false, null,
            Actions:
            [
                new DemoAction("STOP", "Write stop command", 10, "WriteTags",
                    WriteParameters("Stop from MES", ("StopCommand", "true")),
                    SynchronizationQueue: commandQueue,
                    IsPersistent: true,
                    MaximumAttempts: 5),
            ]));
        groups.Add(new DemoActionGroup(
            "SIM-CMD-RESET",
            "Command: reset fault (manual)",
            "Run now: writes ResetCommand = true.",
            ["ResetCommand", "CommandAck", "State"],
            NoTriggers,
            false, false, false, null, null, false, null,
            Actions:
            [
                new DemoAction("RESET", "Write reset command", 10, "WriteTags",
                    WriteParameters("Reset from MES", ("ResetCommand", "true")),
                    SynchronizationQueue: commandQueue,
                    IsPersistent: true,
                    MaximumAttempts: 5),
            ]));
        groups.Add(new DemoActionGroup(
            "SIM-RECIPE",
            "Load recipe 2 (manual)",
            "Run now: writes recipe number, temperature and speed set-points in one action.",
            ["RecipeNumber", "TemperatureSetpoint", "SpeedSetpoint"],
            NoTriggers,
            false, false, false, null, null, false, null,
            Actions:
            [
                new DemoAction("RECIPE", "Write recipe values", 10, "WriteTags",
                    WriteParameters(
                        "Load recipe 2",
                        ("RecipeNumber", "2"),
                        ("TemperatureSetpoint", "185"),
                        ("SpeedSetpoint", "1500")),
                    SynchronizationQueue: commandQueue,
                    IsPersistent: true),
            ]));

        return groups;
    }
}
