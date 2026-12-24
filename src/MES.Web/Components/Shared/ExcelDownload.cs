using Microsoft.JSInterop;

namespace MES.Web.Components.Shared;

/// <summary>Sends a file the server built (an Excel workbook) to the browser as a download.</summary>
internal static class ExcelDownload
{
    public const string WorkbookContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static async Task SendAsync(IJSRuntime javaScriptRuntime, string fileName, byte[] fileBytes)
    {
        using var fileStream = new MemoryStream(fileBytes);
        using var streamReference = new DotNetStreamReference(fileStream);
        await javaScriptRuntime.InvokeVoidAsync(
            "mesPortal.tableExport.downloadStream",
            fileName,
            WorkbookContentType,
            streamReference);
    }
}
