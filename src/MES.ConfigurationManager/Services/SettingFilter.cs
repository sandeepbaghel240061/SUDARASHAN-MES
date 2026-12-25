using MES.Configuration;

namespace MES.ConfigurationManager.Services;

/// <summary>The search box of the page: a setting matches when every word is in its label, key or description.</summary>
public static class SettingFilter
{
    public static bool Matches(SettingDefinition setting, string? filterText)
    {
        if (string.IsNullOrWhiteSpace(filterText))
        {
            return true;
        }
        var searchedText = $"{setting.Label} {setting.Key} {setting.Description}";
        return filterText
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .All(word => searchedText.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    public static bool SectionHasMatch(SettingsSection section, string? filterText)
    {
        return section.Groups.SelectMany(group => group.Settings).Any(setting => Matches(setting, filterText));
    }
}
