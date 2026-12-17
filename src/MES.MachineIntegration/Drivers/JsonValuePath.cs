using System.Globalization;
using System.Text.Json;

namespace MES.MachineIntegration.Drivers;

/// <summary>Splits "source#property.path" addresses and reads a property path from a JSON document.</summary>
public static class JsonValuePath
{
    public static (string Source, string? PropertyPath) Split(string address)
    {
        var separatorIndex = address.IndexOf('#');
        if (separatorIndex < 0)
        {
            return (address, null);
        }
        var source = address[..separatorIndex];
        var propertyPath = address[(separatorIndex + 1)..];
        if (propertyPath.Length == 0)
        {
            return (source, null);
        }
        return (source, propertyPath);
    }

    /// <summary>
    /// The value at a dotted path ("machine.counters.good", array items by index "axes.0.load") as text, or null when
    /// the path does not exist. Booleans become "true"/"false", numbers keep their JSON text.
    /// </summary>
    public static string? Read(JsonElement root, string propertyPath)
    {
        var current = root;
        foreach (var segment in propertyPath.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (current.ValueKind == JsonValueKind.Object)
            {
                var found = false;
                foreach (var property in current.EnumerateObject())
                {
                    if (string.Equals(property.Name, segment, StringComparison.OrdinalIgnoreCase))
                    {
                        current = property.Value;
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    return null;
                }
            }
            else if (current.ValueKind == JsonValueKind.Array
                && int.TryParse(segment, NumberStyles.None, CultureInfo.InvariantCulture, out var index))
            {
                if (index >= current.GetArrayLength())
                {
                    return null;
                }
                current = current[index];
            }
            else
            {
                return null;
            }
        }
        return ToText(current);
    }

    public static string? ToText(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.True:
                return "true";
            case JsonValueKind.False:
                return "false";
            case JsonValueKind.Number:
                return element.GetRawText();
            case JsonValueKind.String:
                return element.GetString();
            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return null;
            default:
                return element.GetRawText();
        }
    }
}
