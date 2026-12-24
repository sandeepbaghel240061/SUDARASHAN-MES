# MES.Shipping

Packaging and shipping. Handling units (carton, pallet, container) hold serial-numbered units or a plain
quantity and can be packed into a larger unit. A serial number must be in stock, can be in one active unit
only, and cannot be packed or shipped with an open defect. A shipment carries closed top-level units to a
customer; shipping marks the units shipped. `GET /shipping/serials/{serial}/trace` gives carton, pallet and shipment.

API: `/api/v1/shipping`. Permissions: `shipping.read`, `shipping.pack`, `shipping.ship`.
