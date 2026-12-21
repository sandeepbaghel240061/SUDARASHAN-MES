# User manual (Phase 1 administration portal and Phase 2 engineering)

## Signing in
Open the portal and sign in with your user name and password. If MFA is enabled, enter the 6-digit code from your
authenticator app. After several wrong passwords the account is locked for a while; an administrator can unlock it.
New users and reset passwords must be changed at first sign-in. Set up MFA under **Profile**.

## Navigation
- **Dashboard**: counts of organization units, master data and recent audit activity.
- **Organization**: the plant hierarchy as a tree. Select a unit to edit it, add a child, deactivate or delete it.
  A unit with active children cannot be deactivated; a unit with children cannot be deleted.
- **Configuration → Parameters**: values such as targets and limits, set globally or for a plant, factory, line,
  work center or machine. The most specific value wins.
- **Configuration → Shifts and calendars**: shift patterns per plant (they may cross midnight; overlapping shifts are refused),
  and calendars with holidays, shutdowns and extra working days.
- **Master data**: products (with revisions), materials, product families, units of measure, operations, operators, tools,
  suppliers and customers. Materials can be exported and imported as CSV; an import is all-or-nothing.
- **Security**: users, roles and permissions, login history and active sessions (which can be revoked).
- **Audit trail**: every change with who, when, old and new values.
- **Modules and roadmap**: which modules are implemented, partial or planned.

## Product revisions
A revision starts as **Draft**. Describe the change and **Submit** it. A different person with the *approve* permission
(e.g. the Quality manager role) then **Approves** (it becomes **Released** and the previous release is **Superseded**)
or **Rejects** it with a reason. The submitter can never approve their own revision.

## Engineering (Phase 2, in development)
- **Bills of materials**: create a BOM for a product (usage, plant, variant, alternative, base quantity and yield). Revision A
  starts as Draft. In the **Designer** tab drag materials from the palette into the BOM and drag lines to reorder them; edit a line
  for scrap, operation, alternates, variant condition (`color=red; size=L`), validity dates and substitutes. **Structure tree**
  explodes the BOM over all levels for a quantity, date and variant; **Requirements** totals the materials; **Validation** lists
  errors (which block submission) and warnings; **Compare** shows the differences to another revision; **Where used** shows
  where this product is used. Submit the revision; a person with the *approve* permission releases it.
- **Routings**: create a routing for a product and scope (plant, line, work center, variant, lot size). Add operations with
  times, resources, tools and quality checkpoints. Add links to run operations in parallel. **Sequence and lead time** shows
  the critical path and bottleneck for a quantity. The routing list has a **Routing selection** panel that shows which routing
  production would use.
- **Change orders**: create an ECO, attach Draft BOM or routing revisions, adjust the approval steps and submit. Each step
  must be approved by a different person who is not the requester or submitter. On approval, someone with the *approve*
  permission implements it: all revisions are released together on the planned date and a change notice (ECN) is issued.
- **Equipment** and **Resources**: register physical assets and the capacities that operations use.

## Production (Phase 4, in development)
- **Production orders**: *New order* picks the product, plant (and optionally line and variant), quantity and mode. The dialog
  shows which released routing and BOM will be used; you can choose others. Batch and process orders get a batch number (the
  order number when left blank); discrete and repetitive orders use whole units. Tick *Release* to send the order to the shop
  floor at once, or release it later from the order page.
- **Order page**: progress, quantities and dates; operations with input, good, scrap, rework and WIP; components with required
  and consumed quantities; confirmations; history. Planners change planning data, split an order (the open quantity moves to a
  new order) or merge compatible orders that have not started, and cancel orders without production. Supervisors put orders on
  hold (operators cannot start or report until resumed), reverse a wrong report, complete an order short, create a rework order
  for units reported as rework (needs a released *Rework* routing for the product) and close completed orders.
- **Dispatching**: choose a work center to see its work orders. Move queued work up or down, and allocate a machine of the work
  center and an operator.
- **Operator terminal**: choose the work center (and your operator record, preselected when it is linked to your user). Pick a job,
  read the work instructions, *Start*, then report good, scrap (with a reason) and rework as often as needed. Tick *Final report*
  on the last report, or use *Complete operation*. An operation can only process what the previous operations produced as good.
- **Scheduling**: choose the plant, finite or infinite capacity, the sequencing rule and the horizon, then *Preview*. *Apply
  schedule* stores the scheduled times on every order and operation. Work centers follow the plant's shifts and calendar.
- **Work in process** and **Production history** show the current queue at every work center and every production report.

## Quality (Phase 7, in development)

- **Defect codes and sampling**: maintain the defect catalog and the sampling plans. *Try* shows the sample size and
  acceptance number a plan gives for a lot quantity.
