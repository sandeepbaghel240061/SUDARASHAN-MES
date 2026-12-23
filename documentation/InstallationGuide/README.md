# Installation guide

## Docker (evaluation and development)
See `docker-compose.yml` and the root README. Copy `.env.example` to `.env` and set every value first.
The compose file seeds demo data and is not meant for production.

## Server installation (outline)
1. Provision PostgreSQL 14+ (or SQL Server 2019+; note SQL Server migrations are not yet verified) and create an empty database and a login.
2. Build: `dotnet publish src/MES.API -c Release -o out/api` and `dotnet publish src/MES.Web -c Release -o out/web`
   (or use the Dockerfiles in `deployment/Docker`).
3. Configure through environment variables or `appsettings.Production.json` (never commit secrets):
   - `ConnectionStrings__Mes`, `Database__Provider`
   - `Jwt__SigningKey` (API, 32+ random characters)
   - `Seed__AdminPassword` (first start only; the admin must change it at first sign-in)
   - `Database__SkipInitialization=true` on the portal if the API applies migrations
4. Put both behind a TLS-terminating reverse proxy. The portal needs WebSockets (Blazor Server) and sticky sessions when scaled out.
5. Persist ASP.NET Core data-protection keys when running more than one portal instance or in containers: set `DataProtection__KeysDirectory` to a folder (a shared volume when several instances run).
6. Check `GET /health` on both hosts.

Installer scripts for Windows services and Linux systemd, a release package builder and an installation check are in
`deployment/Installation` (see its README). Kubernetes manifests are in `deployment/Kubernetes`. After installing, run
`validate-installation` and the performance tests (`tests/MES.PerformanceTests`), and follow `documentation/Validation`.
