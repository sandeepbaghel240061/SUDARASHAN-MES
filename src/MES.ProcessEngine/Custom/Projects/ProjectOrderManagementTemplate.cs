using MES.Domain.ProcessEngine;

namespace MES.ProcessEngine.Custom.Projects;

/// <summary>
/// The Order management sample: a runnable order intake (variables explained one by one), a subprocess, a follow-up that
/// waits for an event, and a reference process that shows the settings of the actions that need master data or machines.
/// Not used (cannot run yet): SQL query, Database operation, C# script, JavaScript.
/// </summary>
internal static partial class ProjectTemplates
{
    private static ProjectTemplateContent BuildOrderManagement(string prefix)
    {
        var content = new ProjectTemplateContent();
        content.Tables.Add(("ORDERS", "Orders", "One row per customer order; the status follows the intake process.",
            new CustomTableBody
            {
                Columns =
                [
                    Column("orderNo", "Order number", required: true, unique: true),
                    Column("customer", "Customer", required: true),
                    Column("productCode", "Product code", required: true),
                    Column("quantity", "Quantity", ProcessVariableType.Number, required: true),
                    Column("unitPrice", "Unit price", ProcessVariableType.Number),
                    Column("valueTotal", "Order value", ProcessVariableType.Number),
                    Column("priority", "Priority", defaultValue: "Normal"),
                    Column("deliveryDate", "Delivery date"),
                    Column("status", "Status", defaultValue: "Created"),
                ],
            }));
        content.Tables.Add(("EVENTS", "Order events", "History of what happened to an order.",
            new CustomTableBody { Columns = [Column("orderNo", "Order number", required: true), Column("event", "Event", required: true), Column("detail", "Detail")] }));
        content.Functions.Add(("ORDER-VALUE", "Order value", "Quantity times unit price; used by the intake process.",
            new CustomFunctionBody
            {
                Parameters = [new CustomParameter { Name = "quantity", Type = ProcessVariableType.Number }, new CustomParameter { Name = "unitPrice", Type = ProcessVariableType.Number }],
                Expression = "quantity * unitPrice",
                Examples = [new CustomFunctionExample { Name = "ten at 2.5", Arguments = new(StringComparer.OrdinalIgnoreCase) { ["quantity"] = "10", ["unitPrice"] = "2.5" }, Expected = "25" }],
            }));
        content.Operations.Add(("CREATE-ORDER", "Create the order", "Saves the order of the process variables in the orders table. Setting: the status to start with.",
            new CustomOperationBody
            {
                Category = "Order management",
                Settings = [new CustomSetting { Name = "initialStatus", Label = "Status to start with", Kind = "Choice", Choices = ["Created", "Approved"], DefaultValue = "Created", Help = "Shown in the designer as a choice; read in the actions as setting.initialStatus." }],
                Outcomes = ["done"],
                Actions =
                [
                    new CustomAction { Type = CustomActionType.CallFunction, Target = prefix + "-ORDER-VALUE", Assignments = "quantity = quantity\nunitPrice = unitPrice", ResultVariable = "valueTotal" },
                    new CustomAction
                    {
                        Type = CustomActionType.TableInsert,
                        Target = prefix + "-ORDERS",
                        Assignments = "orderNo = orderNo\ncustomer = customer\nproductCode = productCode\nquantity = quantity\nunitPrice = unitPrice\nvalueTotal = valueTotal\npriority = priority\nstatus = setting.initialStatus",
                    },
                ],
            }));
        content.Operations.Add(("SET-STATUS", "Set the order status", "Changes the status of the order of the process; refuses an unknown order (outcome notfound).",
            new CustomOperationBody
            {
                Category = "Order management",
                Settings = [new CustomSetting { Name = "status", Label = "New status", Kind = "Choice", IsRequired = true, Choices = ["Open", "Approved", "Rejected", "Confirmed", "Cancelled"] }],
                Outcomes = ["done", "notfound"],
                Actions =
                [
                    new CustomAction { Type = CustomActionType.TableFind, Target = prefix + "-ORDERS", Where = "orderNo = orderNo", ResultVariable = "matches", Assignments = "currentStatus = status" },
                    new CustomAction { Type = CustomActionType.TableUpdate, Condition = "matches > 0", Target = prefix + "-ORDERS", Where = "orderNo = orderNo", Assignments = "status = setting.status" },
                ],
                OutcomeExpression = "if(matches > 0, 'done', 'notfound')",
            }));
        content.Operations.Add(("LOG-EVENT", "Log an order event", "Adds a line to the order events. Setting: the text (a template, so {{variables}} work).",
            new CustomOperationBody
            {
                Category = "Order management",
                Settings = [new CustomSetting { Name = "event", Label = "Event", Kind = "Template", IsRequired = true, Help = "For example: Approved by planner" }],
                Outcomes = ["done"],
                Actions = [new CustomAction { Type = CustomActionType.TableInsert, Target = prefix + "-EVENTS", Assignments = "orderNo = orderNo\nevent = setting.event" }],
            }));
        content.Forms.Add(("NEW-ORDER", "New order", "Starts the order intake process; the field names are the input variables of the process.",
            new CustomFormBody
            {
                Fields =
                [
                    Field("orderNo", "Order number", required: true),
                    Field("customer", "Customer", required: true),
                    Field("productCode", "Product code", required: true, defaultValue: "DEMO-PUMP-100"),
                    Field("quantity", "Quantity", "Number", true, "1"),
                    Field("unitPrice", "Unit price", "Number", false, "0"),
                    Field("priority", "Priority", "Choice", true, "Normal", "Normal", "Urgent"),
                ],
                SubmitKind = CustomFormSubmitKind.Process,
                SubmitTarget = prefix + "-ORDER-INTAKE",
                SuccessMessage = "Order received; the intake process has started.",
            }));
        content.Forms.Add(("FOLLOW-UP", "Follow up an order", "Starts the follow-up that reminds the customer until the order is confirmed.",
            new CustomFormBody
            {
                Fields = [Field("orderNo", "Order number", required: true)],
                SubmitKind = CustomFormSubmitKind.Process,
                SubmitTarget = prefix + "-ORDER-FOLLOW-UP",
            }));
        content.Forms.Add(("ORDER-NOTE", "Add a note to an order", "Saves a line in the order events.",
            new CustomFormBody
            {
                Fields = [Field("orderNo", "Order number", required: true), Field("event", "Event", required: true), Field("detail", "Detail", "MultilineText")],
                SubmitKind = CustomFormSubmitKind.Table,
                SubmitTarget = prefix + "-EVENTS",
            }));
        content.Processes.Add(("ORDER-INTAKE", "Order intake", "From a new order to a confirmed delivery date: calculate, check the product, approve large or urgent orders, create the order and notify in parallel, confirm the date.", OrderIntakeGraph(prefix)));
        content.Processes.Add(("ORDER-CHECKLIST", "Order checklist", "A small process the intake calls as a subprocess.", OrderChecklistGraph()));
        content.Processes.Add(("ORDER-FOLLOW-UP", "Order follow-up", "Waits for the event ORDER-CONFIRMED of the order; reminds up to three times.", OrderFollowUpGraph(prefix)));
        content.Processes.Add(("ORDER-REFERENCE", "Order reference (settings of every action)", "A design-only reference: one step for each action that needs master data, machines or services, with its settings filled in. Do not start it unless those exist.", OrderReferenceGraph()));
        content.Dashboards.Add(new ProjectDashboard
        {
            Code = "OVERVIEW",
            Title = "Order overview",
            Tiles =
            [
                new ProjectDashboardTile { Title = "Open orders", Table = prefix + "-ORDERS", Aggregate = ProjectAggregate.Count, FilterColumn = "status", FilterValue = "Open" },
                new ProjectDashboardTile { Title = "Order value", Table = prefix + "-ORDERS", Aggregate = ProjectAggregate.Sum, Column = "valueTotal" },
                new ProjectDashboardTile { Title = "Orders by status", Table = prefix + "-ORDERS", Aggregate = ProjectAggregate.Count, GroupByColumn = "status" },
                new ProjectDashboardTile { Title = "Value by customer (Pareto)", Table = prefix + "-ORDERS", Aggregate = ProjectAggregate.Sum, Column = "valueTotal", GroupByColumn = "customer" },
            ],
        });
        content.Menu.Add(Entry("new", "New order", "Orders", ProjectMenuKind.Form, prefix + "-NEW-ORDER"));
        content.Menu.Add(Entry("orders", "Orders", "Orders", ProjectMenuKind.Table, prefix + "-ORDERS"));
        content.Menu.Add(Entry("followup", "Follow up an order", "Orders", ProjectMenuKind.Form, prefix + "-FOLLOW-UP"));
        content.Menu.Add(Entry("note", "Add a note", "Orders", ProjectMenuKind.Form, prefix + "-ORDER-NOTE"));
        content.Menu.Add(Entry("events", "Order events", "Orders", ProjectMenuKind.Table, prefix + "-EVENTS"));
        content.Menu.Add(Entry("overview", "Overview", "Reports", ProjectMenuKind.Dashboard, "OVERVIEW"));
        return content;
    }

