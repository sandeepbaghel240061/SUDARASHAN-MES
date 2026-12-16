# SUDARASHAN-MES

An enterprise Manufacturing Execution System (MES / MOM) platform built on C# and .NET 10:
ASP.NET Core, Blazor (Interactive Server) with MudBlazor, Entity Framework Core, and PostgreSQL or SQL Server.

> **Status: Phase 1 (Foundation) complete; Phase 2 (Product engineering) and Phase 4 (Production execution) in development, not production-ready.**
> The platform core, administration portal and REST API are working. Machine integration, quality, traceability and the other shop-floor modules are
> **planned and not implemented**. Their projects exist only as labelled placeholders. Do not use this
> release to run a production line. The in-app page *Modules and roadmap* shows the live status of every module.

## What Phase 1 delivers

| Area | Delivered |
|---|---|
| Solution | All projects from spec section 31, clean-architecture layering (Shared → Domain → Application → Infrastructure → API / Web). |
| Database | 24 schemas (spec section 30). EF Core migrations for **PostgreSQL** and **SQL Server**, plus idempotent SQL scripts. Multi-tenant query filters, soft delete, optimistic concurrency. |
| Security | ASP.NET Core Identity, role-based permissions (15 permissions, 6 seeded roles), account lockout, TOTP MFA, password policy, login history, server-side sessions with immediate revocation, rate-limited sign-in, JWT for the API and cookies for the portal. |
| Administration | Users, roles and permission editing, session management, login history, last-administrator protection. |
| Organization | Company → business unit → plant → factory → production area → line → work center → workstation / machine, plus departments, warehouses and storage locations, with hierarchy rules. |
| Master data | Units of measure with chained conversions, product families, products with controlled revisions (draft → review → released, segregation of duties) and variants, materials (lifecycle, CSV import / export), suppliers, customers, operators, tools, standard operations. |
| Configuration | Typed configuration parameters resolved from machine up to global scope, shift patterns (time-zone aware, crossing midnight, overlap checks), production calendars with holidays and extra days. |
| Audit | Immutable audit trail of every data change (old and new values; password hashes and tokens are never recorded) and of security events; searchable in the portal and API. |
| API | Versioned REST API at `/api/v1`, OpenAPI document at `/openapi/v1.json`, Swagger UI, RFC 7807 problem responses, correlation ids, health check, optional OpenTelemetry export. |
| Tests | 55 unit tests and 13 API integration tests against a real PostgreSQL database. |

## What Phase 2 adds (in development)

| Area | Delivered |
|---|---|
| Bills of materials | BOM headers per product, usage (engineering, manufacturing, production, assembly, batch, packaging, service, configurable), plant, variant and alternative. Controlled revisions with date effectivity, submission, approval by a second person and automatic supersession. Items with quantity, unit, stock / phantom / non-stock / supplied category, scrap %, fixed quantity, operation mapping, alternate groups with priority and usage probability, substitutes, reference designators, variant conditions, validity dates, critical and backflush flags. |
| BOM analysis | Multi-level explosion (quantity × scrap ÷ yield, unit conversion into the child BOM, phantoms exploded through, recursion detection), material requirements, validation and feasibility check, revision comparison (also EBOM vs MBOM), multi-level where-used, derive an MBOM from a released EBOM. |
| Routings | Standard, alternate and rework routings scoped to plant, line, work center, variant and lot size; controlled revisions; operations with work center, machine, resource, setup / cycle / teardown times, takt, labour, skill, tools, quality checkpoints (limits, sampling, blocking) and work instructions; parallel operations through precedence links; lead time with critical path and bottleneck; conditional routing selection; BOM component-to-operation mapping. |
| Change management | Engineering change orders (ECO) that group BOM and routing revisions, configurable sequential approval steps with segregation of duties (requester / submitter cannot approve, one person per step), return for rework, rejection, cancellation, and implementation that releases every revision together on the effective date and issues a numbered change notice (ECN). |
| Equipment and resources | Equipment register (class, hierarchy, plant / work center / machine, make, model, serial, asset number, status, technical properties) and manufacturing resources (units, hours per day, efficiency, capacity, cost rate). |
| Portal | BOM list, BOM designer with drag-and-drop palette and reordering, graphical multi-level structure tree, requirements, validation, comparison, where-used; routing editor with operations, links and lead-time chart; change orders, change notices, equipment and resources. |
| Tests | 76 unit tests and 16 API integration tests (3 new end-to-end engineering scenarios) against PostgreSQL. |

Not in Phase 2 yet: material availability checks (Phase 6 inventory), BOM cost roll-up, PLM / CAD import (Phase 9),
document attachments on BOMs and routings, and capacity planning against resources (Phase 4).

## What Phase 4 adds (in development)

