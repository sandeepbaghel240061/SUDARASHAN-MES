using MES.Application.Spreadsheets;

namespace MES.API.Endpoints;

/// <summary>Excel import and export for every list that has an import definition (master data and others).</summary>
internal static class ExcelEndpoints
{
    private const string WorkbookContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static RouteGroupBuilder MapExcelEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/excel").WithTags("Excel import and export");

        group.MapGet(
                "/entities",
                (IExcelImportService excelImportService, CancellationToken cancellationToken) =>
                    excelImportService.ListEntitiesAsync(cancellationToken))
            .WithSummary("The lists the caller may export or import, with their columns.");

        group.MapGet(
                "/{entityKey}/scopes",
                (string entityKey, IExcelImportService excelImportService, CancellationToken cancellationToken) =>
                    excelImportService.ListScopesAsync(entityKey, cancellationToken))
            .WithSummary("For the organization workbook: the organizations (company, business unit, plant) a file can cover.");

        group.MapGet(
                "/{entityKey}/template",
                async (
                    string entityKey,
                    IExcelImportService excelImportService,
                    CancellationToken cancellationToken) =>
                {
                    var workbookBytes = await excelImportService.BuildTemplateAsync(entityKey, cancellationToken);
                    return TypedResults.File(workbookBytes, WorkbookContentType, $"{entityKey}-template.xlsx");
                })
            .WithSummary("An empty workbook with the column headings and an Instructions sheet (needs masterdata.import).");

        group.MapGet(
                "/{entityKey}/sample",
                async (
                    string entityKey,
                    string? scope,
                    IExcelImportService excelImportService,
                    CancellationToken cancellationToken) =>
                {
                    var workbookBytes = await excelImportService.BuildSampleAsync(entityKey, cancellationToken, scope);
                    return TypedResults.File(workbookBytes, WorkbookContentType, $"{entityKey}-sample.xlsx");
                })
            .WithSummary("A workbook with example rows that can be edited and imported as it is.");

        group.MapGet(
                "/{entityKey}/export",
                async (
                    string entityKey,
                    string? search,
                    bool? includeInactive,
                    string? format,
                    string? scope,
                    IExcelImportService excelImportService,
                    CancellationToken cancellationToken) =>
                {
                    if (string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase))
                    {
                        var csvBytes = await excelImportService.ExportCsvAsync(
                            entityKey, search, includeInactive ?? true, cancellationToken, scope);
                        return TypedResults.File(
                            csvBytes, "text/csv", $"{entityKey}-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv");
                    }
                    var workbookBytes = await excelImportService.ExportAsync(
                        entityKey,
                        search,
                        includeInactive ?? true,
                        cancellationToken,
                        scope);
                    return TypedResults.File(
                        workbookBytes,
                        WorkbookContentType,
                        $"{entityKey}-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
                })
            .WithSummary("The list as a workbook (default) or, with format=csv, as a CSV file, in the layout the import reads.");

        group.MapPost(
                "/{entityKey}/import",
                async (
                    string entityKey,
                    HttpRequest request,
                    IExcelImportService excelImportService,
                    CancellationToken cancellationToken,
                    bool? dryRun,
                    ExistingRecordMode? existing,
                    bool? skipInvalidRows,
                    string? scope) =>
                {
                    using var workbookStream = new MemoryStream();
                    await request.Body.CopyToAsync(workbookStream, cancellationToken);
                    workbookStream.Position = 0;
                    var importOptions = new ImportOptions(
                        existing ?? ExistingRecordMode.Update,
                        dryRun ?? true,
                        skipInvalidRows ?? false);
                    return await excelImportService.ImportAsync(
                        entityKey,
                        workbookStream,
                        importOptions,
                        cancellationToken,
                        scope);
                })
            .Accepts<byte[]>(WorkbookContentType)
            .WithSummary(
                "Send the .xlsx file as the request body. dryRun (default true) checks and reports without saving; "
                + "existing = Skip | Update | Reject; skipInvalidRows = true saves the good rows even when others fail.");

        group.MapPost(
                "/report",
                (ImportReport report, IExcelImportService excelImportService) =>
                    TypedResults.File(
                        excelImportService.BuildReportWorkbook(report),
                        WorkbookContentType,
                        $"{report.EntityKey}-import-report.xlsx"))
            .WithSummary("Turns an import report into a workbook (Summary and Rows sheets).");
        return api;
    }
}
