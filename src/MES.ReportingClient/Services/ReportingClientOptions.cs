namespace MES.ReportingClient.Services;

/// <summary>Settings of the Reporting Client (section "ReportingClient").</summary>
public sealed class ReportingClientOptions
{
    public const string Section = "ReportingClient";

    /// <summary>The company (tenant) whose history is shown. Every query filters on it, which uses the first column of the ODS indexes.</summary>
    public Guid TenantId { get; set; }

    /// <summary>Key that people or programs send in the X-Reporting-Key header (or type on the page). Empty = only this computer may connect.</summary>
    public string AccessKey { get; set; } = "";

    /// <summary>Days shown when no date range is chosen. A short default range keeps every query on the time index.</summary>
    public int DefaultDays { get; set; } = 7;

    /// <summary>Longest date range of one query. Longer ranges are refused instead of scanning the whole history.</summary>
    public int MaximumDays { get; set; } = 366;

    public int PageSize { get; set; } = 200;
    public int MaximumPageSize { get; set; } = 1000;
    public int CommandTimeoutSeconds { get; set; } = 30;
    public int SummaryCacheSeconds { get; set; } = 60;
    public int ExportBatchSize { get; set; } = 2000;
}
