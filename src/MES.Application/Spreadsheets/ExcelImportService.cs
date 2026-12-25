using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;

namespace MES.Application.Spreadsheets;

/// <summary>Excel import and export for the lists that have an <see cref="IExcelImportDefinition"/>.</summary>
public interface IExcelImportService
{
    /// <summary>The lists the current user may export or import.</summary>
    Task<IReadOnlyList<ImportEntityInfo>> ListEntitiesAsync(CancellationToken cancellationToken = default);

    /// <summary>An empty workbook with the right headings and an Instructions sheet.</summary>
    Task<byte[]> BuildTemplateAsync(string entityKey, CancellationToken cancellationToken = default);

    /// <summary>A workbook with example rows that can be edited and imported as it is.</summary>
    Task<byte[]> BuildSampleAsync(string entityKey, CancellationToken cancellationToken = default);

    /// <summary>The records of the list, in the same layout the import reads.</summary>
    Task<byte[]> ExportAsync(
        string entityKey,
        string? search,
        bool includeInactive,
        CancellationToken cancellationToken = default);

    /// <summary>Checks an uploaded workbook (dry run) or imports it, depending on the options.</summary>
    Task<ImportReport> ImportAsync(
        string entityKey,
        Stream workbookStream,
        ImportOptions options,
        CancellationToken cancellationToken = default);

    /// <summary>A workbook listing the result of every row, for fixing errors and uploading again.</summary>
    byte[] BuildReportWorkbook(ImportReport report);
}

