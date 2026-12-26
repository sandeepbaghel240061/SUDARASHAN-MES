# Machine Integrator

The Machine Integrator (MI) connects what the machines report to what the MES does. The edge gateways and drivers
(Phase 5) bring machine values in. The MI decides, from those values and from time, which **actions** run: write a
line to a log file, start a business process, write a value back to a machine, raise an Andon call.

## Structure

| Level | What it is |
|---|---|
| Gateway | An edge gateway (the MI "connector"): the computer next to the machines. |
| Connection | One machine controller reached over a protocol (the MI "data source"). |
| Point group | An optional folder name on a point (`Counters`). |
| Point | A tag. Its **alias** is `Connection\Group\Point`, or `Connection\Point` without a group. |
| Action group | The points to watch, when to run, and the actions to carry out. Belongs to a gateway. |
| Action | One step of a group: type, order, queue, persistence, attempts, parameters. |

## Triggers of an action group

Any combination on one group.

| Trigger | Runs when |
|---|---|
| Start-up | The host that runs the action processor starts. |
| Shut-down | That host stops (best effort, within the stop timeout). |
| Refresh | Someone refreshes the runtime configuration of the gateway. |
| Interval | Every N seconds (1 to 86 400), optionally only while a formula is true. A new group waits one full interval. |
| Point change | A trigger point changes value, optionally only while a formula is true. Values older than `MaximumTriggerAgeSeconds` (replayed from a gateway buffer after an outage) do not trigger. |
| Manual | A person runs the group from the portal or the API (test run). |

## Action types

| Type | Does |
|---|---|
| Log to file | Appends a line built from text with point macros to a file in the server's log folder. File names are plain names; the folder is `MachineIntegration:Integrator:LogDirectory`. |
| Invoke process | Starts a published business process (workflow) and passes point values as inputs. |
| Write points | Writes values calculated by formulas to writable points, through the normal write-command path (expiry, audit trail). |
| Raise Andon | Raises an Andon call for a machine with a message built from point values. |

Not implemented: custom scripts and stored procedures. Formulas cover calculation and conditions; the workflow engine
covers everything that needs logic or database access.

## Formulas and macros

Point references are written `{Connection\Group\Point}` with an optional property: `.Value` (default), `.Number`,
`.Quality`, `.Previous` (value before the change), `.TimeStamp`, `.Alias`, `.IsGood`.

Formulas support numbers, `'text'`, `true`/`false`, `+ - * / %`, `== != < > <= >=`, `&& || !` (short-circuit), brackets and
the functions Abs, Min, Max, Round, Floor, Ceiling, Len, Upper, Lower, Trim, Contains, StartsWith, EndsWith, Iif,
Number, Text, IsNull. A formula can only read point values. It cannot call code, read files or change anything, so a
saved formula is safe to run on the server. Formulas and macros are checked when saved: syntax, and that every point
they read belongs to the group. `POST /api/v1/integrator/formulas/test` calculates a formula with current or supplied values.

## The action queue

Triggering never runs actions in the machine-data path. It writes one **run** per enabled action, with a snapshot of
the group's point values taken at trigger time, to `machine.ActionExecutions`. The **action processor** (a hosted
service in the API host, `MachineIntegration:Integrator:RunProcessor`, default follows `RunHousekeeping`) then:

* runs due runs in creation order and action sequence;
* runs actions with the same **synchronization queue** one at a time, oldest first (one per queue per round);
* retries failed runs up to *attempts* with the *retry delay*; on the last failure the run is `Failed`;
* drops **non-persistent** runs that waited longer than `NonPersistentExpirySeconds` (persistent runs wait);
* puts runs that were `Running` when the host stopped back in the queue (at least once);
* moves finished runs older than `LiveExecutionDays` to the historical database (ODS table `ActionExecutions`,
  connection string `MesArchive`); without an ODS, runs older than `ExecutionRetentionDays` are deleted.

Retrying a run, cancelling a waiting run and running a group by hand need `machines.operate`.

## Data placement

| Database | Holds |
|---|---|
| PDS (`sudarashanPDS`) | Action groups, points, actions (configuration); `ActionExecutions` and `ActionGroupState` (live queue and recent log). |
| ODS (`SudarshanODS`) | Finished action runs older than the live window. |

## API

`/api/v1/integrator`: `action-groups` (CRUD, `/active`, `/duplicate`, `/run`, `/actions`), `gateways/{id}/points`,
`gateways/{id}/export` and `/import` (JSON; imported groups start switched off), `gateways/{id}/refresh`,
`formulas/test`, `summary`, `tree`, `executions` (`/retry`, `/cancel`). Reading needs `machines.read`, changing
configuration `machines.configure`, running and retrying `machines.operate`.

