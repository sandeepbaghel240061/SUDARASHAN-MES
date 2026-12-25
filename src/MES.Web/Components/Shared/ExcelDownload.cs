using Microsoft.JSInterop;

namespace MES.Web.Components.Shared;

/// <summary>Sends a file the server built (an Excel workbook) to the browser as a download.</summary>
internal static class ExcelDownload
{
    public const string WorkbookContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static Task SendCsvAsync(IJSRuntime javaScriptRuntime, string fileName, byte[] fileBytes)
    {
        return SendAsync(javaScriptRuntime, fileName, fileBytes, "text/csv;charset=utf-8");
    }

    public static async Task SendAsync(
        IJSRuntime javaScriptRuntime,
        string fileName,
        byte[] fileBytes,
        string contentType = WorkbookContentType)
    {
        using var fileStream = new MemoryStream(fileBytes);
        using var streamReference = new DotNetStreamReference(fileStream);
        await javaScriptRuntime.InvokeVoidAsync(
            "mesPortal.tableExport.downloadStream",
            fileName,
            contentType,
            streamReference);
    }
}
