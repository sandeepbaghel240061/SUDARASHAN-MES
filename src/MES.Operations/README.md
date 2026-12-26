# MES.Operations

Three features from the Apriso gap list (own design):

- **Operations cockpit** (`/cockpit`): one read-only page that counts what needs attention now: orders by status, orders on hold, open Andon calls, open machine alarms, running batches, open quality cases, open maintenance, open issues (overdue, critical), open warehouse tasks, people clocked in, scales with calibration due, containment cases. Only shows the areas the user may read.
- **Containment** (`/containment`): a case for a suspect lot, order or process with actions (block lot, hold order, inspect, sort, notify). Completing a "block lot" action blocks the lot in stock, a "hold order" action puts the order on hold. A case can only be closed when every action is done.
- **Compliance reports** (`/compliance`): a Part 11 summary (audit trail volume by action and user, electronic signatures by meaning with a check of the signature chain, failed logins and lockouts, sessions) and a GDPR data subject report (where the records of one person are kept and an export of their audit trail). Nothing is erased: manufacturing records are kept for traceability.

Schema `ops` (containment only). Permissions `cockpit.read`, `containment.read|manage|execute`, `compliance.read`.
