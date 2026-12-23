# MES.Automotive: Automotive industry package (Phase 8)

**Status: PARTIAL (in development).**

* **FMEA** (`FmeaStudy`, `FmeaLine`): design and process FMEA. RPN and an action priority per line (`FmeaRisk`: a plant
  rule, not the AIAG-VDA table; replace `FmeaRisk.PriorityOf` if the customer requires that table). Actions are planned
  and completed with new ratings; a study is released (`automotive.approve`) only when every high-priority line has an action.
* **PPAP** (`PpapSubmission`, `PpapElement`): the 18 elements, required ones by submission level (`PpapRequirements`),
  FMEA elements linked to released studies, submission, and the customer decision by a different person.

Permissions: `automotive.read`, `automotive.manage`, `automotive.approve`. API: `/api/v1/automotive/fmea` and `/ppap`.

Not yet: APQP, control plans, MSA, customer-specific requirements, IMDS, SPC link.
