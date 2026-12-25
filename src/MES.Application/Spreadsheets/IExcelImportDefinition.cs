namespace MES.Application.Spreadsheets;

/// <summary>
/// Describes one importable and exportable list. Application modules register one implementation per list; the
/// generic <see cref="IExcelImportService"/> does everything else (template, validation, dry run, audit).
/// </summary>
public interface IExcelImportDefinition
{
    /// <summary>A short stable name used in URLs and the audit trail, for example "materials".</summary>
    string Key { get; }

    string Title { get; }

    /// <summary>The sidebar section the list belongs to, for example "Master data".</summary>
    string Section { get; }

    /// <summary>Permission needed to download the template and to import.</summary>
    string ImportPermission { get; }

    /// <summary>Permission needed to export the list.</summary>
    string ExportPermission { get; }

    IReadOnlyList<SpreadsheetColumn> Columns { get; }

    /// <summary>
    /// False for lists that can only be exported (for example inventory movements, which are recorded by business
    /// actions and never loaded from a sheet).
    /// </summary>
    bool SupportsImport => true;

    /// <summary>The current records as text cells, in the order of <see cref="Columns"/>.</summary>
    Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search,
        bool includeInactive,
        CancellationToken cancellationToken);

    /// <summary>Called once before the rows, to load lookups (units, plants...) shared by all rows.</summary>
    Task PrepareAsync(CancellationToken cancellationToken);

    /// <summary>The value that identifies the row's record (normally the code), or null when it is missing.</summary>
    string? KeyOf(ImportRowValues row);

    /// <summary>Whether a record with this key exists already.</summary>
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken);

    /// <summary>Creates or updates the record. Throws a domain exception to reject the row.</summary>
    Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken);

    /// <summary>
    /// Example rows for the sample file. The sample is meant to be imported as it is, so values that point to other
    /// records (a unit, a plant) are replaced by records that exist. The default is one row of the column examples.
    /// </summary>
    Task<IReadOnlyList<IReadOnlyList<string>>> BuildSampleRowsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<string> exampleRow = Columns.Select(column => column.Example ?? "").ToList();
        return Task.FromResult<IReadOnlyList<IReadOnlyList<string>>>([exampleRow]);
    }
}
