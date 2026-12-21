using MES.Application.Abstractions;

namespace MES.Reporting.Datasets;

/// <summary>One row of a dataset: field key to value (text, decimal, DateTimeOffset, bool or null).</summary>
public sealed class ReportRow : Dictionary<string, object?>
{
    public ReportRow() : base(StringComparer.OrdinalIgnoreCase) { }
}

/// <summary>What a dataset returns: the rows and whether more rows existed than the limit allowed.</summary>
public sealed record ReportDatasetRows(IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows, bool IsTruncated);

/// <summary>
/// A named, read-only view of one subject of the MES (for example production orders). Datasets are written in
/// code; they decide which fields exist and which permission is needed. Reports only choose among them.
/// </summary>
public interface IReportDataset
{
    string Key { get; }
    string Title { get; }
    string Description { get; }

    /// <summary>The permission needed to read the subject (for example production.read).</summary>
    string ReadPermission { get; }

    /// <summary>The date field that the "from" and "to" of a report apply to (the database query uses it).</summary>
    string DateFieldKey { get; }

    IReadOnlyList<ReportFieldInfo> Fields { get; }

    Task<ReportDatasetRows> LoadAsync(
        IApplicationDbContext db,
        DateTimeOffset now,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int rowLimit,
        CancellationToken cancellationToken);
}

internal static class DatasetHelpers
{
    public static ReportFieldInfo Text(string key, string label) => new(key, label, ReportFieldType.Text);
    public static ReportFieldInfo Number(string key, string label) => new(key, label, ReportFieldType.Number);
    public static ReportFieldInfo Date(string key, string label) => new(key, label, ReportFieldType.Date);
    public static ReportFieldInfo Flag(string key, string label) => new(key, label, ReportFieldType.Boolean);

    public static ReportDatasetRows Finish(List<ReportRow> loadedRows, int rowLimit)
    {
        var isTruncated = loadedRows.Count > rowLimit;
        var kept = isTruncated ? loadedRows.Take(rowLimit).ToList() : loadedRows;
        return new ReportDatasetRows(kept.Cast<IReadOnlyDictionary<string, object?>>().ToList(), isTruncated);
    }

    public static DateTimeOffset? DateOf(DateOnly? date)
    {
        return date is { } value ? new DateTimeOffset(value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) : null;
    }

    public static decimal? Minutes(DateTimeOffset? start, DateTimeOffset? end)
    {
        if (start is null || end is null)
        {
            return null;
        }
        return Math.Round((decimal)Math.Max(0, (end.Value - start.Value).TotalMinutes), 2);
    }
}
