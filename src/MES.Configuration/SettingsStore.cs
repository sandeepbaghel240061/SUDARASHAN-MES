using System.Text.Json;

namespace MES.Configuration;

/// <summary>One changed setting, written to the change log. Secret values are never written.</summary>
public sealed record SettingChange(string Key, string OldValue, string NewValue);

public sealed record ChangeLogEntry(DateTimeOffset AtUtc, string By, int Revision, IReadOnlyList<SettingChange> Changes);

public sealed record SettingsBackup(string FileName, DateTimeOffset SavedUtc, int Revision, string SavedBy);

public sealed class SettingsConflictException(string message) : Exception(message);

/// <summary>
/// Reads and writes the shared settings file. Saving is safe: the file is written under a temporary name and then
/// moved into place, the previous version is kept in the history directory, and a change log lists every change
/// (secrets are only marked as changed).
/// </summary>
public sealed class SettingsStore
{
    public const string SecretMask = "(secret)";
    private const int BackupsToKeep = 30;
    private static readonly object WriteLock = new();

    private readonly ConfigurationLocations _locations;
    private readonly ISecretProtector _protector;

    public SettingsStore(ConfigurationLocations locations, ISecretProtector protector)
    {
        _locations = locations;
        _protector = protector;
    }

    public ConfigurationLocations Locations => _locations;

    public SettingsState Load()
    {
        if (!File.Exists(_locations.SettingsFilePath))
        {
            return new SettingsState();
        }
        using var stream = File.OpenRead(_locations.SettingsFilePath);
        return SettingsFileDocument.Parse(stream).ToState(_protector);
    }

    public SettingsFileDocument? ReadDocument()
    {
        if (!File.Exists(_locations.SettingsFilePath))
        {
            return null;
        }
        using var stream = File.OpenRead(_locations.SettingsFilePath);
        return SettingsFileDocument.Parse(stream);
    }

    /// <summary>
    /// Saves the state. Throws <see cref="SettingsConflictException"/> when the file was saved by someone else since the
    /// state was loaded. Returns the changes that were made (empty when nothing differed).
    /// </summary>
    public IReadOnlyList<SettingChange> Save(SettingsState state, string savedBy)
    {
        lock (WriteLock)
        {
            Directory.CreateDirectory(_locations.RootDirectory);
            var existingDocument = ReadDocument();
            var currentRevision = existingDocument?.Revision ?? 0;
            if (currentRevision != state.Revision)
            {
                throw new SettingsConflictException(
                    "The settings were saved by someone else while you were editing. Press Refresh, then make your changes again.");
            }

            var existingState = existingDocument?.ToState(_protector) ?? new SettingsState();
            var newDocument = BuildDocument(state, existingDocument, currentRevision + 1, savedBy);
            var changes = CompareStates(existingState, state);
            if (changes.Count == 0 && existingDocument is not null)
            {
                return changes;
            }

            if (existingDocument is not null)
            {
                KeepBackup(existingDocument);
            }
            WriteAtomically(newDocument);
            AppendChangeLog(new ChangeLogEntry(newDocument.SavedUtc, savedBy, newDocument.Revision, changes));
            state.Revision = newDocument.Revision;
            return changes;
        }
    }

    public IReadOnlyList<SettingsBackup> ListBackups()
    {
        if (!Directory.Exists(_locations.BackupDirectory))
        {
            return [];
        }
        var backups = new List<SettingsBackup>();
        foreach (var path in Directory.EnumerateFiles(_locations.BackupDirectory, "*.json").OrderByDescending(path => path))
        {
            using var stream = File.OpenRead(path);
            var document = SettingsFileDocument.Parse(stream);
            backups.Add(new SettingsBackup(Path.GetFileName(path), document.SavedUtc, document.Revision, document.SavedBy));
        }
        return backups;
    }

