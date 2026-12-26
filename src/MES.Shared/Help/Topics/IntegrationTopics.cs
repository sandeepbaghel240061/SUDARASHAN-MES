namespace MES.Shared.Help;

/// <summary>Help for ERP/PLM integration, the Machine Integrator and electronic manufacturing records.</summary>
internal static class IntegrationTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/integration", "Integration connections", "Connections to ERP, PLM and other systems. Secrets are never stored here: name the secret and set its value in the server configuration.")
            .Operation("New connection", "Press New connection.", "Enter name, system type, address and the secret name.", "Save.")
            .Operation("Test", "Press Test and read the result.")
            .Field("Secret name", "Key under Integration:Secrets in the server configuration.")
            .Example("Connection 'DEMO-ERP', REST, https://erp.example.test/api, secret demo-erp-key.")
            .Build();

        yield return HelpTopicBuilder.For("/integration/flows", "Integration flows", "Which data moves between the MES and a system, and how names and values are translated.")
            .Operation("New flow", "Press New flow, pick connection, direction and event.")
            .Operation("Map fields", "Press Add field: source field, target field, optional value translation.")
            .Operation("Test the mapping", "Press Try it with a sample message.")
            .Example("Outbound flow 'ProductionOrderCompleted': orderNumber to AUFNR, quantity to GAMNG.")
            .Build();

        yield return HelpTopicBuilder.For("/integration/messages", "Integration messages", "Everything sent to or received. Outbound is retried; failed incoming waits for a person.")
            .Operation("Send now", "Press Send due messages now.")
            .Operation("Fix failures", "Open a failed message, fix the cause, press Retry; press Discard if not needed.")
            .Example("Message failed with 'Material DEMO-FG-PUMP unknown in ERP'; add the material there and press Retry.")
            .Build();

        yield return HelpTopicBuilder.For("/integrator", "Machine Integrator", "Gateways, connections, points and action groups with status, and the queue of action runs.")
            .Operation("Watch runs", "Read the run queue; press Retry or Cancel on a run.")
            .Operation("Go to groups", "Press Action groups.")
            .Example($"A run of 'Count parts' for {DemoDataSet.SampleMachineCode} failed once and is waiting for retry.")
            .Build();

        yield return HelpTopicBuilder.For("/integrator/events", "Integrator event log", "What happened to the actions of the action groups: queued, done, failed or dropped.")
            .Operation("Find an event", "Choose a group or a status, or type text into Search.")
            .Operation("Sort", "Switch Oldest first on or off.")
            .Example("Search 'disk full' to see which action of which group failed and when.")
            .Build();

        yield return HelpTopicBuilder.For("/integrator/action-groups", "Action groups", "Watch machine points and run actions on start-up, on an interval or when a point changes.")
            .Operation("Create", "Press New action group, name it and choose the trigger.")
            .Operation("Move between systems", "Export JSON, Import, or Copy.")
            .Operation("Apply changes", "Press Refresh runtime configuration.")
            .Example("Group 'Report torque' triggers when point 'Torque OK' changes to true.")
            .Build();

        yield return HelpTopicBuilder.For("/integrator/action-groups/{Id}", "Action group detail", "Actions of one group.")
            .Operation("Add an action", "Press New action, choose type and fill its settings.")
            .Operation("Check a formula", "Press Calculate with current values.")
            .Operation("Run", "Press Run now for a test run.")
            .Example("Action 'Report good part': quantity = count - lastCount.")
            .Build();

        yield return HelpTopicBuilder.For("/electronic-records/definitions", "Electronic record definitions", "Design what is collected: report key, records, fields and signatures. Fixed once the first report exists.")
            .Operation("Design", "Press New definition, then Add record and Add field.")
            .Operation("Signatures", "Press New signature definition, then Add step with the required role.")
            .Example("Definition 'Pump assembly record' keyed by order number, records Torque and Leak test, signature by Quality.")
            .Build();

        yield return HelpTopicBuilder.For("/electronic-records", "Electronic manufacturing records", "Reports of data collected on the shop floor. Signatures need your password and the right role.")
            .Operation("Open a report", "Press Open report and pick the definition and key.")
            .Operation("Correct", "Press Correct, change the value and give a reason; the old value stays in history.")
            .Operation("Sign", "Press Request signature, then Sign with your password.")
            .Example("Report for order PO-1001: torque 40.1 Nm entered, corrected to 39.9 with reason 'typo', signed by quality inspector.")
            .Build();
    }
}
