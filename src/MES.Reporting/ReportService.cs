using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Reporting;
using MES.Reporting.Datasets;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Reporting;

public interface IReportService
{
    /// <summary>The datasets the current user may read, with their fields.</summary>
    Task<IReadOnlyList<ReportDatasetInfo>> ListDatasetsAsync(CancellationToken cancellationToken = default);

    /// <summary>Runs a report that has not been saved (reporting.read plus the read permission of the dataset).</summary>
    Task<ReportResult> RunAsync(ReportSpecification specification, CancellationToken cancellationToken = default);

    /// <summary>Runs a report and returns it as CSV text (spreadsheet formulas in values are neutralized).</summary>
    Task<string> ExportCsvAsync(ReportSpecification specification, CancellationToken cancellationToken = default);

    /// <summary>Runs a report and returns it as an Excel workbook (.xlsx); values are written as text so formulas are never executed.</summary>
    Task<byte[]> ExportExcelAsync(ReportSpecification specification, CancellationToken cancellationToken = default);

    /// <summary>Runs a report and returns it as a PDF file (A4 landscape table).</summary>
    Task<byte[]> ExportPdfAsync(ReportSpecification specification, CancellationToken cancellationToken = default);

    /// <summary>The shared reports and the current user's own private reports.</summary>
    Task<IReadOnlyList<ReportDefinitionDto>> ListSavedAsync(CancellationToken cancellationToken = default);

    Task<ReportDefinitionDto> GetSavedAsync(Guid reportDefinitionId, CancellationToken cancellationToken = default);
    Task<ReportDefinitionDto> SaveAsync(ReportDefinitionRequest request, CancellationToken cancellationToken = default);
    Task<ReportDefinitionDto> UpdateSavedAsync(Guid reportDefinitionId, ReportDefinitionRequest request, CancellationToken cancellationToken = default);
    Task DeleteSavedAsync(Guid reportDefinitionId, CancellationToken cancellationToken = default);
    Task<ReportResult> RunSavedAsync(Guid reportDefinitionId, CancellationToken cancellationToken = default);
}

