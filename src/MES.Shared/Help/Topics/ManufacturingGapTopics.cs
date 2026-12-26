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

        yield return HelpTopicBuilder.For("/time-labor", "Time and labor", "Working time per person: on production orders (direct time) or on indirect activities such as cleaning, training or waiting.")
            .Operation("Clock in", "Choose an activity or enter a production order number and press Clock in. If you are already clocked in, that record is closed at this moment (you switch over).")
            .Operation("Clock out", "Press Clock out when you stop.")
            .Operation("Correct and approve", "A supervisor can correct the times of a closed record (for example a forgotten clock-out) with a reason, and approves records. Nobody approves their own time.", "Approved records cannot be changed.")
            .Field("Timesheet", "Direct and indirect minutes per person for the last 7 days, with the number of records not yet approved.")
            .Example("Anna clocks in on order PO-5 at 06:00, switches to Cleaning at 10:00 and clocks out at 10:30: 240 direct and 30 indirect minutes.")
            .Build();

        yield return HelpTopicBuilder.For("/issues", "Issues", "A list of problems from the shop floor with owner, due date and history, so that nothing is forgotten.")
            .Operation("Report an issue", "Enter what is wrong, category and severity, optionally the order or equipment, and press Report issue.", "The due date follows the severity: critical 4 hours, high 1 day, medium 3 days, low 7 days.")
            .Operation("Work on it", "A supervisor assigns it (type the name in the box and press Assign), the owner comments and resolves it with a resolution.")
            .Operation("Close it", "A different person confirms and closes it. A closed or resolved issue can be reopened.")
            .Operation("Escalate", "Escalate overdue raises the level of every overdue open issue by one (up to 3) and gives it new time.")
            .Example("Critical issue: the filler leaks. It is due in 4 hours; if nobody solved it, Escalate overdue marks it level 1.")
            .Build();

        yield return HelpTopicBuilder.For("/cockpit", "Operations cockpit", "One page that shows what needs attention in the plant right now.")
            .Operation("Read the tiles", "Each tile is a count (orders in execution and on hold, Andon calls, machine alarms, nonconformances, maintenance, batches, issues, warehouse tasks, people clocked in, scales to calibrate, containment cases). Yellow and red tiles need action; press a tile to open its page.", "You only see tiles for areas you may read.")
            .Operation("Refresh", "Press Refresh to count again.")
            .Example("Two overdue issues and one critical machine alarm: both tiles are coloured, the rest is grey.")
            .Build();

        yield return HelpTopicBuilder.For("/containment", "Containment", "Stop the damage first: a case for a suspect lot, order or process, with actions that must all be done before it can be closed.")
            .Operation("Open a case", "Enter title and reason, and optionally material, lot and production order. Actions to block the lot and hold the order are suggested.")
            .Operation("Do an action", "Press Done on an action. Block lot blocks the lot in stock; Hold order puts the order on hold. Other actions (inspect, sort, notify) are checked off by hand.", "A running operation must be paused before its order can be held.")
            .Operation("Close", "When every action is done, write a closing note and press Close case.")
            .Example("Lot L-77 of RESIN shows contamination: open a case with lot L-77, press Done on Block lot, add an Inspect action for the line leader.")
            .Build();

        yield return HelpTopicBuilder.For("/compliance", "Compliance reports", "Reports for auditors: electronic records (21 CFR Part 11) and personal data (GDPR).")
            .Operation("Part 11 summary", "Choose a period and press Create report: audit trail volume by action and user, electronic signatures by meaning, a check that no signature was changed after signing, and sign-in results with findings in plain words.")
            .Operation("Data subject report", "Enter the user name of a person and press Create report: how many records name the person in each area and their audit trail.", "Nothing is deleted. Batch records and signatures are kept for traceability; deactivate the account to limit use.")
            .Example("An auditor asks who touched batch records in November: create the Part 11 summary for November and open the audit page for details.")
            .Build();

        yield return HelpTopicBuilder.For("/dispensing", "Weighing and dispensing", "Weigh the ingredients of a running batch on a calibrated scale, container by container, with lot check and confirmation by a second person.")
            .Operation("Weigh an ingredient", "Choose the running batch and the scale, press Weigh on the ingredient, enter lot, tare (empty container) and the gross reading and press Record weighing.", "The net weight is gross minus tare. The lot must be released and not expired, and one ingredient uses one lot.")
            .Operation("Several containers", "Weigh each container separately. Tick 'Last container' on the final one: the total is written into the batch record. Below the lower limit a deviation note is required; above the upper limit the weighing is refused.")
            .Operation("Confirm", "A different person presses Confirm on every weighing (four-eyes).")
            .Operation("Scales", "Add a scale with capacity, resolution and calibration interval, and record the calibration. A scale that is not calibrated or whose calibration ran out cannot be used.")
            .Operation("Connect a scale", "Press Connection on a scale: choose Network (host and port) or Serial port (port name and baud rate) and the protocol, save, and press Test reading. Then 'Read scale now' fills the gross weight, or tick 'Take the gross weight from the scale' so nobody types it.", "A weight that is still moving is refused. The unit of the scale must match the unit of the scale setup.")
            .Example("Target 10 kg, tolerance 2 percent: 6.00 kg and 3.95 kg in two containers are 9.95 kg, inside the limits 9.8 to 10.2, so the ingredient can be completed.")
            .Build();

        yield return HelpTopicBuilder.For("/labels", "Label printing", "Labels for lots, serial numbers, locations and handling units, made from templates and printed on network label printers.")
            .Operation("Print a label", "Choose a template, enter the lot, serial, location or unit number, choose the printer and press Print. Use Preview to see the text first.")
            .Operation("Add a printer", "Enter code, name, language (ZPL or plain text), host and port (raw printing is usually port 9100). Without a host the label is only kept in the print log.")
            .Operation("Add a template", "Write the label text with fields in double curly braces, for example {{LotNumber}}. Only fields of the chosen subject, Date and User are allowed.", "Values are cleaned so that they cannot add printer commands.")
            .Example("Template LOT-1 (ZPL): ^XA^FO20,20^FD{{MaterialCode}} {{LotNumber}}^FS^XZ prints the material and lot of the lot you enter.")
            .Build();

        yield return HelpTopicBuilder.For("/wms", "Warehouse tasks", "The work list of the warehouse: putaway after receiving, picking for production orders and replenishment of line-side locations. Completing a task moves the stock.")
            .Operation("Do a task", "Press Take to claim it, bring the material, then press Done and confirm.", "For putaway you may choose another location than the suggested one.")
            .Operation("Fill line-side locations", "Press Run replenishment. For every rule whose stock is at or below the minimum, tasks are created to fill the location up to the maximum.", "Stock that is already on the way is counted, so running it twice does not double the tasks.")
            .Field("Priority", "Replenishment first, then picking, then putaway.")
            .Example("Line-side location LS-1 holds 10 of a part (minimum 20, maximum 100): the run creates tasks for 90, taken from the lots that expire first.")
            .Build();

        yield return HelpTopicBuilder.For("/wms/receiving", "Receiving", "Deliveries announced by the purchasing side. Each line is received separately, so a partial delivery is possible.")
            .Operation("Announce a delivery", "Enter the delivery number, supplier, receiving location and the lines with expected quantities, then press Announce delivery.")
            .Operation("Receive a line", "Open the delivery, press Receive on a line, enter the quantity, lot number and expiry date for lot-controlled material, and receive.", "The goods land in the receiving location and a putaway task is created.")
            .Field("Over-delivery", "More than expected is refused unless the setting wms.receiving.overdelivery.percent allows it.")
            .Example("Delivery D-100 for 500 pieces: receive 300 now (partially received), the other 200 tomorrow.")
            .Build();

        yield return HelpTopicBuilder.For("/wms/picking", "Picking", "Pick lists collect the material of a production order from the storage places to line-side.")
            .Operation("Create a pick list", "Choose the production order and press Create pick list. The destination is the line-side location of the plant unless you choose one.", "Stock that is promised to other open tasks is not offered again. A shortage is shown on the list.")
            .Field("Choice of stock", "Earliest expiry first, then oldest lot. Blocked locations and unusable lots are skipped.")
            .Example("Order PO-7 needs 200 screws: the list takes 120 from the lot that expires first and 80 from the next one.")
            .Build();

        yield return HelpTopicBuilder.For("/wms/counting", "Cycle counting", "A count checks the stock of a warehouse. Counting is blind by default: the counter does not see what the system expects.")
            .Operation("Start a count", "Choose the warehouse, the tolerance in percent and press Start count. A snapshot of the stock is taken.")
            .Operation("Count and submit", "Enter the counted quantity per line and Save, then Submit for review.")
            .Operation("Approve", "A different person with the approval right sees the differences (lines over the tolerance are highlighted), may send the count back, or posts the differences as stock adjustments.", "The person who counted cannot approve.")
            .Field("Serial-controlled materials", "They are not counted by quantity.")
            .Example("Book 100, counted 97, tolerance 2 percent: the line is highlighted; posting changes the stock to 97.")
            .Build();

        yield return HelpTopicBuilder.For("/wms/rules", "Putaway and replenishment rules", "Rules that steer the warehouse: where goods are put away and how much to keep at a location.")
            .Operation("Putaway rule", "Choose material, location and priority (lowest first) and add the rule.", "Without a rule the goods go to a place that already holds the material, otherwise the first free bin or shelf.")
            .Operation("Replenishment rule", "Choose material, location, minimum and maximum quantity.", "Run replenishment on the Warehouse tasks page to create the tasks.")
            .Example("Keep 50 to 200 of part P-1 at line-side LS-1.")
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
