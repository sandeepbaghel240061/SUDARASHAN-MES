# User manual (Phase 1 administration portal)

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

## What is not in Phase 1
Work orders, operator terminals, machine connections, quality inspections, traceability, maintenance and reports are planned
for later phases and are not available yet.
