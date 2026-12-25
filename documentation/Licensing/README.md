# Licensing

SUDARASHAN-MES is licensed by a signed licence file. Two applications take part:

| Application | Who uses it | What it does |
|---|---|---|
| **Licence Creator** (`MES.LicenceCreator`, port 5105) | The supplier | Creates the authority key pair, keeps customers, signs licences, keeps a register of every licence issued. |
| **Configuration Manager** (`MES.ConfigurationManager`, port 5104), page *Licence* | The customer's administrator | Trusts the supplier's public key (once), loads licence files, shows what the licence allows. |

The API, the portal and the other services only read the licence; they enforce it.

## How a licence is protected

* A licence is a JSON file (`.meslicence`): the licence content (customer, modules, limits, dates) and an **ECDSA P-256 / SHA-256 signature** made with the supplier's **private key**.
* The private key exists only in the Licence Creator's folder (default `%LOCALAPPDATA%\Sudarshan\LicenceCreator\authority`, or `MES_LICENCE_CREATOR_DIRECTORY`), **encrypted with a passphrase** (PKCS#8, AES-256, PBKDF2 600,000 rounds). It is never in the repository and never in any MES application. `.gitignore` blocks the usual file names as a safety net.
* The MES applications contain only verification code and the **public key**. They can check a licence but cannot make one.
* The public key is trusted once per installation (Configuration Manager, *Licence* page). After that it cannot be replaced from the screen, so nobody can swap in their own authority; to change it an administrator deletes `licence/authority-public-key.pem` on the server. A release build can contain the public key (`src/MES.Licensing/Authority/licence-authority.pem`); then no key file is needed and none is accepted.
* Everything uses the .NET class library; no third-party software.

Honest limit: this stops customers from editing or forging licences. A person with full control of the server and the program files could still patch the program; that is a contract matter, not something a licence file can prevent.

## What a licence contains

* Customer (code, name, contact), licence number, type (Production, Evaluation, Development).
* Valid from, valid until (empty = no end date) and **grace days**.
* Licensed **modules** (see the list below). Platform (sign-in, users, roles, audit, configuration), Organization, Master data and Reason codes are always included.
* Limits: **active users, plants, machines** (empty = unlimited).
* Optional **installation id**: the licence then works only on that installation (the id is shown in the Configuration Manager).

Modules: Engineering, Production, Inventory and traceability, Kitting, Serialization, Rework, Shipping, Recipes and batches, Product projects, Quality, Supplier quality, Document control, Electronic manufacturing records, 3D models and defects, Maintenance, Workforce, Energy, Machine integration and Andon, Process Builder/workflow/rules/custom items, ERP and external integration, Global Process Manager, Reporting, Analytics, and the Automotive, Pharmaceutical and Electronics packages.

## What happens when

| Situation | Behaviour |
|---|---|
| Valid licence | Licensed modules work; the others answer 403 `licence.feature_not_licensed` and the portal shows a notice. |
| Ends within 30 days | Works, with a warning banner. |
| Ended, inside the grace days | Works, with a warning banner. |
| Ended, grace over | **Read only.** Data can be read, exported and reported. Changes are refused (403 `licence.read_only`). Nothing is deleted or hidden. Sign-in, the licence page/endpoints and machine gateway uploads (`/api/v1/edge`) keep working, so nobody is locked out and no machine data is lost. Loading a new licence ends the read-only mode within seconds, without a restart. |
| No licence | **Trial** for 60 days from the first start: every module, up to 25 users, 3 plants, 25 machines. Then read only, as above. The trial start is stored and cannot be restarted by deleting the licence. |
| Licence refused (damaged, signed by another authority, for another installation, not started) | It is not used; the reason is shown; the trial rules apply. A refused licence never replaces a working one when loading. |
| Development environment (`ASPNETCORE_ENVIRONMENT=Development`) without licence | **Development mode**: every module, no limits, banner says not for production. The laptop is never locked. |
| Limit reached | Adding another active user, plant or machine (also reactivating one) is refused with `licence.limit_users`, `licence.limit_plants` or `licence.limit_machines`. Existing data is untouched. |

## Where it is enforced

* **API**: a middleware in front of every `/api/v1` request checks the module and the read-only mode. A test lists every route of the API and fails if one belongs to no module, so a new endpoint cannot be forgotten.
* **Database writes (API and portal)**: with an ended licence, a signed-in person's changes to business data are refused at the database context, which both the API and the portal use. Security records (sessions, sign-in attempts, audit), user and role administration and machine gateway data stay writable. Start-up, migrations and background work are not affected.
* **Counted limits**: checked inside the user and organization services, so the portal and the API behave the same.
* **Portal**: a banner above every screen, a *Licence* page, and a notice instead of the screen for a module that is not licensed. (The menu still lists unlicensed modules.)
* **Process Builder and Global Process Manager** call the API, so they are covered by the API checks.
* Responses carry the headers `X-Mes-Licence` (state) and `X-Mes-Licence-Warning`.

## Files

Licence files live in the `licence` folder of the shared configuration directory (`%ProgramData%\Sudarshan\MES\config\licence`, or `MES_CONFIG_DIRECTORY`): `current.meslicence`, `authority-public-key.pem`, `installation-id.txt`, `trial-started.txt` and `history\` (every licence ever loaded). Every service reads them again every 15 seconds. In Docker and Kubernetes the configuration directory must be a volume shared by the services.

## Typical work

1. Supplier, once: start the Licence Creator, *Authority key*, create the key pair; back up the private key file; keep the passphrase.
2. Supplier, per customer: *Customers*, add; *New licence*, choose modules, limits and dates, issue, send the file (and, the first time, `licence-authority.pem`).
3. Customer: Configuration Manager, *Licence*, paste the public key (first time), load the licence file. Check the fingerprint with the supplier.
4. Renewal or extra module: issue a new licence with the same customer; the customer loads it. The old one stays in the history.
5. To tie a licence to one installation: the customer sends the installation id; the supplier types it into the new licence.

Run the Licence Creator on the supplier's computer: `dotnet run --project src/MES.LicenceCreator` (http://localhost:5105). It answers only requests from the same computer.

## Not done yet

* Licences cannot be revoked remotely (the installations are offline by design); an ended date is the control.
* The portal menu does not hide unlicensed modules yet.
* Usage figures against the limits are not shown on the Licence pages.
* No per-module limits other than users, plants and machines.
* The Licence Creator has no sign-in (local computer only) and has not been tested on Windows.