    // ---- graph helpers ----

    private static ProcessVariableDefinition Variable(string name, string description, ProcessVariableDirection direction, ProcessVariableType type = ProcessVariableType.Text, bool required = false, string? defaultValue = null)
    {
        return new ProcessVariableDefinition { Name = name, Description = description, Direction = direction, Type = type, IsRequired = required, DefaultValue = defaultValue };
    }

    private static ProcessNode Node(string id, string type, string name, int x, int y, params (string Key, string Value)[] settings)
    {
        var node = new ProcessNode { Id = id, Type = type, Name = name, X = x, Y = y };
        foreach (var (key, value) in settings)
        {
            node.Settings[key] = value;
        }
        return node;
    }

    private static ProcessEdge Edge(string id, string from, string to, int order = 1, string? outcome = null, string? condition = null, bool isDefault = false, string? label = null)
    {
        return new ProcessEdge { Id = id, From = from, To = to, Order = order, Outcome = outcome, Condition = condition, IsDefault = isDefault, Label = label };
    }

    private static string OrderIntakeGraph(string prefix)
    {
        var graph = new ProcessGraph();
        graph.Variables.AddRange(
        [
            Variable("orderNo", "Input: the order number the person typed; must be unique in the orders table.", ProcessVariableDirection.Input, required: true),
            Variable("customer", "Input: the customer name.", ProcessVariableDirection.Input, required: true),
            Variable("productCode", "Input: the product, checked against the master data by the step 'Check the product'.", ProcessVariableDirection.Input, required: true),
            Variable("quantity", "Input: how many pieces; the starting value 1 is used when the form leaves it empty.", ProcessVariableDirection.Input, ProcessVariableType.Number, true, "1"),
            Variable("unitPrice", "Input: price of one piece.", ProcessVariableDirection.Input, ProcessVariableType.Number, false, "0"),
            Variable("priority", "Input: Normal or Urgent. Urgent orders always need approval.", ProcessVariableDirection.Input, defaultValue: "Normal"),
            Variable("valueTotal", "Local: quantity times unit price, set by 'Calculate the value'.", ProcessVariableDirection.Local, ProcessVariableType.Number),
            Variable("needsApproval", "Local: true when the value is above 10000 or the priority is Urgent; the condition step reads it.", ProcessVariableDirection.Local, ProcessVariableType.Boolean),
            Variable("deliveryDate", "Local: the date the planner confirms (yyyy-mm-dd), typed in the step 'Confirm the delivery date'.", ProcessVariableDirection.Local),
            Variable("status", "Output: where the order stands when the process ends (Open, Rejected).", ProcessVariableDirection.Output),
            Variable("finalValue", "Output: the order value returned to the caller.", ProcessVariableDirection.Output, ProcessVariableType.Number),
        ]);
        graph.Nodes.AddRange(
        [
            Node("start", ActivityTypes.Start, "Order received", 30, 200),
            Node("calc", ActivityTypes.SetVariables, "Calculate the value", 190, 200,
                ("assignments", "valueTotal = quantity * unitPrice\nneedsApproval = valueTotal > 10000 or priority == 'Urgent'\nstatus = 'Created'")),
            Node("product", ActivityTypes.ProductValidation, "Check the product", 380, 200, ("productExpression", "productCode")),
            Node("unknownMessage", ActivityTypes.Notification, "Tell the planner: unknown product", 380, 360,
                ("role", "ProductionPlanner"), ("title", "Unknown product {{productCode}}"), ("message", "Order {{orderNo}} names a product that is not in the master data."), ("severity", "Warning"), ("sendEmail", "false")),
            Node("unknown", ActivityTypes.Abandon, "Abandon the order", 570, 360, ("reason", "Unknown product {{productCode}}")),
            Node("needs", ActivityTypes.Condition, "Needs approval?", 570, 200, ("conditionExpression", "needsApproval")),
            Node("approve", ActivityTypes.Approval, "Approve large or urgent order", 760, 80,
                ("title", "Approve order {{orderNo}} ({{valueTotal}})"), ("instructions", "Check the customer and the price. Approve or reject."), ("role", "ProductionPlanner"),
                ("dueHours", "24"), ("escalationRole", "QualityManager"), ("escalateAfterHours", "12"), ("allowStarter", "false")),
            Node("rejected", ActivityTypes.Stop, "Stop: rejected", 950, 20),
            Node("rules", ActivityTypes.RuleEvaluation, "Check the business rules", 950, 200),
            Node("blocked", ActivityTypes.Abandon, "Abandon: blocked by a rule", 1140, 360, ("reason", "Blocked by a business rule")),
            Node("split", ActivityTypes.ParallelGateway, "Do two things at once", 1140, 200),
            Node("create", ActivityTypes.CustomOperation, "Create the order", 1330, 120, ("operationCode", prefix + "-CREATE-ORDER"), ("arg.initialStatus", "Created")),
            Node("tell", ActivityTypes.Notification, "Tell the planner", 1330, 280,
                ("role", "ProductionPlanner"), ("title", "New order {{orderNo}}"), ("message", "{{customer}} ordered {{quantity}} of {{productCode}}."), ("severity", "Information"), ("sendEmail", "false")),
            Node("join", ActivityTypes.ParallelGateway, "Wait for both", 1520, 200),
            Node("date", ActivityTypes.UserInput, "Confirm the delivery date", 1520, 360,
                ("title", "Delivery date for order {{orderNo}} (yyyy-mm-dd)"), ("instructions", "Type the date you can deliver."), ("role", "ProductionPlanner"), ("variable", "deliveryDate"),
                ("pattern", "^\\d{4}-\\d{2}-\\d{2}$"), ("validateAs", "none"), ("dueHours", "8")),
            Node("again", ActivityTypes.GoBack, "Ask again", 1710, 440, ("targetStepId", "date")),
            Node("checklist", ActivityTypes.Subprocess, "Run the order checklist", 1710, 360, ("processCode", prefix + "-ORDER-CHECKLIST"), ("inputs", "orderNo = orderNo\nvalueTotal = valueTotal")),
            Node("log", ActivityTypes.CustomOperation, "Log: order is open", 1900, 360, ("operationCode", prefix + "-LOG-EVENT"), ("arg.event", "Open, delivery date {{deliveryDate}}")),
            Node("status", ActivityTypes.CustomOperation, "Set the status to Open", 1900, 200, ("operationCode", prefix + "-SET-STATUS"), ("arg.status", "Open")),
            Node("finish", ActivityTypes.SetVariables, "Return the results", 2090, 200, ("assignments", "finalValue = valueTotal\nstatus = 'Open'")),
            Node("end", ActivityTypes.End, "Done", 2280, 200),
            Node("handler", ActivityTypes.ExceptionHandler, "If a step fails", 760, 520),
            Node("failedMessage", ActivityTypes.Notification, "Tell the planner: the intake failed", 950, 520,
                ("role", "ProductionPlanner"), ("title", "Order intake failed for {{orderNo}}"), ("message", "A step failed; see the process instance."), ("severity", "Critical"), ("sendEmail", "true")),
            Node("failedStop", ActivityTypes.Stop, "Stop", 1140, 520),
        ]);
        graph.Edges.AddRange(
        [
            Edge("e1", "start", "calc"),
            Edge("e2", "calc", "product"),
            Edge("e3", "product", "needs", outcome: "ok"),
            Edge("e4", "product", "unknownMessage", 2, outcome: "nok"),
            Edge("e5", "unknownMessage", "unknown"),
            Edge("e6", "needs", "approve", outcome: "true"),
            Edge("e7", "needs", "rules", 2, outcome: "false"),
            Edge("e8", "approve", "rules", outcome: "approved"),
            Edge("e9", "approve", "rejected", 2, outcome: "rejected"),
            Edge("e10", "rules", "split", outcome: "passed"),
            Edge("e11", "rules", "blocked", 2, outcome: "blocked"),
            Edge("e12", "split", "create", 1),
            Edge("e13", "split", "tell", 2),
            Edge("e14", "create", "join"),
            Edge("e15", "tell", "join"),
            Edge("e16", "join", "date"),
            Edge("e17", "date", "checklist", outcome: "ok"),
            Edge("e18", "date", "again", 2, outcome: "nok"),
            Edge("e19", "checklist", "log", outcome: "completed"),
            Edge("e20", "log", "status"),
            Edge("e21", "status", "finish"),
            Edge("e22", "finish", "end"),
            Edge("e23", "handler", "failedMessage"),
            Edge("e24", "failedMessage", "failedStop"),
        ]);
        return graph.ToJson();
    }

