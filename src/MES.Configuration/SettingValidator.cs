using System.Globalization;

namespace MES.Configuration;

public enum IssueSeverity
{
    Warning,
    Error,
}

public sealed record SettingIssue(string Key, string Message, IssueSeverity Severity);

/// <summary>Checks the settings before they are saved. Errors block saving; warnings are only shown.</summary>
public static class SettingValidator
{
    public static IReadOnlyList<SettingIssue> Validate(SettingsState state)
    {
        var issues = new List<SettingIssue>();
        ValidateVariables(state, issues);

        foreach (var setting in SettingCatalog.AllSettings)
        {
            var rawValue = state.Get(setting.Key);
            if (state.UnreadableSecretKeys.Contains(setting.Key) && !state.Values.ContainsKey(setting.Key))
            {
                issues.Add(new SettingIssue(setting.Key, $"{setting.Label}: the stored secret cannot be read with the keys of this computer. Type the value again.", IssueSeverity.Warning));
                continue;
            }
            if (!VariableResolver.TryResolve(rawValue, state.Variables, out var resolvedValue, out var resolutionError))
            {
                issues.Add(new SettingIssue(setting.Key, $"{setting.Label}: {resolutionError}", IssueSeverity.Error));
                continue;
            }
            ValidateSetting(setting, rawValue, resolvedValue, issues);
        }

        ValidateRelations(state, issues);
        return issues;
    }

    private static void ValidateVariables(SettingsState state, List<SettingIssue> issues)
    {
        foreach (var variable in state.Variables)
        {
            var key = SettingCatalog.VariablesKeyPrefix + variable.Key;
            if (!VariableResolver.IsValidName(variable.Key))
            {
                issues.Add(new SettingIssue(key, $"The variable name '{variable.Key}' may only contain letters, digits and underscore, and must not start with a digit.", IssueSeverity.Error));
            }
            if (!VariableResolver.TryResolve(variable.Value, state.Variables, out _, out var error))
            {
                issues.Add(new SettingIssue(key, $"Variable {variable.Key}: {error}", IssueSeverity.Error));
            }
        }
    }

    private static void ValidateSetting(SettingDefinition setting, string rawValue, string resolvedValue, List<SettingIssue> issues)
    {
        if (setting.IsRequired && string.IsNullOrWhiteSpace(resolvedValue))
        {
            issues.Add(new SettingIssue(setting.Key, $"{setting.Label} is required.", IssueSeverity.Error));
            return;
        }
        if (string.IsNullOrEmpty(resolvedValue))
        {
            return;
        }

        switch (setting.Kind)
        {
            case SettingKind.Number:
                if (!double.TryParse(resolvedValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                {
                    issues.Add(new SettingIssue(setting.Key, $"{setting.Label} must be a number.", IssueSeverity.Error));
                }
                else if ((setting.Minimum is { } minimum && number < minimum) || (setting.Maximum is { } maximum && number > maximum))
                {
                    issues.Add(new SettingIssue(setting.Key, $"{setting.Label} must be between {setting.Minimum} and {setting.Maximum}.", IssueSeverity.Error));
                }
                break;
            case SettingKind.Toggle:
                if (!bool.TryParse(resolvedValue, out _))
                {
                    issues.Add(new SettingIssue(setting.Key, $"{setting.Label} must be on or off.", IssueSeverity.Error));
                }
                break;
            case SettingKind.Choice:
                if (!setting.Choices.Contains(resolvedValue, StringComparer.OrdinalIgnoreCase))
                {
                    issues.Add(new SettingIssue(setting.Key, $"{setting.Label} must be one of: {string.Join(", ", setting.Choices)}.", IssueSeverity.Error));
                }
                break;
            case SettingKind.Url:
                if (!Uri.TryCreate(resolvedValue, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    issues.Add(new SettingIssue(setting.Key, $"{setting.Label} must be a web address starting with http:// or https://.", IssueSeverity.Error));
                }
                break;
        }
    }

    private static void ValidateRelations(SettingsState state, List<SettingIssue> issues)
    {
        var signingKey = state.Get("Jwt:SigningKey");
        if (signingKey.Length > 0 && signingKey.Length < 32)
        {
            issues.Add(new SettingIssue("Jwt:SigningKey", "The signing key must have at least 32 characters.", IssueSeverity.Error));
        }

        var smtpHost = state.Get("Notification:Smtp:Host");
        if (smtpHost.Length > 0 && state.Get("Notification:Smtp:UserName").Length > 0 && !state.IsSet("Notification:Smtp:Password"))
        {
            issues.Add(new SettingIssue("Notification:Smtp:Password", "A mail user name is set but no password.", IssueSeverity.Warning));
        }

        var pdsServer = state.Get($"{ConnectionStringComposer.SectionName}:Pds:Server");
        var pdsOverride = state.IsSet($"{ConnectionStringComposer.SectionName}:Pds:ConnectionStringOverride");
        if (pdsServer.Length == 0 && !pdsOverride)
        {
            issues.Add(new SettingIssue($"{ConnectionStringComposer.SectionName}:Pds:Server", "No production database server is set here. The applications then use the connection string from appsettings or user secrets.", IssueSeverity.Warning));
        }

        if (string.Equals(state.Get("Seed:DemoData"), "true", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(new SettingIssue("Seed:DemoData", "Demo data is on. Switch it off on a production system.", IssueSeverity.Warning));
        }
        if (string.Equals(state.Get("MachineIntegration:AllowSimulatedMachines"), "true", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(new SettingIssue("MachineIntegration:AllowSimulatedMachines", "Simulated machines are allowed. Switch this off on a production system.", IssueSeverity.Warning));
        }
        if (string.Equals(state.Get("Integration:AllowInsecureHttp"), "true", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(new SettingIssue("Integration:AllowInsecureHttp", "Plain http is allowed for integrations. Use https on a production system.", IssueSeverity.Warning));
        }
    }
}
