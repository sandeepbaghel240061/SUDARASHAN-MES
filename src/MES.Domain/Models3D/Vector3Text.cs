using System.Globalization;

namespace MES.Domain.Models3D;

/// <summary>
/// A point or direction in the model's own units, kept as the text "x,y,z" (invariant culture) so that it can be
/// stored in one column and handed to the browser unchanged.
/// </summary>
public static class Vector3Text
{
    /// <summary>Checks the text and returns it in a normal form, or null when the text is empty.</summary>
    public static string? Normalize(string? text, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var parts = text.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length != 3)
        {
            throw new Common.DomainException($"{fieldName} must be three numbers separated by commas, for example 0,1.5,2.");
        }

        var numbers = new double[3];
        for (var index = 0; index < 3; index++)
        {
            var parsed = double.TryParse(parts[index], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[index]);
            if (!parsed || double.IsNaN(numbers[index]) || double.IsInfinity(numbers[index]))
            {
                throw new Common.DomainException($"{fieldName} must be three numbers separated by commas, for example 0,1.5,2.");
            }
        }

        return string.Join(',', numbers.Select(number => number.ToString("0.#####", CultureInfo.InvariantCulture)));
    }
}
