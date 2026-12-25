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

## Import / Export button on each screen (update)

Every screen has one **Import / Export** button. It opens a dialog with a *Data type* selector (only the data of
that screen; the Organization screen lists company, business unit, plant, factory, department, area, line, work
center, workstation, machine, warehouse and storage location) and these actions: **Export Excel (.xlsx)**,
**Export CSV (.csv)**, **Sample file** (example rows that import unchanged), **Empty template**, and the import
(check first, then import, with a row-by-row report). There is no central page: the options live on their screen.

- Lists without an import (stock, lots, serial numbers, quality, maintenance, shipping, recipes, ...) offer the
  two exports. Their records are created on their own screens.
- BOM and routing imports create **drafts** only; approval stays with engineering. The revision code in the sheet is
  an alias for the starting revision "A".
- Production orders are identified by *External reference*; a new reference creates the order (routing and BOM are
  selected automatically), an existing one updates its planning. Maximum 5000 rows per file.
- CSV is export only; imports read .xlsx.
- REST adds `GET /api/v1/excel/{key}/sample` and `export?format=csv`.

## One file for the whole organization (Organization screen)

The Import / Export dialog of the Organization screen starts with **Whole organization (one Excel file, all levels)**.
It is one workbook with a sheet per level: Company, Business Units, Plants, Production Units, Production Areas,
Departments, Warehouses, Production Lines, Work Centers, Workstations, Machines, Storage Locations, plus a Read Me and
an overview sheet (Organization Hierarchy, not imported). The sheets and columns follow the organization master file
Sandeep supplied: the heading row may be anywhere in the first 15 rows, and a parent is named by code.

- **Which organization:** the dialog asks for the part the file covers: everything, one company, one business unit or
  one plant. The choice applies to the sample file, the export and the import. On import, rows of that part are saved,
  the rows above it (its company and business unit) are reported as skipped and left unchanged, and rows of other
  parts fail with "outside the selected plant X". REST: `scope=Plant:PUN1` on `/api/v1/excel/organization-workbook/...`
  and `GET .../scopes`.
- **Order and rules:** all sheets are saved in one transaction, parents first, through the normal organization
  service, so every rule applies. A check (dry run) reports every row; one bad row means nothing is saved unless
  "import the good rows" is ticked.
- **Mapping of the master file:** a production line that names only a production unit is put in an area created
  from that unit (`<unit>-AREA`, named from the unit's Area / Function). A work center's capacity per hour is
  taken from Capacity Per Hour, or from 3600 / Cycle Time (s). A work center takes its cost center from its
  department. The plant industry "Engineering" is stored as General. The Cost Centers sheet is not a list in the MES
  (the department stores the code). Columns the MES has no field for (Type, Operation Sequence, Operators, Shift Hours)
  and Status "Inactive" are listed in the report, not stored.
- **CSV:** a CSV file cannot hold several sheets, so the CSV export is one flat list of the hierarchy (Level, Parent
  Code, Code, Name, ...). CSV is export only.
- Plants have a new optional column **Business unit code**.
