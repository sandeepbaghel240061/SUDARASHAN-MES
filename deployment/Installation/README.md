# Installation

Three ways to run SUDARASHAN-MES, from simplest to most scalable:

| Way | For | Where |
|---|---|---|
| Docker Compose | Evaluation and development | `docker-compose.yml` in the repository root |
| Installer scripts | One server or PC (Windows services or Linux systemd) | this folder |
| Kubernetes | Several instances, high availability, scale-out | `../Kubernetes` |

## Build the release package

```bash
deployment/Installation/build-release.sh 1.0.0 win-x64      # or linux-x64
```

This publishes the API, the portal and the Process Builder self-contained (the target machine needs no .NET), adds the
installer scripts and the documentation, and writes `artifacts/release/sudarashan-mes-1.0.0-win-x64.zip` (also `.tar.gz`
and a `.sha256` file). Copy the package to the target machine and check the SHA-256 before unpacking.

## Windows (services)

Prerequisites: an empty **live** database (for example `sudarashanPDS`) and, for history archiving, an empty **history**
database (for example `SudarshanODS`), plus a login that may create tables in both. Then, in an elevated PowerShell in the
unpacked package:

```powershell
.\install.ps1 -DatabaseProvider SqlServer `
    -ConnectionString "Server=.;Database=sudarashanPDS;Integrated Security=true;TrustServerCertificate=true" `
    -ArchiveConnectionString "Server=.;Database=SudarshanODS;Integrated Security=true;TrustServerCertificate=true" `
    -AdminPassword (Read-Host -AsSecureString "First administrator password")
```

Add `-WhatIf` to see the steps without doing them. The script installs three services
(`SudarshanMES-Api`, `SudarshanMES-Web`, `SudarshanMES-ProcessBuilder`) under `C:\Program Files\Sudarshan MES`, keeps their settings
and secrets as service environment variables (readable by administrators only, not in a file in the install folder), keeps
the cookie keys and the generated token signing key under `C:\ProgramData\Sudarshan MES`, opens ports 5100 (portal),
5101 (API) and 5102 (Process Builder), starts the API first (it applies the database migrations and creates the first
administrator), then the portal and the Process Builder, and waits for each `/health`.

Upgrade: unpack the new package and run `install.ps1` again with the same parameters. The signing key is reused, so users stay
signed in. Back up the databases first.

Remove: `.\uninstall.ps1` (`-RemoveData` also removes the data folder). The databases are never touched.

## Linux (systemd)

```bash
sudo ./install.sh --provider PostgreSql \
  --connection 'Host=localhost;Database=sudarashan_mes;Username=mes;Password=...' \
  --admin-password-file /root/mes-admin-password.txt
```

`--dry-run` prints every step. Settings go to `/etc/sudarashan-mes/*.env` (mode 0640, root and the service user only),
programs to `/opt/sudarashan-mes`, data to `/var/lib/sudarashan-mes`. Services: `mes-api`, `mes-web`, `mes-processbuilder`.
Remove with `sudo ./uninstall.sh`.

## Check the installation

```powershell
.\validate-installation.ps1 -Password (Read-Host -AsSecureString)
```
```bash
MES_VALIDATE_PASSWORD='...' ./validate-installation.sh
```

The checks (health of all three applications, anonymous calls refused, API contract published, sign-in, four signed-in reads)
are the machine-checked part of the installation qualification in `documentation/Validation`.

## Before real users connect

- Put a TLS-terminating reverse proxy in front (IIS with ARR, nginx, Caddy). The portal needs WebSockets.
- Change the first administrator password (the portal forces it) and create real users and roles.
- Schedule database backups for both databases. Restore a backup once on a spare machine.
- Run the performance tests against the installation (`tests/MES.PerformanceTests`).
- Machines are reached through edge gateways installed on the shop floor (see the Phase 5 documentation).

## Known limits

- The Windows scripts were written on Linux and have not yet been run on Windows; run `-WhatIf` first and report problems.
- There is no graphical installer (MSI). If you need one, wrap `install.ps1` with WiX or Inno Setup.
- The SQL Server migrations have been generated but never run against a real SQL Server by an automated test.
