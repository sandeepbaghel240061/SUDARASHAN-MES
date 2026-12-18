# MES.Traceability: Traceability and genealogy

**Status: IN DEVELOPMENT (roadmap Phase 6). Not production-ready.**

Answers "what went into this lot or serial number?" (backward) and "where did it go?" (forward), using the genealogy
links that the inventory module writes when material is consumed by a production order and output is received.

| File | What it does |
|---|---|
| `GenealogyTracer.cs` | Builds backward and forward trees (lot / serial → order → lots / serials), marks repeated nodes, stops at 25 levels or 2,000 nodes. |
| `DatabaseGenealogySource.cs` | Reads links, lots, serial numbers and orders for the tracer. |
| `TraceabilityService.cs` | Search by lot, serial or order number; trace; order genealogy; recall analysis (orders, lots and serial numbers reached forward, with stock); block every affected lot and serial number in one step. |

Permissions: `traceability.read`; blocking affected items also needs `inventory.release`.

Known limits (not yet built): genealogy is per order (each produced item is linked to everything the order consumed),
not serial-to-serial per assembly step; customer shipments are not traced (no shipping yet); quality inspection results
are not shown in the trace (Phase 7).
