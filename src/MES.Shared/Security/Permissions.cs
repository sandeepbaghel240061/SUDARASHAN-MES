namespace MES.Shared.Security;

/// <summary>
/// Catalog of fine-grained permissions. Permissions are granted to roles and checked
/// both at the API/UI edge (authorization policies) and inside application services.
/// Permission strings are stable identifiers; never rename one without a data migration.
/// </summary>
public static class Permissions
{
    public const string ClaimType = "mes:permission";

    public static class Organization
    {
        public const string Read = "organization.read";
        public const string Manage = "organization.manage";
        /// <summary>See the whole organization, whatever organization access is set for the user's roles.</summary>
        public const string ViewAll = "organization.viewall";
        /// <summary>Choose which organization units each role or user can see.</summary>
        public const string ManageAccess = "organization.access";
    }

    public static class MasterData
    {
        public const string Read = "masterdata.read";
        public const string Manage = "masterdata.manage";
        public const string Approve = "masterdata.approve";
        public const string Import = "masterdata.import";
    }

    public static class Engineering
    {
        public const string Read = "engineering.read";
        /// <summary>Create and change BOMs, routings, change orders, equipment and resources.</summary>
        public const string Manage = "engineering.manage";
        /// <summary>Release BOM and routing revisions, decide change-order approval steps and implement change orders.</summary>
        public const string Approve = "engineering.approve";
    }

    public static class Production
    {
        public const string Read = "production.read";
        /// <summary>Create, change, release, split, merge, schedule, dispatch and cancel production orders.</summary>
        public const string Plan = "production.plan";
        /// <summary>Start, pause and complete operations; report good, scrap and rework; record component consumption.</summary>
        public const string Execute = "production.execute";
        /// <summary>Hold and resume orders, reverse confirmations, complete orders short, close orders and order rework.</summary>
        public const string Supervise = "production.supervise";
    }

    public static class Machines
    {
        public const string Read = "machines.read";
        /// <summary>Configure edge gateways, machine connections, tags, alarms and handshakes.</summary>
        public const string Configure = "machines.configure";
        /// <summary>Write a value to a machine tag (never safety logic) and acknowledge machine alarms.</summary>
        public const string Operate = "machines.operate";
    }

    public static class Andon
    {
        public const string Read = "andon.read";
        /// <summary>Raise an Andon call.</summary>
        public const string Raise = "andon.raise";
        /// <summary>Acknowledge and resolve Andon calls.</summary>
        public const string Respond = "andon.respond";
        /// <summary>Change the Andon escalation rules.</summary>
        public const string Configure = "andon.configure";
    }

    public static class Inventory
    {
        public const string Read = "inventory.read";
        /// <summary>Goods receipts, transfers, issues to and returns from production orders, production output receipts.</summary>
        public const string Move = "inventory.move";
        /// <summary>Stock count corrections and scrap.</summary>
        public const string Adjust = "inventory.adjust";
        /// <summary>Quality decisions on lots and serial numbers: release, block, reject, change expiry dates.</summary>
        public const string Release = "inventory.release";
    }

    public static class Traceability
    {
        /// <summary>Backward and forward genealogy, order genealogy and recall analysis.</summary>
        public const string Read = "traceability.read";
    }

    public static class Quality
    {
        /// <summary>View inspection plans, inspection lots, SPC charts, nonconformances and CAPAs.</summary>
        public const string Read = "quality.read";
        /// <summary>Maintain inspection plans, sampling plans and the defect catalog.</summary>
        public const string Plan = "quality.plan";
        /// <summary>Record inspection results and operation checkpoint results.</summary>
        public const string Inspect = "quality.inspect";
        /// <summary>Release inspection plans, make usage decisions and disposition nonconforming material.</summary>
        public const string Decide = "quality.decide";
        /// <summary>Report nonconformances.</summary>
        public const string Report = "quality.report";
        /// <summary>Open and work corrective and preventive actions (8D) and verify their effectiveness.</summary>
        public const string Capa = "quality.capa";
    }

