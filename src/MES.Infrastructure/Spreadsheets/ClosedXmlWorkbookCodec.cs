using System.Globalization;
using ClosedXML.Excel;
using MES.Application.Spreadsheets;

namespace MES.Infrastructure.Spreadsheets;

/// <summary>Reads and writes .xlsx workbooks with ClosedXML. Every cell is handled as text so codes keep leading zeros.</summary>
internal sealed class ClosedXmlWorkbookCodec : IWorkbookCodec
{
    private const int MaximumSheetNameLength = 31;

    public byte[] Write(
        string sheetName,
        IReadOnlyList<SpreadsheetColumn> columns,
        IReadOnlyList<IReadOnlyList<string>> rows,
        IReadOnlyList<SpreadsheetColumn>? instructionColumns = null)
    {
        using var workbook = new XLWorkbook();
        var dataSheet = workbook.Worksheets.Add(SafeSheetName(sheetName));
        for (var columnIndex = 0; columnIndex < columns.Count; columnIndex++)
        {
            var headerCell = dataSheet.Cell(1, columnIndex + 1);
            headerCell.Value = columns[columnIndex].Header;
            headerCell.Style.Font.Bold = true;
            headerCell.Style.Fill.BackgroundColor = columns[columnIndex].IsRequired
                ? XLColor.FromHtml("#FFF2CC")
                : XLColor.FromHtml("#E7EEF7");
        }
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            for (var columnIndex = 0; columnIndex < columns.Count; columnIndex++)
            {
                var cellText = columnIndex < rows[rowIndex].Count ? rows[rowIndex][columnIndex] : "";
                WriteTextCell(dataSheet.Cell(rowIndex + 2, columnIndex + 1), cellText);
            }
        }
        dataSheet.SheetView.FreezeRows(1);
        if (columns.Count > 0)
        {
            dataSheet.Range(1, 1, Math.Max(1, rows.Count + 1), columns.Count).SetAutoFilter();
        }
        dataSheet.Columns().AdjustToContents(1, Math.Min(rows.Count + 1, 200), 8, 60);

