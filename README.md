# SUDARASHAN-MES

An enterprise Manufacturing Execution System (MES / MOM) platform built on C# and .NET 10:
ASP.NET Core, Blazor (Interactive Server) with MudBlazor, Entity Framework Core, and PostgreSQL or SQL Server.

> **Status: Phase 1 (Foundation) complete; Phase 2 (Product engineering), Phase 4 (Production execution), Phase 5 (Machine integration, Andon, notifications) Phase 6 (Material and traceability), Phase 7 (Quality management), Phase 7b (Maintenance, calibration, tools, workforce) and Phase 3 (Process engineering), Phase 8 (Industry packages), Phase 9 (Integration) Phase 10 (Reporting, analytics, AI and digital twin) and Phase 11 (Validation, performance tests, Kubernetes, installer) in development, not production-ready.**
> The platform core, administration portal and REST API are working. Quality, traceability and the other shop-floor modules are
> **planned and not implemented**. Their projects exist only as labelled placeholders. Do not use this
> release to run a production line. The in-app page *Modules and roadmap* shows the live status of every module.

## What Phase 1 delivers

| Area | Delivered |
|---|---|
| Solution | All projects from spec section 31, clean-architecture layering (Shared → Domain → Application → Infrastructure → API / Web). |
| Database | 24 schemas (spec section 30). EF Core migrations for **PostgreSQL** and **SQL Server**, plus idempotent SQL scripts. Multi-tenant query filters, soft delete, optimistic concurrency. |
| Security | ASP.NET Core Identity, role-based permissions (15 permissions, 6 seeded roles), account lockout, TOTP MFA, password policy, login history, server-side sessions with immediate revocation, rate-limited sign-in, JWT for the API and cookies for the portal. |
| Administration | Users, roles and permission editing, session management, login history, last-administrator protection. |
| Organization | Company → business unit → plant → factory → production area → line → work center → workstation / machine, plus departments, warehouses and storage locations, with hierarchy rules. |
| Master data | Units of measure with chained conversions, product families, products with controlled revisions (draft → review → released, segregation of duties) and variants, materials (lifecycle, CSV import / export), suppliers, customers, operators, tools, standard operations. |
| Configuration | Typed configuration parameters resolved from machine up to global scope, shift patterns (time-zone aware, crossing midnight, overlap checks), production calendars with holidays and extra days. |
| Audit | Immutable audit trail of every data change (old and new values; password hashes and tokens are never recorded) and of security events; searchable in the portal and API. |
| API | Versioned REST API at `/api/v1`, OpenAPI document at `/openapi/v1.json`, Swagger UI, RFC 7807 problem responses, correlation ids, health check, optional OpenTelemetry export. |
| Tests | 55 unit tests and 13 API integration tests against a real PostgreSQL database. |

## What Phase 2 adds (in development)

| Area | Delivered |
|---|---|
| Bills of materials | BOM headers per product, usage (engineering, manufacturing, production, assembly, batch, packaging, service, configurable), plant, variant and alternative. Controlled revisions with date effectivity, submission, approval by a second person and automatic supersession. Items with quantity, unit, stock / phantom / non-stock / supplied category, scrap %, fixed quantity, operation mapping, alternate groups with priority and usage probability, substitutes, reference designators, variant conditions, validity dates, critical and backflush flags. |
| BOM analysis | Multi-level explosion (quantity × scrap ÷ yield, unit conversion into the child BOM, phantoms exploded through, recursion detection), material requirements, validation and feasibility check, revision comparison (also EBOM vs MBOM), multi-level where-used, derive an MBOM from a released EBOM. |
| Routings | Standard, alternate and rework routings scoped to plant, line, work center, variant and lot size; controlled revisions; operations with work center, machine, resource, setup / cycle / teardown times, takt, labour, skill, tools, quality checkpoints (limits, sampling, blocking) and work instructions; parallel operations through precedence links; lead time with critical path and bottleneck; conditional routing selection; BOM component-to-operation mapping. |
| Change management | Engineering change orders (ECO) that group BOM and routing revisions, configurable sequential approval steps with segregation of duties (requester / submitter cannot approve, one person per step), return for rework, rejection, cancellation, and implementation that releases every revision together on the effective date and issues a numbered change notice (ECN). |
| Equipment and resources | Equipment register (class, hierarchy, plant / work center / machine, make, model, serial, asset number, status, technical properties) and manufacturing resources (units, hours per day, efficiency, capacity, cost rate). |
| Portal | BOM list, BOM designer with drag-and-drop palette and reordering, graphical multi-level structure tree, requirements, validation, comparison, where-used; routing editor with operations, links and lead-time chart; change orders, change notices, equipment and resources. |
| Tests | 76 unit tests and 16 API integration tests (3 new end-to-end engineering scenarios) against PostgreSQL. |

Not in Phase 2 yet: material availability checks (Phase 6 inventory), BOM cost roll-up, PLM / CAD import (Phase 9 covers materials and orders only; BOM and CAD import remain open),
document attachments on BOMs and routings, and capacity planning against resources (Phase 4).

## What Phase 4 adds (in development)

