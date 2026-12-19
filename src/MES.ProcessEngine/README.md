# MES.ProcessEngine: Workflow engine

**Status: IN DEVELOPMENT (roadmap Phase 3). Not production-ready.**

Stores process designs (JSON graph of steps, connections and variables) in versions (draft, released, retired; the last
editor cannot release a draft) and runs them. The runner is token based: decisions with conditions and a default branch,
parallel gateways (split and join), loops, retries with delay, error paths, an exception handler and subprocesses.
Waits (approval, input, timer, event) create tasks; they are completed by people with the task's role, by the housekeeping
job (timers, escalation) or by published events.

- `Activities/`: the activity SDK (`IProcessActivity`, `ActivityContext`) and the 24 built-in activities. Register your own
  with `services.AddProcessActivity<MyActivity>()`; it appears in the designer's palette.
- `Engine/`: `ProcessRunner` (pure, no database), `ProcessSimulator` (in memory, debugging) and `ProcessRuntime` (database).
- `ProcessDesignService` / `ProcessExecutionService`: the services behind `/api/v1/processes`.
- `ProcessHousekeeping`: completes due timers, starts scheduled triggers, escalates overdue tasks and moves step history
  older than `ProcessEngine:LiveHistoryDays` (30) to the ODS. Runs in the API host only (`ProcessEngine:RunHousekeeping`).
- API requests from a process only reach hosts listed in `ProcessEngine:AllowedApiHosts`.

Not executable yet (listed in the palette, blocked at release): SQL query, database operation, C# script, JavaScript
(a sandbox is planned) and Python service (Phase 10).