    public static class Maintenance
    {
        /// <summary>View maintenance plans, work orders, calibrations, tools and reliability figures.</summary>
        public const string Read = "maintenance.read";
        /// <summary>Maintain maintenance plans, calibration intervals and tool settings; generate due work orders.</summary>
        public const string Plan = "maintenance.plan";
        /// <summary>Report breakdowns and request corrective maintenance.</summary>
        public const string Request = "maintenance.request";
        /// <summary>Work maintenance orders: start, record tasks, use spare parts, book labor, complete.</summary>
        public const string Execute = "maintenance.execute";
        /// <summary>Assign technicians, close (after checking), reopen and cancel maintenance work orders.</summary>
        public const string Supervise = "maintenance.supervise";
        /// <summary>Record calibrations of equipment and tools.</summary>
        public const string Calibrate = "maintenance.calibrate";
        /// <summary>Mount and unmount tools, reset tool life after regrinding.</summary>
        public const string Tools = "maintenance.tools";
    }

    public static class Workforce
    {
        /// <summary>View skills, the skill matrix, qualifications and labor reports.</summary>
        public const string Read = "workforce.read";
        /// <summary>Maintain skills and grant, renew and revoke operator qualifications.</summary>
        public const string Manage = "workforce.manage";
    }

    public static class Process
    {
        /// <summary>View process designs, instances, tasks and the activity library.</summary>
        public const string Read = "process.read";
        /// <summary>Design processes and triggers; simulate and debug.</summary>
        public const string Design = "process.design";
        /// <summary>Release (deploy), roll back and retire process versions.</summary>
        public const string Release = "process.release";
        /// <summary>Start processes, complete tasks assigned to one's role and publish events.</summary>
        public const string Execute = "process.execute";
        /// <summary>Cancel, suspend, resume and retry instances; complete tasks of other roles.</summary>
        public const string Supervise = "process.supervise";
    }

    public static class Rules
    {
        public const string Read = "rules.read";
        /// <summary>Create and change business rules (a changed rule goes back to draft).</summary>
        public const string Manage = "rules.manage";
        /// <summary>Activate and deactivate rules (not the person who last changed the rule).</summary>
        public const string Activate = "rules.activate";
    }

    public static class Integration
    {
        /// <summary>View connections, flows and the message log of the external integrations.</summary>
        public const string Read = "integration.read";
        /// <summary>Create and change connections and flows; test a connection.</summary>
        public const string Manage = "integration.manage";
        /// <summary>Send data into the MES (inbound messages). Meant for the service account of an external system.</summary>
        public const string Inbound = "integration.inbound";
        /// <summary>Retry, requeue and discard messages.</summary>
        public const string Operate = "integration.operate";
    }

    public static class Reporting
    {
        /// <summary>Run reports and export them. A dataset also needs the read permission of its subject (for example production.read).</summary>
        public const string Read = "reporting.read";
        /// <summary>Save, change and delete report definitions and share them with everybody.</summary>
        public const string Design = "reporting.design";
    }

    public static class Analytics
    {
        /// <summary>View KPIs, trends, forecasts, anomaly detection and the digital twin.</summary>
        public const string Read = "analytics.read";
    }

    public static class Automotive
    {
        /// <summary>View FMEA studies and PPAP submissions.</summary>
        public const string Read = "automotive.read";
        /// <summary>Write FMEA studies, plan actions, and prepare PPAP submissions.</summary>
        public const string Manage = "automotive.manage";
        /// <summary>Release an FMEA and record the customer decision on a PPAP submission.</summary>
        public const string Approve = "automotive.approve";
    }

    public static class Pharmaceutical
    {
        /// <summary>View batch record reviews and electronic signatures.</summary>
        public const string Read = "pharma.read";
        /// <summary>Open a batch record review and work through its items.</summary>
        public const string Review = "pharma.review";
        /// <summary>Release or reject a batch with an electronic signature (quality assurance).</summary>
        public const string Release = "pharma.release";
    }

