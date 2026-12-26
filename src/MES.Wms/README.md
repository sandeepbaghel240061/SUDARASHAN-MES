# MES.Wms

Warehouse management on top of the inventory ledger (`MES.Warehouse`). The idea comes from the receiving, putaway,
picking, replenishment and counting areas of warehouse management systems; design, names and rules are our own.

- **Receiving**: announce a delivery with lines, receive line by line (lot, expiry, serials). Over-delivery is limited by the
  setting `wms.receiving.overdelivery.percent` (plant or global, default 0).
- **Putaway**: every receipt creates a putaway task from the receiving location to a suggested place (putaway rules, then a
  place that already holds the material, then the first free bin or shelf). The worker may confirm another place.
- **Picking**: pick list for a production order; stock is allocated earliest expiry first from storage places to line-side;
  stock already promised to other tasks is not offered twice.
- **Replenishment**: minimum and maximum per material and location; a run creates tasks to fill up.
- **Cycle counting**: snapshot, blind count, tolerance, review, posting by a second person as adjustments.

Completing a task posts a transfer in the inventory ledger. Not yet: wave picking by route, handheld scanning, label
printing, cross-dock.
