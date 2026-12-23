namespace MES.Shared.Help;

/// <summary>Help for maintenance, calibration, tools and workforce.</summary>
internal static class MaintenanceWorkforceTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/maintenance", "Maintenance dashboard", "Breakdowns, due maintenance, calibrations, tool life and reliability (last 90 days).")
            .Operation("Use", "Click a tile to open its list.")
            .Example($"{DemoDataSet.SampleMachineCode}: 1 breakdown, MTTR 45 minutes.")
            .Build();

        yield return HelpTopicBuilder.For("/maintenance/work-orders", "Maintenance work orders", "Breakdowns, repairs and planned work.")
            .Operation("Report a breakdown", "Press Report breakdown, pick equipment, describe the failure.")
            .Operation("New work order", "Press New work order for planned work.")
            .Example($"Breakdown on {DemoDataSet.SampleMachineCode}: 'Torque controller not responding'.")
            .Build();

        yield return HelpTopicBuilder.For("/maintenance/work-orders/{WorkOrderId}", "Work order detail", "Execute one work order.")
            .Operation("Run it", "Assign, Start work, then Complete with the work done and time spent.")
            .Operation("Pause or revisit", "Put on hold and Resume; Reopen a completed one; Cancel if not needed.")
            .Example("Assign to a technician, start, replace cable, complete with 40 minutes.")
            .Build();

        yield return HelpTopicBuilder.For("/maintenance/plans", "Maintenance plans", "Preventive, predictive, inspection and calibration plans by calendar interval, usage or both.")
            .Operation("New plan", "Press New plan with equipment, type and interval.")
            .Operation("Generate work", "Press Create due work orders now.")
            .Example("Lubricate every 30 days or 100000 cycles, whichever comes first.")
            .Build();

        yield return HelpTopicBuilder.For("/maintenance/plans/{PlanId}", "Maintenance plan detail", "Tasks and schedule of one plan.")
            .Operation("Edit tasks", "Press Add task with instruction and estimated minutes; Edit the plan.")
            .Operation("Schedule", "Press Create work order now or Reschedule; Record usage with Record.")
            .Example("Task 1 'Grease spindle', 15 minutes.")
            .Build();

        yield return HelpTopicBuilder.For("/maintenance/equipment", "Assets and reliability", "Maintenance state, calibration intervals, MTBF, MTTR and availability.")
            .Operation("Calculate", "Pick a period and press Calculate.")
            .Example($"{DemoDataSet.SampleMachineCode}: MTBF 320 h, MTTR 0.8 h, availability 99.7 %.")
            .Build();

        yield return HelpTopicBuilder.For("/maintenance/equipment/{EquipmentId}", "Asset detail", "State and history of one asset.")
            .Operation("Record calibration", "Press Record calibration.")
            .Operation("Retire", "Press Retire when scrapped.")
            .Example("Retire an old fixture; it disappears from planning.")
            .Build();

        yield return HelpTopicBuilder.For("/maintenance/calibrations", "Calibration", "Due list and records with as-found and as-left values.")
            .Operation("Record", "Press Record calibration, pick the equipment.", "Press Add point for each reference and enter as-found and as-left values.", "Save.")
            .Example("Torque wrench at 40 Nm: as-found 41.2, as-left 40.1, pass.")
            .Build();

        yield return HelpTopicBuilder.For("/maintenance/calibrations/{CalibrationId}", "Calibration detail", "One calibration record.")
            .Operation("Check impact", "If it failed, press Find affected production to list orders made since the last good calibration.")
            .Example("As-found out of tolerance: 3 orders since the last calibration need review.")
            .Build();

        yield return HelpTopicBuilder.For("/maintenance/tools", "Tool management", "Tool life, usage, calibration state and where each tool is mounted.")
            .Operation("Check", "Press Check tool to see if it may be used now.")
            .Example("Tool DEMO-TQ-01 has 1200 uses left and is calibrated until 2027-03-01.")
            .Build();

        yield return HelpTopicBuilder.For("/maintenance/tools/{ToolId}", "Tool detail", "One tool.")
            .Operation("Calibrate", "Press Record calibration.")
            .Example("Record a calibration valid for 180 days.")
            .Build();

        yield return HelpTopicBuilder.For("/workforce", "Skill matrix", "Who may do what. Skill-requiring operations can only be started by qualified operators.")
            .Operation("Grant", "Press Grant qualification, pick operator, skill and validity.")
            .Example($"Grant {DemoDataSet.FirstOperatorNumber} skill TORQUE until 2027-12-31.")
            .Build();

        yield return HelpTopicBuilder.For("/workforce/skills", "Skills", "Skill catalog.")
            .Operation("New skill", "Press New skill with code and name.")
            .Example("Skill TORQUE 'Torque tool operation'.")
            .Build();

        yield return HelpTopicBuilder.For("/workforce/qualifications", "Qualifications", "Certifications and training: validity, renewal and revocation.")
            .Operation("Grant or renew", "Press Grant qualification; renew by granting again with a new date.")
            .Example("Qualification valid 2026-12-01 to 2027-11-30.")
            .Build();

        yield return HelpTopicBuilder.For("/workforce/labor", "Labor report", "Quantities and labor time per operator.")
            .Operation("Show", "Pick operator and dates, press Show.")
            .Example($"{DemoDataSet.FirstOperatorNumber}: 6.5 h booked, 300 good.")
            .Build();
    }
}
