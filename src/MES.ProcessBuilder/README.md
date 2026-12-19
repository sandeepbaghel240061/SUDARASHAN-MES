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

| Area | What it does |
|---|---|
| Explorer | List, search and create processes (empty, copied from another process or a template). |
| Canvas | Add steps from the activity palette, drag them, connect them (Connect mode), delete, undo and redo, zoom, export the design as JSON. |
| Properties | Name, retries and the settings of the selected step (text, templates, expressions with live syntax check, choices, variables), connection conditions, outcomes, default branch and error path, process variables. |
| Problems | Validation of the design (errors block release; steps that are listed but cannot run are marked). |
| Run and debug | Runs the design in memory with test inputs and answers at steps, breakpoints, step by step, variable inspector. Nothing is saved and nothing outside the process is changed. |
| Versions | New draft, release by a second person, roll back, retire, open any version. |
| Triggers | Schedule (every N minutes or daily) and event triggers. |
| Run | Dashboard, instances with their steps and variables, cancel, suspend, resume, start a process, and the task inbox (approve, reject, enter input). |
| Rules | Business rules: edit, test a condition against facts, activate, switch off, evaluation history. |

The sign-in is kept encrypted in the browser tab, so a reload does not sign you out. The engine, the rule engine and the
contracts live in `MES.ProcessEngine` and `MES.RuleEngine` and are shared with the API.
