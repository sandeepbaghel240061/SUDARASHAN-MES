# MES.GlobalProcessManager: Global Process Manager (separate application)

**Status: IN DEVELOPMENT. Not production-ready.**

The Global Process Manager keeps processes and business rules **synchronised across all related sites (nodes)**.
Like the Process Builder it is a **separate application**: own window, own sign-in, no database access. It signs in to
the MES API and calls `/api/v1/deployment/...` with the access token of the signed-in user, so it can do exactly what
that user's deployment permissions (`gpm.read`, `gpm.design`, `gpm.generate`, `gpm.deploy`, `gpm.approve`,
`gpm.manage`) allow. The services that do the work (`MES.Deployment`) run in the API host.

```bash
dotnet run --project src/MES.API                    # http://localhost:5101
dotnet run --project src/MES.GlobalProcessManager   # http://localhost:5103
```

Set the API address in `appsettings.json` (`MesApi:BaseUrl`). In Visual Studio use multiple startup projects:
`MES.API`, `MES.ProcessBuilder` and `MES.GlobalProcessManager`.

| Screen | What it does |
|---|---|
| Global view (`/`) | Which build of every project is on every node, what waits for approval, what failed, local overrides. |
| Projects (`/projects`) | Projects with folders, items (processes, rules), automatic dependencies, required projects, change detection, package generation. |
| Package repository (`/packages`) | Packages, comparison with this system, package files, send to other nodes, deploy. |
| History and approvals (`/actions`) | Deployments with approval by a second person (password), redeploy, mark as deployed, rollback, cancel. |
| Service hub (`/services`) | The hub of every service: registry (MES API instances, portal, Process Builder, edge gateway, integration services, other sites), health checks (background every 60 s and on demand), version (`X-Mes-Version` header), builds each API holds (read from `GET /deployment/node-info` or reported by heartbeat), drift against the builds the hub expects (Behind / Ahead / Missing), event history, and **push of a package to every service that holds packages**. |
| Environments (`/environments`) | The node registry: this system and the other sites, stage, address, secret name, approval rule. |
| Help (`/help`) | HTML help topics for every screen (the `?` button in the title bar). |

How it is built: the pages use the service interfaces of `MES.Deployment`; in this application each interface is
answered by an HTTP call (`Services/HttpDeploymentServices.cs`). `GET /api/v1/auth/permissions` tells the app which
buttons to show. The portal link "Global Process Manager" (setting `GlobalProcessManager:Url` in the portal) and the old
`/deployment` addresses lead here.

Hub rules: services that hold packages (kind MES API) get packages pushed and their builds compared; the others (portal, Process Builder, edge gateway) read processes and rules from an API, so only health and version count (sync status "Not applicable"). A service on this system shares the database, so it is in step whenever it is healthy. A remote API needs a token under `Deployment:Secrets:<name>`. Services can also report in on their own with `POST /api/v1/deployment/services/heartbeat`. Settings: `Deployment:ServiceCheckIntervalSeconds` (60), `Deployment:ServiceFailuresBeforeDown` (2).

Installers: `deployment/Installation` installs it as service `mes-gpm` / `SudarshanMES-GlobalProcessManager`
(port 5103); Docker file `deployment/Docker/globalprocessmanager.Dockerfile`. Kubernetes manifests are not added yet.
