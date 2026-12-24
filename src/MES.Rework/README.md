# MES.Rework

Rework and repair orders. A defective unit (serial number) or quantity is reported, a decision is made
(rework, repair, use as it is, scrap, return to supplier), rework and repair run through numbered steps and end
with a re-inspection. A failed re-inspection starts the next attempt; when the allowed attempts are used up the
product can only be scrapped. Reasons come from the shared reason-code catalog (context ReworkReport).

API: `/api/v1/rework`. Permissions: `rework.read`, `rework.report`, `rework.decide`, `rework.execute`, `rework.reinspect`.
