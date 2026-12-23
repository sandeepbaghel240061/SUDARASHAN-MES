namespace MES.Shared.Help;

/// <summary>Help for the engineering screens: BOMs, routings, change orders, equipment and resources.</summary>
internal static class EngineeringTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/engineering/boms", "Bills of materials", "Engineering, manufacturing and other BOMs per product, plant, variant and alternative, with controlled revisions.")
            .Operation("Create a BOM", "Press New BOM.", "Pick the product, BOM type and plant.", "Save, then open it to add components.")
            .Field("BOM type", "Engineering (design), Manufacturing (what is built) or other.")
            .Example($"Create a manufacturing BOM for {DemoDataSet.PumpProductCode} at {DemoDataSet.SamplePlantCode} with 1 x {DemoDataSet.SteelBarMaterialCode} (2.5 KG) and 2 x {DemoDataSet.SealMaterialCode}.")
            .Build();

        yield return HelpTopicBuilder.For("/engineering/boms/{Id}", "BOM detail", "Components and revisions of one BOM.")
            .Operation("Edit the header", "Press Edit, change and save.")
            .Operation("Create a revision", "Press New revision; add or edit component lines with Edit revision.")
            .Operation("Release", "Press Submit for review; a second person presses Approve and release.")
            .Operation("Derive a manufacturing BOM", "On an engineering BOM press Derive MBOM and pick the plant.")
            .Field("Quantity per", "Component quantity for one unit of the parent, in the component's unit.")
            .Field("Scrap %", "Expected loss added when material is planned.")
            .Example($"Revision A: {DemoDataSet.SteelBarMaterialCode} 2.5 KG, scrap 2 %; {DemoDataSet.SealMaterialCode} 2 PC.")
            .Build();

        yield return HelpTopicBuilder.For("/engineering/routings", "Routings", "Operation sequences per product; standard, alternate and rework routings.")
            .Operation("Create a routing", "Press New routing.", "Pick the product, type and scope (plant, line, work center).", "Save and open it to add operations.")
            .Operation("Pick a routing for a product", "Press Select routing to choose among routings of a product.")
            .Example($"Routing for {DemoDataSet.PumpProductCode}: 10 TORQUE at {DemoDataSet.SampleWorkCenterCode}, 20 TEST, 30 PACK.")
            .Build();

        yield return HelpTopicBuilder.For("/engineering/routings/{Id}", "Routing detail", "Operations, resources and checkpoints of one routing.")
            .Operation("Edit or add a revision", "Press Edit, or New revision then Edit revision to add operations.")
            .Operation("Release", "Press Submit for review; a second person presses Approve and release or Reject.")
            .Operation("Retire", "Press Make obsolete on a released revision.")
            .Field("Operation number", "Sequence; use steps of 10 so you can insert later.")
            .Field("Required skill", "Only qualified operators can start the operation.")
            .Example($"Operation 10 TORQUE at {DemoDataSet.SampleWorkCenterCode}, setup 10 min, cycle 45 s, checkpoint 'Torque 38-42 Nm'.")
            .Build();

        yield return HelpTopicBuilder.For("/engineering/change-orders", "Engineering change orders", "ECOs group BOM and routing revisions, route them through approval and release them together.")
            .Operation("Raise an ECO", "Press New change order.", "Enter title, reason and the revisions it contains.", "Save.")
            .Example($"ECO-1 'Change seal on {DemoDataSet.PumpProductCode}': BOM revision B and routing revision B.")
            .Build();

        yield return HelpTopicBuilder.For("/engineering/change-orders/{Id}", "Change order detail", "Approval and implementation of one ECO.")
            .Operation("Submit", "Press Edit if needed, then Submit for approval.")
            .Operation("Approve", "An approver presses Approve step. Use Return for rework or Reject with a reason.")
            .Operation("Implement", "After the last approval press Implement and release; an ECN is issued.")
            .Operation("Cancel", "Press Cancel ECO before implementation.")
            .Example("Quality approves step 1, Production approves step 2, Engineering implements.")
            .Build();

        yield return HelpTopicBuilder.For("/engineering/notices", "Engineering change notices", "ECNs issued when change orders are implemented: what changed and from when.")
            .Operation("Read a notice", "Open a row to see the changed items and the effective date.")
            .Example("ECN-1 effective 2027-01-01 tells the shop floor that seal 30 mm replaces seal 28 mm.")
            .Build();

        yield return HelpTopicBuilder.For("/engineering/where-used", "Where-used analysis", "Find every BOM that uses a material, directly, as a substitute, or through assemblies above it.")
            .Operation("Search", "Pick a material.", "Tick multi-level if you want assemblies above.", "Press Search.")
            .Example($"Search {DemoDataSet.SealMaterialCode}: result shows the BOM of {DemoDataSet.PumpProductCode} with quantity 2.")
            .Build();

        yield return HelpTopicBuilder.For("/engineering/equipment", "Equipment", "Machines, robots, fixtures, molds, gauges and other physical assets with hierarchy, location and properties.")
            .Operation("Create equipment", "Press New equipment.", "Enter number, name, type, parent and location.", "Save.")
            .Operation("Add a property", "Open the equipment, press Add property, give name, value and unit.")
            .Example("Equipment 'DEMO-EQ-01' Torque station fixture, property 'Max torque' 200 Nm.")
            .Build();

        yield return HelpTopicBuilder.For("/engineering/resources", "Manufacturing resources", "Capacities that routing operations consume: machine groups, labour pools, tools and test bays.")
            .Operation("Create a resource", "Press New resource.", "Enter code, name, units, shift hours, efficiency and cost rate.", "Save.")
            .Field("Efficiency", "Share of the shift hours that is really productive, for example 0.85.")
            .Example("Resource 'ASSY-TEAM' Assembly team, 4 units, 8 h shift, efficiency 0.85, 450 per hour.")
            .Build();
    }
}
