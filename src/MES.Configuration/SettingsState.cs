namespace MES.Configuration;

/// <summary>
/// The settings as the Configuration Manager edits them, with secrets in plain text in memory only. Values that are
/// not present use the default of the catalog.
/// </summary>
public sealed class SettingsState
{
    public Dictionary<string, string> Variables { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Values { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Secret keys that are stored but could not be decrypted with the keys of this computer.</summary>
    public HashSet<string> UnreadableSecretKeys { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Number of the saved version this state was read from; used to detect that someone else saved meanwhile.</summary>
    public int Revision { get; set; }

    public SettingsState Clone()
    {
        return new SettingsState
        {
            Variables = new Dictionary<string, string>(Variables, StringComparer.OrdinalIgnoreCase),
            Values = new Dictionary<string, string>(Values, StringComparer.OrdinalIgnoreCase),
            UnreadableSecretKeys = new HashSet<string>(UnreadableSecretKeys, StringComparer.OrdinalIgnoreCase),
            Revision = Revision,
        };
    }

    /// <summary>The value of a setting: what is stored, otherwise the default of the catalog, otherwise empty.</summary>
    public string Get(string key)
    {
        if (Values.TryGetValue(key, out var stored))
        {
            return stored;
        }
        return SettingCatalog.Find(key)?.DefaultValue ?? "";
    }

    public bool IsSet(string key)
    {
        return Values.TryGetValue(key, out var stored) && !string.IsNullOrEmpty(stored);
    }

    public void Set(string key, string value)
    {
        Values[key] = value;
    }

    /// <summary>Forget the stored value so that the default applies again.</summary>
    public void Reset(string key)
    {
        Values.Remove(key);
    }

    /// <summary>
    /// Every setting with its value after ${Variable} replacement, as the applications will read it. Secrets are in
    /// plain text, so this object must never be sent to a browser or written to a log.
    /// </summary>
    public Dictionary<string, string> ToEffectiveValues()
    {
        var effective = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var setting in SettingCatalog.AllSettings)
        {
            effective[setting.Key] = ResolveOrKeep(Get(setting.Key));
        }
        foreach (var storedKey in Values.Keys.Where(key => !effective.ContainsKey(key)))
        {
            effective[storedKey] = ResolveOrKeep(Values[storedKey]);
        }
        foreach (var variable in Variables)
        {
            effective[SettingCatalog.VariablesKeyPrefix + variable.Key] = ResolveOrKeep(variable.Value);
        }
        return effective;
    }

    private string ResolveOrKeep(string value)
    {
        return VariableResolver.TryResolve(value, Variables, out var resolved, out _) ? resolved : value;
    }
}
