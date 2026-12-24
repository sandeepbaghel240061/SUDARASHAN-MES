# Global Process Manager (MES.Deployment)

Moves process definitions and business rules from one installation or environment to another in a controlled way:
design in development, package, approve, deploy to test and production sites, and roll back if needed.
Schema `gpm` (live data, PDS). Permissions `gpm.read`, `gpm.design`, `gpm.generate`, `gpm.deploy`, `gpm.approve`, `gpm.manage`.
API: `/api/v1/deployment`. The screens live in the separate application `src/MES.GlobalProcessManager` (http://localhost:5103); the old portal address `/deployment` redirects there.

## Concepts
- **Environment**: a named target (the local one is created automatically from `Deployment:SiteCode`). Remote ones have a URL and a secret name.
- **Project**: a table of contents of items (process definitions, business rules) with their requirements. Dependencies are found automatically.
- **Package**: a frozen, checksummed snapshot of project items (format `sudarashan-gpm-package/1`, JSON + SHA-256). Generated as Everything, LatestChanges, AllChanges or FromSelection.
- **Action**: deploy, redeploy, send, mark as deployed, rollback. Can require approval (different person, password re-entry) or be scheduled.
- **Landscape**: which build each environment holds, plus notifications sent back to the primary site.

## Safety rules
- Local changes on the target are never overwritten unless the person explicitly chooses to (content hash in `DeployedItem`).
- An older item never replaces a newer one unless explicitly allowed.
- Rollback restores each item's previous state; a process created by a deployment is switched off, not deleted.
- A changed package file fails its checksum and is refused. Imported projects are read-only.

## Configuration
`Deployment:SiteCode`, `Deployment:SiteName`, `Deployment:RunHousekeeping`, `Deployment:HousekeepingIntervalSeconds`,
`Deployment:NotificationRetentionDays`, `Deployment:MaximumPackageMegabytes`, and one secret per remote system under
`Deployment:Secrets:<name>` (server configuration only, never in the repository).

## Gaps
Only two item kinds; no source-repository versioning; no ODS archiving of old actions; no command-line tool; no package deletion;
no reason codes on deployments; SQL Server migration not applied; pages not browser-walked; real two-site transport untested.
