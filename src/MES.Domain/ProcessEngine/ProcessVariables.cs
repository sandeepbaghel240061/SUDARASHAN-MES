using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using MES.Domain.Common;
using MES.Domain.ProcessEngine.Expressions;

namespace MES.Domain.ProcessEngine;

/// <summary>
/// Naming, conversion and storage of process variables. Values are null, decimal numbers, text, true/false or
/// date-times (UTC). Names that start with "process.", "global." or "error." are set by the engine.
/// </summary>
public static partial class ProcessVariables
{
    /// <summary>Most characters a single text value may hold.</summary>
    public const int MaximumTextLength = 20000;

    /// <summary>Most characters all variables of an instance may hold together (as JSON).</summary>
    public const int MaximumStoredLength = 200000;

    private static readonly string[] ReservedPrefixes = ["process.", "global.", "error.", "event.", "task."];

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_.]{0,99}$")]
    private static partial Regex NamePattern();

    public static bool IsValidName(string? name)
    {
        return name is not null && NamePattern().IsMatch(name) && !name.EndsWith('.');
    }

    public static bool IsReserved(string name)
    {
        return ReservedPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Converts text typed by a designer or user into a value of the type.</summary>
    public static bool TryConvert(string? text, ProcessVariableType type, out object? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }
        var trimmed = text.Trim();
        switch (type)
        {
            case ProcessVariableType.Number:
                if (decimal.TryParse(trimmed, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                {
                    value = number;
                    return true;
                }
                return false;
            case ProcessVariableType.Boolean:
                if (bool.TryParse(trimmed, out var boolean))
                {
                    value = boolean;
                    return true;
                }
                return false;
            case ProcessVariableType.DateTime:
                if (DateTimeOffset.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date))
                {
                    value = date.ToUniversalTime();
                    return true;
                }
                return false;
            default:
                value = text.Length > MaximumTextLength ? text[..MaximumTextLength] : text;
                return true;
        }
    }

    /// <summary>Converts any value to the declared type, or fails with a clear message.</summary>
    public static object? Coerce(string variableName, object? value, ProcessVariableType type)
    {
        var normalized = ExpressionValues.Normalize(value);
        if (normalized is null)
        {
            return null;
        }
        switch (type)
        {
            case ProcessVariableType.Number when normalized is decimal:
            case ProcessVariableType.Boolean when normalized is bool:
            case ProcessVariableType.DateTime when normalized is DateTimeOffset:
                return normalized;
            case ProcessVariableType.Text:
                return ExpressionValues.AsText(normalized);
        }
        if (TryConvert(ExpressionValues.AsText(normalized), type, out var converted))
        {
            return converted;
        }
        throw new DomainException($"Variable '{variableName}' must be a {type}; '{ExpressionValues.AsText(normalized)}' is not.");
    }

    public static string ToJson(IReadOnlyDictionary<string, object?> variables)
    {
        var json = JsonSerializer.Serialize(variables.ToDictionary(
            pair => pair.Key,
            pair => ExpressionValues.Normalize(pair.Value) switch
            {
                DateTimeOffset date => (object?)date.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
                string text when text.Length > MaximumTextLength => text[..MaximumTextLength],
                var other => other,
            }));
        if (json.Length > MaximumStoredLength)
        {
            throw new DomainException($"The process variables are larger than {MaximumStoredLength} characters.");
        }
        return json;
    }

    public static Dictionary<string, object?> FromJson(string? json)
    {
        var variables = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json))
        {
            return variables;
        }
        using var document = JsonDocument.Parse(json);
        foreach (var property in document.RootElement.EnumerateObject())
        {
            variables[property.Name] = ExpressionValues.FromJson(property.Value);
        }
        return variables;
    }
}
