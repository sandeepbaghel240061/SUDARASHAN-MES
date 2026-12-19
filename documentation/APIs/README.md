# REST API

Base path: `/api/v1`. The full, always-current contract is the OpenAPI document at `/openapi/v1.json`;
Swagger UI is at `/swagger` when `Swagger:Enabled` is `true` (on in Development).

## Authentication

```http
POST /api/v1/auth/login        { "userName": "admin", "password": "...", "mfaCode": null }
→ { "accessToken": "...", "refreshToken": "...", "mustChangePassword": true, ... }
```

Send `Authorization: Bearer <accessToken>`. Refresh with `POST /auth/refresh`, end the session with `POST /auth/logout`.
Other endpoints: `GET /auth/me`, `POST /auth/change-password`, `POST /auth/mfa/setup|enable|disable`.

## Resources

| Area | Endpoints |
|---|---|
| Organization | `GET /organization/tree`, `GET|POST /organization/{level}`, `GET|PUT|DELETE /organization/{level}/{id}`, `POST .../activate|deactivate`. Levels: companies, business-units, plants, factories, departments, production-areas, production-lines, work-centers, workstations, machines, warehouses, storage-locations |
| Configuration | `/configuration/parameters` (+ `/resolve?key=&scope=&scopeId=`), `/configuration/shifts` (+ `/current?plantId=&at=`), `/configuration/calendars` (+ exceptions) |
| Master data | `/master-data/units` (+ `/convert`), `/unit-conversions`, `/product-families`, `/products` (+ revisions submit / approve / reject / obsolete, variants), `/materials` (+ status, CSV `/export` and `/import`), `/suppliers`, `/customers`, `/operators`, `/tools`, `/operations` |
| Engineering: BOM | `/engineering/boms` (+ `/{id}/active`, `/{id}/derive-mbom`, `/{id}/explode`, `/compare?left=&right=`), `/engineering/boms/{id}/revisions` (+ `/{revisionId}`, `/validation`, `/submit`, `/approve`, `/reject`, `/obsolete`, `/items`, `/items/reorder`, `/items/{itemId}/substitutes`), `/engineering/materials` (component search), `/engineering/materials/{id}/where-used?multiLevel=&includeHistory=` |
| Engineering: routing | `/engineering/routings` (+ `/select`, `/{id}/active`), `/engineering/routings/{id}/revisions` (+ `/{revisionId}`, `/submit`, `/approve`, `/reject`, `/obsolete`, `/schedule?quantity=`, `/operations` with `/tools` and `/checkpoints`, `/links`) |
| Engineering: change orders | `/engineering/change-orders` (+ `/notices`, `/available-revisions?search=`, `/{id}/items`, `/{id}/approval-steps`, `/{id}/submit`, `/approve`, `/reject`, `/return`, `/implement`, `/cancel`) |
| Engineering: equipment and resources | `/engineering/equipment` (+ `/{id}/status`), `/engineering/resources` (+ `/{id}/active`), `/engineering/lookups/{kind}?parentId=` |
| Production: orders | `/production/orders?status=&plantId=&productId=&openOnly=` (+ `/source?productId=&plantId=&variantId=&lineId=&quantity=&at=`), `/production/orders/{id}` (+ `/planning`, `/release`, `/hold`, `/resume`, `/cancel`, `/split`, `/merge`, `/complete`, `/close`, `/rework-orders`, `/confirmations/{confirmationId}/reverse`, `/components/{componentId}/consumption`) |
| Production: shop floor | `/production/work-centers?plantId=`, `/production/operators?plantId=`, `/production/work-centers/{id}/dispatch-list?includePending=`, `/production/work-centers/{id}/sequence`, `/production/operations/{operationId}` (+ `/dispatch`, `/start`, `/pause`, `/resume`, `/confirm`, `/complete`) |
| Production: scheduling and monitoring | `POST /production/schedule/preview`, `POST /production/schedule/apply`, `/production/overview?plantId=`, `/production/wip?plantId=`, `/production/history?from=&to=&workCenterId=&orderId=&productId=` |
| Quality: setup and plans | `/quality/defect-codes` (+ `/{id}/active`), `/quality/sampling-plans` (+ `/{id}/active`, `/{id}/sample?lotQuantity=`), `/quality/plans?materialId=&inspectionType=&status=` (+ `/{id}`, `/{id}/characteristics`, `/{id}/release`, `/{id}/new-version`, `/{id}/obsolete`) |
| Quality: inspections | `/quality/inspections?status=&inspectionType=&materialId=&materialLotId=&productionOrderId=&openOnly=` (+ `/{id}`, `/by-lot/{lotId}`, `/{id}/results/{resultId}/measurements`, `/attribute`, `/reset`, `/{id}/decision`, `/{id}/cancel`), `/production/operations/{id}/checkpoints` (GET, POST) |
| Quality: nonconformances and CAPA | `/quality/nonconformances` (+ `/{id}/disposition`, `/capa`, `/close`, `/cancel`), `/quality/capa` (+ `/{id}/root-causes`, `/actions`, `/start-actions`, `/request-verification`, `/verify`, `/cancel`) |
| Quality: analysis | `/quality/spc/characteristics?search=`, `/quality/spc?inspectionCharacteristicId=&qualityCheckpointId=&subgroupSize=&fromUtc=&toUtc=`, `/quality/dashboard?periodDays=` |
| Maintenance: plans and work orders | `/maintenance/plans?equipmentId=&toolId=&type=&dueOnly=` (+ `/{id}`, `/{id}/active`, `/{id}/reschedule`, `/{id}/meter-readings`, `/{id}/work-orders`, `/generate-due`), `/maintenance/work-orders?status=&type=&equipmentId=&toolId=&technician=&openOnly=&overdueOnly=` (+ `/{id}`, `/assign`, `/start`, `/hold`, `/resume`, `/tasks`, `/tasks/{taskId}/record`, `/spare-parts`, `/spare-parts/use`, `/labor`, `/complete`, `/close`, `/reopen`, `/cancel`) |
| Maintenance: calibration and tools | `/maintenance/calibrations?equipmentId=&toolId=&result=` (+ `/due?horizonDays=`, `/{id}`, `/{id}/impact`, `/equipment/{equipmentId}/interval`), `/maintenance/tools?problemsOnly=&torqueToolsOnly=` (+ `/validate?code=`, `/{id}`, `/{id}/history`, `/{id}/management`, `/{id}/assign`, `/{id}/reset-life`) |
| Maintenance: assets | `/maintenance/dashboard`, `/maintenance/equipment?search=` (+ `/{id}/history?fromUtc=&toUtc=`, `/{id}/retire`), `/maintenance/reliability?fromUtc=&toUtc=` |
| Workforce | `/workforce/skills` (+ `/{id}`, `/{id}/active`), `/workforce/qualifications?operatorId=&skillId=&activeOnly=&expiringWithinDays=` (+ `/{id}/revoke`), `/workforce/skill-matrix`, `/workforce/labor?fromUtc=&toUtc=`, `/workforce/check?operatorId=&skillCode=&workCenterId=` |
| Processes: designer | `/processes/activities`, `/processes/functions`, `POST /processes/expressions/check`, `POST /processes/validate`, `POST /processes/simulate` (breakpoints, step by step; send the returned `session` back to continue), `/processes/definitions` (+ `/{code}`, `/{code}/active`, `/{code}/graph?version=`, `/{code}/validation`, `/{code}/draft`, `/{code}/versions/{n}/release`, `/rollback`, `/retire`, `/{code}/triggers`), `/processes/triggers/{id}` (+ `/active`) |
| Processes: runtime | `/processes/instances?processCode=&status=&businessKey=` (+ `/{id}`, `/{id}/cancel`, `/suspend`, `/resume`), `/processes/tasks?mineOnly=&status=&kind=` (+ `/{id}/decision`, `/{id}/input`), `POST /processes/events`, `/processes/dashboard` |
| Business rules | `/rules/trigger-points`, `/rules?triggerPoint=&status=` (+ `/{code}`, `/{code}/activate`, `/deactivate`), `POST /rules/test`, `/rules/evaluations?ruleCode=&triggerPoint=` |
| Users and roles | `/users` (+ activate, deactivate, unlock, reset-password, reset-mfa, roles), `/users/login-history`, `/users/sessions` (+ revoke), `/roles` (+ permissions), `/permissions` |
| Audit | `GET /audit?entityType=&entityId=&userName=&action=&from=&to=`, `GET /audit/entity-types` |
| System | `GET /system/modules`, `GET /system/dashboard`, `GET /health` (anonymous) |

## Errors

Errors use RFC 7807 problem details with a `correlationId`:
400 validation, 401 not signed in, 403 missing permission, 404 not found, 409 duplicate or concurrent change, 422 business rule.
Updates must send the `version` from the last read; a stale version returns 409.
