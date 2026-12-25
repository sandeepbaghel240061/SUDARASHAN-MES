namespace MES.Shared.Help;

/// <summary>Help for the Process Builder application.</summary>
internal static class ProcessBuilderTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For(["/", "/process/{ProcessCode}"], "Process Designer", "Draw a business process, test it and release it.")
            .Operation("Create a process", "Press New, enter code and name, press Create.")
            .Operation("Build the flow", "Drag steps from the Toolbox onto the canvas and connect them; set details in Properties.")
            .Operation("Test", "Press Test Run, use the Debugger to step through and Output to see results.")
            .Operation("Version and release", "Save as draft, Show differences, then Approve (a second person) and Release; New draft from this starts a change.")
            .Operation("Triggers and variables", "Open Triggers (Add trigger) and Variables.")
            .Field("Draft / Released", "Only a released version can run in production.")
            .Example("Process DEMO-RELEASE-ORDER: Start, Check material (rule), Release order, End. Test with order PO-1001.")
            .InApplication(HelpApplication.ProcessBuilder)
            .Build();

        yield return HelpTopicBuilder.For("/rules", "Business rules", "Rules the process engine evaluates.")
            .Operation("Maintain", "Press New, write the condition, press Test condition, then Activate (or Turn off).")
            .Field("Condition", "Expression such as quantity > 100 && contains(product, 'PUMP').")
            .Example("Rule 'Large order needs approval': quantity > 400 (true for PO-1001, 500 PC).")
            .InApplication(HelpApplication.ProcessBuilder)
            .Build();

        yield return HelpTopicBuilder.For("/monitor", "Process monitor", "Running processes and tasks.")
            .Operation("Manage", "Press Refresh; open an instance to Suspend, Resume or Cancel; press Send to complete a waiting task.")
            .Example("An instance waiting for approval of PO-1001 can be completed with Send.")
            .InApplication(HelpApplication.ProcessBuilder)
            .Build();

        yield return HelpTopicBuilder.For("/library", "Process library", "Search all designs, see where a process is used, import and export packages.")
            .Operation("Search", "Type at least 2 characters and press Search; Include old versions also looks in released history.")
            .Operation("Where used", "Choose a process and press Show: callers, triggers, rules that start it and instances.")
            .Operation("Import", "Choose a package file (File, Export package in the designer) and press Import.")
            .Field("Checksum", "A package that was changed by hand after export is refused.")
            .Example("Search 'torque' to find every step that uses a torque setting.")
            .InApplication(HelpApplication.ProcessBuilder)
            .Build();

        yield return HelpTopicBuilder.For("/custom", "Custom items", "Make your own tables, functions, operations (step types) and forms without changing core code.")
            .Operation("Create", "Choose Tables, Functions, Operations or Forms, enter a code and name, press Create draft, edit and press Save draft.")
            .Operation("Publish", "A second person presses Publish; the person who last changed the item cannot. Only published items run.")
            .Operation("Use", "Operations appear as the step Custom operation in the designer; forms appear in the portal under Forms; tables hold rows you add here, from forms or from operations.")
            .Operation("Archive", "On a table, Archive to ODS moves old rows to the historical database.")
            .Field("Actions", "Set variables, add / change / find table rows, call a function, or fail the step. They use the safe expression language; no code runs.")
            .Example("Table CT-LOG (orderNo, quantity), function CF-DOUBLE (x * 2), operation CO-LOG-ORDER that calls the function and adds a row.")
            .InApplication(HelpApplication.ProcessBuilder)
            .Build();

        yield return HelpTopicBuilder.For("/projects", "Projects", "Build a whole MES solution (assembly, quality defect, warehouse, reporting) from processes, rules and custom items, with a portal menu and dashboards.")
            .Operation("Start from a template", "Choose a template (for example Quality defect), enter a project code and a name, and press Create project.")
            .Operation("Release", "Release the items on the Custom page and the processes in the designer (a second person each); then press Release on the project (also a second person).")
            .Operation("Switch on", "Press Switch on for the whole tenant or for one plant: the project is then listed in the portal under Forms, in the section Projects, for people with custom.submit. The main menu of the portal is not changed.")
            .Operation("Try the sample", "With demo data on, the project DEMO-QD (Quality defect, sample project) is already released and switched on. Open it in the portal under Forms, Projects: capture a defect, look at the defect list and the Pareto.")
            .Operation("Try the Order management sample", "The project DEMO-OM (Order management, sample project) has tables, a function, operations, forms, a dashboard and four processes with every variable described. It uses every step type that can run; the four that cannot (SQL query, Database operation, C# script, JavaScript) are left out. Open the processes in the designer and read the Variables tab, then copy the project.")
            .Operation("Read the developer guide", "Open /guide/index.html (also linked on the Help index) for every Process Builder concept, with screenshots of the running application.")
            .Operation("Make your own from the sample", "Open DEMO-QD, enter a new code and name next to Make your own from this project, and press Copy project. Items and the disposition process are copied as drafts with the new code. Change them, release them (a second person), release the project and switch it on.")
            .Operation("Move to another system", "Press Export package, copy the text, and paste it under Import a package on the other system. Items arrive as drafts. The Global Process Manager can also deploy the released items.")
            .Field("Parts", "Every item of the project and its state: Published, Draft, Changed, Off or Missing.")
            .Field("Definition", "The project body as JSON: items, processes, rules, menu entries, dashboards and settings. A tile with groupByColumn is a Pareto.")
            .Example("Quality defect: capture form with a defect code from the reason catalog, disposition process (rework, repair, scrap, concession) and a Pareto.")
            .InApplication(HelpApplication.ProcessBuilder)
            .Build();

        yield return HelpTopicBuilder.For("/signin", "Sign in", "Sign in to the builder with your MES account.")
            .Operation("Sign in", "Enter user name and password and press Sign in.")
            .Example("The same administrator you use in the portal.")
            .InApplication(HelpApplication.ProcessBuilder)
            .Build();
    }
}
