# MES.Engineering: Product engineering (BOM, routing, ECO)

**Status: IN DEVELOPMENT (roadmap Phase 2). Not production-ready.**

Application services for product engineering. Domain logic lives in `src/MES.Domain/Engineering`, persistence
configuration in `src/MES.Infrastructure/Persistence/Configurations/EngineeringConfigurations.cs`, endpoints in
`src/MES.API/Endpoints/EngineeringEndpoints.cs` and screens in `src/MES.Web/Components/Pages/Engineering`.

| Service | Responsibility |
|---|---|
| `IBomService` | BOM headers, revisions, items, substitutes, explosion, validation, comparison, where-used, MBOM derivation |
| `IRoutingService` | Routings, revisions, operations, tools, quality checkpoints, precedence links, lead time, routing selection |
| `IChangeOrderService` | ECO lifecycle, approval steps, implementation and change notices |
| `IResourceService` | Equipment and manufacturing resources, lookups for the portal |

Permissions: `engineering.read`, `engineering.manage` (create and edit, submit), `engineering.approve` (release
revisions, decide and implement change orders).

Known limits: material availability is not checked (needs Phase 6 inventory); no cost roll-up; no PLM / CAD import;
no document attachments; resources are not yet used for capacity planning.

See `documentation/Architecture/README.md` for the roadmap and the order in which modules will be built.
