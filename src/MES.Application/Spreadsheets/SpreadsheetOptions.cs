namespace MES.Application.Spreadsheets;

/// <summary>Limits of Excel and CSV import and export (configuration section "Spreadsheets").</summary>
public sealed class SpreadsheetOptions
{
    public const string Section = "Spreadsheets";

    /// <summary>Largest number of data rows accepted in one upload, to keep one request quick.</summary>
    public int MaximumImportRows { get; set; } = 5000;

    /// <summary>Largest file that can be uploaded for import, in megabytes.</summary>
    public int MaximumFileMegabytes { get; set; } = 10;

    public long MaximumFileBytes => MaximumFileMegabytes * 1024L * 1024L;
}
