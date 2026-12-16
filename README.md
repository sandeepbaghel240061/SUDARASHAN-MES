# SUDARASHAN-MES

An enterprise Manufacturing Execution System (MES / MOM) platform built on C# and .NET 10:
ASP.NET Core, Blazor (Interactive Server) with MudBlazor, Entity Framework Core, and PostgreSQL or SQL Server.

> **Status: Phase 1 (Foundation) complete; Phase 2 (Product engineering) in development, not production-ready.**
> The platform core, administration portal and REST API are working. Production execution, machine integration, quality, traceability and the other shop-floor modules are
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
