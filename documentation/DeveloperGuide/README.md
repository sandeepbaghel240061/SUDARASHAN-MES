# Developer guide

## Prerequisites
.NET SDK 10.0 (see `global.json`), PostgreSQL, optionally Docker. Packages are versioned centrally in `Directory.Packages.props`.

## Adding a feature
1. Model the rules in `MES.Domain` (constructors and methods that validate and throw `DomainException`).
2. Map it in `MES.Infrastructure/Persistence/Configurations` (schema, filtered unique index with `Schemas.NotDeletedFilterToken`).
3. Expose a `DbSet` on `IApplicationDbContext` and `MesDbContext`.
4. Write an application service: call `guard.DemandAsync(Permissions.X)` first, return DTOs, never entities.
   Add new permissions to `MES.Shared/Security/Permissions.cs` (and default roles in `SystemRoles.cs`).
5. Add API endpoints in `MES.API/Endpoints` and a page in `MES.Web/Components/Pages` that calls the service through `Backend`.
6. Add migrations for **both** providers (see the Database guide) and regenerate the idempotent scripts.
7. Add unit tests for domain rules and an integration test for the endpoint.
8. Update `ModuleCatalog` honestly: `Implemented`, `Partial` or `Planned`.

## Conventions
- Codes are upper-case, 1 to 50 characters (`Guard.Code`).
- Times are stored in UTC; plants carry an IANA time zone used for shifts and production dates.
- Do not log or audit secrets; add sensitive property names to `SensitiveProperties` in `MesDbContext` so the audit trail leaves them out.
- Demo or simulated data is only seeded when `Seed:DemoData` is `true` (development and test environments).

## Tests
`dotnet test --project tests/MES.UnitTests` and, with PostgreSQL available,
`MES_TEST_CONNECTIONSTRING=... dotnet test --project tests/MES.IntegrationTests`
(each run creates and drops its own database). Without that variable the integration tests start PostgreSQL in Docker.
