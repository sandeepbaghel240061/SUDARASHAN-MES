# MES.Production: Production execution

**Status: IN DEVELOPMENT (roadmap Phase 4). Not production-ready.**

Application services for production execution. Domain logic lives in `src/MES.Domain/Production`, persistence
configuration in `src/MES.Infrastructure/Persistence/Configurations/ProductionConfigurations.cs` (schema
`production`), endpoints in `src/MES.API/Endpoints/ProductionEndpoints.cs` and screens in
`src/MES.Web/Components/Pages/Production`.

| Service | Responsibility |
|---|---|
| `IProductionOrderService` | Create orders from released routings and BOMs, planning changes, release, hold, resume, cancel, split, merge, complete (also short), close, rework orders |
| `IShopFloorService` | Dispatch lists, machine and operator allocation, sequencing, start / pause / resume / confirm / complete operations, reversals, manual consumption |
| `ISchedulingService` | Finite and infinite capacity scheduling over the plant's shift calendar; preview (simulation) and apply |
| `IProductionMonitoringService` | Overview counters, WIP per work center, production history |

Terms: a **production order** is the manufacturing order; a **batch order** is an order in Batch or Process mode
(batch number required); a **work order** is one operation of an order dispatched to a work center; a **rework
order** repairs units reported as rework, using a rework routing.

Manufacturing modes: Discrete and Repetitive (whole units), Batch, Process and Hybrid (fractional quantities).

Permissions: `production.read`, `production.plan`, `production.execute`, `production.supervise`.

Stock (Phase 6): when the inventory module is registered, backflushed consumption can post stock from line-side
locations (plant parameter `inventory.backflush.mode` = `PostStock`; default `RecordOnly` records it on the order only),
and a confirmation is refused when line-side stock is short. Issues, returns and output receipts are in MES.Warehouse.

Known limits (not yet built): tool availability and operator qualification checks (Phase 7); milestone (reporting-point)
auto-confirmation of preceding operations; phantom components are not exploded into the order; repetitive
production is reported per order, not per period/rate schedule; the scheduler is a constructive forward
heuristic (no optimisation, no backward scheduling, breaks taken off the end of each shift); ERP order (Phase 9 adds inbound orders and outbound status)
synchronisation (Phase 9); live push to the operator screen uses periodic refresh, not SignalR events.
