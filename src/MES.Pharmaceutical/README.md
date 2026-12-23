# MES.Pharmaceutical: Pharmaceutical industry package (Phase 8)

**Status: PARTIAL (in development).**

* **Batch record review** (`BatchRecordReview`): opened for a completed order. Checklist plus exceptions found by the
  system (open nonconformances, inspection lots without usage decision). Release or rejection needs a person who took
  no part in the review and the permission `pharma.release`.
* **Electronic signatures** (`ElectronicSignature`): created only after the user's password is checked again
  (`IPasswordVerifier`). Each carries meaning, signer, time, a digest of the signed content and the previous
  signature's hash, so changes are detected (`GET .../signatures`).

Permissions: `pharma.read`, `pharma.review`, `pharma.release`. API: `/api/v1/pharmaceutical/batch-reviews`.

This is a building block for a validated system, not a validation: a regulated site still needs its own validation
(21 CFR Part 11, EU Annex 11). Not yet: batch record execution, master batch records, deviations, serialization.
