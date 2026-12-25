namespace MES.Configuration;

/// <summary>How a setting is shown and checked in the Configuration Manager.</summary>
public enum SettingKind
{
    Text,
    Number,
    Toggle,
    /// <summary>A password, key or token. Stored encrypted, shown masked, never written to a log.</summary>
    Secret,
    Choice,
    /// <summary>One value per line (for example a list of allowed hosts).</summary>
    List,
    Url,
    Directory,
}

/// <summary>Which running parts of the MES read a setting. Used by the screen to say who is affected by a change.</summary>
[Flags]
public enum SettingConsumers
{
    None = 0,
    Api = 1,
    Portal = 2,
    ProcessBuilder = 4,
    GlobalProcessManager = 8,
    EdgeGateway = 16,
    All = Api | Portal | ProcessBuilder | GlobalProcessManager | EdgeGateway,
}

/// <summary>One setting of the MES: where it lives in the configuration, what it means, and how it is checked.</summary>
public sealed record SettingDefinition(
    string Key,
    string Label,
    string Description,
    SettingKind Kind,
    string DefaultValue,
    SettingConsumers Consumers,
    IReadOnlyList<string> Choices,
    double? Minimum,
    double? Maximum,
    bool IsRequired,
    bool NeedsRestart,
    string Example)
{
    public bool IsSecret => Kind == SettingKind.Secret;
}

/// <summary>A button that checks a group of settings against the real thing (database, mail server, web service...).</summary>
public sealed record ConnectionTestDefinition(string Id, string Label, string Description);

/// <summary>One section of the Configuration Manager: a heading, a text and the settings that belong together.</summary>
public sealed record SettingsSection(
    string Id,
    string Title,
    string Description,
    IReadOnlyList<SettingGroup> Groups,
    IReadOnlyList<ConnectionTestDefinition> Tests);

/// <summary>A framed block of settings inside a tab, like the "Web Server Address" frame of the old Configuration Manager.</summary>
public sealed record SettingGroup(string Title, string Description, IReadOnlyList<SettingDefinition> Settings);

/// <summary>A family of secrets that are added by name, for example the sign-in tokens for other installations.</summary>
public sealed record NamedSecretGroup(string Prefix, string Title, string Description);