    public static class ElectronicRecords
    {
        /// <summary>View electronic manufacturing record designs, reports and signatures.</summary>
        public const string Read = "emr.read";
        /// <summary>Design record definitions and signature definitions.</summary>
        public const string Design = "emr.design";
        /// <summary>Open reports, save records, add annotations and request signatures.</summary>
        public const string Record = "emr.record";
        /// <summary>Give the signatures the roles of the user allow.</summary>
        public const string Sign = "emr.sign";
        /// <summary>Correct values, cancel or reactivate records, cancel signatures and change the report status.</summary>
        public const string Manage = "emr.manage";
    }

    /// <summary>Developer-made items of the Process Builder: custom tables, functions, operations and forms.</summary>
    public static class Custom
    {
        /// <summary>See custom items and their published definitions.</summary>
        public const string Read = "custom.read";
        /// <summary>Create and change drafts of custom tables, functions, operations and forms.</summary>
        public const string Design = "custom.design";
        /// <summary>Publish a draft (not the person who last changed it).</summary>
        public const string Publish = "custom.publish";
        /// <summary>Read, add, change, delete and archive rows of custom tables.</summary>
        public const string Data = "custom.data";
        /// <summary>Open published custom forms and submit them.</summary>
        public const string Submit = "custom.submit";
    }

    public static class Deployment
    {
        /// <summary>View deployment projects, packages, environments and the global deployment view.</summary>
        public const string Read = "gpm.read";
        /// <summary>Make and change deployment projects and environments' project lists.</summary>
        public const string Design = "gpm.design";
        /// <summary>Generate packages from projects, load package files and download them.</summary>
        public const string Generate = "gpm.generate";
        /// <summary>Deploy, redeploy, send, mark as deployed and roll back packages.</summary>
        public const string Deploy = "gpm.deploy";
        /// <summary>Approve or reject deployments on environments that need a second person.</summary>
        public const string Approve = "gpm.approve";
        /// <summary>Register environments and receive packages from other sites.</summary>
        public const string Manage = "gpm.manage";
    }

    public static class Models3D
    {
        /// <summary>Open 3D models, annotations and step-by-step 3D work instructions.</summary>
        public const string Read = "models3d.read";
        /// <summary>Upload, replace, link and annotate 3D models.</summary>
        public const string Manage = "models3d.manage";
    }

    public static class ModelDefects
    {
        /// <summary>See defects on 3D models, the heat-map, the Pareto chart and the part mappings.</summary>
        public const string Read = "modeldefects.read";
        /// <summary>Record defects on a model part, add photos and raise a nonconformance.</summary>
        public const string Record = "modeldefects.record";
        /// <summary>Resolve or cancel defects.</summary>
        public const string Resolve = "modeldefects.resolve";
        /// <summary>Map model parts to BOM components, operations, machine parts and tools.</summary>
        public const string Map = "modeldefects.map";
    }

    public static class Recipes
    {
        /// <summary>See recipes and batch records.</summary>
        public const string Read = "recipes.read";
        /// <summary>Create recipes, phases, parameters and ingredients; create revisions.</summary>
        public const string Manage = "recipes.manage";
        /// <summary>Release a recipe revision for production or make it obsolete.</summary>
        public const string Release = "recipes.release";
        /// <summary>Create and run batches: weigh, record values, complete phases and batches.</summary>
        public const string Execute = "recipes.execute";
    }

    public static class Energy
    {
        /// <summary>See energy meters, readings, emission factors and the consumption summary.</summary>
        public const string Read = "energy.read";
        /// <summary>Record meter readings.</summary>
        public const string Record = "energy.record";
        /// <summary>Create and deactivate meters; maintain emission factors.</summary>
        public const string Manage = "energy.manage";
    }

    public static class TimeLabor
    {
        /// <summary>See activity codes.</summary>
        public const string Read = "timelabor.read";
        /// <summary>Clock in and out and see the own records.</summary>
        public const string Clock = "timelabor.clock";
        /// <summary>Maintain activity codes.</summary>
        public const string Manage = "timelabor.manage";
        /// <summary>See everybody's records, correct times, approve times (not the own) and see timesheets.</summary>
        public const string Approve = "timelabor.approve";
    }

    public static class Labels
    {
        /// <summary>See printers, templates, previews and the print log.</summary>
        public const string Read = "labels.read";
        /// <summary>Print labels.</summary>
        public const string Print = "labels.print";
        /// <summary>Maintain printers and templates.</summary>
        public const string Manage = "labels.manage";
    }