/// <summary>Runs reports over the built-in datasets and keeps saved report definitions.</summary>
internal sealed class ReportService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IEnumerable<IReportDataset> datasets,
    MES.Application.Spreadsheets.IWorkbookCodec workbookCodec,
    Microsoft.Extensions.Options.IOptions<ReportingOptions> reportingOptions) : IReportService
{
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task<IReadOnlyList<ReportDatasetInfo>> ListDatasetsAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Reporting.Read, cancellationToken);
        var visibleDatasets = new List<ReportDatasetInfo>();
        foreach (var dataset in datasets.OrderBy(dataset => dataset.Title))
        {
            if (await guard.HasAsync(dataset.ReadPermission, cancellationToken))
            {
                visibleDatasets.Add(new ReportDatasetInfo(dataset.Key, dataset.Title, dataset.Description, dataset.DateFieldKey, dataset.Fields));
            }
        }
        return visibleDatasets;
    }

    public async Task<ReportResult> RunAsync(ReportSpecification specification, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Reporting.Read, cancellationToken);
        return await RunCoreAsync(specification, cancellationToken);
    }

    public async Task<string> ExportCsvAsync(ReportSpecification specification, CancellationToken cancellationToken = default)
    {
        var result = await RunAsync(specification, cancellationToken);
        var header = result.Columns.Select(column => column.Label);
        var rows = result.Rows.Select(row => row.Select(FormatCell));
        return Csv.Write(header, rows);
    }

    public async Task<byte[]> ExportExcelAsync(ReportSpecification specification, CancellationToken cancellationToken = default)
    {
        var result = await RunAsync(specification, cancellationToken);
        var columns = result.Columns
            .Select(column => new MES.Application.Spreadsheets.SpreadsheetColumn(column.Label, column.Label))
            .ToList();
        var rows = result.Rows
            .Select(row => (IReadOnlyList<string>)row.Select(cellValue => FormatCell(cellValue) ?? string.Empty).ToList())
            .ToList();
        return workbookCodec.Write(specification.DatasetKey, columns, rows);
    }

    public async Task<byte[]> ExportPdfAsync(ReportSpecification specification, CancellationToken cancellationToken = default)
    {
        var result = await RunAsync(specification, cancellationToken);
        var headers = result.Columns.Select(column => column.Label).ToList();
        var rows = result.Rows
            .Select(row => (IReadOnlyList<string>)row.Select(cellValue => FormatCell(cellValue) ?? string.Empty).ToList())
            .ToList();
        return MES.Application.Spreadsheets.PdfTableWriter.Write($"Report: {specification.DatasetKey}", headers, rows);
    }

    public async Task<IReadOnlyList<ReportDefinitionDto>> ListSavedAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Reporting.Read, cancellationToken);
        var actor = guard.ActorName;
        var definitions = await db.ReportDefinitions.AsNoTracking()
            .Where(definition => definition.IsShared || definition.Owner == actor)
            .OrderBy(definition => definition.Name)
            .ToListAsync(cancellationToken);
        return definitions.Select(ToDto).ToList();
    }

    public async Task<ReportDefinitionDto> GetSavedAsync(Guid reportDefinitionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Reporting.Read, cancellationToken);
        return ToDto(await FindVisibleAsync(reportDefinitionId, cancellationToken));
    }

    public async Task<ReportDefinitionDto> SaveAsync(ReportDefinitionRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Reporting.Design, cancellationToken);
        await ValidateSpecificationAsync(request.Specification, cancellationToken);
        var definition = new ReportDefinition(
            request.Code,
            request.Name,
            request.Description,
            request.Specification.DatasetKey,
            JsonSerializer.Serialize(request.Specification, JsonOptions),
            request.IsShared,
            guard.ActorName);
        if (await db.ReportDefinitions.AnyAsync(existing => existing.Code == definition.Code, cancellationToken))
        {
            throw new ConflictException($"A report with code '{definition.Code}' already exists.");
        }
        db.ReportDefinitions.Add(definition);
        audit.Record(AuditAction.Created, nameof(ReportDefinition), definition.Id.ToString(), $"Saved report {definition.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task<ReportDefinitionDto> UpdateSavedAsync(
        Guid reportDefinitionId,
        ReportDefinitionRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Reporting.Design, cancellationToken);
        var definition = await FindOwnedAsync(reportDefinitionId, cancellationToken);
        await ValidateSpecificationAsync(request.Specification, cancellationToken);
        definition.Update(
            request.Name,
            request.Description,
            request.Specification.DatasetKey,
            JsonSerializer.Serialize(request.Specification, JsonOptions),
            request.IsShared);
        audit.Record(AuditAction.Updated, nameof(ReportDefinition), definition.Id.ToString(), $"Changed report {definition.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task DeleteSavedAsync(Guid reportDefinitionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Reporting.Design, cancellationToken);
        var definition = await FindOwnedAsync(reportDefinitionId, cancellationToken);
        db.ReportDefinitions.Remove(definition);
        audit.Record(AuditAction.Deleted, nameof(ReportDefinition), definition.Id.ToString(), $"Deleted report {definition.Code}");
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<ReportResult> RunSavedAsync(Guid reportDefinitionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Reporting.Read, cancellationToken);
        var definition = await FindVisibleAsync(reportDefinitionId, cancellationToken);
        return await RunCoreAsync(ReadSpecification(definition), cancellationToken);
    }

    /// <summary>Runs a saved report for the scheduled delivery (no sign-in: the schedule was set up by someone who may design reports) and returns the CSV.</summary>
    internal async Task<string> RunDefinitionAsSystemAsync(ReportDefinition definition, CancellationToken cancellationToken)
    {
        var result = await RunCoreAsync(ReadSpecification(definition), cancellationToken);
        var header = result.Columns.Select(column => column.Label);
        var rows = result.Rows.Select(row => row.Select(FormatCell));
        return Csv.Write(header, rows);
    }

    // ---- helpers ------------------------------------------------------------------------------

    private async Task<ReportResult> RunCoreAsync(ReportSpecification specification, CancellationToken cancellationToken)
    {
        specification = specification.WithEmptyListsInsteadOfNull();
        var dataset = await FindDatasetAsync(specification.DatasetKey, cancellationToken);
        var fieldsByKey = dataset.Fields.ToDictionary(field => field.Key, StringComparer.OrdinalIgnoreCase);
        try
        {
            ReportEngine.Validate(fieldsByKey, specification);
            var now = clock.UtcNow;
            var rowLimit = reportingOptions.Value.MaximumRows;
            var loaded = await dataset.LoadAsync(db, now, specification.From, specification.To, rowLimit, cancellationToken);
            return ReportEngine.Execute(dataset.Fields, loaded.Rows, specification, loaded.IsTruncated, now, rowLimit);
        }
        catch (ReportSpecificationException exception)
        {
            throw new ValidationFailedException(exception.Field, exception.Message);
        }
    }

    private async Task ValidateSpecificationAsync(ReportSpecification specification, CancellationToken cancellationToken)
    {
        specification = specification.WithEmptyListsInsteadOfNull();
        var dataset = await FindDatasetAsync(specification.DatasetKey, cancellationToken);
        var fieldsByKey = dataset.Fields.ToDictionary(field => field.Key, StringComparer.OrdinalIgnoreCase);
        try
        {
            ReportEngine.Validate(fieldsByKey, specification);
        }
        catch (ReportSpecificationException exception)
        {
            throw new ValidationFailedException(exception.Field, exception.Message);
        }
    }

    private async Task<IReportDataset> FindDatasetAsync(string datasetKey, CancellationToken cancellationToken)
    {
        var dataset = datasets.FirstOrDefault(candidate => string.Equals(candidate.Key, datasetKey, StringComparison.OrdinalIgnoreCase))
            ?? throw new ValidationFailedException("datasetKey", $"'{datasetKey}' is not a known dataset.");
        await guard.DemandAsync(dataset.ReadPermission, cancellationToken);
        return dataset;
    }

    private async Task<ReportDefinition> FindVisibleAsync(Guid reportDefinitionId, CancellationToken cancellationToken)
    {
        var actor = guard.ActorName;
        return await db.ReportDefinitions.AsNoTracking()
            .FirstOrDefaultAsync(
                definition => definition.Id == reportDefinitionId && (definition.IsShared || definition.Owner == actor),
                cancellationToken)
            ?? throw new NotFoundException("Report", reportDefinitionId);
    }

    private async Task<ReportDefinition> FindOwnedAsync(Guid reportDefinitionId, CancellationToken cancellationToken)
    {
        var definition = await db.ReportDefinitions
            .FirstOrDefaultAsync(existing => existing.Id == reportDefinitionId, cancellationToken)
            ?? throw new NotFoundException("Report", reportDefinitionId);
        if (!string.Equals(definition.Owner, guard.ActorName, StringComparison.OrdinalIgnoreCase))
        {
            // Another person's private report must not even be recognizable; a shared one is read-only for others.
            if (!definition.IsShared)
            {
                throw new NotFoundException("Report", reportDefinitionId);
            }
            throw new ConflictException($"Report {definition.Code} belongs to {definition.Owner}; only the owner can change or delete it.");
        }
        return definition;
    }

    private static ReportSpecification ReadSpecification(ReportDefinition definition)
    {
        return JsonSerializer.Deserialize<ReportSpecification>(definition.SpecificationJson, JsonOptions)
            ?? throw new ConflictException($"The specification of report {definition.Code} cannot be read.");
    }

    private static ReportDefinitionDto ToDto(ReportDefinition definition)
    {
        return new ReportDefinitionDto(
            definition.Id,
            definition.Code,
            definition.Name,
            definition.Description,
            definition.DatasetKey,
            ReadSpecification(definition),
            definition.IsShared,
            definition.Owner,
            definition.CreatedAtUtc,
            definition.ModifiedAtUtc);
    }

    private static string? FormatCell(object? cellValue)
    {
        return cellValue switch
        {
            null => null,
            bool flag => flag ? "Yes" : "No",
            DateTimeOffset date => date.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            decimal number => number.ToString("0.######", CultureInfo.InvariantCulture),
            _ => Convert.ToString(cellValue, CultureInfo.InvariantCulture),
        };
    }
}
