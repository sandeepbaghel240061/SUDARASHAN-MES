# MES.PerformanceTests: load test runner

A console program that puts load on a **running** SUDARASHAN-MES API over HTTP and reports speed and errors. It has no
reference to the application code, so the same tool tests a laptop, a server or a Kubernetes cluster.

```bash
export MES_PERF_PASSWORD='the admin password of the TEST system'
dotnet run --project tests/MES.PerformanceTests -c Release -- \
  --base-url http://localhost:8081 --concurrency 25 --duration 60 --output result.json
```

Run it against a test system, not production: the report and edge-upload scenarios write data (edge-upload writes machine
history), and login is limited by the API's sign-in rate limit.

## Scenarios

| Name | What it does | Needs |
|---|---|---|
| `health` | `GET /health` | nothing |
| `login` | `POST /api/v1/auth/login`. Not run by default. Raise `Security:LoginRateLimitPerMinute` on the test system first. | password |
| `read-mix` | five reads a portal user makes: profile, organization tree, report datasets, analytics metrics, saved reports | password |
| `report` | plain report over production orders (1000 rows) and its CSV export | password |
| `edge-upload` | 50 numeric tag values per request, as an edge gateway sends them | `--gateway-key` of a gateway that has numeric tags (create a test gateway in the portal) |

A scenario that lacks what it needs is skipped and listed as skipped. The run fails (exit code 1) when nothing ran.

## Options

`--base-url`, `--user`, `--password` (prefer `MES_PERF_PASSWORD`), `--gateway-key` (`MES_PERF_GATEWAY_KEY`), `--scenarios a,b`,
`--concurrency` (virtual users, default 10), `--duration` seconds per scenario (30), `--warm-up` seconds (3, not recorded),
`--max-p95-ms` (500, 0 = off), `--max-error-percent` (1), `--output file.json`. `--help` lists them.

Exit code 0: limits held. 1: a limit was broken, or nothing ran. 2: wrong usage.

## Reading the result

`req/s` counts requests, not iterations (read-mix sends five requests per iteration). `p95` is the time within which 95 % of
requests finished. Requests cut off at the end of the run are not counted. The runner measures the system including the
network between the two machines: run it from a machine on the plant network to measure what users experience, and from the
server itself to measure the server.

## What is not covered

Blazor Server circuits (portal screens) are not load tested, only the API. There is no soak scheduler: start a long run
(`--duration 28800`) yourself and watch memory on the server. Test acceptance values are in `documentation/Validation`.
