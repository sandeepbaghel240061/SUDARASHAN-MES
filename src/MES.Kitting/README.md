# MES.Kitting

A kit gathers the open BOM components of one production order into pick lines, records what was picked (quantity,
lot, source location) and the staging area, and issues the picked material to the order through the warehouse
module (stock, genealogy, consumption). Serial-controlled components are not part of a kit; backflushed components are staged but not issued with the kit (production consumes them).

API: `/api/v1/kits`. Permissions: `kitting.read`, `kitting.pick`, `kitting.manage`.
