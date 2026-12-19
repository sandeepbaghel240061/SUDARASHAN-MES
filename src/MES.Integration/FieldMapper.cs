using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using MES.Domain.Integration;

namespace MES.Integration;

/// <summary>The result of translating one document.</summary>
public sealed record FieldMappingResult(JsonObject Document, IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}

/// <summary>
/// Translates a JSON document from the names of one system to the names of another, field by field. Source and
/// target names may use dots to go into objects ("header.orderNo"). Without any field definition the document is
/// passed on unchanged.
/// </summary>
public static class FieldMapper
{
    public static FieldMappingResult Map(JsonObject source, IReadOnlyCollection<FieldDefinition> fields)
    {
        if (fields.Count == 0)
        {
            return new FieldMappingResult((JsonObject)source.DeepClone(), []);
        }

        var result = new JsonObject();
        var errors = new List<string>();
        foreach (var field in fields)
        {
            var sourceValue = FindValue(source, field.SourcePath);
            var hasValue = sourceValue is not null && !IsBlank(sourceValue);
            if (!hasValue && field.DefaultValue is not null)
            {
                sourceValue = JsonValue.Create(field.DefaultValue);
                hasValue = true;
            }
            if (!hasValue)
            {
                if (field.IsRequired)
                {
                    errors.Add($"'{field.SourcePath}' is required (target '{field.TargetField}').");
                }
                continue;
            }

            try
            {
                var transformed = Transform(sourceValue!, field);
                SetValue(result, field.TargetField, transformed);
            }
            catch (FormatException exception)
            {
                errors.Add($"'{field.SourcePath}': {exception.Message}");
            }
        }
        return new FieldMappingResult(result, errors);
    }

    /// <summary>Reads a value by a dotted path; names are matched without regard to case.</summary>
    public static JsonNode? FindValue(JsonNode? root, string path)
    {
        var current = root;
        foreach (var segment in path.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (current is not JsonObject currentObject)
            {
                return null;
            }
            JsonNode? next = null;
            foreach (var property in currentObject)
            {
                if (string.Equals(property.Key, segment, StringComparison.OrdinalIgnoreCase))
                {
                    next = property.Value;
                    break;
                }
            }
            current = next;
        }
        return current;
    }

    public static string? FindText(JsonObject root, string path)
    {
        var node = FindValue(root, path);
        return node is null || IsBlank(node) ? null : AsText(node);
    }

    public static IReadOnlyDictionary<string, string> ParseLookupTable(string? lookupTable)
    {
        var pairs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(lookupTable))
        {
            return pairs;
        }
        var entries = lookupTable.Split([';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var entry in entries)
        {
            var separatorIndex = entry.IndexOf('=');
            if (separatorIndex <= 0)
            {
                continue;
            }
            var fromValue = entry[..separatorIndex].Trim();
            var toValue = entry[(separatorIndex + 1)..].Trim();
            pairs[fromValue] = toValue;
        }
        return pairs;
    }

    private static JsonNode? Transform(JsonNode value, FieldDefinition field)
    {
        var text = AsText(value);
        switch (field.Transform)
        {
            case FieldTransform.None:
                return value.DeepClone();
            case FieldTransform.Trim:
                return JsonValue.Create(text.Trim());
            case FieldTransform.UpperCase:
                return JsonValue.Create(text.Trim().ToUpperInvariant());
            case FieldTransform.LowerCase:
                return JsonValue.Create(text.Trim().ToLowerInvariant());
            case FieldTransform.Number:
                return JsonValue.Create(ParseNumber(text));
            case FieldTransform.Boolean:
                return JsonValue.Create(ParseBoolean(text));
            case FieldTransform.Date:
                return JsonValue.Create(ParseDate(text).ToString("o", CultureInfo.InvariantCulture));
            case FieldTransform.Lookup:
                var table = ParseLookupTable(field.LookupTable);
                var trimmed = text.Trim();
                return JsonValue.Create(table.TryGetValue(trimmed, out var replacement) ? replacement : trimmed);
            default:
                return value.DeepClone();
        }
    }

    private static decimal ParseNumber(string text)
    {
        var cleaned = text.Trim();
        // Accept a decimal comma ("12,5") when there is no decimal point.
        if (cleaned.Contains(',') && !cleaned.Contains('.'))
        {
            cleaned = cleaned.Replace(',', '.');
        }
        if (!decimal.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            throw new FormatException($"'{text}' is not a number.");
        }
        return number;
    }

    private static bool ParseBoolean(string text)
    {
        switch (text.Trim().ToLowerInvariant())
        {
            case "true":
            case "1":
            case "yes":
            case "y":
            case "x":
            case "ja":
                return true;
            case "false":
            case "0":
            case "no":
            case "n":
            case "nein":
                return false;
            default:
                throw new FormatException($"'{text}' is not a yes/no value.");
        }
    }

    private static DateTimeOffset ParseDate(string text)
    {
        var trimmed = text.Trim();
        if (DateTimeOffset.TryParse(
                trimmed,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var date))
        {
            return date;
        }
        // SAP style: 20260131
        if (DateTime.TryParseExact(
                trimmed,
                "yyyyMMdd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var compactDate))
        {
            return new DateTimeOffset(compactDate, TimeSpan.Zero);
        }
        throw new FormatException($"'{text}' is not a date.");
    }

    private static void SetValue(JsonObject target, string path, JsonNode? value)
    {
        var segments = path.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var current = target;
        for (var index = 0; index < segments.Length - 1; index++)
        {
            if (current[segments[index]] is not JsonObject child)
            {
                child = new JsonObject();
                current[segments[index]] = child;
            }
            current = child;
        }
        current[segments[^1]] = value;
    }

    private static bool IsBlank(JsonNode node)
    {
        return node is JsonValue jsonValue
            && jsonValue.TryGetValue<string>(out var text)
            && string.IsNullOrWhiteSpace(text);
    }

    private static string AsText(JsonNode node)
    {
        if (node is JsonValue jsonValue)
        {
            if (jsonValue.TryGetValue<string>(out var text))
            {
                return text;
            }
            if (jsonValue.TryGetValue<bool>(out var flag))
            {
                return flag ? "true" : "false";
            }
            return jsonValue.ToJsonString(new JsonSerializerOptions()).Trim('"');
        }
        return node.ToJsonString();
    }
}
