# System validation

Validation shows, with recorded evidence, that SUDARASHAN-MES does what it is meant to do in **your** plant. This folder
gives the plan and the protocol skeleton; automated tests supply most of the evidence. It follows the usual
installation / operational / performance qualification split (IQ / OQ / PQ) used in regulated industries (GAMP 5 style;
Phase 8 added the pharmaceutical package). It is a starting point: a regulated site still needs its own approved
procedures, risk assessment and signatures.

## 1. Scope and approach

- **System:** API, portal, Process Builder, edge gateway, databases (live `sudarashanPDS`, history `SudarshanODS`), Python analytics (optional).
- **Category:** configured product with custom extensions (GAMP category 4/5). Risk is highest for traceability, quality
  release, electronic signatures, audit trail and machine write commands.
- **Evidence:** automated test results attached to the protocol (they are repeatable), plus manual steps for things a script cannot judge (screens, labels, procedures).
- **Change control:** repeat the affected tests after every release; repeat everything after a major version.

## 2. Installation qualification (IQ)

| ID | Check | How | Expected |
|---|---|---|---|
| IQ-1 | Package is the approved one | compare the `.sha256` of the package with the release record | identical |
| IQ-2 | Applications installed and running | `validate-installation.ps1` / `.sh` | all checks pass |
| IQ-3 | Databases exist and are separate | live and history database names and servers | live = production data only, history = archive |
| IQ-4 | Migrations applied | portal: Administration, system information, or `__EFMigrationsHistory` in both databases | latest migration present |
| IQ-5 | Secrets not in files | inspect the install folder for connection strings and passwords | none found |
| IQ-6 | Access restricted | only administrators can read service settings and the signing key | confirmed |
| IQ-7 | TLS in front | browse to the portal address from another machine | HTTPS, valid certificate |
| IQ-8 | Backup and restore | restore last night's backup on a spare machine | data readable |
| IQ-9 | Time is synchronized | server clock against the plant time source | within 1 second |

## 3. Operational qualification (OQ)

Each requirement area is covered by automated tests in the repository. Run them and attach the output:

```bash
dotnet test --project tests/MES.UnitTests
MES_TEST_CONNECTIONSTRING="Host=...;Username=...;Password=..." dotnet test --project tests/MES.IntegrationTests
```

| Requirement area | Evidence |
|---|---|
| Sign-in, lockout, sessions, logout, roles and permissions, audit trail | `tests/MES.IntegrationTests/ApiTests.cs` |
| Every API route needs a token (except sign-in, refresh, gateway protocol), contract published, parallel sign-ins | `ValidationTests.cs` |
| Engineering: parts, BOM, routing, change orders | `EngineeringApiTests.cs`, `MES.UnitTests/Domain` |
| Production orders, dispatch, execution, confirmations | `ProductionApiTests.cs` |
| Machine integration: gateway keys, uploads, alarms, Andon, handshakes, counting, write commands | `MachineApiTests.cs`, `MES.UnitTests/Machines` |
| Material, warehouse, lots, genealogy and recall | `InventoryApiTests.cs`, `MES.UnitTests/Inventory` |
| Quality: inspections, SPC, nonconformance, CAPA, release | `QualityApiTests.cs`, `MES.UnitTests/Quality` |
| Maintenance, calibration, tools, workforce and qualifications | `MaintenanceApiTests.cs`, `MES.UnitTests/Maintenance`, `MES.UnitTests/Workforce` |
| Process engine and rule engine | `ProcessApiTests.cs`, `MES.UnitTests/ProcessEngine` |
| ERP/PLM/external integration | `IntegrationApiTests.cs`, `MES.UnitTests/Integration` |
| Industry packages (automotive, pharmaceutical, electronics) | `IndustryApiTests.cs`, `MES.UnitTests/Industry` |
| Reporting and analytics | `ReportingAnalyticsApiTests.cs`, `MES.UnitTests/Analytics` |

Manual OQ steps (record who, when, result): sign in with each role and confirm menus match the role; create a production
order and run it on a simulated machine; raise an Andon call and check the escalation; record a nonconformance and release
a lot; run a recall query; export a report; confirm the audit trail shows each step with the user and time; check that
a user without permission gets a clear refusal.

## 4. Performance qualification (PQ)

Run the load tests from a machine on the plant network against the installed system, with production-sized data:

```bash
MES_PERF_PASSWORD='...' dotnet run --project tests/MES.PerformanceTests -c Release -- \
  --base-url https://mes-api.yourcompany.com --concurrency 25 --duration 300 --output pq-result.json
```

Acceptance criteria (adjust to your site and write the agreed values into the protocol):

| Scenario | Load | Criterion |
|---|---|---|
| health | 25 users | p95 < 100 ms, 0 % errors |
| read-mix (screens that list data) | 25 users | p95 < 500 ms, < 1 % errors |
| report (plain report and CSV export, 1000 rows) | 10 users | p95 < 2000 ms, < 1 % errors |
| edge-upload (50 values per batch) | one batch per machine per second, scaled to your machine count | p95 < 500 ms, 0 % errors |
| soak | read-mix at 10 users for 8 hours | no growth in memory, no errors, p95 within 20 % of the first hour |

`pq-result.json` records the limits and the measured values, and the runner returns a non-zero exit code when a limit is broken.
Reference result from development (container, PostgreSQL on the same host, 5 users, demo data): health ~1800 req/s, read-mix ~1100 iterations
of 5 requests per second with p95 14 ms, report p95 7 ms, edge-upload ~165 batches/s p95 45 ms. These numbers say nothing about your hardware; measure on yours.

## 5. Traceability matrix (template)

| Requirement ID | Requirement | Risk | Test IDs | Result | Deviation |
|---|---|---|---|---|---|
| URS-001 | Only authorised users change data | High | OQ auth tests, ValidationTests | | |
| URS-002 | Every change has user, time, old and new value | High | ApiTests audit tests | | |
| URS-003 | A lot's full history can be traced forwards and backwards | High | InventoryApiTests | | |
| URS-004 | A failed inspection blocks shipment | High | QualityApiTests | | |
| ... | | | | | |

## 6. Deviation record (template)

| No. | Test ID | What happened | Impact | Cause | Correction | Retest result | Closed by / date |
|---|---|---|---|---|---|---|---|

## 7. Approval

| Role | Name | Signature | Date |
|---|---|---|---|
| Author | | | |
| Quality assurance | | | |
| System owner | | | |
| IT | | | |

## 8. What this does not cover yet

- 21 CFR Part 11 electronic signature checks beyond what the Phase 8 pharmaceutical package implements; a regulated site must assess this itself.
- Validation of the SQL Server migrations (they are generated, but no automated test runs them on SQL Server).
- Penetration test and vulnerability scan: arrange these separately before exposing the system outside the plant.
- Real machine protocols: the drivers were tested against simulators and the Modbus/OPC UA test servers described in the Phase 5 notes, not against your machines. Test each machine type on site.
