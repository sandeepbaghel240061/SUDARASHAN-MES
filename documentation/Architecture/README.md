# Architecture

## Layers

```
MES.Shared          permissions, roles, paging, clock, module catalog (no dependencies)
MES.Domain          entities, value rules, state machines (depends on Shared)
MES.Application     use-case services, DTOs, authorization checks, IApplicationDbContext
MES.Infrastructure  EF Core DbContext, Identity, authentication, audit writer, seeding
MES.API             REST API host (JWT)            MES.Web   Blazor admin portal (cookies)
database/Migrations MES.Migrations.PostgreSql and MES.Migrations.SqlServer
```

Rules:

- Domain objects protect their own invariants (codes, lifecycles, segregation of duties) and throw `DomainException`.
- Every application service method checks a permission first through `IAccessGuard`, so the API and the portal enforce the same rules.
- Hosts are thin: API endpoints and Blazor pages call application services only.
- All changes go through `MesDbContext.SaveChangesAsync`, which stamps audit fields, converts deletes to soft deletes, checks optimistic concurrency and writes audit entries in the same transaction.
- Every business table carries a `TenantId`; global query filters isolate tenants.

## Security model

| Concern | Implementation |
|---|---|
| Identity | ASP.NET Core Identity, `security` schema, Guid v7 keys |
| Sign-in | Lockout after N failures, optional TOTP MFA, rate limit per IP, every attempt recorded |
| Sessions | Server-side `UserSession` rows; API tokens and portal cookies carry the session id and are checked on each request (cached 30 s), so sign-out, deactivation or admin revocation take effect at once |
| Authorization | Permissions are role claims (`mes:permission`); roles are editable except the System administrator role |
| Audit | `audit.AuditEntries`, append-only, password hashes, tokens and other secrets are never written |

## Roadmap and module status

| Phase | Scope | Status |
|---|---|---|
| 1 | Foundation: platform core, security, organization, master data, configuration, audit, admin portal, API | **Delivered** (see gaps in the root README) |
| 2 | Engineering: BOM, routing, engineering change, equipment and resource masters | **In development**, not production-ready (see root README) |
| 3 | Visual Process Builder, workflow engine, rule engine | Partial: Process Builder as a separate application over the API, workflow engine with simulation and debugging, business rules in development (scripting and SQL activities not executable yet) |
| 4 | Production execution: work orders, dispatch, operator terminal | Partial (in development) |
| 5 | Machine integration (OPC UA, Modbus, MQTT), edge gateway, notifications and Andon | Partial (in development) |
| 6 | Material, warehouse and traceability / genealogy | Partial (in development) |
| 7 | Quality, maintenance, workforce | Partial: quality management (QMS, inspection, SPC, nonconformance, CAPA) and Phase 7b maintenance, calibration, tool management and workforce qualification in development |
| 8 | Industry packages: automotive, pharmaceutical, electronics | Partial: automotive FMEA and PPAP, pharmaceutical batch record review with electronic signatures, electronics moisture sensitive parts and solder paste (APQP, control plans, MSA, batch record execution, board traceability not yet) |
| 9 | ERP / PLM / external integration | Partial: connections, field-mapped flows, inbound materials and production orders, outbound order status and confirmations with retries and dead letters (BOM, goods receipt, file and queue adapters not yet) |
| 10 | Reporting, analytics, AI and digital twin | Partial: reporting engine, KPIs, forecast and anomalies, Python service, digital twin (history database, scheduling, PDF/Excel, ML, 3D twin not yet) |
| 11 | Validation, performance tests, Kubernetes scale-out, installer | Partial: load test runner, validation plan and tests, Kubernetes manifests (not applied to a live cluster), Windows and Linux installer scripts (Windows scripts not run on Windows) |

Placeholder projects for later phases contain a `README.md` and a `ModuleInfo` class with `IsImplemented = false`.

## Process Builder (Phase 3)

The Process Builder is a separate Blazor application (`MES.ProcessBuilder`). It has no database access: it signs in to the
MES API and uses `/api/v1/processes` and `/api/v1/rules`, so it can do what the signed-in user's roles allow and nothing
more. The engine (`MES.ProcessEngine`) and rule engine (`MES.RuleEngine`) are libraries used by the API host; other modules
call the rules through `IBusinessRuleGate` (production start, report and completion, material issue) and processes through
`IProcessLauncher`, both defined in `MES.Application` with "do nothing" defaults so modules do not depend on the engine.
