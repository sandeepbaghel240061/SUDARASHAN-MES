using System.Text.RegularExpressions;

namespace MES.Domain.Common;

public static partial class Guard
{
    [GeneratedRegex("^[A-Z0-9][A-Z0-9_.\\-/]{0,49}$")]
    private static partial Regex CodePattern();

    /// <summary>Normalizes a business code (upper-case, trimmed) and validates its format.</summary>
    public static string Code(string? value, string field = "Code")
    {
        var code = (value ?? string.Empty).Trim().ToUpperInvariant();
        if (!CodePattern().IsMatch(code))
            throw new DomainException($"{field} '{value}' is invalid. Use 1-50 characters: letters, digits, '_', '-', '.', '/'; start with a letter or digit.");
        return code;
    }

    public static string Required(string? value, string field, int maxLength = 200)
    {
        var v = (value ?? string.Empty).Trim();
        if (v.Length == 0) throw new DomainException($"{field} is required.");
        if (v.Length > maxLength) throw new DomainException($"{field} must be at most {maxLength} characters.");
        return v;
    }

    public static string? Optional(string? value, string field, int maxLength = 1000)
    {
        var v = value?.Trim();
        if (string.IsNullOrEmpty(v)) return null;
        if (v.Length > maxLength) throw new DomainException($"{field} must be at most {maxLength} characters.");
        return v;
    }

    public static decimal NonNegative(decimal value, string field)
        => value < 0 ? throw new DomainException($"{field} cannot be negative.") : value;

    public static decimal Positive(decimal value, string field)
        => value <= 0 ? throw new DomainException($"{field} must be greater than zero.") : value;

    public static string TimeZone(string? timeZoneId)
    {
        var id = Required(timeZoneId, "Time zone", 64);
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(id, out _))
            throw new DomainException($"Time zone '{id}' is not recognized.");
        return id;
    }

    public static string CurrencyCode(string? code)
    {
        var c = Required(code, "Currency", 3).ToUpperInvariant();
        if (c.Length != 3 || !c.All(char.IsAsciiLetterUpper)) throw new DomainException("Currency must be a 3-letter ISO 4217 code.");
        return c;
    }
}
