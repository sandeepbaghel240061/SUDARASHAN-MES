using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Shared.Security;

namespace MES.Application.Spreadsheets;

/// <summary>Excel import and export for the lists that have an <see cref="IExcelImportDefinition"/>.</summary>
public interface IExcelImportService
{
    /// <summary>The lists the current user may export or import.</summary>
    Task<IReadOnlyList<ImportEntityInfo>> ListEntitiesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// For a list that covers a whole hierarchy (the organization workbook): the parts the user can choose, such as one
    /// plant. Empty for every other list.
    /// </summary>
    Task<IReadOnlyList<ImportScopeOption>> ListScopesAsync(string entityKey, CancellationToken cancellationToken = default);

    /// <summary>An empty workbook with the right headings and an Instructions sheet.</summary>
    Task<byte[]> BuildTemplateAsync(string entityKey, CancellationToken cancellationToken = default);

    /// <summary>A workbook with example rows that can be edited and imported as it is.</summary>
    Task<byte[]> BuildSampleAsync(string entityKey, CancellationToken cancellationToken = default, string? scope = null);

    /// <summary>The records of the list, in the same layout the import reads.</summary>
    Task<byte[]> ExportAsync(
        string entityKey,
        string? search,
        bool includeInactive,
        CancellationToken cancellationToken = default,
        string? scope = null);

    /// <summary>Checks an uploaded workbook (dry run) or imports it, depending on the options.</summary>
    Task<ImportReport> ImportAsync(
        string entityKey,
        Stream workbookStream,
        ImportOptions options,
        CancellationToken cancellationToken = default,
        string? scope = null);

    /// <summary>The same rows as <see cref="ExportAsync"/> as a CSV file (UTF-8 with byte order mark, opens in Excel).</summary>
    Task<byte[]> ExportCsvAsync(
        string entityKey,
        string? search,
        bool includeInactive,
        CancellationToken cancellationToken = default,
        string? scope = null);

    /// <summary>A workbook listing the result of every row, for fixing errors and uploading again.</summary>
    byte[] BuildReportWorkbook(ImportReport report);
}

