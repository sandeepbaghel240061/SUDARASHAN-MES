using System.Globalization;
using System.Text.Json;
using MES.Domain.Common;

namespace MES.Domain.Configuration;

/// <summary>Scope levels for configuration. More specific scopes override broader ones.</summary>
public enum ConfigurationScope
{
    Global = 0,
    Plant = 1,
    Factory = 2,
    ProductionLine = 3,
    WorkCenter = 4,
    Machine = 5,
}

public enum ParameterDataType
{
    String = 1,
    Integer = 2,
    Decimal = 3,
    Boolean = 4,
    Json = 5,
}

/// <summary>
/// A typed configuration value bound to a scope (global, plant, factory, line, work center or machine).
/// Resolution walks from the most specific scope up to global; see ConfigurationResolver.
/// </summary>
public class ConfigurationParameter : TenantEntity
{
    private ConfigurationParameter() { }

    public ConfigurationParameter(
        string key,
        ConfigurationScope scope,
        Guid? scopeId,
        ParameterDataType dataType,
        string value,
        string? description)
    {
        Key = NormalizeKey(key);
        if (scope == ConfigurationScope.Global && scopeId is not null)
        {
            throw new DomainException("A global parameter cannot have a scope id.");
        }
        if (scope != ConfigurationScope.Global && scopeId is null)
        {
            throw new DomainException($"A {scope} parameter needs the id of the {scope}.");
        }
        Scope = scope;
        ScopeId = scopeId;
        DataType = dataType;
        SetValue(value);
        Description = Guard.Optional(description, "Description", 500);
    }

    public string Key { get; private set; } = default!;
    public ConfigurationScope Scope { get; private set; }
    public Guid? ScopeId { get; private set; }
    public ParameterDataType DataType { get; private set; }
    public string Value { get; private set; } = default!;
    public string? Description { get; private set; }

    public void Update(string value, string? description)
    {
        SetValue(value);
        Description = Guard.Optional(description, "Description", 500);
    }

    private void SetValue(string? value)
    {
        var trimmedValue = value?.Trim() ?? string.Empty;
        if (trimmedValue.Length > 4000)
        {
            throw new DomainException("Value must be at most 4000 characters.");
        }
        if (!IsValid(DataType, trimmedValue))
        {
            throw new DomainException($"Value '{trimmedValue}' is not a valid {DataType}.");
        }
        Value = DataType == ParameterDataType.Boolean ? trimmedValue.ToLowerInvariant() : trimmedValue;
    }

    public static string NormalizeKey(string? key)
    {
        var normalizedKey = Guard.Required(key, "Key", 150);
        if (!normalizedKey.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-'))
        {
            throw new DomainException("Key may only contain letters, digits, '.', '_' and '-'.");
        }
        return normalizedKey.ToLowerInvariant();
    }

    public static bool IsValid(ParameterDataType type, string value)
    {
        return type switch
        {
            ParameterDataType.String => true,
            ParameterDataType.Integer => long.TryParse(
                value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out _),
            ParameterDataType.Decimal => decimal.TryParse(
                value,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out _),
            ParameterDataType.Boolean => bool.TryParse(value, out _),
            ParameterDataType.Json => IsJson(value),
            _ => false,
        };
    }

    private static bool IsJson(string value)
    {
        try
        {
            using var _ = JsonDocument.Parse(value);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