- **Inspection plans**: create a plan for a material and inspection type, add characteristics (measured with limits, or
  pass / fail), then ask a quality manager to *Release* it; the person who last changed a draft cannot release it. Change a
  released plan with *New version*.
- **Inspections**: goods received into quarantine appear here automatically when a released plan exists. Open the
  inspection lot, *Record* each characteristic (one measured value per line, optionally `value;serial number`), then a
  quality manager takes the *Usage decision*: accept releases the lot, reject rejects it and opens a nonconformance.
- **Operator terminal**: when the operation has routing checkpoints, record each value or *Pass* / *Fail* in the
  *Quality checkpoints* panel. Mandatory checks must pass before the final report.
- **Nonconformances**: *Raise nonconformance* (also from a lot's *Quality* tab), record the *Disposition*, link or open a
  *Corrective action*, then *Close*.
- **Corrective actions (CAPA)**: fill in the 8D report, add root causes and confirm one, *Start actions*, complete the
  actions, *Request verification*; someone other than the owner records whether the actions were effective.
- **SPC charts**: choose a characteristic and a subgroup size. Red points break a run rule; Cpk below 1.0 shows red,
  1.0 to 1.33 orange.

## Maintenance (Phase 7b, in development)

- **Maintenance dashboard**: open and overdue work orders, breakdowns, plans due, calibrations due, tools near their
  life limit and the worst availability.
- **Work orders**: *Report breakdown* (anyone with maintenance.request, including operators) takes the equipment down.
  A technician *Starts* the work, records each checklist step (a value outside the limits needs a remark), books labor
  and spare parts (with a storage location the stock is issued), then *Completes* with failure code, cause and remedy.
  A supervisor who did not complete the work *Closes* it or *Reopens* it.
- **Maintenance plans**: every N days, every N hours / strokes / uses, or whichever comes first. Due plans create their
  work order automatically (or press *Create due work orders now*). Record meter readings on the plan page.
- **Calibration**: the due list shows overdue, failed and soon-due equipment and tools. *Record calibration* with the
  as-found and as-left value of each point; a failed device is blocked for production until it passes. For a device found
  out of tolerance, *Find affected production* lists the orders made with it since its last good calibration.
- **Tool management**: life limit and warning, torque range, calibration interval, mount on a machine, *Reset life* after
  a regrind, and *Check tool* to validate a scanned code or serial number. Tools are counted automatically from
  production reports of operations that require them.
- **Assets and reliability**: calibration interval per equipment, MTBF, MTTR and availability, asset history and *Retire*.

## Workforce (Phase 7b, in development)

- **Skills**: the skill code must match the skill on the routing operation. A skill is only enforced once it exists here
  and is active.
- **Skill matrix / Qualifications**: *Grant qualification* (training coordinators); trainees cannot work alone. Renew
  before the validity ends; *Revoke* stops the operator at once. Nobody can qualify themselves.
- **Operator terminal**: an operation that needs a skill can only be started and reported with a qualified operator.
- **Labor report**: good, scrap and rework quantities and labor time per operator.

## Process Builder (Phase 3, in development)

The Process Builder is a separate application: open http://localhost:5102 and sign in with your MES account.

- **Design**: pick or create a process on the left. Click an activity in the palette to add a step; drag steps to
  arrange them; press *Connect*, click the first step and then the next to join them; select a step or connection to edit
  it on the right. *Save* stores the draft. *Validate* lists problems (errors block release).
- **Decisions**: give each outgoing connection a condition such as `quantity > 100`; exactly one connection is the default.
  After an approval, set the outcome of each connection to *approved* or *rejected*.
- **Run and debug**: enter test inputs and press *Run*, or *Debug step by step*. Select a step and press *Breakpoint* to stop
  before it. Answers of the tester at steps are written as `stepId=value`. Nothing is saved and nothing outside is changed.
- **Versions**: a released version cannot be changed; *New draft* continues from it. The person who last edited a draft
  cannot release it: a second person with the release permission opens *Versions* and presses *Release*. *Make active*
  rolls back to an earlier version.
- **Triggers**: start a process every N minutes, daily, or when an event with a given name is published.
- **Run**: instances with their steps and variables, cancel / suspend / resume, and your task inbox (approve, reject or
  enter the requested value). The person who started a process cannot approve its approval step unless the step allows it.
- **Rules**: a rule acts at a trigger point (for example operation start) when its condition is true. It starts as a draft;
  a second person activates it. A *Block* rule stops the action with its message; the evaluation history shows what matched.

## What is not available yet
Scripting and SQL activities in the Process Builder, industry packages, ERP integration and reports are planned for later phases.