    public static class Dispensing
    {
        /// <summary>See scales, the dispensing worklist and weighings.</summary>
        public const string Read = "dispensing.read";
        /// <summary>Weigh ingredients of a running batch.</summary>
        public const string Operate = "dispensing.operate";
        /// <summary>Confirm the weighing of someone else.</summary>
        public const string Verify = "dispensing.verify";
        /// <summary>Maintain and calibrate scales.</summary>
        public const string Manage = "dispensing.manage";
    }

    public static class Cockpit
    {
        /// <summary>See the operations cockpit (each tile only for areas the user may read).</summary>
        public const string Read = "cockpit.read";
    }

    public static class Containment
    {
        /// <summary>See containment cases.</summary>
        public const string Read = "containment.read";
        /// <summary>Open, extend and close containment cases.</summary>
        public const string Manage = "containment.manage";
        /// <summary>Complete containment actions (this blocks lots and holds orders).</summary>
        public const string Execute = "containment.execute";
    }

    public static class Compliance
    {
        /// <summary>See the Part 11 and data subject reports.</summary>
        public const string Read = "compliance.read";
    }

    public static class Issues
    {
        /// <summary>See issues.</summary>
        public const string Read = "issues.read";
        /// <summary>Report issues and add comments.</summary>
        public const string Report = "issues.report";
        /// <summary>Mark an issue as resolved with a resolution.</summary>
        public const string Resolve = "issues.resolve";
        /// <summary>Assign, close, reopen and escalate issues.</summary>
        public const string Manage = "issues.manage";
    }

    public static class Wms
    {
        /// <summary>See deliveries, warehouse tasks, pick lists, rules and counts.</summary>
        public const string Read = "wms.read";
        /// <summary>Receive deliveries, do putaway, pick and replenishment tasks, enter count results.</summary>
        public const string Operate = "wms.operate";
        /// <summary>Announce deliveries, create pick lists and counts, run replenishment, maintain rules, cancel tasks.</summary>
        public const string Manage = "wms.manage";
        /// <summary>Review a cycle count, send it back for recount and post its differences (not the person who counted).</summary>
        public const string ApproveCount = "wms.approve-count";
    }

    public static class SupplierQuality
    {
        /// <summary>See supplier corrective actions and supplier scorecards.</summary>
        public const string Read = "supplierquality.read";
        /// <summary>Send, answer, close and cancel supplier corrective action requests.</summary>
        public const string Manage = "supplierquality.manage";
    }

    public static class Documents
    {
        /// <summary>See controlled documents and acknowledge the effective revision.</summary>
        public const string Read = "documents.read";
        /// <summary>Create documents and revisions and send them to review.</summary>
        public const string Author = "documents.author";
        /// <summary>Approve or reject revisions, make documents obsolete, see who acknowledged.</summary>
        public const string Approve = "documents.approve";
    }

    public static class Shipping
    {
        /// <summary>See handling units, shipments and the trace of serial numbers.</summary>
        public const string Read = "shipping.read";
        /// <summary>Pack serial numbers and quantities into cartons and pallets.</summary>
        public const string Pack = "shipping.pack";
        /// <summary>Create, change, ship and cancel shipments.</summary>
        public const string Ship = "shipping.ship";
    }

    public static class Serialization
    {
        /// <summary>See serial number schemes and defect granularity rules.</summary>
        public const string Read = "serialization.read";
        /// <summary>Set serial number schemes, reserve numbers and set defect granularity rules.</summary>
        public const string Manage = "serialization.manage";
    }

    public static class Kitting
    {
        /// <summary>See kits and their pick lines.</summary>
        public const string Read = "kitting.read";
        /// <summary>Record picks and clear picks of kit lines.</summary>
        public const string Pick = "kitting.pick";
        /// <summary>Create, issue and cancel kits.</summary>
        public const string Manage = "kitting.manage";
    }

