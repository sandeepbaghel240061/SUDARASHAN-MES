using System.Globalization;
using MES.Domain.Common;

namespace MES.Domain.ElectronicRecords;

/// <summary>
/// Turns the text a user or machine supplies into the one canonical text form that is stored and signed, so the
/// same value always has the same digest no matter how it was typed.
/// </summary>
public static class EmrValueConverter
{
    /// <summary>The canonical text of the value, or null when it is empty and the field allows that.</summary>
    public static string? ToCanonicalText(string fieldName, EmrFieldType fieldType, bool allowNull, string? rawValue)
    {
        var trimmedValue = rawValue?.Trim();
        if (string.IsNullOrEmpty(trimmedValue))
        {
            if (allowNull)
            {
                return null;
            }
            throw new DomainException($"Field {fieldName} needs a value.");
        }

        switch (fieldType)
        {
            case EmrFieldType.Integer:
                if (!long.TryParse(trimmedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integerValue))
                {
                    throw new DomainException($"Field {fieldName} must be a whole number; '{trimmedValue}' is not.");
                }
                return integerValue.ToString(CultureInfo.InvariantCulture);

            case EmrFieldType.Decimal:
                if (!decimal.TryParse(trimmedValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var decimalValue))
                {
                    throw new DomainException($"Field {fieldName} must be a number; '{trimmedValue}' is not.");
                }
                return decimalValue.ToString("0.#############################", CultureInfo.InvariantCulture);

            case EmrFieldType.DateTime:
                if (!DateTimeOffset.TryParse(
                        trimmedValue,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                        out var dateTimeValue))
                {
                    throw new DomainException($"Field {fieldName} must be a date and time; '{trimmedValue}' is not.");
                }
                return dateTimeValue.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

            case EmrFieldType.Boolean:
                if (!bool.TryParse(trimmedValue, out var booleanValue))
                {
                    throw new DomainException($"Field {fieldName} must be true or false; '{trimmedValue}' is not.");
                }
                return booleanValue ? "true" : "false";

            default:
                if (trimmedValue.Length > 2000)
                {
                    throw new DomainException($"Field {fieldName} must be at most 2000 characters.");
                }
                return trimmedValue;
        }
    }
}
