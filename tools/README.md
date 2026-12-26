# Helper tools (Windows)

PowerShell scripts to run the whole solution without Visual Studio. No extra software needed.

| Script | What it does |
|---|---|
| `Start-All.ps1` | Builds, then starts API, portal, Process Builder, Global Process Manager, Configuration Manager, Licence Creator, Reporting Client and Edge Gateway in the background. `-Only api,web` for some, `-IncludeOptional` adds the OPC UA demo simulator, `-SkipBuild`, `-OpenBrowser`. |
| `Stop-All.ps1` | Stops them (only processes of this solution folder). `-Only web`. |
| `Restart-All.ps1` | Stop + start. `-Only api -SkipBuild` restarts just the API quickly. |
| `Status.ps1` | Table of service, port, state, health, process id. |
| `Health-Check.ps1` | Full check-up in one view: per service up/down, answer time, errors in the log, API health, free disk. `-Watch 10` repeats; exit code 1 on problems. |
| `Open-Apps.ps1` | Opens the running web apps in the browser. |
| `Show-Log.ps1 api -Follow` | Shows or follows a service log (`-Errors` for the error log). |
| `Create-Shortcuts.ps1` | Desktop folder `SUDARASHAN-MES` with Start/Stop/Restart/Status and one shortcut per web app (`-Remove` deletes it). |
| `mes-tools.cmd start|stop|restart|status|health|open|shortcuts` | Same, double-clickable. |

Ports and projects are in `services.json` (portal 5100, API 5101, Process Builder 5102, Global Process Manager 5103,
Configuration Manager 5104, Licence Creator 5105, Reporting Client 5106). Logs and process ids go to `tools\.run` (git-ignored).
Edge Gateway is pointed at `http://localhost:5101`; it still needs its gateway key (set in Configuration Manager or user-secrets).
If a port is used by a program that is not part of this solution, that service is skipped with a warning and the other program is never stopped.
First time, if scripts are blocked: `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`.
