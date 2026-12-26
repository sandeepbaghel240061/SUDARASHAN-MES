using System.Globalization;
using System.Text;

namespace MES.Application.Spreadsheets;

/// <summary>
/// Writes a table as a small PDF file (A4 landscape, built-in Helvetica font, a header row repeated on every page).
/// It has no outside dependencies. Text outside the Western European character set is shown as a question mark;
/// long cell text is shortened with "..." so a row always fits on one line.
/// </summary>
public static class PdfTableWriter
{
    private const double PageWidth = 841.89;
    private const double PageHeight = 595.28;
    private const double Margin = 36;
    private const double FontSize = 7;
    private const double RowHeight = 12;
    private const double AverageCharacterWidth = FontSize * 0.52;
    private const int RowsOnFirstPage = 38;
    private const int RowsOnLaterPages = 41;

    public static byte[] Write(string title, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var columnCount = Math.Max(1, headers.Count);
        var columnWidth = (PageWidth - 2 * Margin) / columnCount;
        var charactersPerColumn = Math.Max(3, (int)((columnWidth - 4) / AverageCharacterWidth));

        var pageContents = new List<string>();
        var rowIndex = 0;
        do
        {
            var isFirstPage = pageContents.Count == 0;
            var rowsOnThisPage = isFirstPage ? RowsOnFirstPage : RowsOnLaterPages;
            var content = new StringBuilder();
            var y = PageHeight - Margin;
            if (isFirstPage)
            {
                AppendText(content, Margin, y - 12, 14, title, 100);
                AppendText(content, Margin, y - 26, 8, $"Created {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC, {rows.Count} row(s)", 100);
                y -= 44;
            }
            AppendRow(content, headers, y, columnWidth, charactersPerColumn, isHeader: true);
            y -= RowHeight;
            for (var onPage = 0; onPage < rowsOnThisPage && rowIndex < rows.Count; onPage++, rowIndex++)
            {
                AppendRow(content, rows[rowIndex], y, columnWidth, charactersPerColumn, isHeader: false);
                y -= RowHeight;
            }
            pageContents.Add(content.ToString());
        }
        while (rowIndex < rows.Count);

        return BuildFile(pageContents);
    }

    private static void AppendRow(StringBuilder content, IReadOnlyList<string> cells, double topY, double columnWidth, int charactersPerColumn, bool isHeader)
    {
        if (isHeader)
        {
            content.Append(string.Create(CultureInfo.InvariantCulture, $"0.9 g {Margin:0.##} {topY - RowHeight + 2:0.##} {columnWidth * Math.Max(1, cells.Count):0.##} {RowHeight:0.##} re f 0 g\n"));
        }
        for (var columnIndex = 0; columnIndex < cells.Count; columnIndex++)
        {
            AppendText(content, Margin + columnIndex * columnWidth + 2, topY - RowHeight + 5, FontSize, cells[columnIndex], charactersPerColumn, isHeader);
        }
    }

    private static void AppendText(StringBuilder content, double x, double y, double size, string text, int maximumCharacters, bool isBold = false)
    {
        var shown = Shorten(text, maximumCharacters);
        content.Append(string.Create(CultureInfo.InvariantCulture, $"BT /{(isBold ? "F2" : "F1")} {size:0.##} Tf {x:0.##} {y:0.##} Td ({Escape(shown)}) Tj ET\n"));
    }

    private static string Shorten(string? text, int maximumCharacters)
    {
        var singleLine = (text ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
        return singleLine.Length <= maximumCharacters ? singleLine : singleLine[..Math.Max(1, maximumCharacters - 3)] + "...";
    }

    /// <summary>Escapes for a PDF string and limits to printable Latin-1 (WinAnsi) characters.</summary>
    private static string Escape(string text)
    {
        var escaped = new StringBuilder();
        foreach (var character in text)
        {
            if (character is '(' or ')' or '\\')
            {
                escaped.Append('\\').Append(character);
            }
            else if (character >= 32 && character <= 126)
            {
                escaped.Append(character);
            }
            else if (character >= 160 && character <= 255)
            {
                escaped.Append('\\').Append(Convert.ToString(character, 8).PadLeft(3, '0'));
            }
            else
            {
                escaped.Append('?');
            }
        }
        return escaped.ToString();
    }

    private static byte[] BuildFile(List<string> pageContents)
    {
        // Objects: 1 catalog, 2 page tree, 3 and 4 fonts, then for every page a page object and a content stream.
        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>",
        };
        var pageObjectNumbers = new List<int>();
        foreach (var content in pageContents)
        {
            var pageObjectNumber = objects.Count + 1;
            var contentObjectNumber = pageObjectNumber + 1;
            pageObjectNumbers.Add(pageObjectNumber);
            objects.Add(string.Create(CultureInfo.InvariantCulture,
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageWidth} {PageHeight}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {contentObjectNumber} 0 R >>"));
            objects.Add($"<< /Length {Encoding.Latin1.GetByteCount(content)} >>\nstream\n{content}endstream");
        }
        objects[1] = $"<< /Type /Pages /Kids [{string.Join(" ", pageObjectNumbers.Select(number => $"{number} 0 R"))}] /Count {pageObjectNumbers.Count} >>";

        using var output = new MemoryStream();
        void Write(string text) => output.Write(Encoding.Latin1.GetBytes(text));
        Write("%PDF-1.4\n");
        var offsets = new List<long>();
        for (var index = 0; index < objects.Count; index++)
        {
            offsets.Add(output.Position);
            Write($"{index + 1} 0 obj\n{objects[index]}\nendobj\n");
        }
        var crossReferenceStart = output.Position;
        Write($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            Write($"{offset:D10} 00000 n \n");
        }
        Write($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{crossReferenceStart}\n%%EOF\n");
        return output.ToArray();
    }
}
