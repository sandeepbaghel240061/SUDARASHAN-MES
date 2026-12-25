namespace MES.Application.Spreadsheets;

/// <summary>One column of an import or export sheet.</summary>
/// <param name="Header">The column heading in row 1 of the sheet. Matching on import ignores case and spaces.</param>
/// <param name="Description">Plain-language help shown in the template's Instructions sheet.</param>
/// <param name="IsRequired">True when a row without a value is rejected.</param>
/// <param name="Example">A sample value shown in the template's Instructions sheet.</param>
public sealed record SpreadsheetColumn(string Header, string Description, bool IsRequired = false, string? Example = null);

/// <summary>A sheet read from a workbook: the heading texts and the data rows, all as text.</summary>
public sealed record SpreadsheetData(IReadOnlyList<string> Headers, IReadOnlyList<SpreadsheetRow> Rows);

/// <summary>One data row. RowNumber is the row as the user sees it in Excel (row 1 holds the headings).</summary>
public sealed record SpreadsheetRow(int RowNumber, IReadOnlyList<string> Cells);

/// <summary>What to do when a row names a record that already exists.</summary>
public enum ExistingRecordMode
{
    /// <summary>Leave the existing record as it is.</summary>
    Skip = 1,

    /// <summary>Change the existing record to match the row.</summary>
    Update = 2,

    /// <summary>Treat the row as an error.</summary>
    Reject = 3,
}

/// <summary>How an import behaves.</summary>
/// <param name="ExistingRecords">Handling of rows whose record already exists.</param>
/// <param name="DryRun">True to check everything and report, but save nothing.</param>
/// <param name="SkipInvalidRows">
/// False (the default) makes the import all-or-nothing: one bad row means nothing is saved.
/// True saves the good rows and reports the bad ones.
/// </param>
public sealed record ImportOptions(
    ExistingRecordMode ExistingRecords = ExistingRecordMode.Update,
    bool DryRun = true,
    bool SkipInvalidRows = false);

public enum ImportRowOutcome
{
    Created = 1,
    Updated = 2,
    Skipped = 3,
    Failed = 4,
}

public sealed record ImportRowResult(int RowNumber, string Key, ImportRowOutcome Outcome, string? Message);

/// <summary>The result of an import or a dry run.</summary>
public sealed record ImportReport(
    string EntityKey,
    string EntityTitle,
    bool WasDryRun,
    bool WasSaved,
    int CreatedCount,
    int UpdatedCount,
    int SkippedCount,
    int FailedCount,
    IReadOnlyList<ImportRowResult> Rows,
    string? FileProblem)
{
    public bool HasProblems => FailedCount > 0 || FileProblem is not null;
}

/// <summary>An entity that can be imported and exported, shown in the import dialog.</summary>
public sealed record ImportEntityInfo(
    string Key,
    string Title,
    string Section,
    IReadOnlyList<SpreadsheetColumn> Columns,
    bool CanImport,
    bool CanExport);

/// <summary>One sheet of a workbook as plain text rows. The first row is row 1 in Excel.</summary>
public sealed record RawSheet(string Name, IReadOnlyList<IReadOnlyList<string>> Rows);

/// <summary>One sheet to write into a workbook with several sheets.</summary>
public sealed record SheetContent(
    string Name,
    IReadOnlyList<SpreadsheetColumn> Columns,
    IReadOnlyList<IReadOnlyList<string>> Rows);

/// <summary>A choice of which part of a list an import, export or sample covers (for example one plant).</summary>
/// <param name="Value">Empty for everything, otherwise "Level:CODE".</param>
public sealed record ImportScopeOption(string Value, string Label);

/// <summary>Reads and writes .xlsx workbooks. Implemented in the infrastructure layer.</summary>
public interface IWorkbookCodec
{
    /// <summary>A workbook with a data sheet and, when instructions are given, an Instructions sheet.</summary>
    byte[] Write(
        string sheetName,
        IReadOnlyList<SpreadsheetColumn> columns,
        IReadOnlyList<IReadOnlyList<string>> rows,
        IReadOnlyList<SpreadsheetColumn>? instructionColumns = null);

    /// <summary>Reads the first sheet. Throws <see cref="InvalidWorkbookException"/> when the file is not a workbook.</summary>
    SpreadsheetData Read(Stream workbookStream);

    /// <summary>Every sheet of the workbook as text rows (used for workbooks with several sheets).</summary>
    IReadOnlyList<RawSheet> ReadAllSheets(Stream workbookStream);

    /// <summary>A workbook with one data sheet for each entry.</summary>
    byte[] WriteSheets(IReadOnlyList<SheetContent> sheets);

    /// <summary>A workbook that lists the row results of an import, for the user to correct and upload again.</summary>
    byte[] WriteReport(ImportReport report);
}

public sealed class InvalidWorkbookException(string message) : Exception(message);