    /// <summary>Makes an earlier saved version the current one (as a new revision, so nothing is lost).</summary>
    public IReadOnlyList<SettingChange> Restore(string backupFileName, int expectedRevision, string restoredBy)
    {
        var safeName = Path.GetFileName(backupFileName);
        var path = Path.Combine(_locations.BackupDirectory, safeName);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("That earlier version does not exist any more.");
        }
        using var stream = File.OpenRead(path);
        var restoredState = SettingsFileDocument.Parse(stream).ToState(_protector);
        restoredState.Revision = expectedRevision;
        return Save(restoredState, restoredBy + " (restored " + safeName + ")");
    }

    public IReadOnlyList<ChangeLogEntry> ReadChangeLog(int maximumEntries = 200)
    {
        if (!File.Exists(_locations.ChangeLogPath))
        {
            return [];
        }
        var entries = new List<ChangeLogEntry>();
        foreach (var line in File.ReadLines(_locations.ChangeLogPath).Reverse().Take(maximumEntries))
        {
            var entry = JsonSerializer.Deserialize<ChangeLogEntry>(line, SettingsFileDocument.JsonOptions);
            if (entry is not null)
            {
                entries.Add(entry);
            }
        }
        return entries;
    }

    // ----- internals -----------------------------------------------------------------------------------------------

    private SettingsFileDocument BuildDocument(SettingsState state, SettingsFileDocument? existing, int revision, string savedBy)
    {
        var document = new SettingsFileDocument
        {
            Revision = revision,
            SavedUtc = DateTimeOffset.UtcNow,
            SavedBy = savedBy,
            Variables = new Dictionary<string, string>(state.Variables, StringComparer.OrdinalIgnoreCase),
        };

        foreach (var entry in state.Values)
        {
            var definition = SettingCatalog.Find(entry.Key);
            var isSecret = definition?.IsSecret ?? false;
            if (isSecret)
            {
                if (entry.Value.Length > 0)
                {
                    document.Values[entry.Key] = _protector.Protect(entry.Value);
                }
            }
            else if (definition is null || entry.Value != definition.DefaultValue)
            {
                document.Values[entry.Key] = entry.Value;
            }
        }

        // A secret that could not be decrypted stays as it is on disk until the administrator types a new value.
        if (existing is not null)
        {
            foreach (var unreadableKey in state.UnreadableSecretKeys)
            {
                if (!state.Values.ContainsKey(unreadableKey) && existing.Values.TryGetValue(unreadableKey, out var storedValue))
                {
                    document.Values[unreadableKey] = storedValue;
                }
            }
        }
        return document;
    }

    private static List<SettingChange> CompareStates(SettingsState before, SettingsState after)
    {
        var changes = new List<SettingChange>();

        foreach (var variableName in before.Variables.Keys.Union(after.Variables.Keys, StringComparer.OrdinalIgnoreCase).Order())
        {
            before.Variables.TryGetValue(variableName, out var oldValue);
            after.Variables.TryGetValue(variableName, out var newValue);
            if (oldValue != newValue)
            {
                changes.Add(new SettingChange("${" + variableName + "}", oldValue ?? "", newValue ?? ""));
            }
        }

        foreach (var key in before.Values.Keys.Union(after.Values.Keys, StringComparer.OrdinalIgnoreCase).Order())
        {
            var definition = SettingCatalog.Find(key);
            var oldValue = before.Values.TryGetValue(key, out var storedOld) ? storedOld : definition?.DefaultValue ?? "";
            var newValue = after.Values.TryGetValue(key, out var storedNew) ? storedNew : definition?.DefaultValue ?? "";
            if (oldValue == newValue)
            {
                continue;
            }
            if (definition?.IsSecret == true)
            {
                changes.Add(new SettingChange(key, oldValue.Length > 0 ? SecretMask : "", newValue.Length > 0 ? SecretMask : ""));
            }
            else
            {
                changes.Add(new SettingChange(key, oldValue, newValue));
            }
        }
        return changes;
    }

    private void WriteAtomically(SettingsFileDocument document)
    {
        var temporaryPath = _locations.SettingsFilePath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(document, SettingsFileDocument.JsonOptions));
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(temporaryPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead);
        }
        File.Move(temporaryPath, _locations.SettingsFilePath, overwrite: true);
    }

    private void KeepBackup(SettingsFileDocument document)
    {
        Directory.CreateDirectory(_locations.BackupDirectory);
        var fileName = $"{document.SavedUtc:yyyyMMdd-HHmmssfff}-r{document.Revision}.json";
        File.WriteAllText(Path.Combine(_locations.BackupDirectory, fileName), JsonSerializer.Serialize(document, SettingsFileDocument.JsonOptions));
        foreach (var oldBackup in Directory.EnumerateFiles(_locations.BackupDirectory, "*.json").OrderByDescending(path => path).Skip(BackupsToKeep))
        {
            File.Delete(oldBackup);
        }
    }

    private void AppendChangeLog(ChangeLogEntry entry)
    {
        File.AppendAllText(_locations.ChangeLogPath, JsonSerializer.Serialize(entry, new JsonSerializerOptions(SettingsFileDocument.JsonOptions) { WriteIndented = false }) + Environment.NewLine);
    }
}
