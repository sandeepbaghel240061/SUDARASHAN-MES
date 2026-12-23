# MES.ElectronicRecords: Electronic manufacturing records (EMR)

**Status: PARTIAL (in development).** Own design, written from the functional description of an electronic
manufacturing records feature (what is collected, who signs, how a report is monitored); it is not a copy of any
product.

## What it does

* **Definitions** (`EmrDefinition`): a *key* (for example WorkOrder + Operation) that identifies a report, *records*
  in a breakdown structure (`1`, `1.1`, `1.2.1`) and typed *fields* (integer, string, decimal, date time, boolean)
  with "may be empty" and "can be corrected" rules. A record can be *exception only* (kept only when the caller says
  it is an exception) and can be linked to a signature definition. A definition can have a retention period. The
  design is **fixed once the first report exists**; make a new definition and retire the old one.
* **Signature definitions** (`EmrSignatureDefinition`): steps with signature class, required role, sequence number,
  *inline* (before production continues) or *delayed* (after), and *blocking* (a delayed signature that must be
  given before the report can be closed). Optionally the sequence is enforced.
* **Reports** (`EmrHeader`, number `EMR-yyyy-nnnnn`): saved records with values checked against the field types,
  annotations, history of corrections. Status Open, Blocked (set by the system while an inline signature is open),
  Completed, Closed (final, sets the keep-until date), Cancelled.
* **Signing**: password again, the role of the signature is required, sequence enforced, a SHA-256 digest of the
  record as signed and the hash of the signature before, so changes show up (`GET .../verify`). Additional
  signatures can be requested on a record. A value correction needs a reason and the password and asks for the
  signatures again.
* **Work lists**: sign-off (all or only what the user may sign) and exceptions. HTML preview (`.../preview`).
* **Production gate**: `GET .../reports/{id}/gate` says whether an inline signature stops production.

Permissions: `emr.read`, `emr.design`, `emr.record`, `emr.sign`, `emr.manage`.
API: `/api/v1/electronic-records/{definitions|signature-definitions|reports}`. Portal: Electronic records.
Schema `emr` (live database). Nothing is ever deleted.

## Not yet

Attachments, PDF report, moving closed reports to the historical database (ODS) after retention, calling records
from the process builder, enforcing the gate inside production order execution, custom report templates, a
regulatory (21 CFR Part 11 / Annex 11) validation of the feature.
