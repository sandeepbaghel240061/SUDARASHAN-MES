using System.Globalization;
using System.Text;
using MES.Infrastructure.Archive;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace MES.ReportingClient.Services;

/// <summary>Information about one available report, for lists.</summary>
public sealed record ReportDatasetInfo(
    string Key, string Title, string Description, string SummaryGroupName, bool RequiresMachine, IReadOnlyList<ReportColumn> Columns);

/// <summary>
/// Reads reports from the historical database (ODS) only. Speed comes from: filtering on tenant and time (index
/// columns), keyset paging instead of OFFSET, projecting only shown columns without change tracking, counting inside
/// the database and keeping those counts in memory for a short time, bounded date ranges and a command timeout.
/// </summary>
public sealed class OdsReportService(
    MesArchiveDbContext archiveDatabase,
    IMemoryCache memoryCache,
    IOptions<ReportingClientOptions> options,
    TimeProvider timeProvider)
{
    private static readonly IReadOnlyList<IOdsDataset> Datasets =
    [
        new StockMovementDataset(), new QualityMeasurementDataset(), new ReasonDataset(),
        new ProductionOrderDataset(), new MachineAlarmDataset(), new MachineStateDataset(),
    ];

    private readonly ReportingClientOptions settings = options.Value;

    /// <summary>Checks a request without reading data, so an export can still answer 400 before it sends the first byte.</summary>
    public void Validate(string datasetKey, ReportRequest request)
    {
        var dataset = FindDataset(datasetKey);
        ResolveRange(request);
        ResolveMachine(dataset, request);
        RequireTenant();
    }

    private void LimitCommandTime()
    {
        archiveDatabase.Database.SetCommandTimeout(Math.Max(1, settings.CommandTimeoutSeconds));
    }

    public IReadOnlyList<ReportDatasetInfo> ListDatasets()
    {
        return Datasets
            .Select(dataset => new ReportDatasetInfo(
                dataset.Key, dataset.Title, dataset.Description, dataset.SummaryGroupName, dataset.RequiresMachine, dataset.Columns))
            .ToList();
    }

    public async Task<ReportPage> QueryAsync(string datasetKey, ReportRequest request, CancellationToken cancellationToken)
    {
        LimitCommandTime();
        var dataset = FindDataset(datasetKey);
        var (fromUtc, toUtc) = ResolveRange(request);
        var machineId = ResolveMachine(dataset, request);
        var pageSize = Math.Clamp(request.PageSize ?? settings.PageSize, 1, settings.MaximumPageSize);
        var cursor = ParseCursor(request.Cursor);

        // One more row than the page tells us whether a next page exists, without a second COUNT query.
        var loadedRows = await dataset.LoadAsync(
            archiveDatabase, RequireTenant(), fromUtc, toUtc, cursor, machineId, pageSize + 1, cancellationToken);

        string? nextCursor = null;
        if (loadedRows.Count > pageSize)
        {
            loadedRows.RemoveAt(loadedRows.Count - 1);
            var lastRow = loadedRows[^1];
            nextCursor = FormatCursor(lastRow);
        }

        var rows = loadedRows.Select(row => row.Values).ToList();
        return new ReportPage(dataset.Key, dataset.Columns, rows, nextCursor, fromUtc, toUtc);
    }

    public async Task<ReportSummary> SummarizeAsync(string datasetKey, ReportRequest request, CancellationToken cancellationToken)
    {
        LimitCommandTime();
        var dataset = FindDataset(datasetKey);
        var (fromUtc, toUtc) = ResolveRange(request);
        var machineId = ResolveMachine(dataset, request);

        // The end of a default range moves every moment; rounding to the minute lets repeated views share one result.
        var cacheKey = $"summary|{dataset.Key}|{machineId}|{fromUtc.UtcTicks / TimeSpan.TicksPerMinute}|{toUtc.UtcTicks / TimeSpan.TicksPerMinute}";
        if (memoryCache.TryGetValue(cacheKey, out ReportSummary? cachedSummary) && cachedSummary is not null)
        {
            return cachedSummary;
        }

        var groups = await dataset.SummarizeAsync(archiveDatabase, RequireTenant(), fromUtc, toUtc, machineId, cancellationToken);
        var summary = new ReportSummary(dataset.Key, dataset.SummaryGroupName, groups, fromUtc, toUtc);
        memoryCache.Set(cacheKey, summary, TimeSpan.FromSeconds(Math.Max(0, settings.SummaryCacheSeconds)));
        return summary;
    }

    /// <summary>Writes the whole range as CSV in batches (keyset paging), so memory stays small however many rows there are.</summary>
    public async Task WriteCsvAsync(string datasetKey, ReportRequest request, Stream output, CancellationToken cancellationToken)
    {
        LimitCommandTime();
        var dataset = FindDataset(datasetKey);
        var (fromUtc, toUtc) = ResolveRange(request);
        var machineId = ResolveMachine(dataset, request);
        var batchSize = Math.Clamp(settings.ExportBatchSize, 100, 10000);

        await using var writer = new StreamWriter(output, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true);
        await writer.WriteLineAsync(string.Join(',', dataset.Columns.Select(column => EscapeCsv(column.Title))));

        ReportCursor? cursor = null;
        while (true)
        {
            var batch = await dataset.LoadAsync(
                archiveDatabase, RequireTenant(), fromUtc, toUtc, cursor, machineId, batchSize, cancellationToken);
            foreach (var row in batch)
            {
                await writer.WriteLineAsync(string.Join(',', row.Values.Select(value => EscapeCsv(FormatValue(value)))));
            }

            if (batch.Count < batchSize)
            {
                break;
            }

            var lastRow = batch[^1];
            cursor = new ReportCursor(lastRow.At, lastRow.Id);
        }

        await writer.FlushAsync(cancellationToken);
    }

    private IOdsDataset FindDataset(string datasetKey)
    {
        return Datasets.FirstOrDefault(dataset => string.Equals(dataset.Key, datasetKey, StringComparison.OrdinalIgnoreCase))
            ?? throw new ReportRequestException($"Unknown report '{datasetKey}'.");
    }

    private Guid RequireTenant()
    {
        if (settings.TenantId == Guid.Empty)
        {
            throw new ReportRequestException("ReportingClient:TenantId is not configured.");
        }

        return settings.TenantId;
    }

    private (DateTimeOffset FromUtc, DateTimeOffset ToUtc) ResolveRange(ReportRequest request)
    {
        var toUtc = request.ToUtc ?? timeProvider.GetUtcNow();
        var fromUtc = request.FromUtc ?? toUtc.AddDays(-Math.Max(1, settings.DefaultDays));
        if (fromUtc > toUtc)
        {
            throw new ReportRequestException("The start of the range is after its end.");
        }

        if ((toUtc - fromUtc).TotalDays > settings.MaximumDays)
        {
            throw new ReportRequestException($"The range may be at most {settings.MaximumDays} days. Read longer periods in several parts.");
        }

        return (fromUtc, toUtc);
    }

    private static Guid? ResolveMachine(IOdsDataset dataset, ReportRequest request)
    {
        if (dataset.RequiresMachine && request.MachineId is null)
        {
            throw new ReportRequestException($"The report '{dataset.Title}' needs a machine id.");
        }

        return request.MachineId;
    }

    private static string FormatCursor(ReportRow row)
    {
        return $"{row.At.UtcTicks.ToString(CultureInfo.InvariantCulture)}.{row.Id:N}";
    }

    private static ReportCursor? ParseCursor(string? cursorText)
    {
        if (string.IsNullOrWhiteSpace(cursorText))
        {
            return null;
        }

        var parts = cursorText.Split('.');
        if (parts.Length == 2
            && long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
            && ticks <= DateTime.MaxValue.Ticks
            && Guid.TryParseExact(parts[1], "N", out var id))
        {
            return new ReportCursor(new DateTimeOffset(ticks, TimeSpan.Zero), id);
        }

        throw new ReportRequestException("The page cursor is not valid.");
    }

    private static string FormatValue(object? value)
    {
        return value switch
        {
            null => "",
            DateTimeOffset moment => moment.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? "",
        };
    }

    private static string EscapeCsv(string text)
    {
        // A leading = + - @ would be run as a formula by Excel: prefix it so it stays text.
        if (text.Length > 0 && "=+-@".Contains(text[0]) && !decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
        {
            text = "'" + text;
        }

        if (text.Contains(',') || text.Contains('"') || text.Contains('\n') || text.Contains('\r'))
        {
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }

        return text;
    }
}
