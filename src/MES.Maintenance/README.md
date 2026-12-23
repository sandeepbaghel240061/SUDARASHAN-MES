# MES.Maintenance: Maintenance, calibration and tool management

**Status: Partial (roadmap Phase 7b). In development, not production-ready.**

| Service | What it does |
|---|---|
| `IMaintenancePlanService` | Preventive, predictive, inspection and calibration plans (calendar, usage or both), meter readings, due work order generation. |
| `IMaintenanceWorkOrderService` | Work order life cycle: breakdown reports (also from Andon calls), assignment, checklist, labor, spare parts issued through `ISparePartStock`, completion, closure by a second person. |
| `ICalibrationService` | Calibration records with as-found / as-left points, due list, equipment intervals, out-of-tolerance impact on production. |
| `IToolManagementService` | Tool life, torque range, calibration interval, mounting, reset after regrind, scan validation, usage history (live and ODS). |
| `IEquipmentMaintenanceService` | Equipment maintenance state, asset history, MTBF / MTTR / availability, retirement, dashboard. |

Production integration (`MaintenanceProductionIntegration.cs`): an `IOperationReadinessCheck` that refuses to start an
operation when its equipment or required tools are not usable, and an `IOperationUsageRecorder` that counts tool usage
from production reports.

Housekeeping (`MaintenanceHousekeeping.cs`, API host only, section `Maintenance`): creates work orders of due plans and
moves tool usage older than `LiveToolUsageDays` (180) to the historical database (ODS).
