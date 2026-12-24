# MES.ProcessBuilder: Process Builder (separate application)

**Status: IN DEVELOPMENT (roadmap Phase 3). Not production-ready.**

The Process Builder is a **separate application**, like a code editor for processes. It has its own window and sign-in,
does not touch the database, and talks to the MES API (`/api/v1/processes/...` and `/api/v1/rules/...`) with the access
token of the signed-in user, so it can do exactly what that user's roles allow.

Run it next to the API:

```bash
dotnet run --project src/MES.API              # http://localhost:5101
dotnet run --project src/MES.ProcessBuilder   # http://localhost:5102
```

Set the API address in `appsettings.json` (`MesApi:BaseUrl`). Sign in with an MES account.

The window follows the layout of a classic process-builder console:

| Area | What it does |
|---|---|
| Menu bar and toolbar | File, Edit, View, Process, Debug, Tools, Help; Save, undo / redo, Select and Connect modes, Delete, Validate, Run, Debug, Breakpoint, Check out, Deploy, zoom. |
| Process Explorer (left) | Processes in folders (their category; templates in their own folder), search, new process (empty, copy or template). Open several processes: each is a document tab. |
| Toolbox (left) | Actions grouped by category with a filter. Drag an action onto the canvas, or double-click it. Actions that cannot run yet are marked. |
| Designer (centre) | Canvas with steps (name bar and information bar) and connections; drag steps, Connect mode, undo and redo, cut / copy / paste / duplicate, Autolayout, find a step, right-click menus (step and background), zoom, full screen, save the diagram as an image, export as JSON. Versions that are not drafts are read-only. |
| Beyond the classic console | Live check (the design is validated a moment after every change; steps with problems get a red or amber marker, also shown on the mini-map and in the status strip). Mini-map with click to jump. Expression help tab: system values, variables of the process, filterable function list, and an expression tester. Compare any two versions (added, removed and changed steps, settings, connections and variables). Favorites and recent processes. Print. |
| End steps | **End** ends one path. **Stop** ends the whole process at once (other paths and their open tasks are dropped; the process counts as completed). **Abandon** ends it as cancelled with a reason. **Go back** returns the path to an earlier step (dashed line on the canvas; put a decision before it to avoid an endless loop). |
| Test Run view and Session | The *Test Run* tab locks the design and opens the Debugger and the Session pane. The Session pane lists the variables of the run; while a run is paused you can change a value and continue. |
| Docking | Each pane can be resized (drag its edge), auto hidden (📌, it opens when the pointer is over its strip) and moved to the other side (⇄ or View > Swap pane sides). The Process Explorer lists the steps of the open process. |
| Working together | Several people can open the same draft. Everyone sees who else is in the process, the step another person has selected is outlined in their colour and locked for you, and changes are passed on live and merged per step (if two people change the same step at the same moment, yours is kept). This works between everyone who uses the same Process Builder server. |
| Keyboard | Ctrl+S save, Ctrl+Z / Ctrl+Y undo / redo, Ctrl+C / X / V / D copy, cut, paste, duplicate, Ctrl+F find, F4 properties, Delete. |
| View menu | Show or hide each tool pane, hide all / show all, zoom, Autolayout, full screen, refresh. The status strip shows the connected user, process version, editable or read-only, zoom and unsaved changes. |
| Properties (right) | Properties tab: name, retries and settings of the selected step (expressions are checked live), connection conditions and outcomes, process details. Variables tab: inputs, outputs and local variables. |
| Output, Problems, Debugger, Versions, Triggers (bottom) | Messages of the builder; validation results; run and debug in memory with test inputs, breakpoints, step by step and a variable inspector; version list with check out, deploy, roll back and retire; schedule and event triggers. |
| Check out and deploy | *Check out* creates a draft you can edit; *Deploy* releases it as the active version (a second person must deploy). *Undo check out* discards the draft. |
| Run, Rules | Separate pages for running processes, the task inbox and business rules. |

The sign-in is kept encrypted in the browser tab, so a reload does not sign you out. The engine, the rule engine and the
contracts live in `MES.ProcessEngine` and `MES.RuleEngine` and are shared with the API.

## Library, tests and packages (rework 2026-12-24)

- **Test cases** are stored inside the design (`ProcessGraph.TestCases`), so they are versioned and frozen with a release. Bottom pane "Tests": inputs, answers at steps, expected status, expected variables, steps that must / must not run. The Debugger can record a finished run as a test ("Save run as test"). A release is refused while a test case fails.
- **Conditional breakpoints**: Debugger field "Breakpoint conditions" (`stepId: expression`).
- **Library page** (`/library`): search across all designs (step names, settings, expressions, variables, tests), where-used (callers, triggers, rules that start the process, instances), package import.
- **Packages**: File, Export package writes the design with a SHA-256 checksum; import creates a new process (or a new draft version of an existing one) and lists called processes that are missing.
- **Documentation**: File, Export documentation writes the design as Markdown.
- API: `POST /processes/tests/run`, `POST /processes/definitions/{code}/tests/run`, `GET /processes/search`, `GET /processes/definitions/{code}/where-used`, `/package`, `/documentation`, `POST /processes/packages/import`.
