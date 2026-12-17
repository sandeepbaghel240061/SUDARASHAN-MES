using System.Text;

namespace MES.Application.Common;

/// <summary>Minimal RFC 4180 CSV reader/writer (quoted fields, embedded commas, quotes and newlines).</summary>
public static class Csv
{
    public static List<(int Line, string[] Fields)> Parse(string text)
    {
        var rows = new List<(int, string[])>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var line = 1;
        var rowStartLine = 1;
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (inQuotes)
            {
                if (character == '"')
                {
                    if (index + 1 < text.Length && text[index + 1] == '"')
                    {
                        field.Append('"');
                        index++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    if (character == '\n')
                    {
                        line++;
                    }
                    field.Append(character);
                }
                continue;
            }
            switch (character)
            {
                case '"': inQuotes = true;
                break;
                case ',': fields.Add(field.ToString());
                field.Clear();
                break;
                case '\r': break;
                case '\n':
                    fields.Add(field.ToString());
                    field.Clear();
                    if (fields.Count > 1 || fields[0].Length > 0)
                    {
                        rows.Add((rowStartLine, fields.ToArray()));
                    }
                    fields.Clear();
                    line++;
                    rowStartLine = line;
                    break;
                default: field.Append(character);
                break;
            }
        }
        if (inQuotes)
        {
            throw new FormatException($"Unterminated quoted field starting on line {rowStartLine}.");
        }
        if (field.Length > 0 || fields.Count > 0)
        {
            fields.Add(field.ToString());
            if (fields.Count > 1 || fields[0].Length > 0)
            {
                rows.Add((rowStartLine, fields.ToArray()));
            }
        }
        return rows;
    }

    public static string Write(IEnumerable<string> header, IEnumerable<IEnumerable<string?>> rows)
    {
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(',', header.Select(Escape)));
        foreach (var row in rows)
        {
            builder.AppendLine(string.Join(',', row.Select(Escape)));
        }
        return builder.ToString();
    }

    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "";
        }
        // Neutralize spreadsheet formula injection for values opened in Excel.
        if (value[0] is '=' or '+' or '-' or '@'
            && !decimal.TryParse(
                value,
                System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture,
                out _))
        {
            value = "'" + value;
        }
        return value.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
    }
}
