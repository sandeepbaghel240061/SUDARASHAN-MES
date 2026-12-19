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
| Keyboard | Ctrl+S save, Ctrl+Z / Ctrl+Y undo / redo, Ctrl+C / X / V / D copy, cut, paste, duplicate, Ctrl+F find, F4 properties, Delete. |
| View menu | Show or hide each tool pane, hide all / show all, zoom, Autolayout, full screen, refresh. The status strip shows the connected user, process version, editable or read-only, zoom and unsaved changes. |
| Properties (right) | Properties tab: name, retries and settings of the selected step (expressions are checked live), connection conditions and outcomes, process details. Variables tab: inputs, outputs and local variables. |
| Output, Problems, Debugger, Versions, Triggers (bottom) | Messages of the builder; validation results; run and debug in memory with test inputs, breakpoints, step by step and a variable inspector; version list with check out, deploy, roll back and retire; schedule and event triggers. |
| Check out and deploy | *Check out* creates a draft you can edit; *Deploy* releases it as the active version (a second person must deploy). *Undo check out* discards the draft. |
| Run, Rules | Separate pages for running processes, the task inbox and business rules. |

The sign-in is kept encrypted in the browser tab, so a reload does not sign you out. The engine, the rule engine and the
contracts live in `MES.ProcessEngine` and `MES.RuleEngine` and are shared with the API.
