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
| Environments (`/environments`) | The node registry: this system and the other sites, stage, address, secret name, approval rule. |
| Help (`/help`) | HTML help topics for every screen (the `?` button in the title bar). |

How it is built: the pages use the service interfaces of `MES.Deployment`; in this application each interface is
answered by an HTTP call (`Services/HttpDeploymentServices.cs`). `GET /api/v1/auth/permissions` tells the app which
buttons to show. The portal link "Global Process Manager" (setting `GlobalProcessManager:Url` in the portal) and the old
`/deployment` addresses lead here.

Installers: `deployment/Installation` installs it as service `mes-gpm` / `SudarshanMES-GlobalProcessManager`
(port 5103); Docker file `deployment/Docker/globalprocessmanager.Dockerfile`. Kubernetes manifests are not added yet.