        if (instructionColumns is not null)
        {
            WriteInstructions(workbook, instructionColumns);
        }
        return Save(workbook);
    }

    public SpreadsheetData Read(Stream workbookStream)
    {
        try
        {
            using var workbook = new XLWorkbook(workbookStream);
            var dataSheet = workbook.Worksheets.FirstOrDefault(
                    worksheet => !worksheet.Name.Equals("Instructions", StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidWorkbookException("The workbook has no sheets.");
            var usedRange = dataSheet.RangeUsed();
            if (usedRange is null)
            {
                return new SpreadsheetData([], []);
            }
            var lastColumn = usedRange.LastColumn().ColumnNumber();
            var lastRow = usedRange.LastRow().RowNumber();
            var headers = Enumerable.Range(1, lastColumn)
                .Select(columnNumber => ReadCellText(dataSheet.Cell(1, columnNumber)))
                .ToList();
            var rows = new List<SpreadsheetRow>();
            for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
            {
                var cells = Enumerable.Range(1, lastColumn)
                    .Select(columnNumber => ReadCellText(dataSheet.Cell(rowNumber, columnNumber)))
                    .ToList();
                rows.Add(new SpreadsheetRow(rowNumber, cells));
            }
            return new SpreadsheetData(headers, rows);
        }
        catch (InvalidWorkbookException)
        {
            throw;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new InvalidWorkbookException(
                "The file could not be read as an Excel workbook. Upload an .xlsx file (not .xls or .csv).");
        }
    }

    public IReadOnlyList<RawSheet> ReadAllSheets(Stream workbookStream)
    {
        try
        {
            using var workbook = new XLWorkbook(workbookStream);
            var sheets = new List<RawSheet>();
            foreach (var worksheet in workbook.Worksheets)
            {
                var usedRange = worksheet.RangeUsed();
                var rows = new List<IReadOnlyList<string>>();
                if (usedRange is not null)
                {
                    var lastColumn = usedRange.LastColumn().ColumnNumber();
                    var lastRow = usedRange.LastRow().RowNumber();
                    for (var rowNumber = 1; rowNumber <= lastRow; rowNumber++)
                    {
                        rows.Add(Enumerable.Range(1, lastColumn)
                            .Select(columnNumber => ReadCellText(worksheet.Cell(rowNumber, columnNumber)))
                            .ToList());
                    }
                }
                sheets.Add(new RawSheet(worksheet.Name, rows));
            }
            return sheets;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new InvalidWorkbookException(
                "The file could not be read as an Excel workbook. Upload an .xlsx file (not .xls or .csv).");
        }
    }

    public byte[] WriteSheets(IReadOnlyList<SheetContent> sheets)
    {
        using var workbook = new XLWorkbook();
        foreach (var sheet in sheets)
        {
            var worksheet = workbook.Worksheets.Add(SafeSheetName(sheet.Name));
            for (var columnIndex = 0; columnIndex < sheet.Columns.Count; columnIndex++)
            {
                var headerCell = worksheet.Cell(1, columnIndex + 1);
                headerCell.Value = sheet.Columns[columnIndex].Header;
                headerCell.Style.Font.Bold = true;
                headerCell.Style.Fill.BackgroundColor = sheet.Columns[columnIndex].IsRequired
                    ? XLColor.FromHtml("#FFF2CC")
                    : XLColor.FromHtml("#E7EEF7");
            }
            for (var rowIndex = 0; rowIndex < sheet.Rows.Count; rowIndex++)
            {
                for (var columnIndex = 0; columnIndex < sheet.Columns.Count; columnIndex++)
                {
                    var cellText = columnIndex < sheet.Rows[rowIndex].Count ? sheet.Rows[rowIndex][columnIndex] : "";
                    WriteTextCell(worksheet.Cell(rowIndex + 2, columnIndex + 1), cellText);
                }
            }
            worksheet.SheetView.FreezeRows(1);
            if (sheet.Columns.Count > 0)
            {
                worksheet.Range(1, 1, Math.Max(1, sheet.Rows.Count + 1), sheet.Columns.Count).SetAutoFilter();
            }
            worksheet.Columns().AdjustToContents(1, Math.Min(sheet.Rows.Count + 1, 200), 8, 60);
        }
        return Save(workbook);
    }

    public byte[] WriteReport(ImportReport report)
    {
        using var workbook = new XLWorkbook();
        var summarySheet = workbook.Worksheets.Add("Summary");
        var summaryLines = new List<(string Label, string Value)>
        {
            ("List", report.EntityTitle),
            ("Mode", report.WasDryRun ? "Dry run (nothing saved)" : report.WasSaved ? "Imported and saved" : "Not saved"),
            ("Created", report.CreatedCount.ToString(CultureInfo.InvariantCulture)),
            ("Updated", report.UpdatedCount.ToString(CultureInfo.InvariantCulture)),
            ("Skipped", report.SkippedCount.ToString(CultureInfo.InvariantCulture)),
            ("Failed", report.FailedCount.ToString(CultureInfo.InvariantCulture)),
        };
        if (report.FileProblem is not null)
        {
            summaryLines.Add(("File problem", report.FileProblem));
        }
        for (var lineIndex = 0; lineIndex < summaryLines.Count; lineIndex++)
        {
            summarySheet.Cell(lineIndex + 1, 1).Value = summaryLines[lineIndex].Label;
            summarySheet.Cell(lineIndex + 1, 1).Style.Font.Bold = true;
            WriteTextCell(summarySheet.Cell(lineIndex + 1, 2), summaryLines[lineIndex].Value);
        }
        summarySheet.Columns().AdjustToContents(1, 20, 10, 80);

        var rowsSheet = workbook.Worksheets.Add("Rows");
        string[] headings = ["Row", "Key", "Result", "Message"];
        for (var columnIndex = 0; columnIndex < headings.Length; columnIndex++)
        {
            rowsSheet.Cell(1, columnIndex + 1).Value = headings[columnIndex];
            rowsSheet.Cell(1, columnIndex + 1).Style.Font.Bold = true;
        }
        for (var rowIndex = 0; rowIndex < report.Rows.Count; rowIndex++)
        {
            var rowResult = report.Rows[rowIndex];
            rowsSheet.Cell(rowIndex + 2, 1).Value = rowResult.RowNumber;
            WriteTextCell(rowsSheet.Cell(rowIndex + 2, 2), rowResult.Key);
            WriteTextCell(rowsSheet.Cell(rowIndex + 2, 3), rowResult.Outcome.ToString());
            WriteTextCell(rowsSheet.Cell(rowIndex + 2, 4), rowResult.Message ?? "");
            if (rowResult.Outcome == ImportRowOutcome.Failed)
            {
                rowsSheet.Range(rowIndex + 2, 1, rowIndex + 2, 4).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8D7DA");
            }
        }
        rowsSheet.SheetView.FreezeRows(1);
        rowsSheet.Columns().AdjustToContents(1, Math.Min(report.Rows.Count + 1, 200), 8, 80);
        return Save(workbook);
    }

    private static void WriteInstructions(XLWorkbook workbook, IReadOnlyList<SpreadsheetColumn> columns)
    {
        var instructionSheet = workbook.Worksheets.Add("Instructions");
        string[] headings = ["Column", "Required", "What to enter", "Example"];
        for (var columnIndex = 0; columnIndex < headings.Length; columnIndex++)
        {
            instructionSheet.Cell(1, columnIndex + 1).Value = headings[columnIndex];
            instructionSheet.Cell(1, columnIndex + 1).Style.Font.Bold = true;
        }
        for (var columnIndex = 0; columnIndex < columns.Count; columnIndex++)
        {
            var column = columns[columnIndex];
            WriteTextCell(instructionSheet.Cell(columnIndex + 2, 1), column.Header);
            WriteTextCell(instructionSheet.Cell(columnIndex + 2, 2), column.IsRequired ? "Yes" : "No");
            WriteTextCell(instructionSheet.Cell(columnIndex + 2, 3), column.Description);
            WriteTextCell(instructionSheet.Cell(columnIndex + 2, 4), column.Example ?? "");
        }
        var noteRow = columns.Count + 3;
        instructionSheet.Cell(noteRow, 1).Value =
            "Fill in the first sheet. Row 1 holds the column headings and must stay as it is. "
            + "Leave unused columns empty. Yellow headings are required.";
        instructionSheet.Columns().AdjustToContents(1, columns.Count + 1, 10, 80);
    }

    /// <summary>Everything is written as text; a leading = + - @ is kept as text and never evaluated as a formula.</summary>
    private static void WriteTextCell(IXLCell cell, string text)
    {
        cell.SetValue(text);
        cell.Style.NumberFormat.Format = "@";
    }

    private static string ReadCellText(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return "";
        }
        if (cell.DataType == XLDataType.DateTime && cell.TryGetValue<DateTime>(out var dateTime))
        {
            return dateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        if (cell.DataType == XLDataType.Number && cell.TryGetValue<double>(out var number))
        {
            return number.ToString("0.##########", CultureInfo.InvariantCulture);
        }
        return cell.GetFormattedString().Trim();
    }

    private static string SafeSheetName(string sheetName)
    {
        var cleaned = new string(sheetName.Where(character => !"[]:*?/\\".Contains(character)).ToArray());
        cleaned = cleaned.Length == 0 ? "Data" : cleaned;
        return cleaned.Length > MaximumSheetNameLength ? cleaned[..MaximumSheetNameLength] : cleaned;
    }

    private static byte[] Save(XLWorkbook workbook)
    {
        using var memoryStream = new MemoryStream();
        workbook.SaveAs(memoryStream);
        return memoryStream.ToArray();
    }
}