| Area | Delivered |
|---|---|
| Orders | Production (manufacturing) orders, batch orders and rework orders for discrete, repetitive, batch, process and hybrid manufacturing. Created from the released routing and BOM revision that apply (selected automatically by plant, line, variant, quantity and date, or chosen), which are copied into the order so later engineering changes do not alter it. Numbering `PO-`, `BO-`, `RW-`. Priority, planned start, due date, batch number, customer and ERP reference, over-delivery tolerance. |
| Order control | Release, hold and resume (with reason), cancel (only before production), split (moves open quantity to a new order), merge (same product, plant, unit, mode, routing and BOM revision), complete (automatic when the last operation finishes, or short with a reason), close. Every step is in the order history and the audit trail. |
| Work orders and dispatching | Each order operation is a work order on its work center. Dispatch lists per work center (running, paused, then the queue), queue sequencing, machine allocation (machine must belong to the work center) and operator allocation (active, same plant). |
| Execution | Operator terminal: pick a job, start, pause, resume; report good, scrap (reason required) and rework, partial or final; complete the operation. Overlapping production through the operation network: an operation can process only what its predecessors produced as good. Backflushed components are consumed with each report; other components are recorded manually. Reversal of wrong reports by a supervisor (blocked when a later operation already used the units). |
| WIP and history | Work in process per work center, order progress, production history of every report and reversal, overview counters. |
| Scheduling | Forward scheduling of a plant's open orders, infinite or finite capacity (capacity units from resources or machines at the work center), over the plant's shifts and production calendar, with sequencing rules (priority, earliest due date, shortest processing time, FIFO), changeover optimisation (same product saves setup), lateness warnings, work-center load. Preview (simulation) or apply. |
| Security | New permissions `production.read`, `production.plan`, `production.execute`, `production.supervise`; new roles *ProductionPlanner* and *ProductionSupervisor*; *Operator* can execute. |
| Tests | 97 unit tests and 18 API integration tests (2 new end-to-end production scenarios) against PostgreSQL. |

Not in Phase 4 yet: material and tool availability checks and stock posting (Phases 6 and 7; consumption is recorded
on the order only), automatic confirmation of non-reporting operations,
explosion of phantom components into orders, rate-based repetitive schedules, schedule optimisation beyond the forward
heuristic (break times are taken off the end of each shift), ERP order synchronisation (Phase 9), and server push to
terminals (screens refresh every 30 seconds). The SQL Server migration for Phase 4 is generated and compiles but has not
been run against a SQL Server instance. On a database created before Phase 4, the seeded roles receive their default
production permissions once at start-up.

## What Phase 5 adds (in development)

| Area | Delivered |
|---|---|
| Edge gateway | `MES.EdgeGateway`, an independent .NET worker near the machines: remote configuration (cached on disk), one connection runner per machine with automatic reconnect, change detection with deadband and scaling, store-and-forward buffer in SQLite (nothing lost while the MES or network is down; oldest values dropped and counted only when full), idempotent batches, immediate upload of handshake triggers, write commands executed once and never after expiry, health reporting. Authenticated with a gateway key that is shown once and stored only as a hash. |
| Protocols | OPC UA, MQTT, Modbus TCP, Modbus RTU (serial or over TCP), REST polling, and a machine simulator that only development and test environments allow. S7, EtherNet/IP, PROFINET, IPC-CFX, Hermes, SECS/GEM and WebSockets are listed as planned and cannot be configured. |
| Machine configuration | Gateways per plant, machine connections, tags (address validated per protocol, data type, access, scaling, deadband, history, signal role), alarm rules (condition, severity, optional Andon call) and handshakes (validate running operation, confirm good or scrap part, answered with a write). Every change raises the gateway's configuration version. |
| Live data | Live values, machine state derived from signals (offline, down, setup, running, idle), state history, events, cycle time, production counts confirmed on the operation running on the machine, supervised writes with reason and audit, alarms that raise and clear themselves and can be acknowledged. |
| History (PDS / ODS) | Recent machine history stays in the production database (PDS); history older than 7 days moves to the historical database (ODS, connection string `MesArchive`). Tag history queries read both. |
| Andon | Andon calls from operators and machine alarms, numbered `AN-`, acknowledged and resolved with a note, escalation by rules per category and plant (operator → team leader → supervisor → maintenance → quality → production manager) with in-app notifications and e-mail. Andon board per line for the current shift: target and actual, rejects, downtime, machine status, cycle and takt time, OEE (availability × performance × quality), open calls. |
| Notifications | In-app notifications with a bell in the portal, e-mail outbox over SMTP with retries. |
| API and live updates | `/api/v1/machines`, `/api/v1/andon`, `/api/v1/notifications`, the gateway protocol at `/api/v1/edge`, and a SignalR hub at `/hubs/shopfloor` (MachineChanged, AlarmChanged, AndonChanged). Portal screens refresh every 5 to 10 seconds. |
| Security | New permissions `machines.read`, `machines.configure`, `machines.operate`, `andon.read`, `andon.raise`, `andon.respond`, `andon.configure`; new roles *TeamLeader* and *MaintenanceTechnician*. Operators can raise Andon calls but cannot write to machines; supervisors can. |
| Tests | 160 unit tests (including a Modbus TCP driver against an in-process device, the offline buffer and the connection runner) and 20 API integration tests (2 new end-to-end machine and Andon scenarios) against PostgreSQL. |

