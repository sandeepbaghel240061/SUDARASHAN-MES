using MES.Domain.ProcessEngine;

namespace MES.ProcessEngine.Custom.Projects;

/// <summary>A starter solution: the items, menu and dashboard a developer gets when a project is made from the template.</summary>
internal sealed class ProjectTemplate
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    /// <summary>Builds the definitions; every item code starts with the project code.</summary>
    public Func<string, ProjectTemplateContent> Build { get; init; } = _ => new ProjectTemplateContent();
}

internal sealed class ProjectTemplateContent
{
    public List<(string Suffix, string Name, string Description, CustomTableBody Body)> Tables { get; } = [];
    public List<(string Suffix, string Name, string Description, CustomFunctionBody Body)> Functions { get; } = [];
    public List<(string Suffix, string Name, string Description, CustomOperationBody Body)> Operations { get; } = [];
    public List<(string Suffix, string Name, string Description, CustomFormBody Body)> Forms { get; } = [];
    /// <summary>Processes the template creates as drafts (a second person releases them): suffix, name, description, design as JSON.</summary>
    public List<(string Suffix, string Name, string Description, string GraphJson)> Processes { get; } = [];
    public List<ProjectDashboard> Dashboards { get; } = [];
    /// <summary>Menu entries whose target is a suffix of an item of the template (or a dashboard code).</summary>
    public List<ProjectMenuEntry> Menu { get; } = [];

    /// <summary>The project definition that groups everything the template made.</summary>
    public CustomProjectBody ToProjectBody(string projectCode, string templateCode)
    {
        var body = new CustomProjectBody { Template = templateCode };
        body.Items.AddRange(Tables.Select(table => new ProjectItemReference { Kind = MES.Domain.Custom.CustomKind.Table, Code = $"{projectCode}-{table.Suffix}" }));
        body.Items.AddRange(Functions.Select(function => new ProjectItemReference { Kind = MES.Domain.Custom.CustomKind.Function, Code = $"{projectCode}-{function.Suffix}" }));
        body.Items.AddRange(Operations.Select(operation => new ProjectItemReference { Kind = MES.Domain.Custom.CustomKind.Operation, Code = $"{projectCode}-{operation.Suffix}" }));
        body.Items.AddRange(Forms.Select(form => new ProjectItemReference { Kind = MES.Domain.Custom.CustomKind.Form, Code = $"{projectCode}-{form.Suffix}" }));
        body.Processes.AddRange(Processes.Select(process => $"{projectCode}-{process.Suffix}"));
        body.Dashboards.AddRange(Dashboards);
        body.Menu.AddRange(Menu);
        return body;
    }
}

internal static partial class ProjectTemplates
{
    public static IReadOnlyList<ProjectTemplate> All { get; } =
    [
        new ProjectTemplate
        {
            Code = "QUALITY-DEFECT",
            Name = "Quality defect",
            Description = "Capture a defect with a code of the shared reason catalog, decide the disposition (rework, repair, scrap, concession) with approval, and rank defects in a Pareto.",
            Build = BuildQualityDefect,
        },
        new ProjectTemplate
        {
            Code = "ORDER-MANAGEMENT",
            Name = "Order management",
            Description = "Orders from intake to confirmation: a table of orders, forms, an intake process with approval, parallel steps, subprocess and follow-up, and a reference process that shows the settings of every other action. Variables are explained one by one.",
            Build = BuildOrderManagement,
        },
        new ProjectTemplate
        {
            Code = "ASSEMBLY",
            Name = "Assembly",
            Description = "Stations, a build record with torque and result, and an overview of builds and rejects.",
            Build = BuildAssembly,
        },
        new ProjectTemplate
        {
            Code = "QUALITY",
            Name = "Quality",
            Description = "Inspections and defect reports with severity, and an overview of failed inspections and defects.",
            Build = BuildQuality,
        },
        new ProjectTemplate
        {
            Code = "WMS",
            Name = "Warehouse (WMS)",
            Description = "Storage locations, stock movements, an operation that records a movement from a process, and an overview.",
            Build = BuildWarehouse,
        },
        new ProjectTemplate
        {
            Code = "REPORTING",
            Name = "Reporting",
            Description = "A table of key figures, a form to enter them and a dashboard that sums and averages them.",
            Build = BuildReporting,
        },
    ];

