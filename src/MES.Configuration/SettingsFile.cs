using System.Text.Json;
using System.Text.Json.Serialization;

namespace MES.Configuration;

/// <summary>The settings file as it is on disk. Secret values are encrypted ("enc:v1:...").</summary>
public sealed class SettingsFileDocument
{
    [JsonPropertyName("revision")]
    public int Revision { get; set; }

    [JsonPropertyName("savedUtc")]
    public DateTimeOffset SavedUtc { get; set; }

    [JsonPropertyName("savedBy")]
    public string SavedBy { get; set; } = "";

    [JsonPropertyName("variables")]
    public Dictionary<string, string> Variables { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("values")]
    public Dictionary<string, string> Values { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    public static SettingsFileDocument Parse(Stream stream)
    {
        var document = JsonSerializer.Deserialize<SettingsFileDocument>(stream, JsonOptions) ?? new SettingsFileDocument();
        document.Variables = new Dictionary<string, string>(document.Variables, StringComparer.OrdinalIgnoreCase);
        document.Values = new Dictionary<string, string>(document.Values, StringComparer.OrdinalIgnoreCase);
        return document;
    }

    /// <summary>Turns the document into a settings state: decrypts secrets; keys that cannot be decrypted are listed.</summary>
    public SettingsState ToState(ISecretProtector protector)
    {
        var state = new SettingsState
        {
            Variables = new Dictionary<string, string>(Variables, StringComparer.OrdinalIgnoreCase),
            Revision = Revision,
        };
        foreach (var entry in Values)
        {
            if (DataProtectionSecretProtector.IsProtected(entry.Value))
            {
                if (protector.TryUnprotect(entry.Value, out var plainText))
                {
                    state.Values[entry.Key] = plainText;
                }
                else
                {
                    state.UnreadableSecretKeys.Add(entry.Key);
                }
            }
            else
            {
                state.Values[entry.Key] = entry.Value;
            }
        }
        return state;
    }
}
