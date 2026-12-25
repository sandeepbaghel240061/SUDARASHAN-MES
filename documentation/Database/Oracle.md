# Oracle

Oracle is supported from **19c** (12.2 or newer works for names up to 128 characters; 19c, 21c and 23ai are the intended
versions). It uses the official Oracle provider `Oracle.EntityFrameworkCore` (the only third-party package added for Oracle;
it brings `Oracle.ManagedDataAccess.Core`, which needs no Oracle client installation).

## Set-up

1. Create two Oracle users (schemas), for example `sudarshan_pds` (production) and `sudarshan_ods` (history), in the same or
   different pluggable databases, with `CREATE SESSION, CREATE TABLE, CREATE SEQUENCE, CREATE VIEW` and a tablespace quota.
2. In the Configuration Manager, section "Database connections": product = Oracle; Server = listener host;
   Port = 1521 (or 0); Database name = the **service name** (for example `FREEPDB1`); user name and password of the schema owner.
   Press the Test buttons.
3. Start the API: with "Update the database structure on start" on, it creates the tables. Or run
   `database/Scripts/Oracle/migrate-idempotent.sql` (production) and `migrate-archive-idempotent.sql` (history) as the schema
   owner, for example with SQL*Plus or SQLcl, and switch the start-up update off.

## How the Oracle model differs

| Topic | SQL Server / PostgreSQL | Oracle |
|---|---|---|
| Schemas | `production.ProductionOrders` | one Oracle user holds everything; the schema becomes a prefix: `production_ProductionOrders` |
| Unique code among non-deleted rows | filtered unique index | unique function-based index `CASE WHEN "IsDeleted" = 0 THEN column END` |
| Empty text | stored as empty | Oracle stores `''` as NULL; required text columns are nullable and read back as `""` |
| Long text | `nvarchar(max)` / `text` | `NCLOB` (anything longer than 2000 characters) |
| Yes/no | `bit` / `boolean` | `NUMBER(1)` (so 19c works) |
| History table | `configuration.__EFMigrationsHistory` | `__EFMigrationsHistory` (PDS) and `__EFMigrationsHistory_Archive` (ODS) |

Known limits: a query that compares a text column with `""` never matches on Oracle (use IS NULL logic); tables keep the
Oracle default of 128 characters for names; Oracle has one migration "InitialSchema" (not the 30 steps of the other two).

## What was tested

See the pull request description. Short version: migrations, the idempotent scripts and the whole API integration test suite
were run against Oracle Database 23ai Free (container image `gvenzl/oracle-free:23-slim-faststart`). Oracle 19c and 21c,
RAC, Data Guard, TLS/wallet connections, and Windows installer scripts were not tested. Run the same tests yourself with
`MES_TEST_ORACLE_CONNECTION` and `MES_TEST_ORACLE_ARCHIVE_CONNECTION` (throw-away users: all their tables are dropped).