## Portal

Machines menu: **Machine Integrator** (status tree of gateways, connections, point groups, points, action groups and
actions; summary; live queue with retry and cancel) and **Action groups** (list, editor with points and triggers,
copy, import and export, refresh runtime configuration). An action group page edits actions and has a formula tester.

## Settings (`MachineIntegration:Integrator`)

`RunProcessor`, `ProcessorIntervalSeconds` (1), `LogDirectory` (`integrator-logs`), `MaximumTriggerAgeSeconds` (60),
`NonPersistentExpirySeconds` (300), `MaximumRunsPerRound` (50), `LiveExecutionDays` (7), `ExecutionRetentionDays` (90).

## Known gaps

* Start-up/shut-down mean start and stop of the processor host, not of an individual gateway.
* Not implemented: custom scripts, stored-procedure actions, script repository, Equipment attribute link,
  OPC browse/import of points, point test screen with value override on live machines (use the supervised write),
  per-point time/value deadband (the gateway deadband applies).
* Not tested against SQL Server (migrations generated and compile) or on a real machine; no load test of the processor.

## Simulation

Try the whole Machine Integrator without a machine: a simulated OPC UA server, a ready-made configuration and a docker
compose profile. See [OpcSimulation.md](OpcSimulation.md).

## Machine Integrator client (runs near the machines)

The Machine Integrator can run in two places, chosen per gateway (**Machines → Edge gateways → Run action groups on**):

| Mode | Who triggers and runs the actions | Use it when |
| --- | --- | --- |
| **MES server** (default) | The MES. Point changes are seen when the gateway uploads. | Small sites, machines and MES on one network. |
| **Edge gateway** | The edge gateway (`MES.EdgeGateway`), installed on its own server next to the machines. | Machines on a separate network, slow or unreliable links, actions that must write to files or machines on that network. |

In edge mode the gateway is the Machine Integrator client:

- It downloads the action groups with its configuration (and caches them), and evaluates triggers and formulas on the
  live values itself: start-up, shut-down (on a normal stop), refresh (a new configuration), interval, point change.
- It keeps a **local queue database** (`integrator.db` in the gateway data folder, SQLite). Queued runs, retries and
  synchronization queues survive a restart and a loss of the network. A run that was interrupted by a restart is tried
  again. Non-persistent runs are dropped when they wait longer than `EdgeGateway:Integrator:NonPersistentExpirySeconds`.
- **Log to file** and **Write points** run on the client (log folder `EdgeGateway:Integrator:LogDirectory` below the
  data folder; writes go straight to the connection runner). **Invoke process** and **Raise Andon** need the MES, so the
  client sends them with its next upload; the MES carries them out once (a repeated request with the same run id returns
  the first result) and answers in the upload response. Without a network they wait in the local queue.
- Every finished run is reported to the MES with the uploads and shown in **Machine Integrator** and the event log,
  like a run of the server mode. The client keeps reported runs for `KeepReportedRunsDays` days.
- In edge mode the MES does not trigger the groups of that gateway; a manual run from the MES is refused (409).
  Changing the mode raises the configuration version, so the gateway reloads at once.

Settings of the client (section `EdgeGateway:Integrator`): `LogDirectory`, `MaximumTriggerAgeSeconds` (60),
`NonPersistentExpirySeconds` (300), `MaximumRunsPerRound` (50), `KeepReportedRunsDays` (7), `MaximumReportsPerUpload` (200).

## Event log

**Machine Integrator → Event log** (`GET /api/v1/integrator/events`) lists what happened to the actions of the action
groups with the columns status (OK, Info, Error), event, time and description. It can be searched by text, filtered by
group, status and time and sorted by time. It is built from the runs, so it works for both modes.

## Queue tools

`GET /executions/statistics` (counts per status, per synchronization queue and per group, and the run added last),
`POST /executions/retry-failed` (put every failed or cancelled run in a scope back in the queue) and
`POST /executions/purge` (remove finished runs, optionally runs that still wait). Retry and purge need the
`machines.operate` permission and are audited. The monitor screen has buttons for retry-all and purge.

## Gaps

- The edge client does not take manual runs from the MES, and the MES monitor shows only finished edge runs (waiting
  and failed-but-retrying runs of the client are visible in its local database and log, not in the MES yet).
- Shut-down groups of the client run only on a normal stop; forwarded actions (process, Andon) of a shut-down group wait
  for the next start.
- The client has no screen of its own; it is monitored through the MES.
