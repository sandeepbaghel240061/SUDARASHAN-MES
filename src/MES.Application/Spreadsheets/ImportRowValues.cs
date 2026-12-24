using System.Globalization;
using MES.Domain.Common;

namespace MES.Application.Spreadsheets;

/// <summary>
/// The cells of one row, looked up by column heading, with typed readers that raise a clear message when a cell
/// cannot be understood. The message ends up next to the row in the import report.
/// </summary>
public sealed class ImportRowValues(int rowNumber, IReadOnlyDictionary<string, string> cellsByHeader)
{
    public int RowNumber { get; } = rowNumber;

    /// <summary>The trimmed text of a cell, or an empty string.</summary>
    public string Text(string header)
    {
        return cellsByHeader.TryGetValue(header, out var cellText) ? cellText.Trim() : "";
    }

    public string? OptionalText(string header)
    {
        var cellText = Text(header);
        return cellText.Length == 0 ? null : cellText;
    }

    public string RequiredText(string header)
    {
        var cellText = Text(header);
        if (cellText.Length == 0)
        {
            throw new DomainException($"{header} is required.");
        }
        return cellText;
    }

    /// <summary>A code: required, trimmed, upper case.</summary>
    public string RequiredCode(string header)
    {
        return RequiredText(header).ToUpperInvariant();
    }

    public string? OptionalCode(string header)
    {
        return OptionalText(header)?.ToUpperInvariant();
    }

    public int RequiredInteger(string header)
    {
        return OptionalInteger(header) ?? throw new DomainException($"{header} is required.");
    }

    public int? OptionalInteger(string header)
    {
        var cellText = Text(header);
        if (cellText.Length == 0)
        {
            return null;
        }
        if (int.TryParse(cellText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
        {
            return number;
        }
        // Excel may hand over a whole number as 12.0
        if (decimal.TryParse(cellText, NumberStyles.Number, CultureInfo.InvariantCulture, out var decimalNumber)
            && decimalNumber == decimal.Truncate(decimalNumber))
        {
            return (int)decimalNumber;
        }
        throw new DomainException($"{header} '{cellText}' is not a whole number.");
    }

    public decimal OptionalDecimal(string header, decimal defaultValue = 0)
    {
        var cellText = Text(header);
        if (cellText.Length == 0)
        {
            return defaultValue;
        }
        if (decimal.TryParse(cellText, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
        {
            return number;
        }
        throw new DomainException($"{header} '{cellText}' is not a number.");
    }

    public bool OptionalBoolean(string header, bool defaultValue = false)
    {
        var cellText = Text(header).ToLowerInvariant();
        return cellText switch
        {
            "" => defaultValue,
            "yes" or "y" or "true" or "1" or "x" => true,
            "no" or "n" or "false" or "0" => false,
            _ => throw new DomainException($"{header} '{cellText}' must be Yes or No."),
        };
    }

    public DateOnly? OptionalDate(string header)
    {
        var cellText = Text(header);
        if (cellText.Length == 0)
        {
            return null;
        }
        if (DateOnly.TryParseExact(cellText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            || DateOnly.TryParse(cellText, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            return date;
        }
        throw new DomainException($"{header} '{cellText}' is not a date (use yyyy-mm-dd).");
    }

    public TEnum RequiredEnum<TEnum>(string header) where TEnum : struct, Enum
    {
        return OptionalEnum<TEnum>(header) ?? throw new DomainException($"{header} is required.");
    }

    public TEnum? OptionalEnum<TEnum>(string header) where TEnum : struct, Enum
    {
        var cellText = Text(header).Replace(" ", "");
        if (cellText.Length == 0)
        {
            return null;
        }
        if (Enum.TryParse<TEnum>(cellText, true, out var value) && Enum.IsDefined(value))
        {
            return value;
        }
        var allowedValues = string.Join(", ", Enum.GetNames<TEnum>());
        throw new DomainException($"{header} '{Text(header)}' is not valid. Use one of: {allowedValues}.");
    }
}
