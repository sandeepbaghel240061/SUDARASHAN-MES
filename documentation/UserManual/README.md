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

## What is not in Phase 1
Work orders, operator terminals, machine connections, quality inspections, traceability, maintenance and reports are planned
for later phases and are not available yet.
