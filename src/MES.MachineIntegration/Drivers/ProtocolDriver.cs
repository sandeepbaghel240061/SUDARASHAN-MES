using System.Text.Json;
using MES.Domain.Machines;
using MES.MachineIntegration.Edge;

namespace MES.MachineIntegration.Drivers;

/// <summary>A raw value read from the controller (before scaling).</summary>
public sealed record DriverReading(Guid TagId, string? Value, TagQuality Quality, DateTimeOffset TimestampUtc, string? Error = null)
{
    public static DriverReading Bad(Guid tagId, DateTimeOffset timestampUtc, string error)
    {
        return new DriverReading(tagId, null, TagQuality.Bad, timestampUtc, error);
    }
}

/// <summary>
/// A protocol driver for one connection. The edge gateway calls ConnectAsync, then ReadAsync every polling interval,
/// and WriteAsync for write commands. Drivers for push protocols (MQTT) keep the last received value of each tag and
/// return it from ReadAsync. A driver instance is used by one connection runner at a time.
/// </summary>
public interface IProtocolDriver : IAsyncDisposable
{
    bool IsConnected { get; }

    Task ConnectAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<DriverReading>> ReadAsync(
        IReadOnlyList<EdgeTagDefinition> tags,
        CancellationToken cancellationToken);

    /// <summary>Writes a raw value (already converted from engineering units).</summary>
    Task WriteAsync(EdgeTagDefinition tag, string rawValue, CancellationToken cancellationToken);
}

/// <summary>Error that means the connection is broken and must be re-established.</summary>
public sealed class DriverConnectionException(string message, Exception? innerException = null)
    : Exception(message, innerException);

/// <summary>Reads typed values from a connection's OptionsJson.</summary>
public sealed class DriverOptions
{
    private readonly JsonElement _root;
    private readonly bool _hasRoot;

    public DriverOptions(string? optionsJson)
    {
        if (string.IsNullOrWhiteSpace(optionsJson))
        {
            _hasRoot = false;
            return;
        }
        using var document = JsonDocument.Parse(optionsJson);
        _root = document.RootElement.Clone();
        _hasRoot = _root.ValueKind == JsonValueKind.Object;
    }

    public string? GetString(string name)
    {
        if (!TryGetProperty(name, out var property))
        {
            return null;
        }
        if (property.ValueKind == JsonValueKind.String)
        {
            return property.GetString();
        }
        return property.ToString();
    }

    public int GetInt(string name, int defaultValue)
    {
        if (!TryGetProperty(name, out var property))
        {
            return defaultValue;
        }
        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out var number))
        {
            return number;
        }
        if (property.ValueKind == JsonValueKind.String && int.TryParse(property.GetString(), out var parsedNumber))
        {
            return parsedNumber;
        }
        return defaultValue;
    }

    public bool GetBool(string name, bool defaultValue)
    {
        if (!TryGetProperty(name, out var property))
        {
            return defaultValue;
        }
        if (property.ValueKind == JsonValueKind.True)
        {
            return true;
        }
        if (property.ValueKind == JsonValueKind.False)
        {
            return false;
        }
        if (property.ValueKind == JsonValueKind.String && bool.TryParse(property.GetString(), out var parsedValue))
        {
            return parsedValue;
        }
        return defaultValue;
    }

    /// <summary>
    /// A secret is never stored in the MES: the option names an environment variable on the gateway computer
    /// (for example "passwordEnvironmentVariable": "MES_PLC1_PASSWORD").
    /// </summary>
    public string? GetSecretFromEnvironment(string optionName)
    {
        var variableName = GetString(optionName);
        if (string.IsNullOrWhiteSpace(variableName))
        {
            return null;
        }
        return Environment.GetEnvironmentVariable(variableName);
    }

    private bool TryGetProperty(string name, out JsonElement property)
    {
        property = default;
        if (!_hasRoot)
        {
            return false;
        }
        foreach (var candidate in _root.EnumerateObject())
        {
            if (string.Equals(candidate.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                property = candidate.Value;
                return true;
            }
        }
        return false;
    }
}