Not in Phase 5 yet: the planned protocols above, OPC UA subscriptions (values are polled), mobile push notifications
and SMS, and OPC UA certificate management screens. The SQL Server migrations for Phase 5 (production and historical
database) are generated and compile but have not been run against a SQL Server instance. To run machine integration,
start the API (it receives the gateway uploads and runs the background housekeeping) and at least one edge gateway.

## Machine Integrator (in development)

On top of the Phase 5 machine integration, the Machine Integrator turns machine values and time into actions: **action
groups** watch points and run **actions** (log to file, start a process, write points, raise Andon) at start-up,
shut-down, after a refresh, on an interval, or when a point changes, each optionally filtered by a formula. Runs go
through a queue with synchronization queues, retries and persistence; finished runs move to the historical database.
Points can be grouped (`Connection\Group\Point`). See [Machine Integrator](documentation/MachineIntegrator/README.md).

## What Phase 6 adds (in development)

| Area | Delivered |
|---|---|
| Lots and serial numbers | Lots per material with origin (receipt or production), supplier lot, manufacturing and expiry dates, status Quarantine → Released / Blocked / Rejected (reason required) and Expired (set automatically). Serial numbers with status and location. |
| Stock | Stock per material, lot and storage location; goods receipt, transfer (within a plant), stock count with automatic adjustment, scrap. Stock never goes negative; only released, unexpired lots are usable. |
| Movement ledger | Every change is an immutable movement (receipt, transfer, issue, return, backflush, reversal, production receipt, scrap, adjustment). Movements older than 90 days move to the historical database (ODS); history screens read both. |
| Production orders | Order material page: requirement, consumption and usable stock per component with shortages; issue and return by lot or serial number; output receipt into a produced lot and serial numbers. Backflush can post stock from line-side locations, earliest expiry first, and refuses a confirmation when stock is short (plant parameter `inventory.backflush.mode` = `PostStock`; default `RecordOnly`). |
| Traceability | Genealogy links from order consumption to produced lots and serial numbers; backward and forward trace trees; order genealogy; recall analysis with stock on hand; block every affected lot and serial number in one step. |
| API and portal | `/api/v1/inventory`, `/api/v1/production/orders/{id}/material`, `/api/v1/traceability`; portal screens Stock, Lots, Serial numbers, Movements, Order material and Traceability. |
| Security | New permissions `inventory.read`, `inventory.move`, `inventory.adjust`, `inventory.release`, `traceability.read`; new role *StoreKeeper*. Operators can move stock but not release lots. |
| Tests | 175 unit tests (lot rules, stock balances, earliest-expiry picking, genealogy tracer) and 21 API integration tests (1 new end-to-end scenario: receive, release, line-side transfer, strict backflush, output receipt, trace, recall and block) against PostgreSQL. |

Not in Phase 6 yet: reservations and picking lists, cross-plant transfers, shipping and customer deliveries, label printing
and barcode scanning, serial-to-serial assembly genealogy (genealogy is per order), movement reversal (corrections use
returns and counts), quality inspection in the trace (Phase 7) and ERP stock sync (Phase 9). The SQL Server migrations
for Phase 6 are generated and compile but have not been run against a SQL Server instance.

## What Phase 7 adds (quality management, in development)

| Area | Delivered |
|---|---|
| Quality planning | Defect code catalog (category, default severity). Sampling plans: full inspection, fixed sample, percentage, or a lot-size table (for example ISO 2859-1 / ANSI Z1.4 rows) with acceptance numbers. Versioned inspection plans per material (incoming, in-process, final; incoming plans optionally per supplier) with measured, attribute and visual characteristics, limits, severity, mandatory and SPC flags. A plan is released by someone other than its last editor. |
| Inspection lots | Goods received into quarantine (and produced lots in quarantine) automatically get an inspection lot when a released plan exists; manual inspection lots too. Sample size per characteristic from the sampling plan (critical characteristics accept zero defects). Measured values or defective counts, reset with a reason, verdict per characteristic and lot. Usage decision: accept (releases the lot), accept with deviation (releases and records a use-as-is nonconformance) or reject (rejects the lot and opens a nonconformance). A lot under inspection cannot be released from inventory. |
| In-process checks | The routing quality checkpoints (Phase 2) are recorded on the operator terminal. A mandatory, blocking checkpoint that is missing or failed stops the final report and the completion of the operation; a failed mandatory check opens a nonconformance. |
| Nonconformances | Report with source, severity, defect code, lot, order, supplier, quantity and containment; optional lot block. Disposition (use as is, rework, repair, scrap, return to supplier, regrade) drives the lot status. Critical and major reports need a CAPA before they close. |
| CAPA (8D) | Corrective and preventive actions: team, problem, containment, root causes (5 why, Ishikawa 6M), actions with owners and due dates, effectiveness check by someone other than the owner; not effective sends the CAPA back. Overdue flags. |
| SPC | I-MR, X̄-R (n 2–10), X̄-S (n > 10) and p-charts, the eight Western Electric / Nelson run rules, Cp, Cpk, Pp, Ppk. Charts combine all versions of a plan characteristic or routing checkpoint and read archived values from the ODS. |
| Dashboard | Open and waiting inspections, acceptance rate, open and critical nonconformances, open and overdue CAPA, defect Pareto, supplier quality, production good rate. |
| Data split | Inspection lots, results, nonconformances and CAPA stay in the live database (PDS). Individual measurements older than `Quality:LiveMeasurementDays` (180) move to the historical database (ODS) once their inspection lot is decided. |
| API and portal | `/api/v1/quality/...` and `/api/v1/production/operations/{id}/checkpoints`; portal menu **Quality**, a checkpoint panel on the operator terminal and a quality tab on the lot page. |
| Security | New permissions `quality.read`, `quality.plan`, `quality.inspect`, `quality.decide`, `quality.report`, `quality.capa`; new role *QualityInspector*. Operators and team leaders record checks and report nonconformances; only quality managers decide on lots and release plans. |
| Tests | 219 unit tests (44 new: SPC constants, limits, run rules, capability, sampling, plan release, inspection decisions, nonconformance and CAPA rules) and 23 API integration tests (2 new: incoming inspection with reject / accept, nonconformance, CAPA and SPC; checkpoint gate on the shop floor) against PostgreSQL. |

