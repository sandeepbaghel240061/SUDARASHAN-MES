# Kubernetes deployment

Kustomize manifests for running SUDARASHAN-MES on Kubernetes 1.27 or newer. Manifests are checked with
`kubectl kustomize`; they have not been applied to a live cluster yet (no cluster was available when they were written).

## What runs

| Workload | Replicas | Notes |
|---|---|---|
| `mes-api` | 2 to 8 (autoscaled) | REST API, SignalR hub, edge gateway endpoints. Stateless. Background housekeeping **off**. |
| `mes-worker` | exactly 1 | Same image as the API, no service. Runs all housekeeping (Andon escalation, archiving to the history database, outbound integration messages, process timers). `Recreate` strategy keeps it at one. |
| `mes-web` | 2 to 6 (autoscaled) | Blazor Server portal. Cookie affinity on the ingress; cookie keys on a shared `ReadWriteMany` volume. |
| `mes-processbuilder` | 1 | Process Builder, no database, calls `mes-api`. |
| `mes-initialize` (job) | once per release | Runs migrations and seed data with `Database__InitializeAndExit=true`, then the others start with `Database__SkipInitialization=true`. |
| `mes-analytics` (optional) | 1 | Python forecasting service. Add `analytics.yaml` to the kustomization. |

The databases are not part of the base. Production uses a managed or operator-run PostgreSQL (or SQL Server with
`Database__Provider=SqlServer`): the **live** database in `ConnectionStrings__Mes` and the **history** database in
`ConnectionStrings__MesArchive`. The `development` overlay adds a single PostgreSQL pod for demonstrations.

## Build and push the images

```bash
docker build -f deployment/Docker/api.Dockerfile            -t registry.example.com/sudarashan-mes/api:1.0.0 .
docker build -f deployment/Docker/web.Dockerfile            -t registry.example.com/sudarashan-mes/web:1.0.0 .
docker build -f deployment/Docker/processbuilder.Dockerfile -t registry.example.com/sudarashan-mes/processbuilder:1.0.0 .
docker build -t registry.example.com/sudarashan-mes/analytics:1.0.0 services/python-analytics   # optional
```

## Deploy

1. Edit `overlays/production/kustomization.yaml` (registry and tag) and `overlays/production/ingress-hosts.yaml` (host names).
2. Create the namespace and the secrets (see `base/secret.example.yaml`; never commit real values).
3. `./deploy.sh overlays/production`: runs the initialize job, applies everything, waits for the rollouts.
4. Sign in as `admin` with the `Seed__AdminPassword` you set; the portal makes you change it.
5. Run the performance tests against the API address (see `tests/MES.PerformanceTests/README.md`).

Development: `./deploy.sh overlays/development` (after creating the `mes-postgres` and `mes-secrets` secrets, see the comment in that overlay).

## Things to know

- **Blazor Server and scaling.** Each user has a live connection to one pod. The ingress uses cookie affinity and a 1 hour
  WebSocket timeout (ingress-nginx annotations; other controllers need equivalents). Scaling down ends the sessions on the removed
  pod, so the autoscaler removes at most one portal pod per five minutes. Users reconnect on their own.
- **Cookie keys.** `DataProtection__KeysDirectory` points at the shared volume. Without it each pod would have its own keys and
  users would be signed out whenever the load balancer switched pods. If your cluster has no `ReadWriteMany` storage class,
  run one portal pod (set `replicas: 1`, access mode `ReadWriteOnce`), as the development overlay does.
- **Edge gateways** run on the shop floor, not in the cluster. They call `https://<api host>/api/v1/edge/*` with their gateway key.
  They buffer data when the cluster is not reachable.
- **Upgrades.** `deploy.sh` replaces the finished initialize job (jobs cannot be edited) and applies migrations before the new
  pods start. The API rolls with `maxUnavailable: 0`. Take a database backup first.
- **Network policies** deny all other traffic into the namespace. They need a CNI that enforces them, and the ingress controller
  namespace label in `base/network-policy.yaml` must match yours.
- **Not included:** certificates (use cert-manager or create `mes-tls`), a backup schedule for the databases, Prometheus scraping
  (the API exports OpenTelemetry to `OpenTelemetry__OtlpEndpoint` when set), and secret management with an external vault.