internal sealed class ExcelImportService(
    IEnumerable<IExcelImportDefinition> definitions,
    IWorkbookCodec workbookCodec,
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    IAuditTrail audit,
    IOrganizationWorkbook organizationWorkbook,
    Microsoft.Extensions.Options.IOptions<SpreadsheetOptions> spreadsheetOptions) : IExcelImportService
{
    private int MaximumRowCount => spreadsheetOptions.Value.MaximumImportRows;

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
        var canImportOrganization = await guard.HasAsync(Permissions.Organization.Manage, cancellationToken);
        var canExportOrganization = await guard.HasAsync(Permissions.Organization.Read, cancellationToken);
        if (canImportOrganization || canExportOrganization)
        {
            entityInfos.Insert(0, new ImportEntityInfo(
                OrganizationWorkbookKeys.Key,
                OrganizationWorkbookKeys.Title,
                "Organization",
                [],
                canImportOrganization,
                canExportOrganization));
        }
        return entityInfos;
    }

    public async Task<IReadOnlyList<ImportScopeOption>> ListScopesAsync(string entityKey, CancellationToken cancellationToken = default)
    {
        if (!IsOrganizationWorkbook(entityKey))
        {
            return [];
        }
        await guard.DemandAsync(Permissions.Organization.Read, cancellationToken);
        return await organizationWorkbook.ListScopesAsync(cancellationToken);
    }

    private static bool IsOrganizationWorkbook(string entityKey)
    {
        return string.Equals(entityKey, OrganizationWorkbookKeys.Key, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<byte[]> BuildTemplateAsync(string entityKey, CancellationToken cancellationToken = default)
    {
        if (IsOrganizationWorkbook(entityKey))
        {
            await guard.DemandAsync(Permissions.Organization.Manage, cancellationToken);
            return await organizationWorkbook.BuildTemplateAsync(cancellationToken);
        }
        var definition = FindImportable(entityKey);
        await guard.DemandAsync(definition.ImportPermission, cancellationToken);
        return workbookCodec.Write(definition.Title, definition.Columns, [], definition.Columns);
    }

    public async Task<byte[]> BuildSampleAsync(string entityKey, CancellationToken cancellationToken = default, string? scope = null)
    {
        if (IsOrganizationWorkbook(entityKey))
        {
            await guard.DemandAsync(Permissions.Organization.Manage, cancellationToken);
            return await organizationWorkbook.BuildSampleAsync(scope, cancellationToken);
        }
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
        CancellationToken cancellationToken = default,
        string? scope = null)
    {
        if (IsOrganizationWorkbook(entityKey))
        {
            return await ExportOrganizationAsync(scope, includeInactive, "Excel", cancellationToken);
        }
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

    public async Task<byte[]> ExportCsvAsync(
        string entityKey,
        string? search,
        bool includeInactive,
        CancellationToken cancellationToken = default,
        string? scope = null)
    {
        if (IsOrganizationWorkbook(entityKey))
        {
            return await ExportOrganizationAsync(scope, includeInactive, "CSV", cancellationToken);
        }
        var definition = Find(entityKey);
        await guard.DemandAsync(definition.ExportPermission, cancellationToken);
        var rows = await definition.ExportRowsAsync(search, includeInactive, cancellationToken);
        audit.Record(
            AuditAction.BusinessEvent,
            "ExcelExport",
            definition.Key,
            $"Exported {rows.Count} {definition.Title} rows to CSV",
            new { search, includeInactive, rowCount = rows.Count, format = "csv" });
        await dbContext.SaveChangesAsync(cancellationToken);
        return CsvWriter.Write(definition.Columns.Select(column => column.Header).ToList(), rows);
    }

    private async Task<byte[]> ExportOrganizationAsync(
        string? scope, bool includeInactive, string format, CancellationToken cancellationToken)
    {
        await guard.DemandAsync(Permissions.Organization.Read, cancellationToken);
        var bytes = format == "CSV"
            ? await organizationWorkbook.ExportCsvAsync(scope, includeInactive, cancellationToken)
            : await organizationWorkbook.ExportAsync(scope, includeInactive, cancellationToken);
        audit.Record(
            AuditAction.BusinessEvent,
            "ExcelExport",
            OrganizationWorkbookKeys.Key,
            $"Exported the organization ({(string.IsNullOrWhiteSpace(scope) ? "everything" : scope)}) to {format}",
            new { scope, includeInactive, format });
        await dbContext.SaveChangesAsync(cancellationToken);
        return bytes;
    }

    public byte[] BuildReportWorkbook(ImportReport report)
    {
        return workbookCodec.WriteReport(report);
    }

    public async Task<ImportReport> ImportAsync(
        string entityKey,
        Stream workbookStream,
        ImportOptions options,
        CancellationToken cancellationToken = default,
        string? scope = null)
    {
        if (IsOrganizationWorkbook(entityKey))
        {
            return await ImportOrganizationAsync(workbookStream, options, scope, cancellationToken);
        }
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
            await ProcessRowAsync(
                definition, new ImportRowValues(dataRow.RowNumber, cellsByHeader), keysSeenInFile, "", options, rowResults, cancellationToken);
        }
    }

    private async Task ProcessRowAsync(
        IExcelImportDefinition definition,
        ImportRowValues rowValues,
        HashSet<string> keysSeenInFile,
        string keyPrefix,
        ImportOptions options,
        List<ImportRowResult> rowResults,
        CancellationToken cancellationToken)
    {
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
                    rowValues.RowNumber, keyPrefix + rowKey, ImportRowOutcome.Skipped, "Already exists; left as it is."));
                return;
            }
            if (recordExists && options.ExistingRecords == ExistingRecordMode.Reject)
            {
                throw new DomainException($"{rowKey} already exists.");
            }
            await definition.SaveRowAsync(rowValues, recordExists, cancellationToken);
            rowResults.Add(new ImportRowResult(
                rowValues.RowNumber,
                keyPrefix + rowKey,
                recordExists ? ImportRowOutcome.Updated : ImportRowOutcome.Created,
                null));
        }
        catch (Exception exception) when (exception is DomainException or ApplicationErrorException
            and not ForbiddenException and not UnauthenticatedException)
        {
            // Forget the half-finished row so it is not saved together with the next good one.
            dbContext.DiscardUnsavedChanges();
            rowResults.Add(new ImportRowResult(
                rowValues.RowNumber, keyPrefix + rowKey, ImportRowOutcome.Failed, DescribeFailure(exception)));
        }
    }

    /// <summary>Imports the organization workbook: all sheets in one transaction, parents before children.</summary>
    private async Task<ImportReport> ImportOrganizationAsync(
        Stream workbookStream, ImportOptions options, string? scope, CancellationToken cancellationToken)
    {
        await guard.DemandAsync(Permissions.Organization.Manage, cancellationToken);
        var parsed = await organizationWorkbook.ParseAsync(workbookStream, scope, cancellationToken);
        if (parsed.FileProblem is not null)
        {
            return BuildOrganizationReport(options, false, parsed.Notes, parsed.FileProblem);
        }

        var rowResults = new List<ImportRowResult>();
        var saved = false;
        try
        {
            await dbContext.InTransactionAsync(
                async () =>
                {
                    foreach (var batch in parsed.Batches)
                    {
                        // Parents saved by the previous sheets are visible to this sheet's lookups.
                        await batch.Definition.PrepareAsync(cancellationToken);
                        var keysSeenInSheet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        var keyPrefix = batch.SheetName + ": ";
                        foreach (var batchRow in batch.Rows)
                        {
                            if (batchRow.Problem is not null)
                            {
                                rowResults.Add(new ImportRowResult(
                                    batchRow.RowNumber, keyPrefix + batchRow.Key, ImportRowOutcome.Failed, batchRow.Problem));
                                continue;
                            }
                            if (batchRow.SkipNote is not null)
                            {
                                rowResults.Add(new ImportRowResult(
                                    batchRow.RowNumber, keyPrefix + batchRow.Key, ImportRowOutcome.Skipped, batchRow.SkipNote));
                                continue;
                            }
                            await ProcessRowAsync(
                                batch.Definition,
                                new ImportRowValues(batchRow.RowNumber, batchRow.Cells),
                                keysSeenInSheet,
                                keyPrefix,
                                options,
                                rowResults,
                                cancellationToken);
                        }
                    }
                    var hasFailures = rowResults.Any(rowResult => rowResult.Outcome == ImportRowOutcome.Failed);
                    if (options.DryRun || (hasFailures && !options.SkipInvalidRows))
                    {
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

        var report = BuildOrganizationReport(options, saved, rowResults.Concat(parsed.Notes).ToList(), null);
        audit.Record(
            AuditAction.BusinessEvent,
            "ExcelImport",
            OrganizationWorkbookKeys.Key,
            $"{(report.WasDryRun ? "Dry run of an import" : report.WasSaved ? "Import" : "Rejected import")} of the organization workbook"
            + $" ({(string.IsNullOrWhiteSpace(scope) ? "everything" : scope)}): {report.CreatedCount} created, "
            + $"{report.UpdatedCount} updated, {report.SkippedCount} skipped, {report.FailedCount} failed",
            new { scope, report.WasDryRun, report.WasSaved, report.CreatedCount, report.UpdatedCount, report.SkippedCount, report.FailedCount });
        await dbContext.SaveChangesAsync(cancellationToken);
        return report;
    }

    private static ImportReport BuildOrganizationReport(
        ImportOptions options, bool saved, IReadOnlyList<ImportRowResult> rowResults, string? fileProblem)
    {
        return new ImportReport(
            OrganizationWorkbookKeys.Key,
            OrganizationWorkbookKeys.Title,
            options.DryRun,
            saved,
            rowResults.Count(rowResult => rowResult.Outcome == ImportRowOutcome.Created),
            rowResults.Count(rowResult => rowResult.Outcome == ImportRowOutcome.Updated),
            rowResults.Count(rowResult => rowResult.Outcome == ImportRowOutcome.Skipped),
            rowResults.Count(rowResult => rowResult.Outcome == ImportRowOutcome.Failed),
            rowResults,
            fileProblem);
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
