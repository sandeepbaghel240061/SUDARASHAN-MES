using System.Globalization;
using MES.Application.Organization;
using MES.Domain.Common;
using MES.Domain.Organization;

namespace MES.Application.Spreadsheets;

/// <summary>One row of one sheet, ready for the import runner.</summary>
/// <param name="Problem">When set the row is reported as failed without being saved.</param>
/// <param name="SkipNote">When set the row is reported as skipped (it belongs above the selected organization).</param>
internal sealed record ImportBatchRow(
    int RowNumber,
    string Key,
    IReadOnlyDictionary<string, string> Cells,
    string? Problem,
    string? SkipNote);

/// <summary>The rows of one sheet, saved through one import definition (one level of the hierarchy).</summary>
internal sealed record ImportBatch(IExcelImportDefinition Definition, string SheetName, IReadOnlyList<ImportBatchRow> Rows);

internal sealed record WorkbookParseResult(
    IReadOnlyList<ImportBatch> Batches,
    IReadOnlyList<ImportRowResult> Notes,
    string? FileProblem);

/// <summary>
/// The whole organization in one Excel workbook (one sheet per level), for a sample file, an export and an import.
/// Everything is saved through the per-level import definitions, so the normal organization rules apply.
/// </summary>
internal interface IOrganizationWorkbook
{
    Task<IReadOnlyList<ImportScopeOption>> ListScopesAsync(CancellationToken cancellationToken);

    Task<byte[]> BuildTemplateAsync(CancellationToken cancellationToken);

    Task<byte[]> BuildSampleAsync(string? scope, CancellationToken cancellationToken);

    Task<byte[]> ExportAsync(string? scope, bool includeInactive, CancellationToken cancellationToken);

    /// <summary>One flat list of the hierarchy (a CSV file cannot hold several sheets).</summary>
    Task<byte[]> ExportCsvAsync(string? scope, bool includeInactive, CancellationToken cancellationToken);

    Task<WorkbookParseResult> ParseAsync(Stream workbookStream, string? scope, CancellationToken cancellationToken);
}

internal static class OrganizationWorkbookKeys
{
    public const string Key = "organization-workbook";
    public const string Title = "Whole organization (one Excel file, all levels)";
}

