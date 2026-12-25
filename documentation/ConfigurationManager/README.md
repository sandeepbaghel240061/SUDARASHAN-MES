# Configuration Manager

**Status: IN DEVELOPMENT. Not production-ready; not yet walked through on a Windows server.**

The Configuration Manager (`src/MES.ConfigurationManager`, http://localhost:5104) is a **separate application**, like the
Process Builder and the Global Process Manager. It is the one place where everything the MES needs configured is viewed,
edited, tested and saved. It lists **only settings that this product really reads**; the list is the catalog in
`src/MES.Configuration/SettingCatalog.cs`, and a unit test compares its defaults with `src/MES.API/appsettings.json`.

```bash
dotnet run --project src/MES.ConfigurationManager     # http://localhost:5104
```
In Visual Studio add `MES.ConfigurationManager` to the multiple startup projects (API 5101, builder 5102, GPM 5103, manager 5104).

## The page (sections, search)

| Section | What is configured |
|---|---|
| System settings | Where each application listens (address and port), variables `WebAddress` and `AppAddress` (and your own) usable as `${Name}` in every value; address of the MES API and the Global Process Manager; allowed host names. Test: DNS names and API health. |
| Database connections | Database product, and for the production database (PDS) and the history database (ODS): server, port, database, user, password (secret), Windows sign-in, trust certificate, or a complete connection string (secret). Test per database (opens a connection, shows server version). |
| Security | HTTPS certificate, reverse proxy trust and largest request, password policy, CORS, sign-in token issuer, audience, signing key (secret, with Generate), token lifetimes; password length, lockout, login rate limit; encryption keys directory. Test: directory writable. |
| Messaging | SMTP host, port, TLS, user, password (secret), sender. Test: connects and reads the greeting; optionally sends a test mail. |
| Machine integration | Simulated machines, gateway watch, upload sizes, write command lifetime, history retention. Test: network connection to a machine address (host:port). |
| Analytics configuration | The optional Python analytics service. Test: calls its address. |
| Integration | Allowed target hosts, plain-http switch, retry and delivery settings. Test: calls a web address. |
| Processes and rules | Process engine and rule engine background work, allowed hosts, limits. |
| History and archive | When material, orders, quality and maintenance data move from PDS to ODS. |
| Edge gateway (this computer) | Only on a gateway computer: MES address, gateway key (secret), buffer, timeouts. |
| Global Process Manager (sites) | Site code and name, health checks, background work, secrets for other installations (named secrets). |
| Storage | Largest 3D model file, Excel/CSV import limits (rows, file size), report row limits. |
| Portal | Idle sign-out, sign-in duration, cookie security, kiosk mode. |
| Logging and monitoring | Log level, OpenTelemetry collector (test: connection), Swagger. |
| Start and demo data | First tenant, administrator and its first password (secret), demo data switches. |

Everything is on **one page**: a list of sections on the left (with the number of unsaved changes per section), a search
box that filters the settings by label, key or description, and the sections one below the other. Named secrets
(`Deployment:Secrets:<name>`, `ProcessEngine:ApiSecrets:<name>`) are added by name in their section.

The History page lists every save with old and new values and keeps the last 30 versions; **Restore** makes an earlier
version the current one (as a new version).

## Nothing fixed in code

The rule is: a value an administrator may need to change is not in code or in a checked-in file. Guarded by tests
(`NoHardCodedSettingsTests`): every property of every options class and every value in the `appsettings.json` of
API, portal, Process Builder, Global Process Manager and edge gateway must be a setting of the manager.
What was changed for this:

* `appsettings.Development.json` of API and portal no longer hold a database password, a JWT signing key or an
  administrator password. Use the manager (the Generate buttons make a signing key and a first administrator password).
* New settings: CORS origins, tenant name, Python service key, Production:RequireProductionLine, Machine Integrator,
  reason codes, Global Process Manager site settings, edge gateway, named secrets.
* Safe defaults for a first start stay in the product (the catalog shows them and a test compares them with the API's
  appsettings); a default is never a password or key.

**What must stay outside the manager, and why**

| Item | Why |
|---|---|
| Where the settings file is (`MES_CONFIG_DIRECTORY`, default `ProgramData\Sudarshan\MES\config`) | The services need it to find the file. |
| `ASPNETCORE_URLS` (installer, launch profile) | Optional: it still wins over the manager. The manager holds the normal listening addresses (`Hosting:Urls:*`), read by each application at start, so ports are no longer fixed anywhere else. |
| `ASPNETCORE_ENVIRONMENT`, `Database:SkipInitialization`, `Database:InitializeAndExit` | Set per process by the installer (the portal must not create tables; a shared value would stop the API too). |
| `ConfigurationManager:AllowRemoteAccess` | Decides who may open the manager. |
| Per-category `Logging` levels | A developer tool; the manager sets the default level. |
| The key ring of the settings file (`config\keys`) | It decrypts the secrets, so it cannot be inside what it protects. |
| Hard-coded fallbacks such as `http://localhost:5103` for the portal's Global Process Manager link | Only used when nothing is configured; the setting overrides it. |

## SQL Server

Both databases (production PDS and history ODS) can be PostgreSQL or Microsoft SQL Server (one product for both).
Choose **SqlServer** under Database connections; server may be `host`, `host\instance` or `host,port`; tick *Use Windows
sign-in* to connect with the service account. Verified in the cloud on SQL Server 2022 (Linux): the migrations of both
databases, all 100 integration tests, the API started only from the manager's settings file, the portal sign-in, and the
manager's Test buttons (`SqlServerConnectionTests` run when `MES_TEST_SQLSERVER_*` are set). To run the integration tests
on SQL Server yourself: `MES_TEST_PROVIDER=SqlServer MES_TEST_CONNECTIONSTRING="Server=localhost;User Id=sa;Password=...;TrustServerCertificate=true"`
(the tests create and drop their own databases). Not verified: your own SQL Server edition and Windows sign-in; press the
Test buttons on your laptop first.

## How the settings reach the services

The manager writes one file, `mes-configuration.json`, in the configuration directory:

* Windows: `C:\ProgramData\Sudarshan\MES\config`; Linux installer: `/var/lib/sudarashan-mes/config`;
  anywhere: set the environment variable `MES_CONFIG_DIRECTORY` (the same value for every service and the manager).
* The MES API, portal, Process Builder, Global Process Manager and edge gateway add this file to their configuration at start
  (`builder.Configuration.AddMesSharedConfiguration()`). Order of precedence, lowest to highest:
  `appsettings.json`, user secrets, **the settings file**, environment variables, command line. So a value saved here replaces
  `appsettings.json`, and an operator can still force a value with an environment variable.
* The connection strings are built from the separate database fields and given to the applications as
  `ConnectionStrings:Mes` and `ConnectionStrings:MesArchive`.
* Most settings are read at start: restart the services after saving (each field says **Restart needed**).
* If the directory does not exist the applications ignore the file; create it by saving once in the manager and restart.

## Secrets

* Passwords, keys and tokens (field kind *Secret*) are stored as `enc:v1:` text, encrypted with ASP.NET Core Data
  Protection (part of .NET, no third-party software). The key ring is in `config/keys`; on Windows it is itself protected
  with DPAPI for the machine, on Linux the directory is private to its owner.
* A secret is never shown again, never sent to the browser, never written to the change log (it only says *changed*) and
  is removed from any error text of a test.
* If the keys are lost (for example the directory is copied to another computer) the stored secrets cannot be read: the
  manager says so and you type them again.
* Back up the `config` directory as a whole (file and keys together), restrict it to administrators and the service accounts.

## Access

The manager changes passwords and addresses of the whole system, so it answers **only requests from the computer it runs
on** (`ConfigurationManager:AllowRemoteAccess` = false). It has no sign-in of its own: to open it to other computers, set
that option to true and put it behind your own authentication (for example a reverse proxy with sign-in). Changes are
logged with the Windows or Linux user name of the process that saved.

## Known gaps

* No sign-in or role check inside the manager (protected by local-only access).
* Settings still read only from `appsettings.json` or user secrets (nothing here) stay there; the catalog lists only the
  ones the product reads today. Add a setting to the catalog when a module starts reading a new key.
* Changes need a restart; no push of new values into running services.
* No custom (user-defined) database connections or per-site overlays; no export/import of the file between computers
  (the secrets are tied to the keys of the computer).
* Not walked through in a browser on Windows; installer additions (`install.ps1`, `install.sh`) untested.
