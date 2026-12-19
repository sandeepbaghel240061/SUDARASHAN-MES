# MES.Warehouse: Material and warehouse management

**Status: IN DEVELOPMENT (roadmap Phase 6). Not production-ready.**

Stock of materials by lot, serial number and storage location, and the material side of production orders.

| File | What it does |
|---|---|
| `InventoryService.cs` | Material and location look-ups, stock list, goods receipt (creates the lot and serial numbers), transfer, stock count (difference posted as an adjustment), scrap, movement history. |
| `LotService.cs` | Lots and serial numbers: list, detail, status changes (Quarantine → Released / Blocked / Rejected, with a reason), expiry date changes. |
| `OrderMaterialService.cs` | Per production order: requirement, consumption and usable stock per component; issue and return; output receipt into a produced lot (number = given, else batch number, else order number) and serial numbers (`{OrderNumber}-0001`). |
| `BackflushStockPosting.cs` | Called by production confirmations and reversals. In `PostStock` mode takes backflushed components from line-side locations of the plant, earliest expiry first, and refuses the confirmation when stock is short. |
| `StockLedger.cs` | The only place that changes stock balances; writes one movement per lot or serial number and the genealogy links of order consumption. |
| `MovementReader.cs` | Reads movements from the production database (PDS) and the historical database (ODS) together. |
| `InventoryHousekeeping.cs` | Background job (API host only, `Inventory:RunHousekeeping`): expires released lots past their expiry date and moves movements older than `Inventory:LiveMovementDays` (90) to the ODS. |

Rules:
- Stock never goes negative. Only Released, unexpired lots are usable; quarantined, blocked, expired and rejected lots stay in stock but cannot be issued or backflushed.
- Movements are never changed or deleted; corrections are new movements (return, count, adjustment). Old movements are moved to the ODS, never deleted without archiving.
- Stock balances, lots, serial numbers and genealogy links stay in the production database (PDS).

Permissions: `inventory.read`, `inventory.move`, `inventory.adjust`, `inventory.release`. Role *StoreKeeper*.

Backflush mode: configuration parameter `inventory.backflush.mode` (`RecordOnly` or `PostStock`) at plant scope, else global.

Known limits (not yet built): reservations and picking lists, cross-plant transfers, shipping to customers, label printing
and barcode scanning, movement reversal (use returns and counts), ERP stock synchronisation (Phase 9).