Not in Phase 7 yet: skip-lot and
switching rules (tightened / reduced inspection), dynamic modification of sampling, certificates of analysis, customer
complaints portal, quality cost, inspection results in the trace tree, and printable 8D / inspection reports. The SQL Server
migrations for Phase 7 are generated and compile but have not been run against a SQL Server instance.

## What Phase 7b adds (maintenance, calibration, tools and workforce, in development)

| Area | Delivered |
|---|---|
| Maintenance plans | Preventive, predictive, inspection and calibration plans for an equipment item or a tool: every N days (with lead days), every N units of usage (meter readings; tool plans read the tool counter), or whichever comes first. Checklist with measured limits and spare parts per execution. The housekeeping job creates the work order when a plan is due and none is open. |
| Work orders | Breakdown, corrective, preventive, predictive, inspection and calibration work orders. Open → Assigned → In progress (⇄ On hold) → Completed → Closed. Checklist results, labor, spare parts issued from stock (`IssueToMaintenance` movement), failure code / cause / remedy. Breakdowns record failure and restore times, take the equipment down (tool: in maintenance) and can be opened from an Andon call. The person who completed the work cannot close it. |
| Calibration | Records with as-found / as-left points, result Pass / Pass after adjustment / Fail, certificate and reference standard, next due date. Due lists for equipment and tools. A failed or overdue device blocks production. Out-of-tolerance impact lists production orders made with the device since its last good calibration. |
| Tool management | Life limit and warning, usage counted from production reports of operations that require the tool or of tools mounted on the machine, regrind / reset, torque tools with a range, calibration interval, mounting on machines and work centers, scan validation, usage history. |
| Production checks | Starting an operation is refused when the machine's equipment is down, under maintenance or out of calibration, or a required tool is worn out, in maintenance or out of calibration. Starting and reporting are refused when the operator is not qualified for the operation's skill. |
| Workforce | Skill catalog (certificate, validity), qualifications per operator (trainee / qualified / expert / trainer, validity, certificate, training reference, optional work-center scope), renew and revoke, skill matrix, labor report per operator. |
| Reliability | MTBF, MTTR and availability per asset from breakdowns; asset history; asset retirement deactivates its plans. |
| Data split | Plans, work orders, calibrations and qualifications stay in the live database (PDS). Tool usage records older than `Maintenance:LiveToolUsageDays` (180) move to the historical database (ODS). |
| API and portal | `/api/v1/maintenance/...` and `/api/v1/workforce/...`; portal menus **Maintenance** and **Workforce**. |
| Security | New permissions `maintenance.read`, `.plan`, `.request`, `.execute`, `.supervise`, `.calibrate`, `.tools`, `workforce.read`, `workforce.manage`; new roles *MaintenanceManager* and *TrainingCoordinator*. |
| Tests | 249 unit tests (30 new: plan due logic, work order life cycle and segregation, calibration evaluation, tool life and calibration blocking, MTBF / MTTR, qualifications) and 26 API integration tests (3 new: plan and breakdown work orders with reliability; calibration blocking a torque tool; qualification check on operation start) against PostgreSQL. |

Not in Phase 7b yet: condition-based maintenance from live machine signals, spare-part reservations and purchasing,
maintenance costs, a mobile technician app, calibration certificate attachments, training courses, attendance and time
clock, skill-based shift allocation and labor cost. The SQL Server migrations for Phase 7b are generated and compile but
have not been run against a SQL Server instance.

## What Phase 3 adds (process engineering, in development)