    private static string OrderChecklistGraph()
    {
        var graph = new ProcessGraph();
        graph.Variables.AddRange(
        [
            Variable("orderNo", "Input: the order the checklist belongs to.", ProcessVariableDirection.Input, required: true),
            Variable("valueTotal", "Input: the order value, passed in by the parent process.", ProcessVariableDirection.Input, ProcessVariableType.Number),
            Variable("note", "Local: the sentence the checklist writes.", ProcessVariableDirection.Local),
        ]);
        graph.Nodes.AddRange(
        [
            Node("start", ActivityTypes.Start, "Start", 40, 100),
            Node("note", ActivityTypes.SetVariables, "Write the checklist note", 220, 100, ("assignments", "note = 'Checked order ' + orderNo")),
            Node("end", ActivityTypes.End, "End", 420, 100),
        ]);
        graph.Edges.AddRange([Edge("e1", "start", "note"), Edge("e2", "note", "end")]);
        return graph.ToJson();
    }

    private static string OrderFollowUpGraph(string prefix)
    {
        var graph = new ProcessGraph();
        graph.Variables.AddRange(
        [
            Variable("orderNo", "Input: the order to follow up; the event ORDER-CONFIRMED must carry the same number as its correlation key.", ProcessVariableDirection.Input, required: true),
            Variable("reminders", "Local: how many reminders were sent; the loop stops at 3.", ProcessVariableDirection.Local, ProcessVariableType.Number, false, "0"),
            Variable("confirmed", "Output: true when the customer confirmed before the reminders ran out.", ProcessVariableDirection.Output, ProcessVariableType.Boolean),
        ]);
        graph.Nodes.AddRange(
        [
            Node("start", ActivityTypes.Start, "Follow-up started", 40, 160),
            Node("loop", ActivityTypes.Loop, "Remind up to 3 times", 230, 160, ("whileExpression", "reminders < 3"), ("maximumIterations", "5")),
            Node("wait", ActivityTypes.WaitForEvent, "Wait for the confirmation", 430, 100,
                ("eventName", "ORDER-CONFIRMED"), ("correlationExpression", "orderNo"), ("timeoutMinutes", "1440")),
            Node("remind", ActivityTypes.Notification, "Remind the planner", 640, 220,
                ("role", "ProductionPlanner"), ("title", "No confirmation yet for {{orderNo}}"), ("message", "Reminder {{reminders}} of 3."), ("severity", "Warning"), ("sendEmail", "false")),
            Node("count", ActivityTypes.SetVariables, "Count the reminder", 830, 220, ("assignments", "reminders = reminders + 1")),
            Node("pause", ActivityTypes.Delay, "Pause a moment", 1020, 220, ("seconds", "2")),
            Node("confirmedStep", ActivityTypes.SetVariables, "Remember: confirmed", 640, 40, ("assignments", "confirmed = true")),
            Node("setStatus", ActivityTypes.CustomOperation, "Set the status to Confirmed", 850, 40, ("operationCode", prefix + "-SET-STATUS"), ("arg.status", "Confirmed")),
            Node("giveUp", ActivityTypes.Notification, "Tell the planner: no answer", 430, 320,
                ("role", "ProductionPlanner"), ("title", "Order {{orderNo}} was not confirmed"), ("message", "Three reminders were sent without an answer."), ("severity", "Critical"), ("sendEmail", "false")),
            Node("end", ActivityTypes.End, "End", 1060, 100),
        ]);
        graph.Edges.AddRange(
        [
            Edge("e1", "start", "loop"),
            Edge("e2", "loop", "wait", outcome: "repeat"),
            Edge("e3", "loop", "giveUp", 2, outcome: "done"),
            Edge("e4", "wait", "confirmedStep", outcome: "received"),
            Edge("e5", "wait", "remind", 2, outcome: "timeout"),
            Edge("e6", "confirmedStep", "setStatus"),
            Edge("e7", "setStatus", "end"),
            Edge("e8", "remind", "count"),
            Edge("e9", "count", "pause"),
            Edge("e10", "pause", "loop"),
            Edge("e11", "giveUp", "end"),
        ]);
        return graph.ToJson();
    }

