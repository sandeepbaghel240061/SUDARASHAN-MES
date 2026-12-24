# Order management

Production orders (manufacturing, batch and rework orders) with their operations (work orders). Screens are under
**Production → Orders**; the REST API is under `/api/v1/production/orders`.

## Life cycle

Created → Released → In progress → Completed → Closed. An order can also be On hold, Cancelled (also used for an order
merged into another) or **reopened** (Completed → In progress, supervisor right and a reason, not after Closed).
Every change is written to the order history (status history) with who, when and why.

| Action | Right | Endpoint |
| --- | --- | --- |
| Create, change planning, release, split, merge, cancel, reprioritise, reschedule | production.plan | `POST .../{id}/release`, `/priority`, `/reschedule`, `/split`, `/merge`, `/cancel` |
| Hold, resume, complete short, close, reopen, rework order | production.supervise | `POST .../{id}/hold`, `/resume`, `/complete`, `/close`, `/reopen` |
| Several orders at once | production.plan (per order) | `POST .../bulk` (Release, Hold, Resume, Cancel, SetPriority; every order succeeds or fails on its own) |

Each order keeps its own copy (snapshot) of the released routing revision (operations) and BOM revision
(components), so engineering changes do not alter an order that exists.

## Order sources: ERP and MES

Both ways are supported and share the same lists, filters (`source=Mes|Erp`), readiness check, bulk actions and archive.

* **Created in the MES** (`source` Mes): planners create the order; everything is editable, and it can be split and merged.
  Numbers come from the MES sequence (PO-yyyy-nnnn, BO-... for batch, RW-... for rework).
* **From the ERP** (`source` Erp): created only by the inbound ERP flow. The ERP order number is the `externalReference`,
  and the order also gets an MES number from the same sequence, so numbers never clash. Quantity and the dates
  (planned start, due date) belong to the ERP: they change only through the inbound flow, and split, merge and
  reschedule are refused in the MES. The shop floor still sets priority, line, batch, notes, tolerance, and releases,
  holds, cancels and executes the order. An ERP document whose reference matches an order created in the MES is not applied.

## Readiness check before release

`GET .../{id}/readiness` (screen: **Readiness check**) looks at:

* **Material**: open component quantity against free stock of the plant (lots in quarantine, blocked, expired or
  rejected are not free). A shortage is a warning; with `requireMaterial=true` (or *Material shortages block the
  release*) it blocks.
* **Equipment and tools**: the installed checks of Maintenance (equipment down or under maintenance, calibration, tool
  status and life) for the machine planned by each operation. Always blocking. The operator is not checked, because
  the operator is chosen when the operation starts.
* **Engineering**: a newer released routing revision than the one the order copied (information).
* **Dates**: due date passed, schedule ends after the due date, order not scheduled.

`POST .../{id}/release` runs the same check. Blocking findings refuse the release unless a supervisor gives an
`overrideReason`, which is written to the history.

## ERP

Orders from the ERP use the inbound flow of entity type *ProductionOrder* (see the Integration module). For an order
that exists (same ERP order number), changed priority, dates, batch and notes are applied while the order is Created,
Released, On hold or In progress, and the optional field `action` (Release, Hold, Resume, Cancel) with `reason` is
carried out with the rights of the sending account. The standard service account (role IntegrationService) has the
planning right (Release, Cancel) but not the supervisor right (Hold, Resume); give it a role with that right if the
ERP must hold orders. Status changes and confirmations go back to the ERP through the outbound flows.

## Archive (historical database)

The live database (PDS) holds current orders. Closed and cancelled orders older than `Production:ArchiveAfterDays`
(default 90) are copied, with operations, components, confirmations and history, to the historical database
(ODS, table `archive.ProductionOrders`) by the housekeeping job (`Production:RunHousekeeping`, runs in the API host)
or on demand (`POST .../archive/run`, supervisor right). The order row stays in PDS because stock lots, genealogy and
quality records refer to it; it is marked archived (`ArchivedAtUtc`) and no longer appears in the live list unless
`includeArchived=true`. The archive is read with `GET .../archive?search=` and `GET .../archive/{id}`
(screen **Production → Orders → Archive**). Without a historical database (connection string `MesArchive`) nothing is
archived.

## List filters

`GET /api/v1/production/orders` accepts `status`, `plantId`, `productId`, `lineId`, `openOnly`, `overdueOnly`,
`mostUrgentPriority` (1 to 9), `dueFrom`, `dueTo`, `includeArchived` and the usual `search` (number, product, batch,
ERP reference).
