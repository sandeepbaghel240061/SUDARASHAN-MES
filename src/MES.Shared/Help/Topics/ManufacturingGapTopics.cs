namespace MES.Shared.Help;

/// <summary>Help for recipes, batch records, shipping, energy, supplier quality, document control, defect level rules and capacity.</summary>
internal static class ManufacturingGapTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/recipes", "Recipes", "A recipe says how a batch of a product is made: the ingredients, the phases in order and the process parameters with their limits. A released recipe is frozen; changes go into a new revision.")
            .Operation("Create a recipe", "Enter code, revision, name, product material code and the batch size; press Create draft recipe.", "The recipe is a draft. Add ingredients (with tolerance), phases and parameters while it is a draft.")
            .Operation("Release", "Press Release on a draft that has at least one phase and one ingredient.", "A released recipe can no longer be changed. Use New revision to change it; the new revision is a draft.")
            .Field("Critical parameter", "A parameter that must be recorded before its phase can be completed in a batch.")
            .Field("Tolerance", "How far an ingredient may differ from its planned quantity, in percent, before a deviation note is needed.")
            .Example("Recipe SYRUP revision A for 100 kg: 40 kg sugar, 60 kg water, phase 1 Mix with a critical temperature of 60 to 80 degrees.")
            .Build();

        yield return HelpTopicBuilder.For("/batches", "Batch records", "A batch record is the proof of one batch made from a released recipe: what was weighed with which lot, which phases were done and which process values were recorded.")
            .Operation("Create and start a batch", "Choose a released recipe, enter the planned quantity and press Create batch; then press Start.", "The ingredient quantities are scaled to the planned quantity.")
            .Operation("Weigh an ingredient", "Enter the weighed quantity and the lot number and press Weigh. If the weight is outside the limits, enter a deviation note first.", "The lot is stored in the batch record for traceability.")
            .Operation("Work the phases", "Start a phase, record its values, complete it. Phases run in order.", "A value outside its limits needs a deviation note and counts as a deviation of the batch.")
            .Operation("Complete", "Enter the quantity made and the product lot and press Complete batch. All phases must be done and all ingredients weighed.")
            .Field("Deviations", "Number of weights and process values that were outside their limits.")
            .Example("Weigh 40.5 kg of sugar from lot S-100, record the mixing temperature 72 degrees, complete the phase, then complete the batch with 98 kg of lot B-1.")
            .Build();

        yield return HelpTopicBuilder.For("/shipping", "Packaging and shipping", "Pack serial-numbered units into cartons and pallets, close them and put them on a shipment. The serial number can be traced to its carton, pallet and shipment.")
            .Operation("Pack", "Create a handling unit, select it, enter a serial number and press Pack serial. For material without serial numbers enter the material and quantity.", "A serial number must be in stock, in one active handling unit only and must have no open defect.")
            .Operation("Close and ship", "Close the handling unit, create a shipment, add the closed unit and press Ship.", "A unit with an open defect cannot be shipped; this is checked again when the shipment is shipped.")
            .Operation("Trace", "Enter a serial number under Trace a serial number.")
            .Field("Handling unit", "A carton, pallet or container that holds units.")
            .Example("Pack serials PUMP-0001 and PUMP-0002 into carton HU-1, close it, add it to a shipment for the customer and ship it.")
            .Build();

        yield return HelpTopicBuilder.For("/energy", "Energy and sustainability", "Meters for electricity, gas, water, compressed air and steam. The consumption is the difference between two cumulative readings; with an emission factor it becomes kilograms of CO2 equivalent.")
            .Operation("Add a meter", "Enter code, name, energy type and unit and press Add meter.")
            .Operation("Record a reading", "Press Record reading on a meter, enter the meter value, optionally the production order the energy belongs to, and save.", "The first reading is the starting point. A value lower than the last one is refused unless you tick that the meter was replaced.")
            .Operation("Emission factors", "Enter energy type, unit and kilograms CO2e per unit and press Set factor.", "The latest factor valid at the time of a reading is used. The summary warns when a factor is missing.")
            .Field("Summary", "Consumption and CO2e of the last 30 days per energy type and per production order.")
            .Example("Meter EL-1 read 1000 kWh on Monday and 1400 kWh on Tuesday for order PO-1: 400 kWh, 200 kg CO2e at 0.5 kg per kWh.")
            .Build();

        yield return HelpTopicBuilder.For("/supplier-quality", "Supplier quality", "The supplier scorecard rates each supplier from the incoming inspections and nonconformances. A corrective action request (SCAR) asks a supplier to find the cause and fix a problem.")
            .Operation("Send a SCAR", "Enter the supplier code, the problem and the days until the response is due; press Send SCAR.")
            .Operation("Record the response", "Enter root cause and supplier action and press Record response on the SCAR.", "A SCAR without a response after its due date is overdue.")
            .Operation("Close", "After reviewing the response press Close, effective or Close, not effective. Not effective needs a comment.")
            .Field("Score", "Acceptance rate of decided lots (a lot accepted with deviation counts half) minus 5 points per overdue SCAR.")
            .Field("Rating", "A from 95, B from 85, C from 70, otherwise D.")
            .Example("Supplier with 9 accepted lots and 1 rejected: 90 percent, rating B; one overdue SCAR lowers the score to 85.")
            .Build();

        yield return HelpTopicBuilder.For("/documents", "Document control", "Controlled documents such as procedures and work instructions have numbered revisions. Only the effective revision may be used. The author of a revision cannot approve it.")
            .Operation("Create a document", "Enter code, title, category and the file path or link; press Create document.", "Revision 1 is a draft.")
            .Operation("Review and approve", "The author presses Send to review; another person with approval rights presses Approve or Reject (with a reason).", "Approving makes the revision effective and the older one superseded.")
            .Operation("Acknowledge", "Press I have read this on a document that needs acknowledgement.", "A banner on top lists the documents you still have to confirm. A new effective revision must be confirmed again.")
            .Field("Next review", "Date by which the effective revision must be reviewed again, when the document has a review interval.")
            .Example("Anna creates SOP-001 and sends it to review; Ben approves it; every operator confirms that they read it.")
            .Build();

        yield return HelpTopicBuilder.For("/defect-levels", "Defect level rules", "Choose whether defects are logged against the production order or against single units. The most specific rule wins: product, then production line, then plant.")
            .Operation("Add a rule", "Choose what the rule applies to (plant, production line or product), choose the item and the level, and press Save rule.", "With the level Unit a defect report needs a serial number; with Production order it needs the order number.")
            .Operation("Remove a rule", "Press Remove. Without a rule a defect may be logged with or without order and serial number.")
            .Field("Applies to", "Plant, production line or product. A product rule beats a line rule, and a line rule beats a plant rule.")
            .Example("Plant P1 logs per order, but product PUMP is logged per unit because every pump has a serial number.")
            .Build();

        yield return HelpTopicBuilder.For("/production/capacity", "Capacity load", "Compares the work still to be done with the shift time available at each work center, day by day, so you can see overloaded days before they happen.")
            .Operation("Show the load", "Choose the plant and the number of days and press Show.", "Run the finite schedule first so the work is placed on days. Operations that are not scheduled yet are shown as not scheduled.")
            .Field("Available time", "Shift time of the plant (holidays and shutdowns taken off) times the capacity units of the work center.")
            .Field("Overloaded day", "A day on which the load is more than the available time. It is shown in red.")
            .Example("A work center with one machine and one 8 hour shift has 8 hours a day; 10 hours of scheduled work on a day shows 125 percent in red.")
            .Build();
    }
}
