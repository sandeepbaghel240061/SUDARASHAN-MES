# Reporting Client (ODS only)

A separate, read-only web application (`src/MES.ReportingClient`, default http://localhost:5106) for people and programs
that only need to **read history**. It connects **only to the historical database (ODS)**, connection string `MesArchive`.
There is no connection string, database context or sign-in to the live production database (PDS) in this application,
so reporting load can never slow production.

## Settings (section `ReportingClient`, shared settings file or user secrets)

| Setting | Meaning | Default |
|---|---|---|
| `ConnectionStrings:MesArchive` | The ODS database. Required. | |
| `Database:ArchiveProvider` (or `Provider`) | PostgreSql, SqlServer or Oracle. | |
| `ReportingClient:TenantId` | Company whose history is shown. Required. | |
| `ReportingClient:AccessKey` | Key sent in the `X-Reporting-Key` header (typed once on the page). Empty = only this computer may connect. | empty |
| `ReportingClient:DefaultDays` / `MaximumDays` | Range when none is chosen / longest range of one query. | 7 / 366 |
| `ReportingClient:PageSize` / `MaximumPageSize` | Rows per page. | 200 / 1000 |
| `ReportingClient:CommandTimeoutSeconds` | Longest running time of one query. | 30 |
| `ReportingClient:SummaryCacheSeconds` | How long group counts are kept in memory. | 60 |
| `ReportingClient:ExportBatchSize` | Rows read per batch while writing a CSV. | 2000 |
| `Hosting:Urls:ReportingClient` | Address to listen on. | http://localhost:5106 |

## Reports

`stock-movements`, `quality-measurements`, `reasons`, `production-orders` (finished orders), and per machine
`machine-alarms` and `machine-states`. The ODS keeps ids, not names, of materials, lots, locations and machines, so those
columns show ids (finished orders show product and plant codes).

## REST

* `GET /api/reports` list of reports with columns
* `GET /api/reports/{report}?from=&to=&pageSize=&cursor=&machineId=` one page; `nextCursor` is empty on the last page
* `GET /api/reports/{report}/summary?...` row counts per group, counted inside the database
* `GET /api/reports/{report}/export.csv?...` whole range as CSV, streamed in batches
* `GET /health`

## Why it is fast

* Every query filters on tenant and time, the first columns of the ODS indexes; ranges are bounded.
* Keyset paging (`cursor`) instead of OFFSET: page 500 costs the same as page 1; ties on the same instant are handled by the id.
* Only the shown columns are read (the large `SnapshotJson` of finished orders never is), without change tracking.
* Counts are computed by the database (`GROUP BY`) and kept in memory for `SummaryCacheSeconds`.
* Pooled database contexts, a command timeout, and CSV written in batches (constant memory).

## Known gaps

* ODS indexes alarms and states per machine and time only, so those two reports need a machine id; an index on tenant and time would need a migration of the ODS.
* Tested on PostgreSQL only; SQL Server and Oracle queries are the same LINQ but were not run.
* Not added to the Windows installer script yet.
