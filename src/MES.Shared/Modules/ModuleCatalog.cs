namespace MES.Shared.Modules;

public enum ModuleStatus
{
    /// <summary>Backed by real services, persistence and tests. Not a production-readiness claim.</summary>
    Implemented,
    /// <summary>Some capabilities are implemented; the rest are planned.</summary>
    Partial,
    /// <summary>Project exists as a labelled placeholder; no functionality yet.</summary>
    Planned,
}

public sealed record ModuleInfo(string Project, string Name, int Phase, ModuleStatus Status, string Notes);

/// <summary>
/// Honest status of every module in the solution. The UI's System page and the
/// /api/v1/system/modules endpoint read from here. Update it when a phase lands.
/// Nothing in SUDARASHAN-MES is declared production-ready until the validation in documentation/Validation has been run on the customer site.
/// </summary>
public static class ModuleCatalog
{
    public static IReadOnlyList<ModuleInfo> Modules { get; } =
    [
        new(
            "MES.Licensing / MES.LicenceCreator",
            "Licensing",
            1,
            ModuleStatus.Partial,
            "Signed licences (customer, modules, limits for users, plants and machines, validity, grace period), a separate Licence Creator application for the supplier, loading in the Configuration Manager, enforcement in the API, the portal and the database writes, trial and development modes. An ended licence makes the system read only and never deletes or hides data. Usage figures (users, plants and machines in use against the limits) are shown on the licence page, and menu entries of modules that are not licensed are hidden. Not yet: remote revocation (needs an online service run by the supplier)."),
        new(
            "MES.Domain / Application / Infrastructure",
            "Core platform",
            1,
            ModuleStatus.Implemented,
            "Clean-architecture core, EF Core, PostgreSQL and SQL Server migrations, audit trail, multi-tenant filters."),
        new(
            "MES.API",
            "REST API",
            1,
            ModuleStatus.Implemented,
            "Versioned REST API (/api/v1), JWT auth, OpenAPI document and Swagger UI."),
        new(
            "MES.Web",
            "Administration portal",
            1,
            ModuleStatus.Implemented,
            "Blazor Server portal for organization, master data, configuration, users, roles and audit."),
        new(
            "Security",
            "Authentication and RBAC",
            1,
            ModuleStatus.Partial,
            "Identity, RBAC permissions, lockout, TOTP MFA, login history and session revocation are implemented. SSO, OIDC, Active Directory and ABAC are planned."),
        new(
            "Organization",
            "Organization hierarchy",
            1,
            ModuleStatus.Implemented,
            "Company to machine, departments, warehouses and storage locations."),
        new(
            "MasterData",
            "Core master data",
            1,
            ModuleStatus.Partial,
            "UoM and conversions, product families, products with revisions and approval, variants, materials, suppliers, customers, operators, tools and operations. Equipment and resource masters are maintained in Engineering (Phase 2)."),
        new(
            "Configuration",
            "Configuration management",
            1,
            ModuleStatus.Partial,
            "Hierarchical parameters, shifts and calendars are implemented. Notification settings (SMTP, Andon escalation rules) arrived in Phase 5; integration configuration is planned for Phase 9."),
        new(
            "MES.Engineering",
            "Product engineering (BOM, routing, ECO)",
            2,
            ModuleStatus.Partial,
            "In development, not production-ready: multi-level BOMs (EBOM/MBOM, alternates, substitutes, scrap, yield, effectivity, revisions, comparison, where-used), routings (parallel/alternate/rework, times, resources, tools, quality checkpoints, lead time), ECO/ECN approval workflow, equipment and resource masters. Not yet: material availability (Phase 6), PLM/CAD import (Phase 9), BOM cost roll-up, document attachments."),
        new(
            "MES.ProcessBuilder",
            "Visual Process Builder",
            3,
            ModuleStatus.Partial,
            "In development, not production-ready: a separate application (own sign-in and window, talks to the MES API) with a drag-and-drop canvas, activity palette, property and variable editors, expression checking, validation, simulation and debugging (breakpoints, step by step, variable inspector), versions with four-eyes release and rollback, triggers, an instance and task monitor and the business rule editor. Not yet: copy and paste, process templates gallery, mini-map, live editing by several people."),
        new(
            "MES.ProcessEngine",
            "Workflow engine",
            3,
            ModuleStatus.Partial,
            "In development, not production-ready: JSON process designs with versions, a safe expression language, a token-based runner (decisions, parallel split and join, loops, retries, error paths, exception handler, subprocesses), approval, input, timer and event tasks with escalation, triggers (schedule, event, rule), 24 built-in activities (operations, material, scans, machine and PLC, notifications, API requests, rules) and a custom activity SDK. Live history older than 30 days moves to the ODS. Not yet: scripting activities (C#, JavaScript) and SQL activities (sandbox planned), Python services (Phase 10), a mobile task app."),
        new(
            "MES.RuleEngine",
            "Business rule engine",
            3,
            ModuleStatus.Partial,
            "In development, not production-ready: rules with a condition over the facts of a trigger point (operation start, report, completion, material consumption) and an action (block, warn, open a nonconformance, start a process, notify). Draft, second-person activation, test tool and evaluation history (older than 30 days in the ODS). Not yet: rules on more trigger points, rule sets and versions with effectivity."),
        new(
            "MES.Production",
            "Production execution",
            4,
            ModuleStatus.Partial,
            "In development, not production-ready: production, batch and rework orders from released routings and BOMs; release, hold, split, merge, cancel, complete short, close; dispatch lists with machine/operator allocation and sequencing; operator terminal (start, pause, partial/final good, scrap, rework, reversal); backflush and manual consumption recording; WIP and production history; finite/infinite scheduling over shift calendars with changeover optimisation. Material availability, stock posting and output receipt come from MES.Warehouse (Phase 6). Not yet: tool availability (Phase 7), operator qualification checks (Phase 7), ERP order sync (Phase 9), schedule optimisation."),
        new(
            "MES.MachineIntegration",
            "Machine integration engine",
            5,
            ModuleStatus.Partial,
            "In development, not production-ready: edge gateways with keys and remote configuration; machine connections over OPC UA, MQTT, Modbus TCP/RTU and REST (simulator only in development and test); tags with scaling, deadband, signal roles and history; machine state from signals; alarm rules; handshakes; production counting on the running operation; supervised writes; live monitor; history moved to the historical database (ODS). Not yet: Siemens S7, EtherNet/IP, PROFINET, IPC-CFX, Hermes, SECS/GEM, WebSockets."),
        new(
            "MES.EdgeGateway",
            "Edge gateway worker",
            5,
            ModuleStatus.Partial,
            "In development, not production-ready: independent .NET worker with protocol drivers, automatic reconnect, change detection, store-and-forward buffer on disk (SQLite), cached remote configuration, idempotent batches and write commands, health reporting."),
        new(
            "MES.Notification",
            "Notifications and Andon escalation",
            5,
            ModuleStatus.Partial,
            "In development, not production-ready: in-app notifications per role, e-mail outbox over SMTP with retries, Andon calls (operator and machine alarm) with escalation operator, team leader, supervisor, maintenance, quality and production manager, Andon board with target/actual, rejects, downtime, cycle and takt time and OEE. Not yet: mobile push notifications, SMS."),
        new(
            "MES.Warehouse",
            "Material and warehouse management",
            6,
            ModuleStatus.Partial,
            "In development, not production-ready: lots (quarantine, release, block, expiry, reject) and serial numbers; stock per material, lot and location; goods receipt, transfer, stock count, scrap; immutable movement ledger with history moved to the historical database (ODS) after 90 days; issue and return to production orders; strict backflush from line-side stock (earliest expiry first, per plant parameter inventory.backflush.mode); production output receipt into produced lots and serial numbers. Not yet: reservations and picking lists, cross-plant transfers, shipping, label printing and barcode scanning, ERP stock sync (Phase 9)."),
        new(
            "MES.Traceability",
            "Traceability and genealogy",
            6,
            ModuleStatus.Partial,
            "In development, not production-ready: genealogy links from order consumption to produced lots and serial numbers; backward and forward trace trees; order genealogy; recall analysis with stock on hand; block every affected lot and serial number in one step. Not yet: serial-to-serial assembly genealogy (links are per order), customer shipment trace, quality inspection results in the trace (Phase 7)."),
        new(
            "MES.Quality",
            "Quality management",
            7,
            ModuleStatus.Partial,
            "In development, not production-ready: defect catalog, sampling plans (fixed, percentage, 100 %, lot-size tables such as ISO 2859-1), versioned inspection plans with segregation of duties, incoming / in-process / final inspection lots created automatically for lots received into quarantine, usage decisions that release or reject the lot, routing checkpoint results with a completion gate in production, nonconformance reports with material review disposition, CAPA with 8D steps and an independent effectiveness check, SPC (I-MR, X̄-R, X̄-S, p-charts, Western Electric / Nelson rules, Cp/Cpk/Pp/Ppk), quality dashboard with defect Pareto and supplier scores. Measurements older than 180 days move to the historical database (ODS). Not yet: calibration and gauge management (Phase 7 maintenance), APQP / PPAP / FMEA / MSA, electronic signatures, defect images, pharmaceutical batch review (Phase 8)."),
        new(
            "MES.Maintenance",
            "Maintenance, calibration and tool management",
            7,
            ModuleStatus.Partial,
            "In development, not production-ready: preventive, predictive, inspection and calibration plans by calendar, usage meter or whichever comes first, generated automatically when due; maintenance work orders (breakdown, corrective, planned) with checklist and measured limits, technician assignment, hold, labor, spare parts issued from stock, completion with failure code, cause and remedy, closure by a second person; breakdowns take the equipment down and Andon calls can open them; calibration records with as-found / as-left points, pass / adjusted / fail, due lists and out-of-tolerance impact on production orders; tool life, usage counting from production reports, warnings, regrind, torque range, mounting on machines and scan validation; equipment and tools that are down, out of calibration or worn out block operation start; MTBF, MTTR and availability; asset retirement. Tool usage older than 180 days moves to the historical database (ODS). Not yet: condition-based triggers from live machine signals, spare-part reservations and purchasing, maintenance budgets and costs, mobile technician app, calibration certificates as attachments."),
        new(
            "MES.Workforce",
            "Workforce and labor",
            7,
            ModuleStatus.Partial,
            "In development, not production-ready: skill catalog with certificate requirement and validity, operator qualifications (trainee, qualified, expert, trainer) with expiry, renewal, revocation and optional work-center scope, skill matrix, qualification check that blocks starting and reporting an operation that needs a skill, labor report per operator from production reports. Not yet: training plans and courses, attendance and time clock integration, shift rosters and skill-based shift allocation, labor cost."),
        new(
            "MES.Automotive",
            "Automotive industry package",
            8,
            ModuleStatus.Partial,
            "In development, not production-ready: design and process FMEA with severity, occurrence and detection ratings, risk priority, actions with re-rating and release; PPAP submissions with the 18 elements required by the submission level, linked released FMEA studies, submission and the customer decision by a different person (approved, interim approved with expiry, rejected). Not yet: APQP, control plans, MSA, SPC link, customer-specific requirements, IMDS, official AIAG-VDA action priority table."),
        new(
            "MES.Pharmaceutical",
            "Pharmaceutical industry package",
            8,
            ModuleStatus.Partial,
            "In development, not production-ready: batch record review by exception (checklist plus open nonconformances and inspection lots without decision), electronic signatures with meaning, password re-entry, record digest and a tamper-evident chain, release or rejection of a batch by a qualified person who took no part in the review. Not yet: electronic batch record execution, master batch records, deviation management, stability, serialization, full 21 CFR Part 11 / Annex 11 validation package."),
        new(
            "MES.ElectronicRecords",
            "Electronic manufacturing records",
            8,
            ModuleStatus.Partial,
            "In development, not production-ready: record definitions (key, records in a breakdown structure, typed fields with null and edit rules, retention), signature definitions (role, class, sequence, inline or delayed, blocking), reports per key with records saved from the shop floor or by API (records kept only for exceptions are skipped otherwise), signatures with password re-entry, role check, enforced sequence, record digest and tamper-evident chain, value corrections with reason that ask for signatures again, annotations, cancel and reactivate, additional signature requests, report status with automatic blocking while inline signatures are open, sign-off and exception work lists, HTML preview and integrity check. Not yet: attachments, PDF report, archiving closed reports to the historical database (ODS), calling the records from the process builder, production order gate for inline signatures."),
        new(
            "MES.ReasonCodes",
            "Reason codes (shared catalog)",
            7,
            ModuleStatus.Partial,
            "In development, not production-ready: one reason catalog for all modules (categories, hierarchy, allowed contexts, severity, comment required, retire and reactivate, translations); a recorder that production reports (scrap, rework), order hold, cancel and short close, operation pause, material lot status changes, maintenance hold and cancel, nonconformances and machine stops call to check the code and store each event; quality rules per code that raise a nonconformance (and block the lot) from any module; machine stops get their reason from a work list; Pareto across modules by occurrences, quantity or minutes; recorded reasons older than a year move to the historical database (ODS); import of old free-text scrap reasons. Not yet: reasons in engineering changes, deviations, EMR and the industry packages, reasons in the process builder, per-plant catalogs, automatic downtime reasons from machine signals."),
        new(
            "MES.Deployment",
            "Global Process Manager (deployment across sites, separate application)",
            3,
            ModuleStatus.Partial,
            "In development, not production-ready: a separate application (own sign-in and window on port 5103, talks to the MES API like the Process Builder) with deployment projects with folders, items (processes, business rules) and automatic dependencies, required projects, change detection, packages (everything, latest changes, all changes, selection) with checksum and package dependencies, package files and sending to other installations over the API, deployment on this system with local-override protection, older-over-newer check, optional approval by a second person with password, scheduled deployment, redeploy of failed items, mark as deployed, rollback, environment registry, global deployment view with reports from monitored sites. service hub (registry of MES API instances, portal, Process Builder, edge gateway and other services with background health checks, versions, held builds, drift detection, event history and push of packages to every API), Not yet: other kinds of items (screens, reports, master data), source repository versioning, per-module partial deploy, archiving old packages to the historical database (ODS), command line tool, 21 CFR Part 11 signature meaning and reason codes on deployment, tested against a real second installation."),
        new(
            "MES.Models3D",
            "3D models and 3D work instructions",
            10,
            ModuleStatus.Partial,
            "In development, not production-ready: upload of GLB models (checked on upload, stored in the production database with a size limit), links to products, routings, operations, machines and tools, a browser viewer (rotate, zoom, pan, exploded view, part list with show/hide and highlight, standard views), markers and numbered annotation steps that play as a step-by-step work instruction with highlighted parts and camera views, a 3D button on routings and the production terminal, download with cache tag. Not yet: CAD conversion (STEP, CATIA), measuring, sectioning, animation, markers placed by clicking on the model, link from the digital twin to machine models, large models streamed from file storage."),
        new(
            "MES.ModelDefects",
            "Quality defects on 3D models",
            10,
            ModuleStatus.Partial,
            "In development, not production-ready: mapping of 3D model parts to BOM components, operations, machine parts, tools and products (name-based suggestions, manual edit, validation against master data); defects recorded on a part with a marker placed by clicking the model, defect type from the quality defect catalog, reason, severity, quantity, production order, lot, serial number, inspection lot and optional photo; optional nonconformance (NCR) raised in the quality module; defect list with click-to-focus camera; heat-map of the model by defect count, quantity or severity; Pareto by component, defect type or reason; filters by period, order, lot and serial number. Reasons come from the shared reason-code catalog (context ModelDefect). Not yet: archiving old defects to the historical database (ODS), defects raised from the production terminal, CAD conversion."),
        new(
            "MES.Rework",
            "Rework and repair",
            10,
            ModuleStatus.Partial,
            "In development, not production-ready: report a defective unit (serial number) or quantity with production order, material, lot and reason from the shared reason-code catalog; decision rework, repair, use as it is (needs a justification), scrap (needs a note) or return to supplier; numbered rework steps done in order; re-inspection; a failed re-inspection starts the next attempt and after the allowed attempts the product can only be scrapped; summary with counts, scrapped quantity and top reasons. A scrapped serial number that is in stock leaves the stock ledger (a unit still in production or a plain quantity is not stock, so nothing is posted). Not yet: new routing operations created from rework steps, rework cost, archiving finished orders to the historical database (ODS), screens on the production terminal."),
        new(
            "MES.DocumentControl",
            "Document control",
            10,
            ModuleStatus.Partial,
            "In development, not production-ready: controlled documents (procedures, work instructions, specifications, drawings, policies, forms) with numbered revisions through draft, review and effective; the author cannot approve their own revision; one effective revision at a time (the older one becomes superseded); rejection back to draft with a reason; obsolete with a reason; optional periodic review date with an overdue list; optional read-and-understood acknowledgement per user and revision with a list of what is pending for the signed-in user. Operations and routings link to the effective revision by document code; screens exist. Approval can be signed with the approver's password (electronic signature in the tamper-evident chain; the setting ESignatures:RequireForDocumentApproval makes it mandatory). Not yet: file storage and viewer (revisions point to a file path or link), training matrix."),
        new(
            "MES.SupplierQuality",
            "Supplier quality",
            10,
            ModuleStatus.Partial,
            "In development, not production-ready: supplier corrective action requests (SCAR) with due date, supplier response (root cause and action), review and close with effectiveness, link to a nonconformance; supplier scorecard from decided incoming inspection lots (accepted, accepted with deviation, rejected), nonconformances and overdue corrective actions, with score and rating A to D. Not yet: supplier audits and certificates, delivery punctuality, price and cost of poor quality, supplier portal for the response."),
        new(
            "MES.Operations",
            "Operations cockpit, containment, compliance reports",
            6,
            ModuleStatus.Partial,
            "In development, not production-ready: cockpit tiles across production, Andon, machines, quality, maintenance, batches, issues, warehouse, people, scales and containment (only for areas the user may read); containment cases with actions that block a lot or hold an order and close only when all actions are done; Part 11 summary (audit trail volume, signatures by meaning, signature chain check, sign-in results, findings) and GDPR data subject report with audit trail export. The cockpit refreshes itself every 30 seconds; SOPs link to controlled documents; scheduled report delivery exists. Not yet: thresholds per plant, anonymization workflow."),
        new(
            "MES.Dispensing",
            "Weighing and dispensing",
            6,
            ModuleStatus.Partial,
            "In development, not production-ready: scales with capacity, resolution and calibration interval (expired or never calibrated scales are refused), ingredient weighing per container against the recipe tolerance with net = gross - tare, lot check (right material, released, not expired, one lot per ingredient), refusal above the upper limit, completion into the batch record with a deviation note below the lower limit, confirmation by a second person. Scale drivers (TCP and serial, SICS and continuous) and stock reduction of the lot are in place. Not yet: label print per container, scale verification checks, tests against real scale hardware."),
        new(
            "MES.ShopSupport",
            "Time and labor, label printing, issue management",
            6,
            ModuleStatus.Partial,
            "In development, not production-ready: clock in and out on production orders or indirect activity codes (switching closes the open record), supervisor correction with reason, approval by someone else, timesheet with direct and indirect minutes; label printers (raw TCP, ZPL or text), templates with placeholders filled from lots, serial numbers, locations and handling units, preview and print log; shop floor issues with category, severity, due date by severity, owner, comments, resolution, close by a different person, reopen and escalation of overdue issues on request. Not yet: shift calendars and overtime rules, label designer, scheduled escalation and notifications, attendance from badge readers."),
        new(
            "MES.Wms",
            "Warehouse management (receiving, putaway, picking, counting)",
            6,
            ModuleStatus.Partial,
            "In development, not production-ready: announced deliveries received line by line (lot, expiry, serials, over-delivery tolerance setting wms.receiving.overdelivery.percent) with a putaway task for every receipt and a suggested place (putaway rules, place already holding the material, first free bin); pick lists for production orders with stock allocated earliest expiry first to line-side and stock promised to other tasks not offered twice; replenishment rules (minimum, maximum) with a run that creates tasks; cycle counts with snapshot, blind counting, tolerance, review, recount and posting by a second person as adjustments. Completing a task posts the transfer in the inventory ledger. Not yet: wave and route-optimised picking, handheld scanning, label printing, cross-dock, put-to-light, serial-controlled materials in counts."),
        new(
            "MES.Energy",
            "Energy and sustainability",
            10,
            ModuleStatus.Partial,
            "In development, not production-ready: energy meters for electricity, gas, water, compressed air and steam (optionally tied to equipment or a production line), cumulative readings with the consumption per interval (meter replacement handled), consumption charged to production orders, emission factors (kg CO2e per unit, valid from a date) and a summary of consumption and CO2e per energy type and per order for a period. Energy and CO2e per good unit of a production order are shown on the screens. Not yet: automatic readings from machine data (OPC UA tags), targets and alerts for peaks, water and waste balances."),
        new(
            "MES.Recipes",
            "Recipes and batch records",
            10,
            ModuleStatus.Partial,
            "In development, not production-ready: master recipes for batch and process manufacturing (product, nominal batch size, ingredients with tolerance, phases in order, process parameters with target, limits and critical flag), draft, released (frozen) and obsolete, new revisions by copy; batch records from a released recipe scaled to the planned quantity with ingredient weighing and lot numbers, phases done in order, recorded process values, deviation notes for values outside limits, critical parameters needed before a phase completes, completion with actual quantity and product lot, abort with reason. Batch completion can be signed with the password (ESignatures:RequireForBatchCompletion makes it mandatory). Not yet: electronic signatures on single phases (see electronic records and pharmaceutical modules), stock posting of ingredients and output, equipment assignment per phase, recipe parameters from machine data."),
        new(
            "MES.Shipping",
            "Packaging and shipping",
            10,
            ModuleStatus.Partial,
            "In development, not production-ready: cartons, pallets and containers (handling units) with serial-numbered units or a plain quantity, nested carton in pallet in container; a serial number must be in stock, is in one active unit only and cannot be packed or shipped with an open defect; close and reopen; shipments to a customer with carrier and reference, added closed units, pack list, ship with tracking number, cancel; trace of a serial number to carton, pallet and shipment. Printable delivery note (HTML) and advance shipping notice (ASN, JSON) per shipment; screens exist. Shipping posts the goods issue to the stock ledger (movement GoodsIssue; serial numbers become Shipped, plain quantities leave the stock and a shortage refuses the shipment). Not yet: labels and SSCC barcodes, sending the ASN to the ERP, weights and dimensions, packaging instructions by product."),
        new(
            "MES.Serialization",
            "Serial numbers and defect level",
            10,
            ModuleStatus.Partial,
            "In development, not production-ready: a product is serialized when its material is serial-controlled; serial number scheme per material (pattern with sequence, year, month, day, order, line, plant and material tokens, sequence length, first number, restart never/yearly/monthly/daily), unique numbers per material with already used numbers skipped, preview and reservation of numbers for labels, used when output is received; rules for the level at which defects are logged (order or unit) per plant, line or product, most specific wins, followed by rework and repair. Not yet: check digits or customer formats, serial ranges imported from ERP, defect level in 3D defects and nonconformances."),
        new(
            "MES.Kitting",
            "Kitting and staging",
            10,
            ModuleStatus.Partial,
            "In development, not production-ready: a kit per production order with a pick line for every open component (serial-controlled components are left out; backflushed ones are staged but consumed by production, not by the kit issue), shortage warning when the kit is made, picks with quantity, lot and source location (a line is picked from one place), staging area, progress in percent, issue of the whole kit to the order through the warehouse module (stock, genealogy, consumption), cancel. Not yet: pick waves for several orders, pick by serial number, return of unused kit material, labels and mobile picking screen, automatic kit creation on release."),
        new(
            "MES.Electronics",
            "Electronics industry package",
            8,
            ModuleStatus.Partial,
            "In development, not production-ready: moisture sensitive components (MSL 1 to 6) with floor life clock, dry storage, bake reset and usability check; solder paste jars with refrigeration, warm-up before opening, time out of the refrigerator, time in use and expiry. Not yet: board and panel serial traceability, feeder and stencil management, reflow profiles, line-side checks that call the usability rules automatically, IPC-CFX."),
        new(
            "MES.Integration",
            "ERP, PLM and external integration",
            9,
            ModuleStatus.Partial,
            "In development, not production-ready: connections with named secrets, flows with field mapping and preview, inbound materials and production orders with idempotency, outbound order status and confirmations through an outbox with retries, HMAC signature and dead letters; finished messages older than 30 days move to the historical database (ODS). Not yet: BOM / routing import from PLM, stock exchange, file drop, SFTP, SOAP, queues, SAP / Oracle / Dynamics adapters."),
        new(
            "MES.Reporting",
            "Reporting engine",
            10,
            ModuleStatus.Partial,
            "In development, not production-ready: seven built-in datasets (production orders, material lots, nonconformances, maintenance work orders, Andon calls, machine states, reasons of all modules); reports choose columns, filters, grouping, aggregates, sorting and a period and never contain SQL; each dataset needs the read permission of its subject; CSV export; saved, shared or private report definitions. Excel (.xlsx) and PDF export next to CSV; scheduled e-mail delivery of saved reports; history datasets read the ODS. Not yet: charts in reports, joins across datasets, user-defined datasets."),
        new(
            "MES.Analytics",
            "Analytics, AI and digital twin",
            10,
            ModuleStatus.Partial,
            "In development, not production-ready: KPIs (orders, on-time delivery, first pass yield, nonconformances, breakdowns, Andon, machine availability), daily trends, forecast with a 95 % range (Holt) and anomaly detection (modified z-score) built in, the optional Python analytics service (seasonal forecast) with automatic fallback, the Python service process activity, and a live digital twin of plants, lines and machines. OEE with availability, performance and quality per machine. Not yet: machine-learning models, predictive maintenance, 3D twin, simulation."),
        new(
            "MES.PerformanceTests",
            "Performance tests, validation, deployment",
            11,
            ModuleStatus.Partial,
            "In development, not production-ready: load test runner for any running API (health, login, portal-style reads, reports, edge gateway uploads) with percentiles and pass or fail limits; validation plan (IQ / OQ / PQ) and system validation tests; Kubernetes manifests (API and portal scale-out, one worker for housekeeping, initialize job, ingress, network policies); installer scripts for Windows services and Linux systemd; installation check. Not yet: MSI installer, the Windows scripts run on Windows, manifests applied to a live cluster, portal circuit load tests, soak runs, failover tests, backup automation."),
    ];
}