| Area | Delivered |
|---|---|
| Process Builder | A **separate application** (`src/MES.ProcessBuilder`, http://localhost:5102) that signs in to the MES API: drag-and-drop canvas, activity palette, property and variable editors, expression checking, validation, simulation and debugging (breakpoints, step by step, variable inspector), versions, triggers, instance and task monitor, rule editor. |
| Global Process Manager | A **separate application** (`src/MES.GlobalProcessManager`, http://localhost:5103) that keeps processes and business rules in step across all related sites: node registry, projects, packages, approval, deploy, rollback and the global view. Signs in to the MES API like the Process Builder. |
| Reporting Client | A **separate, read-only application** (`src/MES.ReportingClient`, http://localhost:5106) for report users. It connects **only to the historical database (ODS, connection string `MesArchive`)** and has no connection to the live database (PDS). Built for speed: keyset paging, counts inside the database, short-lived cache, bounded date ranges, streamed CSV. See `documentation/ReportingClient/README.md`. |
| Configuration Manager | A **separate application** (`src/MES.ConfigurationManager`, http://localhost:5104, this computer only) where everything the MES needs configured is viewed, tested and saved on one page: system addresses with `${Variable}` reuse, PDS and ODS databases, security, e-mail, machines, analytics, integration, archive, monitoring. Passwords are stored encrypted; the services read the shared settings file at start. See `documentation/ConfigurationManager/README.md`. |
| Licensing | Signed licences with modules, limits (users, plants, machines) and validity. The supplier's **Licence Creator** (`src/MES.LicenceCreator`, http://localhost:5105, this computer only) signs them with a private key that never leaves it; the customer loads them on the **Licence** page of the Configuration Manager; the API, portal and database writes enforce them. An ended licence makes the system read only; nothing is deleted or hidden. See `documentation/Licensing/README.md`. |
| Workflow engine | Process designs as versioned JSON (draft, released, retired; the last editor cannot release). Token-based runner with decisions, parallel split and join, loops, retries, error paths, exception handler and subprocesses. Approval, input, timer and event tasks with due dates and escalation. Schedule and event triggers. |
| Activities | 24 built-in activities (operation, machine operation, material consumption and verification, barcode / QR / RFID scan, operator authentication, product and work order validation, quality inspection, PLC communication, machine handshake, API request, condition, decision, delay, timer, notification, approval, subprocess, parallel gateway, exception handler, set variables, rule evaluation, wait for event, loop, user input) and a custom activity SDK (`AddProcessActivity<T>()`). |
| Expression language | A small safe language (comparisons, and / or / not, arithmetic, text, 29 functions, dotted names) shared by processes and rules. No code is compiled. |
| Business rules | Rules at operation start, production report, operation completion and material consumption with the actions block, warn, open a nonconformance, start a process and notify. Draft until a second person activates; test tool; evaluation history. |
| Data split | Instances, tasks and variables stay in the live database (PDS). Step history and rule evaluations older than 30 days move to the historical database (ODS). |
| API and security | `/api/v1/processes/...` and `/api/v1/rules/...`; permissions `process.read`, `.design`, `.release`, `.execute`, `.supervise`, `rules.read`, `.manage`, `.activate`; new role *ProcessEngineer*. |
| Tests | 287 unit tests (38 new: expression language, definition versions and four-eyes, rules, simulation and debugging, graph validation) and 29 API integration tests (3 new: design, release by a second person and run; approval task with starter barred; blocking rule on operation start) against PostgreSQL. |

Not in Phase 3 yet: scripting activities (C#, JavaScript) and SQL activities (a sandbox is planned), Python services
(Phase 10), a mobile task app, copy and paste and a mini-map in the builder, live editing by several people, rule sets
with effectivity. Steps that need a signed-in user (material, machine, notification activities) fail clearly when a
process is started by a trigger without a user. The SQL Server migrations for Phase 3 are generated and compile but have
not been run against a SQL Server instance in the cloud build. The Process Builder pages were checked in a browser
(sign-in, designer, drag, connect, save, run) but not on every screen.

Known gaps in Phase 1 (tracked for later phases): SSO / OpenID Connect / Active Directory, attribute-based access control,
Redis caching, Dapper read models, reporting views and table partitioning, notification and integration settings.
The SQL Server migrations (Phase 1 and Phase 2) are generated and compile, but they have not yet been run against a SQL Server instance.
The engineering permissions (`engineering.read`, `engineering.manage`, `engineering.approve`) are granted to the seeded roles on a new
database; on a database created before Phase 2 only the administrator role receives them automatically, so grant them to the other
roles under **Security → Roles**.

## What Phase 8 adds (industry packages, in development)

| Area | Delivered |
|---|---|
| Automotive: FMEA | Design and process FMEA studies. Each line has failure mode, effect, cause, severity / occurrence / detection (1 to 10), controls and special characteristic; RPN and an action priority (plant rule: severity 9 or 10 is looked at first; it is **not** the official AIAG-VDA table). Actions are planned and completed with new ratings (never worse than before). A study with an unaddressed high-priority line cannot be released; after release lines are frozen but actions can still be completed. |
| Automotive: PPAP | Submissions per product and customer with the 18 PPAP elements; the submission level decides which are required. Elements record where the evidence is kept; the FMEA elements link a released FMEA of the right type and product. Submission needs every required element; the customer decision (approved, interim approved with expiry, rejected with reason) is recorded by a person other than the submitter. `GET /automotive/ppap/may-ship/{productId}` says whether an approved or unexpired interim PPAP exists. |
| Pharmaceutical: batch review | Review of a completed production order: fixed checklist plus every open nonconformance and inspection lot without usage decision as an exception. Problems are resolved with an explanation; a problem reported later reopens the review and blocks release. |
| Pharmaceutical: electronic signatures | Release or rejection of a batch is signed: the user types the password again (a wrong password counts toward lockout and signs nothing), the signature records the meaning, signer, time, a SHA-256 digest of the reviewed content and the hash of the previous signature. Signatures cannot be changed; `GET /pharmaceutical/batch-reviews/{id}/signatures` shows whether the chain is intact and the record is unchanged since signing. A person who took part in the review cannot release or reject. |
| Electronic manufacturing records | Definitions (key, records in a breakdown structure, typed fields), signature definitions (role, kind, sequence, inline or delayed, blocking), reports per key with records saved from the shop floor or by API, signing with password and role check, correction with reason that asks for signatures again, annotations, status with automatic blocking, sign-off and exception lists, HTML preview, integrity check. See `src/MES.ElectronicRecords/README.md`. |
| 3D models and work instructions | Upload GLB models (checked, stored in the production database, size limit), link them to products, routings, operations, machines and tools, browser viewer (rotate, zoom, standard views, exploded view, part list with show/hide/highlight), markers and numbered steps that play as a 3D work instruction. 3D buttons on routings, the production terminal and the digital twin. Viewer uses three.js (MIT, vendored). See `src/MES.Models3D/README.md`. |
| Electronics: moisture sensitive parts | Reels and trays with MSL 1 to 6 and the floor life of each level (the label time can shorten it, and is required for level 6). The clock runs while the package is out of its bag; dry storage pauses it; a bake of at least 8 hours resets it. Opened packages whose time is used up cannot be used; `GET /electronics/moisture-items/check/{code}` is the check a line station calls. List of packages running out within N hours. |
| Electronics: solder paste | Jars from refrigerator to printer: minimum warm-up before opening, maximum time out of the refrigerator, maximum time in use (limits are per jar, with defaults of 4, 72 and 24 hours) and expiry date. Paste taken out is never put back; `GET /electronics/solder-paste/check/{code}` is the check for the printer. |
| Live and historical database | These records are low volume and stay in sudarashanPDS. Nothing is moved to SudarshanODS in this phase. Changes are audited. |
| Portal | Automotive > FMEA, PPAP; Pharmaceutical > Batch review; Electronic records > Reports and sign-off, Definitions; Electronics > Moisture sensitive parts, Solder paste. |
| Security | New permissions `automotive.read / manage / approve`, `pharma.read / review / release`, `electronics.read / operate / manage`; new role *QualifiedPerson* (releases batches). *QualityManager*, *ManufacturingEngineer* and *Operator* receive the matching permissions on a new database; roles created earlier get each new group once at start-up. |
| Tests | 43 new unit tests and 3 end-to-end API tests against PostgreSQL (FMEA release and PPAP approval, batch review with signature and tamper check, floor life and paste rules). |

Not in Phase 8 yet: APQP, control plans, MSA, customer-specific requirements and IMDS (automotive); electronic batch record execution, master batch records, deviation management, serialization and a full 21 CFR Part 11 / Annex 11 validation package (pharmaceutical); board and panel serial traceability, feeder and stencil management, reflow profiles, automatic calls of the usability checks from production, IPC-CFX (electronics). The SQL Server migration is generated and compiles but has not been run against a SQL Server instance.

## What Phase 9 adds (ERP / PLM / external integration, in development)

| Area | Delivered |
|---|---|
| Connections | Connections to ERP, PLM and other systems (address, authentication mode, timeout). Secrets are never stored in the database: a connection names its secret and the host configuration supplies the value (`Integration:Secrets:{name}`). Connection test, activate / deactivate. Only https unless `Integration:AllowInsecureHttp`; optional host allow-list `Integration:AllowedHosts`; redirects are not followed. |
| Flows and field mapping | One flow per connection, direction and kind of data. Field mapping translates names (dotted paths), units and formats: trim, upper / lower case, number (decimal comma accepted), yes/no, date (also `20260131`), lookup table, default value, required. Mapping can be tried on a sample document before it is used. An active outbound flow is the subscription that makes the MES send that event. |
| Inbound (ERP / PLM to MES) | `POST /api/v1/integration/inbound/{connection}/{Material\|ProductionOrder}` with a service account (role *IntegrationService*). Material master is created or updated; production orders are created from the ERP order (the ERP number is the identity: a repeated or changed order updates the planning of an order that is still *Created* and never creates a second order). Everything goes through the normal services, so every rule and permission applies. `Idempotency-Key` makes repeated deliveries harmless. A document that cannot be applied is kept as a failed message with the reason; a person fixes the cause and retries. |
| Outbound (MES to ERP) | Production order status changes and production confirmations (also reversals) are written to an outbox in the same transaction as the production change. A sender in the API host delivers them with retries (1, 5, 15 minutes, 1 and 6 hours), `Idempotency-Key`, HMAC-SHA256 signature `X-Mes-Signature`, and in order per production order. Permanent errors (HTTP 4xx except 408 / 423 / 429) and exhausted retries become dead letters that a person retries or discards. Unchanged status is not sent twice. |
| Live and historical database | Open and recent messages stay in sudarashanPDS. Finished messages older than 30 days move to SudarshanODS (`IntegrationMessages`); `GET /integration/messages/archived?businessKey=` reads them back. |
| Portal | Integration > Connections (health, secret state, open and dead counts), Flows and mapping (with sample preview), Messages (filter, inspect, retry, discard, send due messages now). |
| Security | New permissions `integration.read`, `integration.manage`, `integration.inbound`, `integration.operate`; new roles *IntegrationEngineer* and *IntegrationService*. |
| Tests | 29 new unit tests and 2 end-to-end API tests (inbound materials and orders, outbound delivery against a fake external system with signature, retry, dead letter and manual retry) against PostgreSQL. |

Not in Phase 9 yet: BOM / routing / CAD import from PLM, customers and suppliers, goods receipt and stock level exchange,
file drop (CSV / XML / IDoc) and SFTP, SOAP and message queues, per-system adapters (SAP, Oracle, Dynamics), API-key
authentication and signature check for senders (they sign in with a service account), a notification when a message becomes
a dead letter. The SQL Server migrations are generated and compile but have not been run against a SQL Server instance.

## What Phase 10 adds (reporting, analytics, AI and digital twin, in development)

| Area | Delivered |
|---|---|
| Reporting engine | Six built-in datasets (production orders, material lots, nonconformances, maintenance work orders, Andon calls, machine states). A report chooses columns, filters (equals, contains, starts with, greater / less, empty), grouping with count, sum, average, minimum and maximum, sorting and a period. A report never contains SQL: it can only use the fields a dataset offers, and a dataset needs the read permission of its subject (for example `production.read`) on top of `reporting.read`. Results are cut at 20,000 rows and say so. CSV export neutralizes spreadsheet formulas. |
| Saved reports | Save, change and delete report definitions (`reporting.design`); shared with everybody who may run reports, or private to the owner; only the owner changes a report; saves are audited. |
| KPIs | Orders completed and in progress, on-time delivery, first pass yield, nonconformances (open, critical), breakdowns and mean time to restore, Andon calls and time to acknowledge, machine availability and downtime. A section is left out when the user may not read its subject. |
| Trends, forecast, anomalies | Daily series for six measures. Forecast with Holt's linear trend method and a 95 % range; anomaly detection with the modified z-score (median and median absolute deviation). Both run inside the MES. |
| Python AI service | `services/python-analytics`: a small standard-library Python service (Docker image and `docker compose --profile analytics`) with the same two methods plus seasonal forecasts (additive Holt-Winters, for example weekly patterns). Its address and key are set only in the host (`Analytics:PythonService`), the call carries only numbers, and in "automatic" mode the MES falls back to the built-in method when the service is down. The process activity **Python service** (forecast or anomalies) is now executable. |
| Digital twin | A live picture of plants, factories, areas, lines, work centers and machines: machine state, open Andon calls and orders in progress, with the worst health shown on every level. The portal page refreshes every 10 seconds. |
| Portal | Menu *Reports and analytics*: Reports (builder, run, export, save), KPIs, trends and forecast, Digital twin. |
| Database | One new table `reporting.ReportDefinitions` (PostgreSQL and SQL Server migration `ReportingAndAnalytics`). Nothing goes to SudarshanODS: reports and analytics read the live database (sudarashanPDS) only. |
| Security | New permissions `reporting.read`, `reporting.design`, `analytics.read`; granted to plant manager, engineer, quality manager, supervisor, maintenance manager and auditor as fits (design only plant manager and engineer). |
| Tests | 45 new unit tests (report engine, forecast and anomaly math, Python client, twin health), 11 Python tests, 2 end-to-end API tests against PostgreSQL. |

Not in Phase 10 yet: reading archived history from the historical database (SudarshanODS) in reports and series, report
scheduling and e-mail delivery, PDF / Excel output and pixel-exact layouts, charts inside reports, cross-dataset joins,
user-defined datasets and SQL against read-only reporting connections, OEE with performance and quality (the dashboard
shows availability only), machine-learning models (predictive maintenance, quality prediction, optimization), a 3D or
layout-based twin, and simulation ("what if") on the twin. The portal pages were compiled and checked to start, but not
walked through in a browser; the SQL Server migration has not been run against a SQL Server instance.

## What Phase 11 adds (validation, performance, deployment, in development)

| Area | Delivered |
|---|---|
| Performance tests | `tests/MES.PerformanceTests`: a load test runner for any running API (laptop, server, cluster). Scenarios: health, login, read-mix (portal-style reads), report (run and CSV export), edge-upload (machine values as a gateway sends them). Virtual users, warm-up, p50 / p95 / p99, error rate, JSON output, and limits (`--max-p95-ms`, `--max-error-percent`) that give a non-zero exit code when broken. |
| Validation | `documentation/Validation`: validation plan with installation, operational and performance qualification (IQ / OQ / PQ), traceability matrix, deviation and approval templates. `ValidationTests` (integration): every API route needs a token except sign-in, refresh and the gateway protocol; contract published; parallel sign-ins; health. |
| Bugs found by these tests, fixed | Several simultaneous sign-ins of one account failed with 409 (each rewrote the whole user row); a report request without `columns` or `filters` returned 500. |
| Kubernetes | `deployment/Kubernetes`: Kustomize base and development / production overlays. Scaled API and portal with autoscaling, disruption budgets, cookie affinity for Blazor Server, a shared volume for cookie keys, one worker instance for background housekeeping, an initialize job for migrations, network policies, ingress with TLS, optional Python analytics, `deploy.sh`. New API settings: `Database:InitializeAndExit`, `DataProtection:KeysDirectory`. |
| Installer | `deployment/Installation`: `build-release.sh` (self-contained package), `install.ps1` / `uninstall.ps1` (Windows services, settings kept in the service environment, firewall, health waits), `install.sh` / `uninstall.sh` (Linux systemd), `validate-installation.ps1` / `.sh`. The API, portal and Process Builder now run as Windows services or systemd units. |

Not in Phase 11 yet: a graphical installer (MSI), the Windows scripts have not been run on Windows, the Kubernetes manifests
have not been applied to a live cluster, no automated load test of the portal (Blazor Server circuits), no soak run of
8 hours, no failover or chaos testing, no database backup and restore automation, SQL Server not load tested, a penetration
test, and 21 CFR Part 11 assessment. Performance numbers in the validation guide come from a development container and say
nothing about production hardware.

## Quick start (local development)

Requirements: .NET SDK 10.0, PostgreSQL 14 or later.

```bash
# 1. Database: create an empty database (the app applies migrations on start-up)
createdb sudarashan_mes

# 2. Check the connection string in src/MES.API/appsettings.Development.json and src/MES.Web/appsettings.Development.json

# 3. Run the API (http://localhost:5101/swagger) and the portal (http://localhost:5100)
dotnet run --project src/MES.API
dotnet run --project src/MES.Web
```

Sign in as `admin` with the development password from `Seed:AdminPassword` that you set in the Configuration Manager (Start and demo data, Generate).
You are asked to change it on first sign-in. Development mode also seeds clearly labelled **demo data**
(company `DEMO`, plant `PUN1`, a simulated torque controller `TRQ-0001`). Demo data is never seeded unless
`Seed:DemoData` is `true`.

### Try machine integration with the simulator (development only)

1. In the portal open **Machines → Edge gateways**, create a gateway for plant `PUN1` and choose **Issue key**.
2. Open **Machines → Connections**, create a connection for machine `TRQ-0001` with protocol *Simulator (development
   and test only)* and endpoint `simulator`, then add tags with the addresses `running`, `good-count`, `scrap-count`,
   `temperature` and `memory` (see the address help on the screen).
3. Start the gateway: `EdgeGateway__GatewayKey=<key> dotnet run --project src/MES.EdgeGateway`
   (its development settings point at the local API and allow the simulator).
4. Watch **Machines → Live monitor**, **Machines → Alarms** and **Andon → Andon board**.

### Historical database (ODS)

Set `ConnectionStrings:MesArchive` (user secrets or environment variable `ConnectionStrings__MesArchive`) to the
historical database, for example `SudarshanODS` on SQL Server. The API creates the `archive` schema there on start-up
and moves machine history older than `MachineIntegration:LiveHistoryDays`, stock movements older than
`Inventory:LiveMovementDays` and quality measurements older than `Quality:LiveMeasurementDays` into it.

### With Docker

```bash
cp .env.example .env   # set the passwords and signing key
docker compose up --build
```

Portal: http://localhost:8080 · API and Swagger: http://localhost:8081/swagger

## Tests

```bash
dotnet test --project tests/MES.UnitTests
# Integration tests need PostgreSQL: either Docker (Testcontainers) or an existing server
MES_TEST_CONNECTIONSTRING="Host=localhost;Username=postgres;Password=postgres" dotnet test --project tests/MES.IntegrationTests
# Load test a running API (see tests/MES.PerformanceTests/README.md)
MES_PERF_PASSWORD='...' dotnet run --project tests/MES.PerformanceTests -c Release -- --base-url http://localhost:8081
```

## Repository layout

```
src/            application projects (see documentation/Architecture)
database/       EF Core migration projects per provider, seed data, idempotent SQL scripts
tests/          unit, integration, validation and performance (load) tests
deployment/     Dockerfiles, Kubernetes manifests, installer scripts
documentation/  architecture, database, API, user, developer and installation guides
```

## Documentation

- [Architecture and roadmap](documentation/Architecture/README.md)
- [Database](documentation/Database/README.md)
- [REST API](documentation/APIs/README.md)
- [User manual](documentation/UserManual/README.md)
- [Developer guide](documentation/DeveloperGuide/README.md)
- [Installation guide](documentation/InstallationGuide/README.md) and [installer](deployment/Installation/README.md)
- [Kubernetes](deployment/Kubernetes/README.md)
- [System validation](documentation/Validation/README.md)