internal sealed class ExcelImportService(
    IEnumerable<IExcelImportDefinition> definitions,
    IWorkbookCodec workbookCodec,
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    IAuditTrail audit) : IExcelImportService
{
    /// <summary>Largest number of data rows accepted in one upload, to keep one request quick.</summary>
    public const int MaximumRowCount = 5000;

    public async Task<IReadOnlyList<ImportEntityInfo>> ListEntitiesAsync(CancellationToken cancellationToken = default)
    {
        var entityInfos = new List<ImportEntityInfo>();
        foreach (var definition in definitions.OrderBy(definition => definition.Section).ThenBy(definition => definition.Title))
        {
            var canImport = definition.SupportsImport && await guard.HasAsync(definition.ImportPermission, cancellationToken);
            var canExport = await guard.HasAsync(definition.ExportPermission, cancellationToken);
            if (canImport || canExport)
            {
                entityInfos.Add(new ImportEntityInfo(
                    definition.Key,
                    definition.Title,
                    definition.Section,
                    definition.Columns,
                    canImport,
                    canExport));
            }
        }
        return entityInfos;
    }

    public async Task<byte[]> BuildTemplateAsync(string entityKey, CancellationToken cancellationToken = default)
    {
        var definition = FindImportable(entityKey);
        await guard.DemandAsync(definition.ImportPermission, cancellationToken);
        return workbookCodec.Write(definition.Title, definition.Columns, [], definition.Columns);
    }

    public async Task<byte[]> BuildSampleAsync(string entityKey, CancellationToken cancellationToken = default)
    {
        var definition = FindImportable(entityKey);
        await guard.DemandAsync(definition.ImportPermission, cancellationToken);
        await definition.PrepareAsync(cancellationToken);
        var sampleRows = await definition.BuildSampleRowsAsync(cancellationToken);
        return workbookCodec.Write(definition.Title, definition.Columns, sampleRows, definition.Columns);
    }

    public async Task<byte[]> ExportAsync(
        string entityKey,
        string? search,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var definition = Find(entityKey);
        await guard.DemandAsync(definition.ExportPermission, cancellationToken);
        var rows = await definition.ExportRowsAsync(search, includeInactive, cancellationToken);
        audit.Record(
            AuditAction.BusinessEvent,
            "ExcelExport",
            definition.Key,
            $"Exported {rows.Count} {definition.Title} rows to Excel",
            new { search, includeInactive, rowCount = rows.Count });
        await dbContext.SaveChangesAsync(cancellationToken);
        return workbookCodec.Write(definition.Title, definition.Columns, rows);
    }

    public byte[] BuildReportWorkbook(ImportReport report)
    {
        return workbookCodec.WriteReport(report);
    }

    public async Task<ImportReport> ImportAsync(
        string entityKey,
        Stream workbookStream,
        ImportOptions options,
        CancellationToken cancellationToken = default)
    {
        var definition = FindImportable(entityKey);
        await guard.DemandAsync(definition.ImportPermission, cancellationToken);

        SpreadsheetData spreadsheet;
        try
        {
            spreadsheet = workbookCodec.Read(workbookStream);
        }
        catch (InvalidWorkbookException exception)
        {
            return RejectedFile(definition, options, exception.Message);
        }

        var headerProblem = FindHeaderProblem(definition, spreadsheet, out var columnIndexByHeader);
        if (headerProblem is not null)
        {
            return RejectedFile(definition, options, headerProblem);
        }
        var dataRows = spreadsheet.Rows.Where(row => row.Cells.Any(cell => !string.IsNullOrWhiteSpace(cell))).ToList();
        if (dataRows.Count == 0)
        {
            return RejectedFile(definition, options, "The sheet has no data rows.");
        }
        if (dataRows.Count > MaximumRowCount)
        {
            return RejectedFile(
                definition,
                options,
                $"The sheet has {dataRows.Count} rows. Upload at most {MaximumRowCount} rows at a time.");
        }

        var rowResults = new List<ImportRowResult>();
        var saved = false;
        try
        {
            await dbContext.InTransactionAsync(
                async () =>
                {
                    await definition.PrepareAsync(cancellationToken);
                    await ProcessRowsAsync(definition, dataRows, columnIndexByHeader, options, rowResults, cancellationToken);
                    var hasFailures = rowResults.Any(rowResult => rowResult.Outcome == ImportRowOutcome.Failed);
                    var mustDiscard = options.DryRun || (hasFailures && !options.SkipInvalidRows);
                    if (mustDiscard)
                    {
                        // Leaving the transaction without a commit undoes everything the rows did.
                        throw new DiscardImportException();
                    }
                    saved = true;
                },
                cancellationToken);
        }
        catch (DiscardImportException)
        {
            saved = false;
        }
        dbContext.DiscardUnsavedChanges();

        var report = BuildReport(definition, options, saved, rowResults, null);
        await RecordAuditAsync(definition, report, cancellationToken);
        return report;
    }

    private async Task ProcessRowsAsync(
        IExcelImportDefinition definition,
        IReadOnlyList<SpreadsheetRow> dataRows,
        IReadOnlyDictionary<string, int> columnIndexByHeader,
        ImportOptions options,
        List<ImportRowResult> rowResults,
        CancellationToken cancellationToken)
    {
        var keysSeenInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var dataRow in dataRows)
        {
            var cellsByHeader = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (header, columnIndex) in columnIndexByHeader)
            {
                cellsByHeader[header] = columnIndex < dataRow.Cells.Count ? dataRow.Cells[columnIndex] : "";
            }
            var rowValues = new ImportRowValues(dataRow.RowNumber, cellsByHeader);
            var rowKey = "";
            try
            {
                rowKey = definition.KeyOf(rowValues)
                    ?? throw new DomainException("The first column (the code) is required.");
                if (!keysSeenInFile.Add(rowKey))
                {
                    throw new DomainException($"{rowKey} appears more than once in the file.");
                }
                var recordExists = await definition.ExistsAsync(rowKey, cancellationToken);
                if (recordExists && options.ExistingRecords == ExistingRecordMode.Skip)
                {
                    rowResults.Add(new ImportRowResult(
                        dataRow.RowNumber,
                        rowKey,
                        ImportRowOutcome.Skipped,
                        "Already exists; left as it is."));
                    continue;
                }
                if (recordExists && options.ExistingRecords == ExistingRecordMode.Reject)
                {
                    throw new DomainException($"{rowKey} already exists.");
                }
                await definition.SaveRowAsync(rowValues, recordExists, cancellationToken);
                rowResults.Add(new ImportRowResult(
                    dataRow.RowNumber,
                    rowKey,
                    recordExists ? ImportRowOutcome.Updated : ImportRowOutcome.Created,
                    null));
            }
            catch (Exception exception) when (exception is DomainException or ApplicationErrorException
                and not ForbiddenException and not UnauthenticatedException)
            {
                // Forget the half-finished row so it is not saved together with the next good one.
                dbContext.DiscardUnsavedChanges();
                rowResults.Add(new ImportRowResult(
                    dataRow.RowNumber,
                    rowKey,
                    ImportRowOutcome.Failed,
                    DescribeFailure(exception)));
            }
        }
    }

    private static string DescribeFailure(Exception exception)
    {
        if (exception is ValidationFailedException validationFailure)
        {
            return string.Join(
                " ",
                validationFailure.Errors.SelectMany(errorsOfField => errorsOfField.Value));
        }
        return exception.Message;
    }

    private static string? FindHeaderProblem(
        IExcelImportDefinition definition,
        SpreadsheetData spreadsheet,
        out Dictionary<string, int> columnIndexByHeader)
    {
        var foundColumnIndexes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        columnIndexByHeader = foundColumnIndexes;
        for (var columnIndex = 0; columnIndex < spreadsheet.Headers.Count; columnIndex++)
        {
            var normalisedSheetHeader = NormaliseHeader(spreadsheet.Headers[columnIndex]);
            var matchingColumn = definition.Columns.FirstOrDefault(
                column => NormaliseHeader(column.Header) == normalisedSheetHeader);
            if (matchingColumn is not null && !foundColumnIndexes.ContainsKey(matchingColumn.Header))
            {
                foundColumnIndexes[matchingColumn.Header] = columnIndex;
            }
        }
        var missingRequiredColumns = definition.Columns
            .Where(column => column.IsRequired && !foundColumnIndexes.ContainsKey(column.Header))
            .Select(column => column.Header)
            .ToList();
        return missingRequiredColumns.Count == 0
            ? null
            : $"Row 1 must contain these columns: {string.Join(", ", missingRequiredColumns)}. "
              + "Download the template to get the right headings.";
    }

    private static string NormaliseHeader(string header)
    {
        return new string(header.Where(character => !char.IsWhiteSpace(character) && character != '*').ToArray())
            .ToLowerInvariant();
    }

    private static ImportReport RejectedFile(IExcelImportDefinition definition, ImportOptions options, string problem)
    {
        return BuildReport(definition, options, false, [], problem);
    }

    private static ImportReport BuildReport(
        IExcelImportDefinition definition,
        ImportOptions options,
        bool saved,
        IReadOnlyList<ImportRowResult> rowResults,
        string? fileProblem)
    {
        return new ImportReport(
            definition.Key,
            definition.Title,
            options.DryRun,
            saved,
            rowResults.Count(rowResult => rowResult.Outcome == ImportRowOutcome.Created),
            rowResults.Count(rowResult => rowResult.Outcome == ImportRowOutcome.Updated),
            rowResults.Count(rowResult => rowResult.Outcome == ImportRowOutcome.Skipped),
            rowResults.Count(rowResult => rowResult.Outcome == ImportRowOutcome.Failed),
            rowResults,
            fileProblem);
    }

    private async Task RecordAuditAsync(
        IExcelImportDefinition definition,
        ImportReport report,
        CancellationToken cancellationToken)
    {
        var action = report.WasDryRun ? "Dry run of an import" : report.WasSaved ? "Import" : "Rejected import";
        audit.Record(
            AuditAction.BusinessEvent,
            "ExcelImport",
            definition.Key,
            $"{action} of {definition.Title}: {report.CreatedCount} created, {report.UpdatedCount} updated, "
            + $"{report.SkippedCount} skipped, {report.FailedCount} failed",
            new
            {
                report.WasDryRun,
                report.WasSaved,
                report.CreatedCount,
                report.UpdatedCount,
                report.SkippedCount,
                report.FailedCount,
                report.FileProblem,
            });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private IExcelImportDefinition FindImportable(string entityKey)
    {
        var definition = Find(entityKey);
        return definition.SupportsImport
            ? definition
            : throw new ConflictException($"{definition.Title} can only be exported to Excel, not imported.");
    }

    private IExcelImportDefinition Find(string entityKey)
    {
        return definitions.FirstOrDefault(
                definition => string.Equals(definition.Key, entityKey, StringComparison.OrdinalIgnoreCase))
            ?? throw new NotFoundException("Import type", entityKey);
    }

    private sealed class DiscardImportException : Exception;
}
