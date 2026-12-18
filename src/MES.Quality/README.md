# MES.Quality: Quality management

**Status: PARTIAL (roadmap Phase 7, in development). Not production-ready.**

Quality management system (QMS) of SUDARASHAN-MES:

- Defect code catalog and sampling plans (full, fixed, percentage, lot-size table).
- Versioned inspection plans per material and inspection type (incoming, in-process, final), released by a second person.
- Inspection lots created automatically for quarantined receipts and produced lots, with results, verdicts and the usage
  decision that releases or rejects the material lot.
- Routing checkpoint results on order operations and the quality gate that blocks completion
  (`IOperationQualityGate`, called by the shop floor service).
- Nonconformances with disposition, and CAPA worked through the eight disciplines (8D).
- SPC (I-MR, X̄-R, X̄-S, p-chart, run rules, capability) and a quality dashboard.
- Housekeeping that moves old measurements to the historical database (ODS); runs in the API host only
  (`Quality:RunHousekeeping`).

The domain model is in `src/MES.Domain/Quality`, the hooks used by other modules in
`src/MES.Application/Abstractions/IQualityIntegration.cs`.

Not yet: maintenance, calibration, tool management, workforce qualification (Phase 7b), switching rules, certificates of
analysis, quality cost.
