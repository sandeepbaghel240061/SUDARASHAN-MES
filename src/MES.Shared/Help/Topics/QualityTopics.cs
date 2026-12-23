namespace MES.Shared.Help;

/// <summary>Help for quality management.</summary>
internal static class QualityTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/quality", "Quality dashboard", "Inspections waiting, nonconformances, corrective actions and the most frequent defects.")
            .Operation("Use", "Click a tile to open its list.")
            .Example("2 inspection lots waiting for a decision, 1 open nonconformance.")
            .Build();

        yield return HelpTopicBuilder.For("/quality/setup", "Defect codes and sampling plans", "The defect catalog and the sampling plans that set sample size and acceptance number.")
            .Operation("New defect code", "Press New defect code, enter code, name, severity.")
            .Operation("New sampling plan", "Press New sampling plan; enter lot-size ranges, sample size and acceptance number.")
            .Operation("Try a plan", "Press Try and enter a lot size to see the sample size.")
            .Example("Defect SCR-DIM 'Dimension out of tolerance', major. Lot size 500 gives sample 50, accept 3.")
            .Build();

        yield return HelpTopicBuilder.For("/quality/plans", "Inspection plans", "What to inspect for a material: characteristics, limits, sampling and severity. Versioned; a second person releases.")
            .Operation("New plan", "Press New plan, pick the material and type (incoming, in-process, final), save.")
            .Example($"Incoming plan for {DemoDataSet.SteelBarMaterialCode}: diameter 40.00 +/- 0.05 mm, hardness 180-220 HB.")
            .Build();

        yield return HelpTopicBuilder.For("/quality/plans/{PlanId}", "Inspection plan detail", "Characteristics and release of one plan.")
            .Operation("Edit header", "Press Edit header.")
            .Operation("Add a characteristic", "Press Add characteristic: name, type, lower and upper limit, unit.")
            .Operation("Release", "Another user presses Release.")
            .Operation("Change", "Press New version or Make obsolete.")
            .Example("Characteristic 'Diameter' lower 39.95, upper 40.05, unit MM.")
            .Build();

        yield return HelpTopicBuilder.For("/quality/inspections", "Inspections", "Inspection lots for incoming goods, in-process and final inspection. Receipts into quarantine create lots automatically.")
            .Operation("Create a lot", "Press New inspection lot, pick the plan and material lot, save.")
            .Example("Receipt of steel lot L-2026-001 creates an inspection lot with sample size 8.")
            .Build();

        yield return HelpTopicBuilder.For("/quality/inspections/{InspectionLotId}", "Inspection lot detail", "Enter results and decide.")
            .Operation("Record results", "Type a measurement for every characteristic and sample.")
            .Operation("Decide", "Press Usage decision: accept, accept with deviation or reject; accepted lots become Released.")
            .Operation("Cancel", "Press Cancel lot.")
            .Example("8 diameters between 39.98 and 40.03: accept; lot L-2026-001 becomes Released.")
            .Build();

        yield return HelpTopicBuilder.For("/quality/nonconformances", "Nonconformances", "Defects found in inspection, production, at the supplier or by the customer.")
            .Operation("Raise", "Press Raise nonconformance, pick source, item, quantity and defect code.")
            .Example("5 pumps with leaking seal found in final test, defect LEAK.")
            .Build();

        yield return HelpTopicBuilder.For("/quality/nonconformances/{NonconformanceId}", "Nonconformance detail", "Disposition and closure.")
            .Operation("Disposition", "Press Disposition: use as is, rework, scrap or return to supplier.")
            .Operation("Link a CAPA", "Press Corrective action.")
            .Operation("Close or cancel", "Press Close when done, Cancel if raised in error.")
            .Example("Disposition rework, then close after 5 pumps pass retest.")
            .Build();

        yield return HelpTopicBuilder.For("/quality/capa", "Corrective and preventive actions", "8D problem solving: team, problem, containment, root cause, actions, verification.")
            .Operation("New CAPA", "Press New CAPA with title, problem and owner.")
            .Example("CAPA-1 'Seal leakage', owner Asha Patil.")
            .Build();

        yield return HelpTopicBuilder.For("/quality/capa/{CorrectiveActionId}", "CAPA detail", "Work through one 8D.")
            .Operation("Fill the 8D", "Press Add for team members and causes; Add action for actions with owner and due date.")
            .Operation("Progress", "Press Start actions, Complete on each action, Request verification, then Verify effectiveness.")
            .Operation("Cancel", "Press Cancel with a reason.")
            .Example("Root cause: seal groove too deep; action: change tool, due in 14 days.")
            .Build();

        yield return HelpTopicBuilder.For("/quality/spc", "Statistical process control", "Control charts and capability. Red points break a run rule.")
            .Operation("Chart", "Pick a characteristic and range to see the chart, Cp and Cpk.")
            .Example("Diameter with Cpk 1.45 is capable; a red point means 8 points in a row above the mean.")
            .Build();
    }
}