internal sealed class OrganizationWorkbook(
    IEnumerable<IExcelImportDefinition> allDefinitions,
    IWorkbookCodec workbookCodec,
    Microsoft.Extensions.Options.IOptions<SpreadsheetOptions> spreadsheetOptions) : IOrganizationWorkbook
{
    private const int HeaderSearchRows = 15;

    /// <summary>Parents first: the order in which the sheets are saved.</summary>
    private static readonly OrganizationLevel[] LevelOrder =
    [
        OrganizationLevel.Company, OrganizationLevel.BusinessUnit, OrganizationLevel.Plant, OrganizationLevel.Factory,
        OrganizationLevel.Department, OrganizationLevel.Warehouse, OrganizationLevel.ProductionArea,
        OrganizationLevel.ProductionLine, OrganizationLevel.WorkCenter, OrganizationLevel.Workstation,
        OrganizationLevel.Machine, OrganizationLevel.StorageLocation,
    ];

    private static readonly Dictionary<OrganizationLevel, string> DefinitionKeys = new()
    {
        [OrganizationLevel.Company] = "companies",
        [OrganizationLevel.BusinessUnit] = "business-units",
        [OrganizationLevel.Plant] = "plants",
        [OrganizationLevel.Factory] = "factories",
        [OrganizationLevel.Department] = "departments",
        [OrganizationLevel.Warehouse] = "warehouses",
        [OrganizationLevel.ProductionArea] = "production-areas",
        [OrganizationLevel.ProductionLine] = "production-lines",
        [OrganizationLevel.WorkCenter] = "work-centers",
        [OrganizationLevel.Workstation] = "workstations",
        [OrganizationLevel.Machine] = "machines",
        [OrganizationLevel.StorageLocation] = "storage-locations",
    };

    // ---- sheet layouts (the layout of the customer's organization master workbook, plus a few extra columns) ----

    private static readonly SheetLayout[] Layouts =
    [
        new(OrganizationLevel.Company, "Company", ["company", "companies"], "Company Code", "Company Name",
            ["Company Code", "Company Name", "Description", "Legal Name", "Country ISO", "Currency ISO", "Time Zone", "Default Culture", "Status"]),
        new(OrganizationLevel.BusinessUnit, "Business Units", ["businessunits", "businessunit"], "Business Unit Code", "Business Unit Name",
            ["Business Unit Code", "Business Unit Name", "Description", "Company Code", "Status"]),
        new(OrganizationLevel.Plant, "Plants", ["plants", "plant"], "Plant Code", "Plant Name",
            ["Plant Code", "Plant Name", "Description", "Time Zone", "Industry", "Business Unit Code", "Country ISO", "Currency Override", "Address", "City", "Status"]),
        new(OrganizationLevel.Factory, "Production Units", ["productionunits", "productionunit", "factories", "factory", "productionunitsfactories"], "Production Unit Code", "Production Unit Name",
            ["Production Unit Code", "Production Unit Name", "Description", "Plant Code", "Business Unit Code", "Area / Function", "Status"], ["Plant Code"]),
        new(OrganizationLevel.ProductionArea, "Production Areas", ["productionareas", "productionarea", "areas"], "Production Area Code", "Production Area Name",
            ["Production Area Code", "Production Area Name", "Description", "Production Unit Code", "Status"], ["Production Unit Code"]),
        new(OrganizationLevel.Department, "Departments", ["departments", "department"], "Department Code", "Department Name",
            ["Department Code", "Department Name", "Description", "Plant Code", "Cost Center Code", "Status"], ["Plant Code"]),
        new(OrganizationLevel.Warehouse, "Warehouses", ["warehouses", "warehouse"], "Warehouse Code", "Warehouse Name",
            ["Warehouse Code", "Warehouse Name", "Description", "Plant Code", "Business Unit Code", "Status", "Warehouse Type"], ["Plant Code"]),
        new(OrganizationLevel.ProductionLine, "Production Lines", ["productionlines", "productionline", "lines"], "Production Line Code", "Production Line Name",
            ["Production Line Code", "Production Line Name", "Description", "Plant Code", "Production Unit Code", "Business Unit Code", "Area / Function", "Status", "Production Area Code", "Manufacturing Mode", "Takt Time Seconds"]),
        new(OrganizationLevel.WorkCenter, "Work Centers", ["workcenters", "workcenter"], "Work Center Code", "Work Center Name",
            ["Work Center Code", "Work Center Name", "Description", "Type", "Plant Code", "Production Unit Code", "Production Line Code", "Business Unit Code", "Department Code", "Operation Sequence", "Cycle Time (s)", "Operators", "Shift Hours", "Status", "Capacity Per Hour", "Cost Center"], ["Production Line Code"]),
        new(OrganizationLevel.Workstation, "Workstations", ["workstations", "workstation"], "", "", [], []),
        new(OrganizationLevel.Machine, "Machines", ["machines", "machine"], "", "", [], []),
        new(OrganizationLevel.StorageLocation, "Storage Locations", ["storagelocations", "storagelocation"], "", "", [], []),
    ];

    private static readonly string[] HierarchyHeaders =
        ["Level", "Parent Code", "Code", "Name", "Description", "Business Unit Code", "Plant Code", "Production Line Code", "Status"];

    /// <summary>Their workbook says "Engineering" for a plant; the MES has no such industry, General is the nearest.</summary>
    private static readonly Dictionary<string, string> IndustryAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Engineering"] = "General",
    };

    private IExcelImportDefinition DefinitionOf(OrganizationLevel level)
    {
        return allDefinitions.First(definition => definition.Key == DefinitionKeys[level]);
    }

    // ---- scopes ----

    public async Task<IReadOnlyList<ImportScopeOption>> ListScopesAsync(CancellationToken cancellationToken)
    {
        var hierarchy = await ReadDatabaseAsync(cancellationToken);
        var options = new List<ImportScopeOption> { new("", "Whole organization (all companies)") };
        foreach (var level in new[] { OrganizationLevel.Company, OrganizationLevel.BusinessUnit, OrganizationLevel.Plant })
        {
            foreach (var record in hierarchy.Records.Where(record => record.Level == level).OrderBy(record => record.Code))
            {
                options.Add(new ImportScopeOption(
                    ScopeValue(record),
                    $"{OrganizationLevels.DisplayName(level)} {record.Code} - {record.Name} (and everything under it)"));
            }
        }
        return options;
    }

    private static string ScopeValue(OrgRecord record) => $"{record.Level}:{record.Code.ToUpperInvariant()}";

    private static (OrganizationLevel Level, string Code)? ParseScope(string? scope)
    {
        if (string.IsNullOrWhiteSpace(scope))
        {
            return null;
        }
        var parts = scope.Split(':', 2);
        if (parts.Length == 2 && Enum.TryParse<OrganizationLevel>(parts[0], true, out var level) && parts[1].Trim().Length > 0)
        {
            return (level, parts[1].Trim().ToUpperInvariant());
        }
        throw new DomainException($"'{scope}' is not a valid organization choice.");
    }

    private static OrgRecord RequireScopeRecord(Hierarchy hierarchy, string? scope)
    {
        var parsedScope = ParseScope(scope);
        if (parsedScope is null)
        {
            throw new InvalidOperationException("No scope selected.");
        }
        return hierarchy.Find(parsedScope.Value.Level, parsedScope.Value.Code)
            ?? throw new DomainException($"The selected organization '{scope}' does not exist.");
    }

    // ---- reading the database ----

    private async Task<Hierarchy> ReadDatabaseAsync(CancellationToken cancellationToken)
    {
        var hierarchy = new Hierarchy();
        foreach (var level in LevelOrder)
        {
            var definition = DefinitionOf(level);
            var allRows = await definition.ExportRowsAsync(null, true, cancellationToken);
            var activeRows = await definition.ExportRowsAsync(null, false, cancellationToken);
            var activeKeys = activeRows
                .Select(row => string.Join("|", row.Take(OrganizationLevels.ParentOf(level) is null ? 2 : 3)))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var row in allRows)
            {
                var cellsByHeader = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (var columnIndex = 0; columnIndex < definition.Columns.Count; columnIndex++)
                {
                    cellsByHeader[definition.Columns[columnIndex].Header] = columnIndex < row.Count ? row[columnIndex] : "";
                }
                var hasParent = OrganizationLevels.ParentOf(level) is not null;
                var key = string.Join("|", row.Take(hasParent ? 3 : 2));
                hierarchy.Add(new OrgRecord(
                    level,
                    cellsByHeader["Code"],
                    cellsByHeader["Name"],
                    cellsByHeader["Description"],
                    hasParent ? cellsByHeader[definition.Columns[0].Header] : "",
                    activeKeys.Contains(key),
                    cellsByHeader));
            }
        }
        return hierarchy;
    }

    // ---- export, template and sample ----

    public Task<byte[]> BuildTemplateAsync(CancellationToken cancellationToken)
    {
        var hierarchy = new Hierarchy();
        return Task.FromResult(WriteWorkbook(hierarchy, [], isTemplate: true));
    }

    public async Task<byte[]> BuildSampleAsync(string? scope, CancellationToken cancellationToken)
    {
        var database = await ReadDatabaseAsync(cancellationToken);
        OrgRecord? scopeRecord = string.IsNullOrWhiteSpace(scope) ? null : RequireScopeRecord(database, scope);
        var sampleRecords = BuildSampleRecords(scopeRecord, database);
        var sampleHierarchy = new Hierarchy();
        foreach (var record in database.Records)
        {
            sampleHierarchy.Add(record);
        }
        foreach (var record in sampleRecords)
        {
            sampleHierarchy.Add(record);
        }
        return WriteWorkbook(sampleHierarchy, sampleRecords, isTemplate: false);
    }

    public async Task<byte[]> ExportAsync(string? scope, bool includeInactive, CancellationToken cancellationToken)
    {
        var (hierarchy, records) = await ReadForExportAsync(scope, includeInactive, cancellationToken);
        return WriteWorkbook(hierarchy, records, isTemplate: false);
    }

    public async Task<byte[]> ExportCsvAsync(string? scope, bool includeInactive, CancellationToken cancellationToken)
    {
        var (hierarchy, records) = await ReadForExportAsync(scope, includeInactive, cancellationToken);
        return CsvWriter.Write(HierarchyHeaders, HierarchyRows(hierarchy, records));
    }

    private async Task<(Hierarchy Hierarchy, List<OrgRecord> Records)> ReadForExportAsync(
        string? scope, bool includeInactive, CancellationToken cancellationToken)
    {
        var hierarchy = await ReadDatabaseAsync(cancellationToken);
        var records = hierarchy.Records.Where(record => includeInactive || record.IsActive).ToList();
        if (!string.IsNullOrWhiteSpace(scope))
        {
            var scopeRecord = RequireScopeRecord(hierarchy, scope);
            var scopeToken = TokenOf(scopeRecord);
            records = records.Where(record => hierarchy.Tokens(record).Contains(scopeToken)).ToList();
        }
        return (hierarchy, records);
    }

    private byte[] WriteWorkbook(Hierarchy hierarchy, IReadOnlyList<OrgRecord> records, bool isTemplate)
    {
        var sheets = new List<SheetContent>
        {
            new(
                "Read Me",
                [new SpreadsheetColumn("Notes", "")],
                ReadMeLines(isTemplate).Select(line => (IReadOnlyList<string>)[line]).ToList()),
        };
        foreach (var layout in Layouts)
        {
            var levelRecords = records
                .Where(record => record.Level == layout.Level)
                .OrderBy(record => record.Code, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (layout.Headers.Count == 0)
            {
                var definition = DefinitionOf(layout.Level);
                sheets.Add(new SheetContent(
                    layout.SheetName,
                    definition.Columns,
                    levelRecords.Select(record => (IReadOnlyList<string>)definition.Columns
                        .Select((column, columnIndex) => columnIndex == 0 && OrganizationLevels.ParentOf(record.Level) is not null
                            ? record.ParentCode
                            : record.Cell(column.Header)).ToList()).ToList()));
                continue;
            }
            var requiredHeaders = new HashSet<string>([layout.CodeHeader, layout.NameHeader], StringComparer.OrdinalIgnoreCase);
            sheets.Add(new SheetContent(
                layout.SheetName,
                layout.Headers.Select(header => new SpreadsheetColumn(header, "", requiredHeaders.Contains(header))).ToList(),
                levelRecords.Select(record => (IReadOnlyList<string>)RenderRow(layout, record, hierarchy)).ToList()));
        }
        sheets.Add(new SheetContent(
            "Organization Hierarchy",
            HierarchyHeaders.Select(header => new SpreadsheetColumn(header, "")).ToList(),
            HierarchyRows(hierarchy, records)));
        return workbookCodec.WriteSheets(sheets);
    }

    private static IEnumerable<string> ReadMeLines(bool isTemplate)
    {
        yield return "ORGANIZATION MASTER: one workbook for the whole organization or for one company, business unit or plant.";
        yield return isTemplate
            ? "Fill one record per row on the sheets you need and import the file. Sheets you leave empty are ignored."
            : "Edit the rows or add new ones and import the file again. Existing records are updated by code, new codes are created.";
        yield return "Order of the sheets: Company, Business Units, Plants, Production Units, Production Areas, Departments, Warehouses, Production Lines, Work Centers, Workstations, Machines, Storage Locations.";
        yield return "Parents are named by code (for example the Plant Code of a department). Codes should be unique in the whole file, as in the sample.";
        yield return "A Production Line without a Production Area Code is placed in an area created from its Production Unit.";
        yield return "A Work Center takes its capacity from Capacity Per Hour, or from Cycle Time (s) when that is empty (3600 / cycle time).";
        yield return "The sheet 'Organization Hierarchy' is an overview and is not imported. Columns that the MES does not store are listed in the import report.";
        yield return "If you choose one organization in the import dialog, rows outside it are rejected and its parents are left unchanged.";
    }

    private static List<string> RenderRow(SheetLayout layout, OrgRecord record, Hierarchy hierarchy)
    {
        var plant = hierarchy.AncestorOrSelf(record, OrganizationLevel.Plant);
        var factory = hierarchy.AncestorOrSelf(record, OrganizationLevel.Factory);
        var area = hierarchy.AncestorOrSelf(record, OrganizationLevel.ProductionArea);
        var businessUnitCode = plant?.Cell("Business unit code") ?? "";
        var status = record.IsActive ? "Active" : "Inactive";
        switch (layout.Level)
        {
            case OrganizationLevel.Company:
                return [record.Code, record.Name, record.Description, record.Cell("Legal name"), record.Cell("Country code"),
                    record.Cell("Currency code"), record.Cell("Time zone"), record.Cell("Default culture"), status];
            case OrganizationLevel.BusinessUnit:
                return [record.Code, record.Name, record.Description, record.ParentCode, status];
            case OrganizationLevel.Plant:
                return [record.Code, record.Name, record.Description, record.Cell("Time zone"), record.Cell("Industry"),
                    record.Cell("Business unit code"), record.Cell("Country code"), record.Cell("Currency code"),
                    record.Cell("Address"), record.Cell("City"), status];
            case OrganizationLevel.Factory:
                var firstArea = hierarchy.Records
                    .Where(candidate => candidate.Level == OrganizationLevel.ProductionArea
                        && string.Equals(candidate.ParentCode, record.Code, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(candidate => candidate.Code).FirstOrDefault();
                return [record.Code, record.Name, record.Description, record.ParentCode, businessUnitCode, firstArea?.Name ?? "", status];
            case OrganizationLevel.ProductionArea:
                return [record.Code, record.Name, record.Description, record.ParentCode, status];
            case OrganizationLevel.Department:
                return [record.Code, record.Name, record.Description, record.ParentCode, record.Cell("Cost center"), status];
            case OrganizationLevel.Warehouse:
                return [record.Code, record.Name, record.Description, record.ParentCode, businessUnitCode, status, record.Cell("Warehouse type")];
            case OrganizationLevel.ProductionLine:
                return [record.Code, record.Name, record.Description, plant?.Code ?? "", factory?.Code ?? "", businessUnitCode,
                    area?.Name ?? "", status, record.ParentCode, record.Cell("Manufacturing mode"), record.Cell("Takt time seconds")];
            case OrganizationLevel.WorkCenter:
                return [record.Code, record.Name, record.Description, "", plant?.Code ?? "", factory?.Code ?? "", record.ParentCode,
                    businessUnitCode, "", "", "", "", "", status, record.Cell("Capacity per hour"), record.Cell("Cost center")];
            default:
                throw new InvalidOperationException($"No layout for {layout.Level}.");
        }
    }

    private static List<IReadOnlyList<string>> HierarchyRows(Hierarchy hierarchy, IEnumerable<OrgRecord> records)
    {
        var levelIndexes = LevelOrder.Select((level, index) => (level, index)).ToDictionary(pair => pair.level, pair => pair.index);
        return records
            .OrderBy(record => levelIndexes[record.Level])
            .ThenBy(record => record.Code, StringComparer.OrdinalIgnoreCase)
            .Select(record =>
            {
                var plant = hierarchy.AncestorOrSelf(record, OrganizationLevel.Plant);
                var line = hierarchy.AncestorOrSelf(record, OrganizationLevel.ProductionLine);
                var businessUnit = record.Level == OrganizationLevel.BusinessUnit ? record.Code : plant?.Cell("Business unit code") ?? "";
                return (IReadOnlyList<string>)new List<string>
                {
                    LevelLabel(record.Level), record.ParentCode, record.Code, record.Name, record.Description, businessUnit,
                    plant?.Code ?? "", line?.Code ?? "", record.IsActive ? "Active" : "Inactive",
                };
            })
            .ToList();
    }

    private static string LevelLabel(OrganizationLevel level)
    {
        return level == OrganizationLevel.Factory ? "Production Unit / Factory" : ToTitleCase(OrganizationLevels.DisplayName(level));
    }

    private static string ToTitleCase(string text)
    {
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(text);
    }

    // ---- sample records ----

    private static List<OrgRecord> BuildSampleRecords(OrgRecord? scope, Hierarchy database)
    {
        var prefix = scope is null ? "SMP" : "SMP-" + scope.Code.ToUpperInvariant();
        var records = new List<OrgRecord>();
        string companyCode;
        string? businessUnitCode = null;
        string plantCode;

        if (scope is null)
        {
            companyCode = prefix + "-CO";
            records.Add(Sample(OrganizationLevel.Company, companyCode, "Sample Manufacturing Ltd", "", new()
            {
                ["Legal name"] = "Sample Manufacturing Ltd", ["Country code"] = "DE", ["Currency code"] = "EUR",
                ["Time zone"] = "UTC", ["Default culture"] = "en-US",
            }));
        }
        else if (scope.Level == OrganizationLevel.Company)
        {
            companyCode = scope.Code;
        }
        else
        {
            companyCode = database.AncestorOrSelf(scope, OrganizationLevel.Company)?.Code ?? "";
        }

        if (scope is null || scope.Level == OrganizationLevel.Company)
        {
            businessUnitCode = prefix + "-BU";
            records.Add(Sample(OrganizationLevel.BusinessUnit, businessUnitCode, "Sample business unit", companyCode, new()));
        }
        else if (scope.Level == OrganizationLevel.BusinessUnit)
        {
            businessUnitCode = scope.Code;
        }
        else
        {
            businessUnitCode = database.AncestorOrSelf(scope, OrganizationLevel.Plant)?.Cell("Business unit code");
        }

        if (scope is null || scope.Level is OrganizationLevel.Company or OrganizationLevel.BusinessUnit)
        {
            plantCode = prefix + "-PLANT";
            records.Add(Sample(OrganizationLevel.Plant, plantCode, "Sample plant", companyCode, new()
            {
                ["City"] = "Stuttgart", ["Address"] = "1 Sample Street", ["Industry"] = "General",
                ["Business unit code"] = businessUnitCode ?? "",
            }));
        }
        else
        {
            plantCode = scope.Code;
        }

        var factoryCode = prefix + "-FAC";
        var areaCode = prefix + "-AREA";
        var lineCode = prefix + "-LINE";
        var workCenterCode = prefix + "-WC";
        var warehouseCode = prefix + "-WH";
        records.Add(Sample(OrganizationLevel.Factory, factoryCode, "Sample factory", plantCode, new()));
        records.Add(Sample(OrganizationLevel.ProductionArea, areaCode, "Sample area", factoryCode, new()));
        records.Add(Sample(OrganizationLevel.Department, prefix + "-DEP", "Sample department", plantCode, new() { ["Cost center"] = "CC-SMP" }));
        records.Add(Sample(OrganizationLevel.Warehouse, warehouseCode, "Sample warehouse", plantCode, new() { ["Warehouse type"] = "RawMaterial" }));
        records.Add(Sample(OrganizationLevel.ProductionLine, lineCode, "Sample line", areaCode, new()
        {
            ["Manufacturing mode"] = "Discrete", ["Takt time seconds"] = "60",
        }));
        records.Add(Sample(OrganizationLevel.WorkCenter, workCenterCode, "Sample work center", lineCode, new()
        {
            ["Capacity per hour"] = "120", ["Cost center"] = "CC-SMP",
        }));
        records.Add(Sample(OrganizationLevel.Machine, prefix + "-MC", "Sample machine", workCenterCode, new()
        {
            ["Machine type"] = "CNC", ["Manufacturer"] = "DMG Mori", ["Model"] = "NLX 2500",
            ["Serial number"] = prefix + "-SN-1", ["Commissioned on"] = "2024-05-01",
        }));
        records.Add(Sample(OrganizationLevel.StorageLocation, prefix + "-BIN", "Sample bin", warehouseCode, new()
        {
            ["Location type"] = "Bin", ["Blocked"] = "No",
        }));
        return records;
    }

    private static OrgRecord Sample(
        OrganizationLevel level, string code, string name, string parentCode, Dictionary<string, string> values)
    {
        return new OrgRecord(level, code, name, "Created from the sample file", parentCode, true, values);
    }

    // ---- import ----

    public async Task<WorkbookParseResult> ParseAsync(Stream workbookStream, string? scope, CancellationToken cancellationToken)
    {
        IReadOnlyList<RawSheet> rawSheets;
        try
        {
            rawSheets = workbookCodec.ReadAllSheets(workbookStream);
        }
        catch (InvalidWorkbookException exception)
        {
            return new WorkbookParseResult([], [], exception.Message);
        }

        var notes = new List<ImportRowResult>();
        var readers = new Dictionary<OrganizationLevel, SheetReader>();
        var problems = new List<string>();
        foreach (var rawSheet in rawSheets)
        {
            var normalisedName = Normalise(rawSheet.Name);
            var layout = Layouts.FirstOrDefault(candidate => candidate.Aliases.Contains(normalisedName));
            if (layout is null)
            {
                if (normalisedName == "costcenters")
                {
                    notes.Add(new ImportRowResult(1, rawSheet.Name, ImportRowOutcome.Skipped,
                        "Not imported as a list. The cost center code of each department is stored on the department."));
                }
                else if (normalisedName is not ("readme" or "organizationhierarchy" or "instructions"))
                {
                    notes.Add(new ImportRowResult(1, rawSheet.Name, ImportRowOutcome.Skipped, "Sheet not recognised; ignored."));
                }
                continue;
            }
            if (readers.ContainsKey(layout.Level))
            {
                continue;
            }
            var definition = DefinitionOf(layout.Level);
            var keyHeader = layout.Headers.Count == 0 ? definition.Columns[0].Header : layout.CodeHeader;
            var reader = SheetReader.Find(rawSheet, layout, keyHeader);
            if (reader is null)
            {
                problems.Add($"Sheet '{rawSheet.Name}': the heading row with '{keyHeader}' was not found in the first {HeaderSearchRows} rows.");
                continue;
            }
            var requiredHeaders = layout.Headers.Count == 0
                ? definition.Columns.Where(column => column.IsRequired).Select(column => column.Header)
                : new[] { layout.CodeHeader, layout.NameHeader }.Concat(layout.RequiredParentHeaders);
            var missing = requiredHeaders.Where(header => !reader.Has(header)).ToList();
            if (missing.Count > 0)
            {
                problems.Add($"Sheet '{rawSheet.Name}' must have the columns: {string.Join(", ", missing)}.");
                continue;
            }
            readers[layout.Level] = reader;
        }
        if (problems.Count > 0)
        {
            return new WorkbookParseResult([], notes, string.Join(" ", problems));
        }
        if (readers.Count == 0)
        {
            return new WorkbookParseResult(
                [],
                notes,
                "No sheet of the organization workbook was found. Download the sample file to see the sheets: "
                + string.Join(", ", Layouts.Select(layout => layout.SheetName)) + ".");
        }

        var database = await ReadDatabaseAsync(cancellationToken);
        var parsedRows = ParseSheets(readers, database, notes);

        // The file wins over the database when both know a record.
        var hierarchy = new Hierarchy();
        foreach (var record in database.Records)
        {
            hierarchy.Add(record);
        }
        foreach (var parsed in parsedRows.Where(parsed => parsed.Record is not null && parsed.Problem is null))
        {
            hierarchy.Add(parsed.Record!);
        }

        OrgRecord? scopeRecord = null;
        if (!string.IsNullOrWhiteSpace(scope))
        {
            try
            {
                scopeRecord = RequireScopeRecord(hierarchy, scope);
            }
            catch (DomainException exception)
            {
                return new WorkbookParseResult([], notes, exception.Message);
            }
        }

        var batches = new List<ImportBatch>();
        foreach (var level in LevelOrder)
        {
            var rowsOfLevel = parsedRows.Where(parsed => parsed.Level == level).ToList();
            if (rowsOfLevel.Count == 0)
            {
                continue;
            }
            var definition = DefinitionOf(level);
            var batchRows = rowsOfLevel
                .Select(parsed => ToBatchRow(parsed, definition, hierarchy, scopeRecord))
                .ToList();
            batches.Add(new ImportBatch(definition, rowsOfLevel[0].SheetName, batchRows));
        }
        if (batches.Count == 0 || batches.All(batch => batch.Rows.Count == 0))
        {
            return new WorkbookParseResult([], notes, "The workbook has no data rows.");
        }
        var totalRows = batches.Sum(batch => batch.Rows.Count);
        var maximumRowCount = spreadsheetOptions.Value.MaximumImportRows;
        if (totalRows > maximumRowCount)
        {
            return new WorkbookParseResult(
                [], notes, $"The workbook has {totalRows} rows. Import at most {maximumRowCount} rows at a time (for example one plant at a time).");
        }
        return new WorkbookParseResult(batches, notes, null);
    }

    private static ImportBatchRow ToBatchRow(
        ParsedRow parsed, IExcelImportDefinition definition, Hierarchy hierarchy, OrgRecord? scopeRecord)
    {
        if (parsed.Problem is not null || parsed.Record is null)
        {
            return new ImportBatchRow(parsed.RowNumber, parsed.Key, new Dictionary<string, string>(), parsed.Problem, null);
        }
        var record = parsed.Record;
        var cells = new Dictionary<string, string>(record.Values, StringComparer.OrdinalIgnoreCase)
        {
            ["Code"] = record.Code,
            ["Name"] = record.Name,
            ["Description"] = record.Description,
        };
        if (OrganizationLevels.ParentOf(record.Level) is not null)
        {
            cells[definition.Columns[0].Header] = record.ParentCode;
            // Tells two parents with the same code apart, such as plant PUN1 of two companies.
            var grandparent = hierarchy.ParentOf(record) is { } parentRecord ? hierarchy.ParentOf(parentRecord) : null;
            if (grandparent is not null)
            {
                cells["Parent scope code"] = grandparent.Code;
            }
        }
        if (scopeRecord is null)
        {
            return new ImportBatchRow(parsed.RowNumber, record.Code, cells, null, null);
        }
        var scopeToken = TokenOf(scopeRecord);
        if (hierarchy.Tokens(record).Contains(scopeToken))
        {
            return new ImportBatchRow(parsed.RowNumber, record.Code, cells, null, null);
        }
        var scopeLabel = $"{OrganizationLevels.DisplayName(scopeRecord.Level).ToLowerInvariant()} {scopeRecord.Code}";
        if (hierarchy.Tokens(scopeRecord).Contains(TokenOf(record)))
        {
            return new ImportBatchRow(parsed.RowNumber, record.Code, cells, null,
                $"Belongs above the selected {scopeLabel}; left unchanged.");
        }
        return new ImportBatchRow(parsed.RowNumber, record.Code, cells,
            $"{record.Code} is outside the selected {scopeLabel}. Select the organization it belongs to, or 'Whole organization'.",
            null);
    }

    private sealed record ParsedRow(
        OrganizationLevel Level, string SheetName, int RowNumber, string Key, OrgRecord? Record, string? Problem);

    private List<ParsedRow> ParseSheets(
        Dictionary<OrganizationLevel, SheetReader> readers, Hierarchy database, List<ImportRowResult> notes)
    {
        var parsedRows = new List<ParsedRow>();

        // Lookups that rows of one sheet need from another sheet (or from the database).
        var companyCodes = new List<string>();
        var companyOfBusinessUnit = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var costCenterOfDepartment = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var areaFunctionOfUnit = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var record in database.Records)
        {
            if (record.Level == OrganizationLevel.Company)
            {
                companyCodes.Add(record.Code);
            }
            else if (record.Level == OrganizationLevel.BusinessUnit)
            {
                companyOfBusinessUnit[record.Code] = record.ParentCode;
            }
            else if (record.Level == OrganizationLevel.Department)
            {
                costCenterOfDepartment[record.Code] = record.Cell("Cost center");
            }
        }
        if (readers.TryGetValue(OrganizationLevel.Company, out var companyReader))
        {
            companyCodes = companyReader.Rows.Select(row => companyReader.Get(row, "Company Code").ToUpperInvariant())
                .Where(code => code.Length > 0).Concat(companyCodes).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
        var soleCompanyCode = companyCodes.Count == 1 ? companyCodes[0] : "";
        if (readers.TryGetValue(OrganizationLevel.BusinessUnit, out var businessUnitReader))
        {
            foreach (var row in businessUnitReader.Rows)
            {
                var companyCode = businessUnitReader.Get(row, "Company Code");
                companyOfBusinessUnit[businessUnitReader.Get(row, "Business Unit Code")] =
                    (companyCode.Length > 0 ? companyCode : soleCompanyCode).ToUpperInvariant();
            }
        }
        if (readers.TryGetValue(OrganizationLevel.Department, out var departmentReader))
        {
            foreach (var row in departmentReader.Rows)
            {
                costCenterOfDepartment[departmentReader.Get(row, "Department Code")] = departmentReader.Get(row, "Cost Center Code");
            }
        }
        if (readers.TryGetValue(OrganizationLevel.Factory, out var unitReader))
        {
            foreach (var row in unitReader.Rows)
            {
                areaFunctionOfUnit[unitReader.Get(row, "Production Unit Code")] = unitReader.Get(row, "Area / Function");
            }
        }

        var derivedAreaCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var explicitAreaCodes = readers.TryGetValue(OrganizationLevel.ProductionArea, out var areaReader)
            ? areaReader.Rows.Select(row => areaReader.Get(row, "Production Area Code")).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : [];

        foreach (var level in LevelOrder)
        {
            if (!readers.TryGetValue(level, out var reader))
            {
                continue;
            }
            var layout = Layouts.First(candidate => candidate.Level == level);
            var definition = DefinitionOf(level);
            foreach (var row in reader.Rows)
            {
                var rowNumber = reader.RowNumberOf(row);
                string code;
                try
                {
                    code = layout.Headers.Count == 0 ? reader.Get(row, "Code") : reader.Get(row, layout.CodeHeader);
                    var record = layout.Headers.Count == 0
                        ? ParseDirectRow(level, definition, reader, row, code)
                        : ParseLayoutRow(
                            level, reader, row, code, soleCompanyCode, companyOfBusinessUnit, costCenterOfDepartment,
                            areaFunctionOfUnit, derivedAreaCodes, explicitAreaCodes, parsedRows, layout.SheetName);
                    parsedRows.Add(new ParsedRow(level, layout.SheetName, rowNumber, code, record, null));
                }
                catch (DomainException exception)
                {
                    parsedRows.Add(new ParsedRow(level, layout.SheetName, rowNumber, "", null, exception.Message));
                }
            }
            AddColumnNotes(notes, reader, layout);
        }
        return parsedRows;
    }

    private static OrgRecord ParseDirectRow(
        OrganizationLevel level, IExcelImportDefinition definition, SheetReader reader, IReadOnlyList<string> row, string code)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var column in definition.Columns)
        {
            values[column.Header] = reader.Get(row, column.Header);
        }
        var parentHeader = definition.Columns[0].Header;
        return new OrgRecord(level, code, values["Name"], values["Description"], values[parentHeader], true, values, reader.RowNumberOf(row), reader.Name);
    }

    private static OrgRecord ParseLayoutRow(
        OrganizationLevel level,
        SheetReader reader,
        IReadOnlyList<string> row,
        string code,
        string soleCompanyCode,
        Dictionary<string, string> companyOfBusinessUnit,
        Dictionary<string, string> costCenterOfDepartment,
        Dictionary<string, string> areaFunctionOfUnit,
        HashSet<string> derivedAreaCodes,
        HashSet<string> explicitAreaCodes,
        List<ParsedRow> parsedRows,
        string sheetName)
    {
        string Get(string header) => reader.Get(row, header);
        var rowNumber = reader.RowNumberOf(row);
        reader.MarkUsed("Status");
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (code.Length == 0)
        {
            throw new DomainException("The code is required.");
        }
        switch (level)
        {
            case OrganizationLevel.Company:
                var companyName = Get("Company Name");
                values["Legal name"] = Get("Legal Name").Length > 0 ? Get("Legal Name") : companyName;
                values["Country code"] = Get("Country ISO");
                values["Currency code"] = Get("Currency ISO");
                values["Time zone"] = Get("Time Zone");
                values["Default culture"] = Get("Default Culture");
                return new OrgRecord(level, code, companyName, Get("Description"), "", true, values, rowNumber, sheetName);
            case OrganizationLevel.BusinessUnit:
                var companyCode = Get("Company Code").Length > 0 ? Get("Company Code") : soleCompanyCode;
                RequireParent(companyCode, "Company Code", "the company cannot be told because the file or the system has more than one");
                return new OrgRecord(level, code, Get("Business Unit Name"), Get("Description"), companyCode, true, values, rowNumber, sheetName);
            case OrganizationLevel.Plant:
                var businessUnitCode = Get("Business Unit Code");
                var plantCompany = businessUnitCode.Length > 0 && companyOfBusinessUnit.TryGetValue(businessUnitCode, out var companyOfUnit)
                    ? companyOfUnit
                    : soleCompanyCode;
                RequireParent(plantCompany, "Business Unit Code", "the company of the plant cannot be told: the business unit is unknown or there is more than one company");
                var industry = Get("Industry");
                values["City"] = Get("City");
                values["Address"] = Get("Address");
                values["Country code"] = Get("Country ISO");
                values["Time zone"] = Get("Time Zone");
                values["Currency code"] = Get("Currency Override");
                values["Industry"] = IndustryAliases.GetValueOrDefault(industry, industry);
                values["Business unit code"] = businessUnitCode;
                return new OrgRecord(level, code, Get("Plant Name"), Get("Description"), plantCompany, true, values, rowNumber, sheetName);
            case OrganizationLevel.Factory:
                reader.MarkUsed("Business Unit Code");
                reader.MarkUsed("Area / Function");
                RequireParent(Get("Plant Code"), "Plant Code", "it is required");
                return new OrgRecord(level, code, Get("Production Unit Name"), Get("Description"), Get("Plant Code"), true, values, rowNumber, sheetName);
            case OrganizationLevel.ProductionArea:
                RequireParent(Get("Production Unit Code"), "Production Unit Code", "it is required");
                return new OrgRecord(level, code, Get("Production Area Name"), Get("Description"), Get("Production Unit Code"), true, values, rowNumber, sheetName);
            case OrganizationLevel.Department:
                values["Cost center"] = Get("Cost Center Code");
                RequireParent(Get("Plant Code"), "Plant Code", "it is required");
                return new OrgRecord(level, code, Get("Department Name"), Get("Description"), Get("Plant Code"), true, values, rowNumber, sheetName);
            case OrganizationLevel.Warehouse:
                reader.MarkUsed("Business Unit Code");
                values["Warehouse type"] = Get("Warehouse Type");
                RequireParent(Get("Plant Code"), "Plant Code", "it is required");
                return new OrgRecord(level, code, Get("Warehouse Name"), Get("Description"), Get("Plant Code"), true, values, rowNumber, sheetName);
            case OrganizationLevel.ProductionLine:
                reader.MarkUsed("Plant Code");
                reader.MarkUsed("Business Unit Code");
                reader.MarkUsed("Area / Function");
                var areaCode = Get("Production Area Code");
                if (areaCode.Length == 0)
                {
                    var unitCode = Get("Production Unit Code");
                    RequireParent(unitCode, "Production Unit Code", "a line needs its production unit (or a Production Area Code)");
                    areaCode = unitCode.ToUpperInvariant() + "-AREA";
                    if (!explicitAreaCodes.Contains(areaCode) && derivedAreaCodes.Add(areaCode))
                    {
                        var areaName = areaFunctionOfUnit.GetValueOrDefault(unitCode);
                        var derivedValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        parsedRows.Add(new ParsedRow(
                            OrganizationLevel.ProductionArea,
                            "Production Areas (from the lines)",
                            rowNumber,
                            areaCode,
                            new OrgRecord(
                                OrganizationLevel.ProductionArea,
                                areaCode,
                                string.IsNullOrWhiteSpace(areaName) ? unitCode + " area" : areaName,
                                "Created from the production unit of the production lines",
                                unitCode,
                                true,
                                derivedValues,
                                rowNumber,
                                "Production Areas (from the lines)"),
                            null));
                    }
                }
                reader.MarkUsed("Production Unit Code");
                values["Manufacturing mode"] = Get("Manufacturing Mode");
                values["Takt time seconds"] = Get("Takt Time Seconds");
                return new OrgRecord(level, code, Get("Production Line Name"), Get("Description"), areaCode, true, values, rowNumber, sheetName);
            case OrganizationLevel.WorkCenter:
                reader.MarkUsed("Plant Code");
                reader.MarkUsed("Production Unit Code");
                reader.MarkUsed("Business Unit Code");
                RequireParent(Get("Production Line Code"), "Production Line Code", "it is required");
                var capacity = Get("Capacity Per Hour");
                var cycleTime = Get("Cycle Time (s)");
                if (capacity.Length == 0 && cycleTime.Length > 0)
                {
                    if (!decimal.TryParse(cycleTime, NumberStyles.Number, CultureInfo.InvariantCulture, out var cycleSeconds) || cycleSeconds <= 0)
                    {
                        throw new DomainException($"Cycle Time (s) '{cycleTime}' must be a number greater than 0.");
                    }
                    capacity = Math.Round(3600m / cycleSeconds, 4).ToString("0.####", CultureInfo.InvariantCulture);
                }
                values["Capacity per hour"] = capacity;
                var departmentCode = Get("Department Code");
                var costCenter = Get("Cost Center");
                if (costCenter.Length == 0 && departmentCode.Length > 0)
                {
                    costCenter = costCenterOfDepartment.GetValueOrDefault(departmentCode) ?? "";
                }
                values["Cost center"] = costCenter;
                return new OrgRecord(level, code, Get("Work Center Name"), Get("Description"), Get("Production Line Code"), true, values, rowNumber, sheetName);
            default:
                throw new DomainException("Unsupported level.");
        }
    }

    private static void RequireParent(string parentCode, string header, string reason)
    {
        if (string.IsNullOrWhiteSpace(parentCode))
        {
            throw new DomainException($"{header}: {reason}.");
        }
    }

    private static void AddColumnNotes(List<ImportRowResult> notes, SheetReader reader, SheetLayout layout)
    {
        var unused = reader.UnusedFilledHeaders();
        if (unused.Count > 0)
        {
            notes.Add(new ImportRowResult(
                reader.HeaderRowNumber,
                layout.SheetName,
                ImportRowOutcome.Skipped,
                "Columns not stored (the MES organization has no field for them): " + string.Join(", ", unused) + "."));
        }
        if (reader.HasInactiveStatus())
        {
            notes.Add(new ImportRowResult(
                reader.HeaderRowNumber,
                layout.SheetName,
                ImportRowOutcome.Skipped,
                "Rows with Status 'Inactive' are saved as active; deactivate them on the Organization screen."));
        }
    }

    // ---- small helpers ----

    internal static string Normalise(string text)
    {
        return new string(text.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
    }

    private static string TokenOf(OrgRecord record) => $"{record.Level}:{record.Code.ToUpperInvariant()}";

    private sealed record SheetLayout(
        OrganizationLevel Level,
        string SheetName,
        string[] AliasList,
        string CodeHeader,
        string NameHeader,
        IReadOnlyList<string> Headers,
        IReadOnlyList<string>? ParentHeaders = null)
    {
        public HashSet<string> Aliases { get; } = new(AliasList);

        public IReadOnlyList<string> RequiredParentHeaders => ParentHeaders ?? [];
    }

    /// <summary>One record of the organization, from the database, a sample or a sheet.</summary>
    private sealed record OrgRecord(
        OrganizationLevel Level,
        string Code,
        string Name,
        string Description,
        string ParentCode,
        bool IsActive,
        IReadOnlyDictionary<string, string> Values,
        int RowNumber = 0,
        string SheetName = "")
    {
        public string Cell(string header)
        {
            return header switch
            {
                "Code" => Code,
                "Name" => Name,
                "Description" => Description,
                _ => Values.TryGetValue(header, out var value) ? value : "",
            };
        }
    }

    /// <summary>All records with the lookups needed to find the ancestors of a record. Codes are treated as unique per level.</summary>
    private sealed class Hierarchy
    {
        private readonly Dictionary<string, OrgRecord> _recordsByToken = new(StringComparer.OrdinalIgnoreCase);

        public IEnumerable<OrgRecord> Records => _recordsByToken.Values;

        public void Add(OrgRecord record)
        {
            _recordsByToken[TokenOf(record)] = record;
        }

        public OrgRecord? Find(OrganizationLevel level, string code)
        {
            return _recordsByToken.GetValueOrDefault($"{level}:{code.ToUpperInvariant()}");
        }

        public OrgRecord? ParentOf(OrgRecord record)
        {
            return OrganizationLevels.ParentOf(record.Level) is { } parentLevel && record.ParentCode.Length > 0
                ? Find(parentLevel, record.ParentCode)
                : null;
        }

        public OrgRecord? AncestorOrSelf(OrgRecord record, OrganizationLevel level)
        {
            var current = record;
            for (var depth = 0; current is not null && depth < 20; depth++)
            {
                if (current.Level == level)
                {
                    return current;
                }
                current = ParentOf(current);
            }
            return null;
        }

        /// <summary>The record itself, its parents up to the company, and for a plant its business unit.</summary>
        public HashSet<string> Tokens(OrgRecord record)
        {
            var tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var current = record;
            for (var depth = 0; current is not null && depth < 20; depth++)
            {
                tokens.Add(TokenOf(current));
                if (current.Level == OrganizationLevel.Plant && current.Cell("Business unit code").Length > 0)
                {
                    tokens.Add($"{OrganizationLevel.BusinessUnit}:{current.Cell("Business unit code").ToUpperInvariant()}");
                }
                current = ParentOf(current);
            }
            return tokens;
        }
    }

    /// <summary>A sheet found in the uploaded workbook, with its heading row located.</summary>
    private sealed class SheetReader
    {
        private readonly Dictionary<string, int> _columnIndexByHeader;
        private readonly List<string> _headerTexts;
        private readonly HashSet<string> _usedHeaders = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<IReadOnlyList<string>, int> _rowNumbers = new(ReferenceEqualityComparer.Instance);

        private SheetReader(string name, int headerRowNumber, List<string> headerTexts, List<IReadOnlyList<string>> rows, IReadOnlyList<int> rowNumbers)
        {
            Name = name;
            HeaderRowNumber = headerRowNumber;
            _headerTexts = headerTexts;
            _columnIndexByHeader = new Dictionary<string, int>();
            for (var columnIndex = 0; columnIndex < headerTexts.Count; columnIndex++)
            {
                _columnIndexByHeader.TryAdd(Normalise(headerTexts[columnIndex]), columnIndex);
            }
            Rows = rows;
            for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                _rowNumbers[rows[rowIndex]] = rowNumbers[rowIndex];
            }
        }

        public string Name { get; }
        public int HeaderRowNumber { get; }
        public IReadOnlyList<IReadOnlyList<string>> Rows { get; }

        public static SheetReader? Find(RawSheet sheet, SheetLayout layout, string keyHeader)
        {
            var normalisedKey = Normalise(keyHeader);
            for (var rowIndex = 0; rowIndex < Math.Min(sheet.Rows.Count, HeaderSearchRows); rowIndex++)
            {
                if (!sheet.Rows[rowIndex].Any(cell => Normalise(cell) == normalisedKey))
                {
                    continue;
                }
                var dataRows = new List<IReadOnlyList<string>>();
                var rowNumbers = new List<int>();
                for (var dataIndex = rowIndex + 1; dataIndex < sheet.Rows.Count; dataIndex++)
                {
                    if (sheet.Rows[dataIndex].Any(cell => !string.IsNullOrWhiteSpace(cell)))
                    {
                        dataRows.Add(sheet.Rows[dataIndex]);
                        rowNumbers.Add(dataIndex + 1);
                    }
                }
                return new SheetReader(sheet.Name, rowIndex + 1, sheet.Rows[rowIndex].ToList(), dataRows, rowNumbers);
            }
            return null;
        }

        public bool Has(string header) => _columnIndexByHeader.ContainsKey(Normalise(header));

        public int RowNumberOf(IReadOnlyList<string> row) => _rowNumbers[row];

        public void MarkUsed(string header) => _usedHeaders.Add(Normalise(header));

        public string Get(IReadOnlyList<string> row, string header)
        {
            _usedHeaders.Add(Normalise(header));
            return _columnIndexByHeader.TryGetValue(Normalise(header), out var columnIndex) && columnIndex < row.Count
                ? row[columnIndex].Trim()
                : "";
        }

        public List<string> UnusedFilledHeaders()
        {
            var unused = new List<string>();
            for (var columnIndex = 0; columnIndex < _headerTexts.Count; columnIndex++)
            {
                var header = _headerTexts[columnIndex].Trim();
                if (header.Length == 0 || _usedHeaders.Contains(Normalise(header)))
                {
                    continue;
                }
                if (Rows.Any(row => columnIndex < row.Count && !string.IsNullOrWhiteSpace(row[columnIndex])))
                {
                    unused.Add(header);
                }
            }
            return unused;
        }

        public bool HasInactiveStatus()
        {
            return _columnIndexByHeader.TryGetValue("status", out var columnIndex)
                && Rows.Any(row => columnIndex < row.Count && row[columnIndex].Trim().Equals("Inactive", StringComparison.OrdinalIgnoreCase));
        }
    }
}
