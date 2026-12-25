using System.Security.Cryptography;
using MES.Configuration;

namespace MES.ConfigurationManager.Services;

/// <summary>
/// What one browser tab is editing: the saved settings, the working copy with unsaved changes, the checks and the
/// test buttons. Secrets are held in plain text here (server memory only) and are never given to the browser.
/// </summary>
public sealed class ConfigurationSession
{
    private readonly SettingsStore _store;
    private readonly ConnectionTestRunner _testRunner;
    private SettingsState _saved = new();

    public ConfigurationSession(SettingsStore store, ConnectionTestRunner testRunner)
    {
        _store = store;
        _testRunner = testRunner;
        Working = new SettingsState();
    }

    public event Action? Changed;

    public SettingsState Working { get; private set; }
    public IReadOnlyList<SettingIssue> Issues { get; private set; } = [];
    public string SettingsFilePath => _store.Locations.SettingsFilePath;
    public bool IsLoaded { get; private set; }

    public void Load()
    {
        _saved = _store.Load();
        Working = _saved.Clone();
        SuggestAddressVariables();
        IsLoaded = true;
        Recheck();
    }

    public IReadOnlyList<string> ChangedKeys()
    {
        var changedKeys = new List<string>();
        foreach (var key in _saved.Values.Keys.Union(Working.Values.Keys, StringComparer.OrdinalIgnoreCase))
        {
            if (!string.Equals(ValueOf(_saved, key), ValueOf(Working, key), StringComparison.Ordinal))
            {
                changedKeys.Add(key);
            }
        }
        foreach (var name in _saved.Variables.Keys.Union(Working.Variables.Keys, StringComparer.OrdinalIgnoreCase))
        {
            _saved.Variables.TryGetValue(name, out var oldValue);
            Working.Variables.TryGetValue(name, out var newValue);
            if (oldValue != newValue)
            {
                changedKeys.Add(SettingCatalog.VariablesKeyPrefix + name);
            }
        }
        return changedKeys;
    }

    public bool IsChanged(string key)
    {
        return ChangedKeys().Contains(key, StringComparer.OrdinalIgnoreCase);
    }

    public bool HasUnsavedChanges => ChangedKeys().Count > 0;

    public IEnumerable<SettingIssue> IssuesOf(string key)
    {
        return Issues.Where(issue => string.Equals(issue.Key, key, StringComparison.OrdinalIgnoreCase));
    }

    // ----- editing -------------------------------------------------------------------------------------------------

    public void SetValue(string key, string value)
    {
        var definition = SettingCatalog.Find(key);
        if (definition is not null && !definition.IsSecret && value == definition.DefaultValue)
        {
            Working.Reset(key);
        }
        else
        {
            Working.Set(key, value);
        }
        Working.UnreadableSecretKeys.Remove(key);
        Recheck();
    }

    public void ResetToDefault(string key)
    {
        Working.Reset(key);
        Recheck();
    }

    public void ClearSecret(string key)
    {
        Working.Reset(key);
        Working.UnreadableSecretKeys.Remove(key);
        Recheck();
    }

    public void SetVariable(string name, string value)
    {
        Working.Variables[name] = value;
        Recheck();
    }

    public void RemoveVariable(string name)
    {
        Working.Variables.Remove(name);
        Recheck();
    }

    public void RenameVariable(string oldName, string newName)
    {
        if (!Working.Variables.TryGetValue(oldName, out var value) || oldName == newName)
        {
            return;
        }
        Working.Variables.Remove(oldName);
        Working.Variables[newName] = value;
        Recheck();
    }

    /// <summary>A long random key for the sign-in tokens.</summary>
    public static string GenerateSigningKey()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    }

    /// <summary>A strong first password for the administrator (upper, lower, digits and symbols).</summary>
    public static string GeneratePassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "#$%&*+-=?@";
        var characters = new List<char>
        {
            upper[RandomNumberGenerator.GetInt32(upper.Length)],
            lower[RandomNumberGenerator.GetInt32(lower.Length)],
            digits[RandomNumberGenerator.GetInt32(digits.Length)],
            symbols[RandomNumberGenerator.GetInt32(symbols.Length)],
        };
        const string all = upper + lower + digits + symbols;
        while (characters.Count < 16)
        {
            characters.Add(all[RandomNumberGenerator.GetInt32(all.Length)]);
        }
        return new string(characters.OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue)).ToArray());
    }

    // ----- saving and tests ----------------------------------------------------------------------------------------

    /// <summary>Saves the working copy. Returns the changes made, or throws when the settings have errors or are out of date.</summary>
    public IReadOnlyList<SettingChange> Save()
    {
        Recheck();
        var errors = Issues.Where(issue => issue.Severity == IssueSeverity.Error).ToList();
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                $"{errors.Count} setting(s) have errors. Correct them first: " + string.Join(" ", errors.Take(3).Select(error => error.Message)));
        }

        var changes = _store.Save(Working, Environment.UserName);
        _saved = Working.Clone();
        Changed?.Invoke();
        return changes;
    }

    public Task<ConnectionTestResult> RunTestAsync(string testId, string input, CancellationToken cancellationToken)
    {
        return _testRunner.RunAsync(testId, Working.ToEffectiveValues(), input, cancellationToken);
    }

    public IReadOnlyList<ChangeLogEntry> ReadChangeLog() => _store.ReadChangeLog();

    public IReadOnlyList<SettingsBackup> ListBackups() => _store.ListBackups();

    public IReadOnlyList<SettingChange> Restore(string backupFileName)
    {
        var changes = _store.Restore(backupFileName, _saved.Revision, Environment.UserName);
        Load();
        Changed?.Invoke();
        return changes;
    }

    // ----- helpers -------------------------------------------------------------------------------------------------

    private void Recheck()
    {
        Issues = SettingValidator.Validate(Working);
        Changed?.Invoke();
    }

    private static string ValueOf(SettingsState state, string key)
    {
        return state.Values.TryGetValue(key, out var value) ? value : "\u0000default";
    }

    /// <summary>First start: offer this computer's name as WebAddress and AppAddress, like a fresh installation does.</summary>
    private void SuggestAddressVariables()
    {
        foreach (var name in new[] { "WebAddress", "AppAddress" })
        {
            if (!Working.Variables.ContainsKey(name))
            {
                Working.Variables[name] = Environment.MachineName;
            }
        }
    }
}
