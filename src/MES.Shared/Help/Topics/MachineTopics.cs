namespace MES.Shared.Help;

/// <summary>Help for machine integration and Andon.</summary>
internal static class MachineTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/machines/monitor", "Machine monitor", "Live state of every connected machine, refreshed every 5 seconds.")
            .Operation("Watch", "Colours show state: running, idle, down or offline. Click a machine for its detail.")
            .Example($"{DemoDataSet.SampleMachineCode} shows Offline until a gateway sends data.")
            .Build();

        yield return HelpTopicBuilder.For("/machines/{MachineId}", "Machine detail", "State, signals, alarms and history of one machine.")
            .Operation("See history", "Press History and pick a time range.")
            .Operation("Write a value", "Press Write, enter tag and value; supervisors only.")
            .Operation("Acknowledge an alarm", "Press Acknowledge on an alarm.")
            .Example($"On {DemoDataSet.SampleMachineCode} write the torque setpoint 40 Nm.")
            .Build();

        yield return HelpTopicBuilder.For("/machines/gateways", "Edge gateways", "Gateway computers near the machines. They buffer data offline and forward it.")
            .Operation("Register", "Press New gateway, enter code and name, save.")
            .Operation("Edit", "Press Edit to rename or rotate the key.")
            .Example("Gateway GW-PUN1-01 for plant PUN1.")
            .Build();

        yield return HelpTopicBuilder.For("/machines/connections", "Machine connections", "How each machine is reached: gateway, protocol, address and polling.")
            .Operation("Create", "Press New connection.", "Pick machine, gateway, protocol, address and polling interval.", "Save; open it to add tags.")
            .Field("Protocol", "OPC UA, MQTT, Modbus or simulated.")
            .Example($"Machine {DemoDataSet.SampleMachineCode}, protocol OPC UA, opc.tcp://192.168.1.50:4840, poll 1000 ms.")
            .Build();

        yield return HelpTopicBuilder.For("/machines/connections/{ConnectionId}", "Connection detail", "Tags, alarm rules and handshakes of one connection.")
            .Operation("Live view", "Press Live view for current values.")
            .Operation("Add a tag", "Press Add tag, give name, address, type and the meaning (state, count, torque).")
            .Operation("Add an alarm rule", "Press Add alarm rule with condition and severity.")
            .Operation("Edit or remove", "Use Edit, Remove or Delete.")
            .Example("Tag 'Torque' ns=2;s=Torque, Double, alarm when above 45 Nm (Warning).")
            .Build();

        yield return HelpTopicBuilder.For("/machines/alarms", "Machine alarms", "Alarms raised by machine signals. Active alarms clear themselves.")
            .Operation("Acknowledge", "Select an alarm and press Acknowledge.")
            .Example("Alarm 'Torque high' on TRQ-0001, acknowledge with a note.")
            .Build();

        yield return HelpTopicBuilder.For("/andon/board", "Andon board", "Line performance for the current shift, refreshed every 10 seconds, for a shop floor display.")
            .Operation("Show on a screen", "Open in full screen; no input needed.")
            .Example($"Line {DemoDataSet.SampleLineCode}: target 500, actual 120, OEE 78 %, 1 open call.")
            .Build();

        yield return HelpTopicBuilder.For("/andon/calls", "Andon calls", "Calls for help from operators and machine alarms. Unacknowledged calls escalate.")
            .Operation("Raise", "Press Raise Andon; pick the work center and call type.")
            .Operation("Acknowledge", "A responder presses Acknowledge.")
            .Operation("Resolve", "Press Resolve with the fix.")
            .Example($"Raise 'Material shortage' at {DemoDataSet.SampleWorkCenterCode}; the Team Leader acknowledges, stores brings seals, resolve.")
            .Build();

        yield return HelpTopicBuilder.For("/andon/rules", "Andon escalation rules", "Who is notified, and when, while a call is not acknowledged.")
            .Operation("New rule", "Press New rule, choose call type, level, minutes and role.", "Save.")
            .Operation("Edit", "Press Edit.")
            .Field("Level", "Level 1 is notified at once; higher levels after the given minutes.")
            .Example("Level 1 Team Leader at 0 min, level 2 Production Supervisor at 5 min.")
            .Build();
    }
}