    public static ProjectTemplate? Find(string? code)
    {
        return All.FirstOrDefault(template => string.Equals(template.Code, code?.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static CustomColumn Column(string name, string label, ProcessVariableType type = ProcessVariableType.Text, bool required = false, bool unique = false, string? defaultValue = null)
    {
        return new CustomColumn { Name = name, Label = label, Type = type, IsRequired = required, IsUnique = unique, DefaultValue = defaultValue };
    }

    private static CustomFormField Field(string name, string label, string kind = "Text", bool required = false, string? defaultValue = null, params string[] choices)
    {
        return new CustomFormField { Name = name, Label = label, Kind = kind, IsRequired = required, DefaultValue = defaultValue, Choices = [.. choices] };
    }

    private static ProjectMenuEntry Entry(string key, string title, string group, ProjectMenuKind kind, string target)
    {
        return new ProjectMenuEntry { Key = key, Title = title, Group = group, Kind = kind, Target = target };
    }

    private static ProjectTemplateContent BuildAssembly(string prefix)
    {
        var content = new ProjectTemplateContent();
        content.Tables.Add(("STATIONS", "Assembly stations", "The stations of the line.",
            new CustomTableBody { Columns = [Column("station", "Station", required: true, unique: true), Column("description", "Description")] }));
        content.Tables.Add(("BUILDS", "Builds", "One row per assembled unit.",
            new CustomTableBody
            {
                Columns =
                [
                    Column("serialNumber", "Serial number", required: true, unique: true),
                    Column("station", "Station", required: true),
                    Column("torqueNm", "Torque (Nm)", ProcessVariableType.Number),
                    Column("result", "Result", defaultValue: "OK"),
                ],
            }));
        content.Forms.Add(("BUILD-RECORD", "Record a build", "Saves one assembled unit.",
            new CustomFormBody
            {
                Fields = [Field("serialNumber", "Serial number", required: true), Field("station", "Station", required: true), Field("torqueNm", "Torque (Nm)", "Number"), Field("result", "Result", "Choice", true, "OK", "OK", "NOK")],
                SubmitKind = CustomFormSubmitKind.Table,
                SubmitTarget = prefix + "-BUILDS",
                SuccessMessage = "Build saved.",
            }));
        content.Forms.Add(("STATION-NEW", "New station", "Adds a station.",
            new CustomFormBody
            {
                Fields = [Field("station", "Station", required: true), Field("description", "Description")],
                SubmitKind = CustomFormSubmitKind.Table,
                SubmitTarget = prefix + "-STATIONS",
            }));
        content.Dashboards.Add(new ProjectDashboard
        {
            Code = "OVERVIEW",
            Title = "Assembly overview",
            Tiles =
            [
                new ProjectDashboardTile { Title = "Builds", Table = prefix + "-BUILDS", Aggregate = ProjectAggregate.Count },
                new ProjectDashboardTile { Title = "Rejected builds", Table = prefix + "-BUILDS", Aggregate = ProjectAggregate.Count, FilterColumn = "result", FilterValue = "NOK" },
                new ProjectDashboardTile { Title = "Average torque (Nm)", Table = prefix + "-BUILDS", Aggregate = ProjectAggregate.Average, Column = "torqueNm" },
            ],
        });
        content.Menu.Add(Entry("record", "Record a build", "Assembly", ProjectMenuKind.Form, prefix + "-BUILD-RECORD"));
        content.Menu.Add(Entry("builds", "Builds", "Assembly", ProjectMenuKind.Table, prefix + "-BUILDS"));
        content.Menu.Add(Entry("stations", "Stations", "Setup", ProjectMenuKind.Table, prefix + "-STATIONS"));
        content.Menu.Add(Entry("newstation", "New station", "Setup", ProjectMenuKind.Form, prefix + "-STATION-NEW"));
        content.Menu.Add(Entry("overview", "Overview", "Assembly", ProjectMenuKind.Dashboard, "OVERVIEW"));
        return content;
    }

    private static ProjectTemplateContent BuildQuality(string prefix)
    {
        var content = new ProjectTemplateContent();
        content.Tables.Add(("INSPECTIONS", "Inspections", "One row per inspection.",
            new CustomTableBody
            {
                Columns = [Column("partNumber", "Part number", required: true), Column("lot", "Lot"), Column("inspector", "Inspector"), Column("passed", "Passed", ProcessVariableType.Boolean, defaultValue: "true")],
            }));
        content.Tables.Add(("DEFECTS", "Defects", "One row per defect found.",
            new CustomTableBody
            {
                Columns = [Column("defectCode", "Defect code", required: true), Column("partNumber", "Part number", required: true), Column("quantity", "Quantity", ProcessVariableType.Number, defaultValue: "1"), Column("severity", "Severity", defaultValue: "Minor")],
            }));
        content.Forms.Add(("INSPECTION", "Record an inspection", "Saves one inspection.",
            new CustomFormBody
            {
                Fields = [Field("partNumber", "Part number", required: true), Field("lot", "Lot"), Field("inspector", "Inspector"), Field("passed", "Passed", "Boolean", false, "true")],
                SubmitKind = CustomFormSubmitKind.Table,
                SubmitTarget = prefix + "-INSPECTIONS",
            }));
        content.Forms.Add(("DEFECT-REPORT", "Report a defect", "Saves one defect.",
            new CustomFormBody
            {
                Fields = [Field("defectCode", "Defect code", required: true), Field("partNumber", "Part number", required: true), Field("quantity", "Quantity", "Number", false, "1"), Field("severity", "Severity", "Choice", true, "Minor", "Minor", "Major", "Critical")],
                SubmitKind = CustomFormSubmitKind.Table,
                SubmitTarget = prefix + "-DEFECTS",
            }));
        content.Dashboards.Add(new ProjectDashboard
        {
            Code = "OVERVIEW",
            Title = "Quality overview",
            Tiles =
            [
                new ProjectDashboardTile { Title = "Inspections", Table = prefix + "-INSPECTIONS", Aggregate = ProjectAggregate.Count },
                new ProjectDashboardTile { Title = "Failed inspections", Table = prefix + "-INSPECTIONS", Aggregate = ProjectAggregate.Count, FilterColumn = "passed", FilterValue = "false" },
                new ProjectDashboardTile { Title = "Defects found", Table = prefix + "-DEFECTS", Aggregate = ProjectAggregate.Sum, Column = "quantity" },
                new ProjectDashboardTile { Title = "Critical defect reports", Table = prefix + "-DEFECTS", Aggregate = ProjectAggregate.Count, FilterColumn = "severity", FilterValue = "Critical" },
            ],
        });
        content.Menu.Add(Entry("inspection", "Record an inspection", "Quality", ProjectMenuKind.Form, prefix + "-INSPECTION"));
        content.Menu.Add(Entry("defect", "Report a defect", "Quality", ProjectMenuKind.Form, prefix + "-DEFECT-REPORT"));
        content.Menu.Add(Entry("inspections", "Inspections", "Lists", ProjectMenuKind.Table, prefix + "-INSPECTIONS"));
        content.Menu.Add(Entry("defects", "Defects", "Lists", ProjectMenuKind.Table, prefix + "-DEFECTS"));
        content.Menu.Add(Entry("overview", "Overview", "Quality", ProjectMenuKind.Dashboard, "OVERVIEW"));
        return content;
    }

    private static ProjectTemplateContent BuildWarehouse(string prefix)
    {
        var content = new ProjectTemplateContent();
        content.Tables.Add(("LOCATIONS", "Storage locations", "Where material can be stored.",
            new CustomTableBody { Columns = [Column("location", "Location", required: true, unique: true), Column("zone", "Zone")] }));
        content.Tables.Add(("MOVEMENTS", "Stock movements", "One row per movement of material.",
            new CustomTableBody
            {
                Columns = [Column("material", "Material", required: true), Column("quantity", "Quantity", ProcessVariableType.Number, required: true), Column("fromLocation", "From"), Column("toLocation", "To", required: true)],
            }));
        content.Operations.Add(("LOG-MOVE", "Log a stock movement", "Adds a movement to the movements table from a process step.",
            new CustomOperationBody
            {
                Category = "Warehouse",
                Settings =
                [
                    new CustomSetting { Name = "material", Label = "Material", Kind = "Template", IsRequired = true },
                    new CustomSetting { Name = "quantity", Label = "Quantity", Kind = "Expression", IsRequired = true },
                    new CustomSetting { Name = "toLocation", Label = "To location", Kind = "Template", IsRequired = true },
                ],
                Outcomes = ["done"],
                Actions =
                [
                    new CustomAction
                    {
                        Type = CustomActionType.TableInsert,
                        Target = prefix + "-MOVEMENTS",
                        Assignments = "material = setting.material\nquantity = setting.quantity\ntoLocation = setting.toLocation",
                    },
                ],
            }));
        content.Forms.Add(("MOVE-STOCK", "Move stock", "Saves one movement.",
            new CustomFormBody
            {
                Fields = [Field("material", "Material", required: true), Field("quantity", "Quantity", "Number", true), Field("fromLocation", "From location"), Field("toLocation", "To location", required: true)],
                SubmitKind = CustomFormSubmitKind.Table,
                SubmitTarget = prefix + "-MOVEMENTS",
            }));
        content.Forms.Add(("LOCATION-NEW", "New location", "Adds a storage location.",
            new CustomFormBody
            {
                Fields = [Field("location", "Location", required: true), Field("zone", "Zone")],
                SubmitKind = CustomFormSubmitKind.Table,
                SubmitTarget = prefix + "-LOCATIONS",
            }));
        content.Dashboards.Add(new ProjectDashboard
        {
            Code = "OVERVIEW",
            Title = "Warehouse overview",
            Tiles =
            [
                new ProjectDashboardTile { Title = "Locations", Table = prefix + "-LOCATIONS", Aggregate = ProjectAggregate.Count },
                new ProjectDashboardTile { Title = "Movements", Table = prefix + "-MOVEMENTS", Aggregate = ProjectAggregate.Count },
                new ProjectDashboardTile { Title = "Quantity moved", Table = prefix + "-MOVEMENTS", Aggregate = ProjectAggregate.Sum, Column = "quantity" },
            ],
        });
        content.Menu.Add(Entry("move", "Move stock", "Warehouse", ProjectMenuKind.Form, prefix + "-MOVE-STOCK"));
        content.Menu.Add(Entry("movements", "Movements", "Warehouse", ProjectMenuKind.Table, prefix + "-MOVEMENTS"));
        content.Menu.Add(Entry("locations", "Locations", "Setup", ProjectMenuKind.Table, prefix + "-LOCATIONS"));
        content.Menu.Add(Entry("newlocation", "New location", "Setup", ProjectMenuKind.Form, prefix + "-LOCATION-NEW"));
        content.Menu.Add(Entry("overview", "Overview", "Warehouse", ProjectMenuKind.Dashboard, "OVERVIEW"));
        return content;
    }

    private static ProjectTemplateContent BuildReporting(string prefix)
    {
        var content = new ProjectTemplateContent();
        content.Tables.Add(("KPI-VALUES", "Key figures", "One row per measured value.",
            new CustomTableBody
            {
                Columns = [Column("kpi", "Key figure", required: true), Column("value", "Value", ProcessVariableType.Number, required: true), Column("unit", "Unit"), Column("period", "Period")],
            }));
        content.Forms.Add(("KPI-ENTRY", "Enter a key figure", "Saves one value.",
            new CustomFormBody
            {
                Fields = [Field("kpi", "Key figure", required: true), Field("value", "Value", "Number", true), Field("unit", "Unit"), Field("period", "Period")],
                SubmitKind = CustomFormSubmitKind.Table,
                SubmitTarget = prefix + "-KPI-VALUES",
            }));
        content.Dashboards.Add(new ProjectDashboard
        {
            Code = "KPIS",
            Title = "Key figures",
            Tiles =
            [
                new ProjectDashboardTile { Title = "Values entered", Table = prefix + "-KPI-VALUES", Aggregate = ProjectAggregate.Count },
                new ProjectDashboardTile { Title = "Total", Table = prefix + "-KPI-VALUES", Aggregate = ProjectAggregate.Sum, Column = "value" },
                new ProjectDashboardTile { Title = "Average", Table = prefix + "-KPI-VALUES", Aggregate = ProjectAggregate.Average, Column = "value" },
                new ProjectDashboardTile { Title = "Highest", Table = prefix + "-KPI-VALUES", Aggregate = ProjectAggregate.Maximum, Column = "value" },
                new ProjectDashboardTile { Title = "Lowest", Table = prefix + "-KPI-VALUES", Aggregate = ProjectAggregate.Minimum, Column = "value" },
            ],
        });
        content.Menu.Add(Entry("entry", "Enter a key figure", "Reporting", ProjectMenuKind.Form, prefix + "-KPI-ENTRY"));
        content.Menu.Add(Entry("values", "All values", "Reporting", ProjectMenuKind.Table, prefix + "-KPI-VALUES"));
        content.Menu.Add(Entry("kpis", "Key figures", "Reporting", ProjectMenuKind.Dashboard, "KPIS"));
        return content;
    }

    private static ProjectTemplateContent BuildQualityDefect(string prefix)
    {
        var content = new ProjectTemplateContent();
        content.Tables.Add(("DEFECTS", "Defects", "One row per defect captured; the status follows the disposition.",
            new CustomTableBody
            {
                Columns =
                [
                    Column("defectNo", "Defect number", required: true, unique: true),
                    Column("reasonCode", "Defect code (reason catalog)", required: true),
                    Column("partNumber", "Part number", required: true),
                    Column("serialNumber", "Serial number"),
                    Column("lot", "Lot"),
                    Column("quantity", "Quantity", ProcessVariableType.Number, defaultValue: "1"),
                    Column("severity", "Severity", defaultValue: "Minor"),
                    Column("station", "Station"),
                    Column("description", "Description"),
                    Column("status", "Status", defaultValue: "Open"),
                    Column("disposition", "Disposition"),
                ],
            }));
        content.Tables.Add(("DISPOSITIONS", "Dispositions", "One row per disposition decision.",
            new CustomTableBody
            {
                Columns =
                [
                    Column("defectNo", "Defect number", required: true),
                    Column("disposition", "Disposition", required: true),
                    Column("partNumber", "Part number"),
                    Column("serialNumber", "Serial number"),
                    Column("quantity", "Quantity", ProcessVariableType.Number),
                ],
            }));
        content.Operations.Add(("LOG-DEFECT", "Log the defect", "Adds the captured defect to the defect table; the defect number is the number of the process run.",
            new CustomOperationBody
            {
                Category = "Quality defect",
                Outcomes = ["done"],
                Actions =
                [
                    new CustomAction
                    {
                        Type = CustomActionType.TableInsert,
                        Target = prefix + "-DEFECTS",
                        Assignments = "defectNo = process.instance\nreasonCode = reasonCode\npartNumber = partNumber\nserialNumber = serialNumber\nlot = lot\nquantity = quantity\nseverity = severity\nstation = station\ndescription = description",
                    },
                ],
            }));
        content.Operations.Add(("RECORD-DISPOSITION", "Record the disposition", "Saves the decision and closes the defect.",
            new CustomOperationBody
            {
                Category = "Quality defect",
                Outcomes = ["done"],
                Actions =
                [
                    new CustomAction
                    {
                        Type = CustomActionType.TableInsert,
                        Target = prefix + "-DISPOSITIONS",
                        Assignments = "defectNo = process.instance\ndisposition = disposition\npartNumber = partNumber\nserialNumber = serialNumber\nquantity = quantity",
                    },
                    new CustomAction
                    {
                        Type = CustomActionType.TableUpdate,
                        Target = prefix + "-DEFECTS",
                        Where = "defectNo = process.instance",
                        Assignments = "status = 'Dispositioned'\ndisposition = disposition",
                    },
                ],
            }));
        content.Operations.Add(("REJECT-DISPOSITION", "Mark the disposition as rejected", "The approver rejected the disposition: the defect goes back to review.",
            new CustomOperationBody
            {
                Category = "Quality defect",
                Outcomes = ["done"],
                Actions =
                [
                    new CustomAction
                    {
                        Type = CustomActionType.TableUpdate,
                        Target = prefix + "-DEFECTS",
                        Where = "defectNo = process.instance",
                        Assignments = "status = 'Disposition rejected'",
                    },
                ],
            }));
        content.Forms.Add(("DEFECT-CAPTURE", "Capture a defect", "Starts the disposition process for the defect.",
            new CustomFormBody
            {
                Fields =
                [
                    new CustomFormField { Name = "reasonCode", Label = "Defect code", Kind = "ReasonCode", ReasonCategory = "Defect", IsRequired = true, Help = "From the shared reason catalog (Load starter catalog there first)." },
                    Field("partNumber", "Part number", required: true),
                    Field("serialNumber", "Serial number"),
                    Field("lot", "Lot"),
                    Field("quantity", "Quantity", "Number", false, "1"),
                    Field("severity", "Severity", "Choice", true, "Minor", "Minor", "Major", "Critical"),
                    Field("station", "Station"),
                    Field("description", "Description", "MultilineText"),
                ],
                SubmitKind = CustomFormSubmitKind.Process,
                SubmitTarget = prefix + "-DISPOSITION",
                SuccessMessage = "Defect captured; the disposition process has started.",
            }));
        content.Processes.Add(("DISPOSITION", "Defect disposition", "Logs the defect, lets a person choose rework, repair, scrap or concession, and asks a second person to approve scrap and concession.",
            DispositionGraph(prefix)));
        content.Dashboards.Add(new ProjectDashboard
        {
            Code = "PARETO",
            Title = "Defect Pareto",
            Tiles =
            [
                new ProjectDashboardTile { Title = "Defects by code (Pareto)", Table = prefix + "-DEFECTS", Aggregate = ProjectAggregate.Sum, Column = "quantity", GroupByColumn = "reasonCode" },
                new ProjectDashboardTile { Title = "Defects by part (Pareto)", Table = prefix + "-DEFECTS", Aggregate = ProjectAggregate.Count, GroupByColumn = "partNumber" },
                new ProjectDashboardTile { Title = "Defects by severity", Table = prefix + "-DEFECTS", Aggregate = ProjectAggregate.Count, GroupByColumn = "severity" },
                new ProjectDashboardTile { Title = "Dispositions", Table = prefix + "-DISPOSITIONS", Aggregate = ProjectAggregate.Count, GroupByColumn = "disposition" },
                new ProjectDashboardTile { Title = "Open defects", Table = prefix + "-DEFECTS", Aggregate = ProjectAggregate.Count, FilterColumn = "status", FilterValue = "Open" },
            ],
        });
        content.Menu.Add(Entry("capture", "Capture a defect", "Defects", ProjectMenuKind.Form, prefix + "-DEFECT-CAPTURE"));
        content.Menu.Add(Entry("defects", "Defects", "Defects", ProjectMenuKind.Table, prefix + "-DEFECTS"));
        content.Menu.Add(Entry("dispositions", "Dispositions", "Defects", ProjectMenuKind.Table, prefix + "-DISPOSITIONS"));
        content.Menu.Add(Entry("pareto", "Pareto", "Reports", ProjectMenuKind.Dashboard, "PARETO"));
        return content;
    }

    /// <summary>start - log - choose disposition - decision (scrap and concession need approval) - record - end.</summary>
    private static string DispositionGraph(string prefix)
    {
        var graph = new ProcessGraph();
        graph.Variables.AddRange(
        [
            new ProcessVariableDefinition { Name = "reasonCode", Direction = ProcessVariableDirection.Input, IsRequired = true },
            new ProcessVariableDefinition { Name = "partNumber", Direction = ProcessVariableDirection.Input, IsRequired = true },
            new ProcessVariableDefinition { Name = "serialNumber", Direction = ProcessVariableDirection.Input },
            new ProcessVariableDefinition { Name = "lot", Direction = ProcessVariableDirection.Input },
            new ProcessVariableDefinition { Name = "quantity", Type = ProcessVariableType.Number, Direction = ProcessVariableDirection.Input, DefaultValue = "1" },
            new ProcessVariableDefinition { Name = "severity", Direction = ProcessVariableDirection.Input },
            new ProcessVariableDefinition { Name = "station", Direction = ProcessVariableDirection.Input },
            new ProcessVariableDefinition { Name = "description", Direction = ProcessVariableDirection.Input },
            new ProcessVariableDefinition { Name = "disposition", Direction = ProcessVariableDirection.Local },
        ]);
        graph.Nodes.Add(new ProcessNode { Id = "start", Type = ActivityTypes.Start, Name = "Defect captured", X = 40, Y = 140 });
        graph.Nodes.Add(CustomStep("log", "Log the defect", prefix + "-LOG-DEFECT", 220, 140));
        graph.Nodes.Add(new ProcessNode
        {
            Id = "choose",
            Type = ActivityTypes.UserInput,
            Name = "Choose the disposition",
            X = 420,
            Y = 140,
            Settings =
            {
                ["title"] = "Disposition of {{partNumber}} {{serialNumber}} ({{reasonCode}}): REWORK, REPAIR, SCRAP or CONCESSION",
                ["role"] = "QualityManager",
                ["variable"] = "disposition",
                ["pattern"] = "^(REWORK|REPAIR|SCRAP|CONCESSION)$",
            },
        });
        graph.Nodes.Add(new ProcessNode { Id = "decide", Type = ActivityTypes.Decision, Name = "Needs approval?", X = 640, Y = 140 });
        graph.Nodes.Add(new ProcessNode
        {
            Id = "approve",
            Type = ActivityTypes.Approval,
            Name = "Approve scrap or concession",
            X = 840,
            Y = 60,
            Settings =
            {
                ["title"] = "Approve {{disposition}} of {{partNumber}} {{serialNumber}}",
                ["role"] = "QualityManager",
                ["dueHours"] = "24",
            },
        });
        graph.Nodes.Add(CustomStep("record", "Record the disposition", prefix + "-RECORD-DISPOSITION", 1040, 140));
        graph.Nodes.Add(CustomStep("reject", "Mark rejected", prefix + "-REJECT-DISPOSITION", 1040, 20));
        graph.Nodes.Add(new ProcessNode { Id = "end", Type = ActivityTypes.End, Name = "End", X = 1240, Y = 140 });
        graph.Edges.AddRange(
        [
            new ProcessEdge { Id = "e1", From = "start", To = "log", Order = 1 },
            new ProcessEdge { Id = "e2", From = "log", To = "choose", Order = 1 },
            new ProcessEdge { Id = "e3", From = "choose", To = "decide", Order = 1 },
            new ProcessEdge { Id = "e4", From = "decide", To = "approve", Order = 1, Condition = "disposition == 'SCRAP' or disposition == 'CONCESSION'", Label = "scrap or concession" },
            new ProcessEdge { Id = "e5", From = "decide", To = "record", Order = 2, IsDefault = true, Label = "rework or repair" },
            new ProcessEdge { Id = "e6", From = "approve", To = "record", Order = 1, Outcome = "approved" },
            new ProcessEdge { Id = "e7", From = "approve", To = "reject", Order = 2, Outcome = "rejected" },
            new ProcessEdge { Id = "e8", From = "record", To = "end", Order = 1 },
            new ProcessEdge { Id = "e9", From = "reject", To = "end", Order = 1 },
        ]);
        return graph.ToJson();
    }

    private static ProcessNode CustomStep(string id, string name, string operationCode, int x, int y)
    {
        return new ProcessNode
        {
            Id = id,
            Type = ActivityTypes.CustomOperation,
            Name = name,
            X = x,
            Y = y,
            Settings = { ["operationCode"] = operationCode },
        };
    }
}
