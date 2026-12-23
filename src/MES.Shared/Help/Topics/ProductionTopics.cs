namespace MES.Shared.Help;

/// <summary>Help for production execution screens.</summary>
internal static class ProductionTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/production/orders", "Production orders", "Manufacturing, batch and rework orders created from released routings and BOMs.")
            .Operation("Create an order", "Press New order.", "Pick the product, plant, quantity and due date.", "Save; the order starts as Created.")
            .Field("Quantity", "Number of units to make, in the product's base unit.")
            .Field("Status", "Created, Released, In progress, Completed, On hold or Cancelled.")
            .Example($"New order for {DemoDataSet.PumpProductCode}, plant {DemoDataSet.SamplePlantCode}, quantity 500 PC, due in 7 days.")
            .Build();

        yield return HelpTopicBuilder.For("/production/orders/{Id}", "Production order detail", "Status, operations and material of one order.")
            .Operation("Release", "Press Release so the operations can be dispatched and started.")
            .Operation("Plan", "Press Planning to see material availability and capacity.")
            .Operation("Split or merge", "Press Split to move a quantity to a new order, or Merge to combine orders of the same product.")
            .Operation("Hold and resume", "Press Hold with a reason; press Resume to continue.")
            .Operation("Complete short", "Press Complete short when the order ends below its quantity; give a reason.")
            .Example("Release order PO-1001 (500 PC), split 100 PC off for an urgent customer order.")
            .Build();

        yield return HelpTopicBuilder.For("/production/schedule", "Production scheduling", "Forward scheduling of a plant's open orders over its shift calendar. Preview first, then apply.")
            .Operation("Schedule", "Pick the plant and finite or infinite capacity.", "Press Preview and check the dates.", "Press Apply schedule to store them.")
            .Example($"Preview plant {DemoDataSet.SamplePlantCode}: order PO-1001 runs Monday 06:00 to Tuesday 10:30 across shift A and B.")
            .Build();

        yield return HelpTopicBuilder.For("/production/dispatch", "Dispatching", "Work orders per work center: sequence the queue and allocate machines and operators.")
            .Operation("Allocate", "Pick a work center.", "Select an operation and press Allocate; choose the machine and operator.", "Save.")
            .Operation("Open the terminal", "Press Open terminal to start the job.")
            .Example($"At {DemoDataSet.SampleWorkCenterCode} allocate operation 10 to machine {DemoDataSet.SampleMachineCode} and operator {DemoDataSet.FirstOperatorNumber}.")
            .Build();

        yield return HelpTopicBuilder.For("/production/terminal", "Operator terminal", "Select your work center, pick the next job, start it and report good, scrap and rework.")
            .Operation("Start a job", "Pick your work center.", "Select the next job and press Start.")
            .Operation("Report quantity", "Type good, scrap and rework quantities; press Report.")
            .Operation("Pause or resume", "Press Pause with a reason; Resume continues.")
            .Operation("Finish", "Press Complete operation when the last unit is reported.")
            .Field("Scrap", "Units that are lost; give the defect code.")
            .Example("Operation 10: report 50 good, 1 scrap (code SCR-DIM), then Complete operation.")
            .Build();

        yield return HelpTopicBuilder.For("/production/wip", "Work in process", "Queued and running work per work center, refreshed every 30 seconds.")
            .Operation("Read", "Each row is a work center with queued, running and finished quantities.")
            .Example($"{DemoDataSet.SampleWorkCenterCode}: 1 job running (120 of 500), 2 queued.")
            .Build();

        yield return HelpTopicBuilder.For("/production/history", "Production history", "Every production report (good, scrap, rework) and its reversals, newest first.")
            .Operation("Find a report", "Filter by order, operator or date.")
            .Example("Search order PO-1001 to see each 50-piece report with the operator and time.")
            .Build();
    }
}