    public static class Rework
    {
        /// <summary>See rework and repair orders and their summary.</summary>
        public const string Read = "rework.read";
        /// <summary>Report a defective unit or quantity.</summary>
        public const string Report = "rework.report";
        /// <summary>Decide what is done (rework, repair, use as it is, scrap, return) and cancel.</summary>
        public const string Decide = "rework.decide";
        /// <summary>Carry out the rework and repair steps.</summary>
        public const string Execute = "rework.execute";
        /// <summary>Record the result of the re-inspection.</summary>
        public const string Reinspect = "rework.reinspect";
    }

    public static class ReasonCodes
    {
        /// <summary>View the reason catalog and the Pareto analysis of reasons across modules.</summary>
        public const string Read = "reasoncodes.read";
        /// <summary>Assign reasons to machine stops and import reasons from old free text.</summary>
        public const string Record = "reasoncodes.record";
        /// <summary>Create, change, retire and translate reason codes and set their quality rules.</summary>
        public const string Manage = "reasoncodes.manage";
    }

    public static class Electronics
    {
        /// <summary>View moisture sensitive packages and solder paste jars.</summary>
        public const string Read = "electronics.read";
        /// <summary>Open, store, bake, scrap and use packages and paste jars.</summary>
        public const string Operate = "electronics.operate";
        /// <summary>Register packages and jars and set their limits.</summary>
        public const string Manage = "electronics.manage";
    }

    public static class Configuration
    {
        public const string Read = "configuration.read";
        public const string Manage = "configuration.manage";
    }

    public static class Users
    {
        public const string Read = "users.read";
        public const string Manage = "users.manage";
        public const string ManageSessions = "users.sessions.manage";
    }

    public static class Roles
    {
        public const string Read = "roles.read";
        public const string Manage = "roles.manage";
    }

    public static class Audit
    {
        public const string Read = "audit.read";
    }

    public static class System
    {
        public const string Read = "system.read";
    }