    /// <summary>One step for each action that needs master data, machines or services, so every setting is shown filled in.</summary>
    private static string OrderReferenceGraph()
    {
        var graph = new ProcessGraph();
        graph.Variables.AddRange(
        [
            Variable("orderNo", "Input: an existing production order number.", ProcessVariableDirection.Input, required: true),
            Variable("materialCode", "Input: component material code.", ProcessVariableDirection.Input, required: true),
            Variable("lotNumber", "Local: lot scanned or typed.", ProcessVariableDirection.Local),
            Variable("machineCode", "Input: the machine of the order.", ProcessVariableDirection.Input, required: true),
            Variable("badge", "Local: the operator badge.", ProcessVariableDirection.Local),
            Variable("scanValue", "Local: a scanned value.", ProcessVariableDirection.Local),
            Variable("measuredValue", "Local: a value read from the machine.", ProcessVariableDirection.Local, ProcessVariableType.Number),
            Variable("passed", "Local: whether the measurement was within tolerance.", ProcessVariableDirection.Local, ProcessVariableType.Boolean),
            Variable("forecast", "Local: result prefix of the forecast service.", ProcessVariableDirection.Local),
        ]);
        var steps = new List<ProcessNode>
        {
            Node("woCheck", ActivityTypes.WorkOrderValidation, "Check the production order", 0, 0, ("orderExpression", "orderNo")),
            Node("badgeStep", ActivityTypes.OperatorAuthentication, "Identify the operator", 0, 0, ("title", "Scan your badge"), ("role", "Operator"), ("variable", "badge"), ("pattern", "OP-[0-9]{4}")),
            Node("scanBarcode", ActivityTypes.BarcodeScan, "Scan the lot barcode", 0, 0, ("title", "Scan the lot of {{materialCode}}"), ("role", "Operator"), ("variable", "lotNumber"), ("validateAs", "lot")),
            Node("scanQr", ActivityTypes.QrScan, "Scan the work instruction QR code", 0, 0, ("title", "Scan the QR code on the tray"), ("role", "Operator"), ("variable", "scanValue"), ("validateAs", "none")),
            Node("scanRfid", ActivityTypes.RfidScan, "Read the pallet tag", 0, 0, ("title", "Hold the pallet tag to the reader"), ("role", "Operator"), ("variable", "scanValue"), ("validateAs", "none")),
            Node("materialCheck", ActivityTypes.MaterialVerification, "Verify the material lot", 0, 0, ("materialExpression", "materialCode"), ("lotExpression", "lotNumber")),
            Node("consume", ActivityTypes.MaterialConsumption, "Book the material", 0, 0,
                ("orderExpression", "orderNo"), ("materialExpression", "materialCode"), ("quantityExpression", "1"), ("locationExpression", "'LINE-1'"), ("lotExpression", "lotNumber")),
            Node("operation", ActivityTypes.Operation, "Assemble the unit", 0, 0,
                ("title", "Assemble order {{orderNo}}"), ("instructions", "Follow the work instruction."), ("role", "Operator"), ("dueHours", "8"), ("escalationRole", "QualityManager"), ("escalateAfterHours", "4")),
            Node("handshake", ActivityTypes.MachineHandshake, "Ask the machine to start", 0, 0,
                ("machineExpression", "machineCode"), ("requestTagExpression", "'START_REQ'"), ("requestValueExpression", "1"), ("acknowledgeTagExpression", "'START_ACK'"), ("expectedValueExpression", "1"), ("timeoutSeconds", "30"), ("pollSeconds", "1")),
            Node("machineCommand", ActivityTypes.MachineOperation, "Send a command to the machine", 0, 0,
                ("machineExpression", "machineCode"), ("commandTagExpression", "'RECIPE_NO'"), ("commandValueExpression", "12"), ("reason", "Recipe for order {{orderNo}}")),
            Node("plcRead", ActivityTypes.PlcCommunication, "Read the measured value", 0, 0,
                ("mode", "read"), ("machineExpression", "machineCode"), ("tagExpression", "'TORQUE'"), ("variable", "measuredValue")),
            Node("plcWrite", ActivityTypes.PlcCommunication, "Write the result to the machine", 0, 0,
                ("mode", "write"), ("machineExpression", "machineCode"), ("tagExpression", "'RESULT'"), ("valueExpression", "if(passed, 1, 0)"), ("reason", "Inspection result")),
            Node("inspect", ActivityTypes.QualityInspection, "Inspect the measurement", 0, 0,
                ("passExpression", "measuredValue >= 9.5 and measuredValue <= 10.5"), ("title", "Torque out of tolerance on {{orderNo}}"), ("severity", "Major"), ("openNonconformance", "true"), ("orderExpression", "orderNo")),
            Node("api", ActivityTypes.ApiRequest, "Tell the ERP", 0, 0,
                ("method", "POST"), ("url", "https://erp.example.com/orders/{{orderNo}}/status"), ("bodyTemplate", "{ \"status\": \"done\" }"), ("authorizationHeader", "ERP_TOKEN"), ("timeoutSeconds", "20")),
            Node("python", ActivityTypes.PythonService, "Forecast the demand", 0, 0,
                ("service", "forecast"), ("values", "10,12,13,12,15,16"), ("horizon", "3"), ("seasonLength", "1"), ("resultVariable", "forecast")),
            Node("timer", ActivityTypes.Timer, "Wait until the next shift", 0, 0, ("dueExpression", "now()")),
        };
        graph.Nodes.Add(Node("start", ActivityTypes.Start, "Start (reference only)", 30, 40));
        var x = 200;
        foreach (var step in steps)
        {
            step.X = x;
            step.Y = 40 + (graph.Nodes.Count % 2) * 160;
            x += 190;
            graph.Nodes.Add(step);
        }
        graph.Nodes.Add(Node("end", ActivityTypes.End, "End", x, 40));
        var previous = "start";
        var edgeNumber = 0;
        foreach (var step in steps)
        {
            edgeNumber++;
            graph.Edges.Add(Edge($"e{edgeNumber}", previous, step.Id));
            previous = step.Id;
        }
        graph.Edges.Add(Edge($"e{edgeNumber + 1}", previous, "end"));
        return graph.ToJson();
    }
}
