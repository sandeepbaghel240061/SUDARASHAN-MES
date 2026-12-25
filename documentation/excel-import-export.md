# Excel export and import

## Export on every page
Every page that uses the standard page header has an **Excel** button. It downloads the tables currently shown
(as filtered and paged on screen) as an .xlsx workbook, one sheet per table. It is built in the browser, so it
shows exactly what the user is allowed to see. Pages with a complete server-side export turn it off.

## Master data: export all, template, import
Master data lists have an **Excel** menu: *Export all* (honours the search), *Download template* and
*Import from Excel*. The import dialog first **checks** the file (dry run, nothing is saved) and lists every row
with its result; **Import** is enabled after a check. Options: what to do with records that already exist
(update, leave, report an error) and whether good rows are saved when others fail (default: all or nothing).
The result can be downloaded as a report workbook.

Lists: units of measure, product families, suppliers, customers, materials, products, operators, tools,
operations, work centers, machines, warehouses, storage locations, reason codes.

## How it works
- A list is added by one class implementing `IExcelImportDefinition` (columns, export rows, save row) and one
  `AddScoped` line. The row is saved through the list's normal application service, so every business rule,
  permission and audit entry applies. `masterdata.import` (organization lists: `organization.manage`,
  reason codes: `reasoncodes.manage`) is needed to import; the list's read permission to export.
- Check and import run in one database transaction; a check is rolled back. Tenant scoping comes from the
  database context as everywhere else.
- Each check, import and export is written to the audit trail (entity types `ExcelImport` and `ExcelExport`);
  no extra tables are used.
- REST: `GET /api/v1/excel/entities`, `GET /api/v1/excel/{key}/template`, `GET /api/v1/excel/{key}/export`,
  `POST /api/v1/excel/{key}/import?dryRun=&existing=&skipInvalidRows=` (body = .xlsx), `POST /api/v1/excel/report`.
- At most 5000 rows per upload. Cells are read as text, so codes keep leading zeros; exports never write formulas.