    /// <summary>All permissions, grouped for the role/permission matrix.</summary>
    public static IReadOnlyList<PermissionDescriptor> All { get; } =
    [
        new(Organization.Read, "Organization", "View company, plant, line and machine hierarchy"),
        new(Organization.Manage, "Organization", "Create, change, activate and deactivate organization units"),
        new(Organization.ViewAll, "Organization", "See the whole organization regardless of role-based organization access"),
        new(Organization.ManageAccess, "Organization", "Choose which organization units each role or user can see"),
        new(MasterData.Read, "Master data", "View master data"),
        new(MasterData.Manage, "Master data", "Create and change master data"),
        new(MasterData.Approve, "Master data", "Approve and release product revisions"),
        new(MasterData.Import, "Master data", "Bulk import master data from CSV"),
        new(Engineering.Read, "Engineering", "View BOMs, routings, change orders, equipment and resources"),
        new(
            Engineering.Manage,
            "Engineering",
            "Create and change BOMs, routings, change orders, equipment and resources"),
        new(
            Engineering.Approve,
            "Engineering",
            "Release BOM and routing revisions and approve or implement change orders"),
        new(
            Production.Read,
            "Production",
            "View production orders, dispatch lists, schedules, WIP and production history"),
        new(
            Production.Plan,
            "Production",
            "Create, release, split, merge, schedule, dispatch and cancel production orders"),
        new(
            Production.Execute,
            "Production",
            "Start and complete operations and report production, scrap, rework and consumption"),
        new(
            Production.Supervise,
            "Production",
            "Hold orders, reverse confirmations, complete short, close orders and create rework orders"),
        new(Machines.Read, "Machines", "View edge gateways, machine connections, tags, live values, alarms and machine states"),
        new(
            Machines.Configure,
            "Machines",
            "Configure edge gateways, machine connections, tags, alarm rules and handshakes"),
        new(Machines.Operate, "Machines", "Write values to machine tags and acknowledge machine alarms"),
        new(Andon.Read, "Andon", "View Andon boards and calls"),
        new(Andon.Raise, "Andon", "Raise Andon calls"),
        new(Andon.Respond, "Andon", "Acknowledge and resolve Andon calls"),
        new(Andon.Configure, "Andon", "Change Andon escalation rules"),
        new(Inventory.Read, "Inventory", "View stock, lots, serial numbers, material availability and stock movements"),
        new(
            Inventory.Move,
            "Inventory",
            "Receive goods, transfer stock, issue material to and return it from orders, receive production output"),
        new(Inventory.Adjust, "Inventory", "Correct stock after a count and scrap stock"),
        new(
            Inventory.Release,
            "Inventory",
            "Release, block and reject lots and serial numbers and change expiry dates"),
        new(Traceability.Read, "Traceability", "View genealogy (backward and forward traces) and run recall analyses"),
        new(Quality.Read, "Quality", "View inspection plans, inspections, SPC charts, nonconformances and CAPAs"),
        new(Quality.Plan, "Quality", "Maintain inspection plans, sampling plans and defect codes"),
        new(Quality.Inspect, "Quality", "Record inspection results and operation checkpoint results"),
        new(
            Quality.Decide,
            "Quality",
            "Release inspection plans, make usage decisions on inspection lots and disposition nonconformances"),
        new(Quality.Report, "Quality", "Report nonconformances"),
        new(Quality.Capa, "Quality", "Open and work corrective and preventive actions (8D) and verify their effectiveness"),
        new(Maintenance.Read, "Maintenance", "View maintenance plans, work orders, calibrations, tools and MTBF / MTTR"),
        new(
            Maintenance.Plan,
            "Maintenance",
            "Maintain maintenance plans, calibration intervals and tool settings and generate due work orders"),
        new(Maintenance.Request, "Maintenance", "Report breakdowns and request corrective maintenance"),
        new(
            Maintenance.Execute,
            "Maintenance",
            "Work maintenance orders: start, record tasks, use spare parts, book labor and complete"),
        new(
            Maintenance.Supervise,
            "Maintenance",
            "Assign technicians and close, reopen or cancel maintenance work orders"),
        new(Maintenance.Calibrate, "Maintenance", "Record calibrations of equipment and tools"),
        new(Maintenance.Tools, "Maintenance", "Mount and unmount tools and reset tool life after regrinding"),
        new(Workforce.Read, "Workforce", "View skills, the skill matrix, qualifications and labor reports"),
        new(Workforce.Manage, "Workforce", "Maintain skills and grant, renew and revoke operator qualifications"),
        new(Process.Read, "Process engine", "View process designs, instances, tasks and the activity library"),
        new(Process.Design, "Process engine", "Design processes and triggers; simulate and debug processes"),
        new(Process.Release, "Process engine", "Release (deploy), roll back and retire process versions"),
        new(Process.Execute, "Process engine", "Start processes, complete tasks assigned to one's role and publish events"),
        new(Process.Supervise, "Process engine", "Cancel, suspend, resume and retry process instances; complete tasks of any role"),
        new(Rules.Read, "Process engine", "View business rules and rule evaluations"),
        new(Rules.Manage, "Process engine", "Create and change business rules"),
        new(Rules.Activate, "Process engine", "Activate and deactivate business rules"),
        new(Integration.Read, "Integration", "View connections, flows and the message log of external integrations"),
        new(Integration.Manage, "Integration", "Create and change connections and flows; test connections"),
        new(Integration.Inbound, "Integration", "Send data into the MES (service accounts of ERP and PLM systems)"),
        new(Integration.Operate, "Integration", "Retry and discard integration messages"),
        new(Reporting.Read, "Reporting", "Run reports and export them to CSV"),
        new(Reporting.Design, "Reporting", "Save, change and delete report definitions"),
        new(Analytics.Read, "Analytics", "View KPIs, trends, forecasts, anomalies and the digital twin"),
        new(Automotive.Read, "Automotive", "View FMEA studies and PPAP submissions"),
        new(Automotive.Manage, "Automotive", "Write FMEA studies and prepare PPAP submissions"),
        new(Automotive.Approve, "Automotive", "Release FMEA studies and record the PPAP decision"),
        new(Pharmaceutical.Read, "Pharmaceutical", "View batch record reviews and electronic signatures"),
        new(Pharmaceutical.Review, "Pharmaceutical", "Review batch records"),
        new(Pharmaceutical.Release, "Pharmaceutical", "Release or reject batches with an electronic signature"),
        new(ElectronicRecords.Read, "Electronic records", "View record designs, reports and signatures"),
        new(ElectronicRecords.Design, "Electronic records", "Design record definitions and signature definitions"),
        new(ElectronicRecords.Record, "Electronic records", "Open reports, save records, annotate and request signatures"),
        new(ElectronicRecords.Sign, "Electronic records", "Sign records with the roles the user holds"),
        new(ElectronicRecords.Manage, "Electronic records", "Correct values, cancel records and signatures, change report status"),
        new(Custom.Read, "Custom items", "See custom tables, functions, operations and forms"),
        new(Custom.Design, "Custom items", "Create and change drafts of custom tables, functions, operations and forms"),
        new(Custom.Publish, "Custom items", "Publish custom items drafted by someone else"),
        new(Custom.Data, "Custom items", "Read, change, delete and archive rows of custom tables"),
        new(Custom.Submit, "Custom items", "Open published custom forms and submit them"),
        new(Deployment.Read, "Global Process Manager", "View deployment projects, packages, environments and the global deployment view"),
        new(Deployment.Design, "Global Process Manager", "Make and change deployment projects"),
        new(Deployment.Generate, "Global Process Manager", "Generate, load and download packages"),
        new(Deployment.Deploy, "Global Process Manager", "Deploy, redeploy, send, mark as deployed and roll back packages"),
        new(Deployment.Approve, "Global Process Manager", "Approve or reject deployments that need a second person"),
        new(Deployment.Manage, "Global Process Manager", "Register environments and receive packages from other sites"),
        new(Models3D.Read, "3D models", "Open 3D models, annotations and 3D work instructions"),
        new(Models3D.Manage, "3D models", "Upload, replace, link and annotate 3D models"),
        new(ModelDefects.Read, "3D defects", "See defects on 3D models, heat-map, Pareto chart and part mappings"),
        new(ModelDefects.Record, "3D defects", "Record defects on 3D model parts, add photos, raise nonconformances"),
        new(ModelDefects.Resolve, "3D defects", "Resolve or cancel defects recorded on 3D models"),
        new(Recipes.Read, "Recipes", "See recipes and batch records"),
        new(Recipes.Manage, "Recipes", "Create recipes, phases, parameters, ingredients and revisions"),
        new(Recipes.Release, "Recipes", "Release recipe revisions or make them obsolete"),
        new(Recipes.Execute, "Recipes", "Create and run batches, record weights and process values"),
        new(Energy.Read, "Energy", "See energy meters, readings, emission factors and the consumption summary"),
        new(Energy.Record, "Energy", "Record energy meter readings"),
        new(Energy.Manage, "Energy", "Create and deactivate energy meters, maintain emission factors"),
        new(TimeLabor.Read, "Time and labor", "See activity codes"),
        new(TimeLabor.Clock, "Time and labor", "Clock in and out and see the own attendance records"),
        new(TimeLabor.Manage, "Time and labor", "Maintain activity codes"),
        new(TimeLabor.Approve, "Time and labor", "See all attendance records, correct and approve times, see timesheets"),
        new(Labels.Read, "Label printing", "See printers, label templates, previews and the print log"),
        new(Labels.Print, "Label printing", "Print labels"),
        new(Labels.Manage, "Label printing", "Maintain label printers and templates"),
        new(Dispensing.Read, "Weighing and dispensing", "See scales, the dispensing worklist and weighings"),
        new(Dispensing.Operate, "Weighing and dispensing", "Weigh ingredients of a running batch"),
        new(Dispensing.Verify, "Weighing and dispensing", "Confirm the weighing of someone else"),
        new(Dispensing.Manage, "Weighing and dispensing", "Maintain and calibrate scales"),
        new(Cockpit.Read, "Operations cockpit", "See the operations cockpit"),
        new(Containment.Read, "Containment", "See containment cases"),
        new(Containment.Manage, "Containment", "Open, extend and close containment cases"),
        new(Containment.Execute, "Containment", "Complete containment actions (blocks lots, holds orders)"),
        new(Compliance.Read, "Compliance reports", "See the Part 11 and data subject reports"),
        new(Issues.Read, "Issue management", "See shop floor issues"),
        new(Issues.Report, "Issue management", "Report issues and add comments"),
        new(Issues.Resolve, "Issue management", "Resolve issues with a resolution"),
        new(Issues.Manage, "Issue management", "Assign, close, reopen and escalate issues"),
        new(Wms.Read, "Warehouse management", "See deliveries, putaway, pick and replenishment tasks, rules and cycle counts"),
        new(Wms.Operate, "Warehouse management", "Receive deliveries, complete warehouse tasks and enter count results"),
        new(Wms.Manage, "Warehouse management", "Announce deliveries, create pick lists and counts, run replenishment, maintain putaway and replenishment rules"),
        new(Wms.ApproveCount, "Warehouse management", "Review and post cycle counts and see book quantities during a blind count"),
        new(SupplierQuality.Read, "Supplier quality", "See supplier corrective actions and supplier scorecards"),
        new(SupplierQuality.Manage, "Supplier quality", "Send, answer, close and cancel supplier corrective action requests"),
        new(Documents.Read, "Documents", "See controlled documents and acknowledge the effective revision"),
        new(Documents.Author, "Documents", "Create controlled documents and revisions and send them to review"),
        new(Documents.Approve, "Documents", "Approve or reject revisions, make documents obsolete, see acknowledgements"),
        new(Shipping.Read, "Shipping", "See handling units, shipments and the trace of serial numbers"),
        new(Shipping.Pack, "Shipping", "Pack serial numbers and quantities into cartons, pallets and containers"),
        new(Shipping.Ship, "Shipping", "Create, ship and cancel shipments"),
        new(Serialization.Read, "Serialization", "See serial number schemes and defect granularity rules"),
        new(Serialization.Manage, "Serialization", "Set serial number schemes, reserve numbers and set defect granularity"),
        new(Kitting.Read, "Kitting", "See kits and pick lines"),
        new(Kitting.Pick, "Kitting", "Pick material for kit lines"),
        new(Kitting.Manage, "Kitting", "Create, issue and cancel kits"),
        new(Rework.Read, "Rework", "See rework and repair orders and the summary"),
        new(Rework.Report, "Rework", "Report a defective unit or quantity for rework"),
        new(Rework.Decide, "Rework", "Decide rework, repair, use as it is, scrap or return to supplier; cancel"),
        new(Rework.Execute, "Rework", "Carry out rework and repair steps"),
        new(Rework.Reinspect, "Rework", "Record the re-inspection after rework"),
        new(ModelDefects.Map, "3D defects", "Map 3D model parts to BOM components, operations, machine parts and tools"),
        new(ReasonCodes.Read, "Reason codes", "View the reason catalog and the Pareto analysis of reasons"),
        new(ReasonCodes.Record, "Reason codes", "Assign reasons to machine stops and import old free-text reasons"),
        new(ReasonCodes.Manage, "Reason codes", "Maintain reason codes, translations and quality rules"),
        new(Electronics.Read, "Electronics", "View moisture sensitive packages and solder paste"),
        new(Electronics.Operate, "Electronics", "Open, bake, store and use packages and solder paste"),
        new(Electronics.Manage, "Electronics", "Register packages and solder paste jars"),
        new(Configuration.Read, "Configuration", "View parameters, shifts and calendars"),
        new(Configuration.Manage, "Configuration", "Change parameters, shifts and calendars"),
        new(Users.Read, "Users", "View users and login history"),
        new(Users.Manage, "Users", "Create users, reset passwords, assign roles, activate and deactivate"),
        new(Users.ManageSessions, "Users", "View and revoke active sessions"),
        new(Roles.Read, "Roles", "View roles and their permissions"),
        new(Roles.Manage, "Roles", "Create roles and change role permissions"),
        new(Audit.Read, "Audit", "View the audit trail"),
        new(System.Read, "System", "View module status and system information"),
    ];

    public static bool IsKnown(string permission)
    {
        return All.Any(permissionDescriptor => permissionDescriptor.Name == permission);
    }
}

public sealed record PermissionDescriptor(string Name, string Group, string Description);
