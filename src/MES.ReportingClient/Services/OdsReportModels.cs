namespace MES.ReportingClient.Services;

/// <summary>One column of a report.</summary>
public sealed record ReportColumn(string Key, string Title);

/// <summary>What the caller asks for. A missing range means "the last DefaultDays days".</summary>
public sealed record ReportRequest(
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToUtc,
    int? PageSize,
    string? Cursor,
    Guid? MachineId);

/// <summary>One page of rows. NextCursor is null on the last page; pass it back to read the following page.</summary>
public sealed record ReportPage(
    string Dataset,
    IReadOnlyList<ReportColumn> Columns,
    IReadOnlyList<IReadOnlyList<object?>> Rows,
    string? NextCursor,
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc);

/// <summary>A number of rows per group (for example per movement type) over a date range.</summary>
public sealed record ReportSummary(
    string Dataset,
    string GroupedBy,
    IReadOnlyList<ReportSummaryGroup> Groups,
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc);

public sealed record ReportSummaryGroup(string Name, int Count);

/// <summary>One row before it is turned into values: the keyset position plus the shown values.</summary>
internal sealed record ReportRow(DateTimeOffset At, Guid Id, IReadOnlyList<object?> Values);

/// <summary>A refused request (wrong range, unknown report, missing machine).</summary>
public sealed class ReportRequestException(string message) : Exception(message);
