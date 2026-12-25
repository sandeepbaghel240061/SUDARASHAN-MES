using System.Text;

namespace MES.Application.Spreadsheets;

/// <summary>Writes rows as CSV that opens correctly in Excel and cannot run a formula.</summary>
public static class CsvWriter
{
    public static byte[] Write(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var builder = new StringBuilder();
        AppendLine(builder, headers);
        foreach (var row in rows)
        {
            AppendLine(builder, row);
        }
        // The byte order mark makes Excel read the file as UTF-8.
        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(builder.ToString()))
            .ToArray();
    }

    private static void AppendLine(StringBuilder builder, IReadOnlyList<string> cells)
    {
        builder.Append(string.Join(',', cells.Select(Escape))).Append("\r\n");
    }

    /// <summary>Quotes a cell when needed and keeps a leading = + - @ from being read as a formula.</summary>
    public static string Escape(string cell)
    {
        var text = cell ?? "";
        var isPlainNumber = decimal.TryParse(
            text,
            System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture,
            out _);
        if (!isPlainNumber && text.Length > 0 && "=+-@\t\r".Contains(text[0]))
        {
            text = "'" + text;
        }
        return text.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? "\"" + text.Replace("\"", "\"\"") + "\"" : text;
    }
}
