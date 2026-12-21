# MES.Reporting: Reporting engine (Phase 10)

**Status: in development, not production-ready.**

Reports over built-in datasets. A report is a specification (columns, filters, grouping, aggregates, sorting, period); it
never contains SQL and can only use the fields a dataset exposes.

* `IReportDataset` (one class per subject in `Datasets/`): fields, the permission needed to read the subject, and the
  database query for a period. To add a dataset, implement the interface, register it in `DependencyInjection.cs` and
  add a test.
* `ReportEngine` (pure code, unit tested): filters, grouping, aggregates, sorting (empty values last), validation.
* `ReportService`: runs reports, exports CSV, keeps saved definitions (`reporting.ReportDefinitions`). Needs
  `reporting.read` plus the read permission of the dataset; saving needs `reporting.design`; only the owner changes a report.
* API: `/api/v1/reporting/datasets|run|export|saved`. Portal: `/reporting`.

Limits: 20,000 rows per report (`IsTruncated` tells), live database only (the historical database, SudarshanODS, is not read).