| Area | Delivered |
|---|---|
| Orders | Production (manufacturing) orders, batch orders and rework orders for discrete, repetitive, batch, process and hybrid manufacturing. Created from the released routing and BOM revision that apply (selected automatically by plant, line, variant, quantity and date, or chosen), which are copied into the order so later engineering changes do not alter it. Numbering `PO-`, `BO-`, `RW-`. Priority, planned start, due date, batch number, customer and ERP reference, over-delivery tolerance. |
| Order control | Release, hold and resume (with reason), cancel (only before production), split (moves open quantity to a new order), merge (same product, plant, unit, mode, routing and BOM revision), complete (automatic when the last operation finishes, or short with a reason), close. Every step is in the order history and the audit trail. |
| Work orders and dispatching | Each order operation is a work order on its work center. Dispatch lists per work center (running, paused, then the queue), queue sequencing, machine allocation (machine must belong to the work center) and operator allocation (active, same plant). |
| Execution | Operator terminal: pick a job, start, pause, resume; report good, scrap (reason required) and rework, partial or final; complete the operation. Overlapping production through the operation network: an operation can process only what its predecessors produced as good. Backflushed components are consumed with each report; other components are recorded manually. Reversal of wrong reports by a supervisor (blocked when a later operation already used the units). |
| WIP and history | Work in process per work center, order progress, production history of every report and reversal, overview counters. |
| Scheduling | Forward scheduling of a plant's open orders, infinite or finite capacity (capacity units from resources or machines at the work center), over the plant's shifts and production calendar, with sequencing rules (priority, earliest due date, shortest processing time, FIFO), changeover optimisation (same product saves setup), lateness warnings, work-center load. Preview (simulation) or apply. |
| Security | New permissions `production.read`, `production.plan`, `production.execute`, `production.supervise`; new roles *ProductionPlanner* and *ProductionSupervisor*; *Operator* can execute. |
| Tests | 97 unit tests and 18 API integration tests (2 new end-to-end production scenarios) against PostgreSQL. |

Not in Phase 4 yet: material and tool availability checks and stock posting (Phases 6 and 7; consumption is recorded
on the order only), operator qualification checks (Phase 7), automatic confirmation of non-reporting operations,
explosion of phantom components into orders, rate-based repetitive schedules, schedule optimisation beyond the forward
heuristic (break times are taken off the end of each shift), ERP order synchronisation (Phase 9), and server push to
terminals (screens refresh every 30 seconds). The SQL Server migration for Phase 4 is generated and compiles but has not
been run against a SQL Server instance. On a database created before Phase 4, the seeded roles receive their default
production permissions once at start-up.

Known gaps in Phase 1 (tracked for later phases): SSO / OpenID Connect / Active Directory, attribute-based access control,
Redis caching, Dapper read models, reporting views and table partitioning, notification and integration settings.
The SQL Server migrations (Phase 1 and Phase 2) are generated and compile, but they have not yet been run against a SQL Server instance.
The engineering permissions (`engineering.read`, `engineering.manage`, `engineering.approve`) are granted to the seeded roles on a new
database; on a database created before Phase 2 only the administrator role receives them automatically, so grant them to the other
roles under **Security → Roles**.

## Quick start (local development)

Requirements: .NET SDK 10.0, PostgreSQL 14 or later.

```bash
# 1. Database: create an empty database (the app applies migrations on start-up)
createdb sudarashan_mes

# 2. Check the connection string in src/MES.API/appsettings.Development.json and src/MES.Web/appsettings.Development.json

# 3. Run the API (http://localhost:5101/swagger) and the portal (http://localhost:5100)
dotnet run --project src/MES.API
dotnet run --project src/MES.Web
```

Sign in as `admin` with the development password from `Seed:AdminPassword` in `appsettings.Development.json`.
You are asked to change it on first sign-in. Development mode also seeds clearly labelled **demo data**
(company `DEMO`, plant `PUN1`, a simulated torque controller `TRQ-0001`). Demo data is never seeded unless
`Seed:DemoData` is `true`.

### With Docker

```bash
cp .env.example .env   # set the passwords and signing key
docker compose up --build
```

Portal: http://localhost:8080 · API and Swagger: http://localhost:8081/swagger

## Tests

```bash
dotnet test --project tests/MES.UnitTests
# Integration tests need PostgreSQL: either Docker (Testcontainers) or an existing server
MES_TEST_CONNECTIONSTRING="Host=localhost;Username=postgres;Password=postgres" dotnet test --project tests/MES.IntegrationTests
```

## Repository layout

```
src/            application projects (see documentation/Architecture)
database/       EF Core migration projects per provider, seed data, idempotent SQL scripts
tests/          unit, integration and (planned) performance tests
deployment/     Dockerfiles, Kubernetes and installation notes
documentation/  architecture, database, API, user, developer and installation guides
```

## Documentation

- [Architecture and roadmap](documentation/Architecture/README.md)
- [Database](documentation/Database/README.md)
- [REST API](documentation/APIs/README.md)
- [User manual](documentation/UserManual/README.md)
- [Developer guide](documentation/DeveloperGuide/README.md)
- [Installation guide](documentation/InstallationGuide/README.md)
