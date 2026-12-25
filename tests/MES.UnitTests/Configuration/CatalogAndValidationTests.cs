using System.Text.Json;
using MES.Configuration;
using Shouldly;

namespace MES.UnitTests.Configuration;

public class CatalogAndValidationTests
{
    [Fact]
    public void Every_setting_key_is_listed_once()
    {
        var duplicates = SettingCatalog.AllSettings.GroupBy(setting => setting.Key, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1).Select(group => group.Key).ToList();

        duplicates.ShouldBeEmpty();
    }

    [Fact]
    public void Every_tab_group_and_setting_is_explained()
    {
        foreach (var section in SettingCatalog.Sections)
        {
            section.Description.ShouldNotBeNullOrWhiteSpace(section.Id);
            foreach (var group in section.Groups)
            {
                group.Description.ShouldNotBeNullOrWhiteSpace(group.Title);
                foreach (var setting in group.Settings)
                {
                    setting.Label.ShouldNotBeNullOrWhiteSpace(setting.Key);
                    setting.Description.ShouldNotBeNullOrWhiteSpace(setting.Key);
                }
            }
        }
    }

    [Fact]
    public void The_defaults_of_the_catalog_are_valid()
    {
        var issues = SettingValidator.Validate(new SettingsState());

        issues.Where(issue => issue.Severity == IssueSeverity.Error).ShouldBeEmpty();
    }

    [Fact]
    public void The_defaults_agree_with_the_appsettings_of_the_API()
    {
        var appsettingsPath = Path.Combine(TemporaryConfigurationDirectory.FindRepositoryRoot(), "src", "MES.API", "appsettings.json");
        using var document = JsonDocument.Parse(File.ReadAllText(appsettingsPath));
        var differences = new List<string>();

        foreach (var setting in SettingCatalog.AllSettings.Where(setting => setting.Kind is not (SettingKind.Secret or SettingKind.List)))
        {
            var element = document.RootElement;
            var found = true;
            foreach (var part in setting.Key.Split(':'))
            {
                if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(part, out element))
                {
                    found = false;
                    break;
                }
            }
            if (!found || element.ValueKind == JsonValueKind.Object)
            {
                continue;
            }
            var appsettingsValue = element.ValueKind switch
            {
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => element.ToString(),
            };
            if (!string.Equals(appsettingsValue, setting.DefaultValue, StringComparison.OrdinalIgnoreCase)
                && !(setting.Kind == SettingKind.Number && double.TryParse(appsettingsValue, out var left) && double.TryParse(setting.DefaultValue, out var right) && left == right))
            {
                differences.Add($"{setting.Key}: appsettings has '{appsettingsValue}', catalog default is '{setting.DefaultValue}'");
            }
        }

        differences.ShouldBeEmpty();
    }

    [Fact]
    public void A_number_outside_its_range_is_an_error()
    {
        var state = new SettingsState();
        state.Set("Jwt:AccessTokenMinutes", "99999");
        state.Set("Notification:Smtp:Port", "abc");

        var errors = SettingValidator.Validate(state).Where(issue => issue.Severity == IssueSeverity.Error).Select(issue => issue.Key).ToList();

        errors.ShouldContain("Jwt:AccessTokenMinutes");
        errors.ShouldContain("Notification:Smtp:Port");
    }

    [Fact]
    public void A_web_address_must_be_a_web_address_after_the_variables_are_replaced()
    {
        var state = new SettingsState();
        state.Variables["AppAddress"] = "APP01";
        state.Set("MesApi:BaseUrl", "http://${AppAddress}:5101");
        SettingValidator.Validate(state).ShouldNotContain(issue => issue.Key == "MesApi:BaseUrl");

        state.Set("MesApi:BaseUrl", "ftp://${AppAddress}");
        SettingValidator.Validate(state).ShouldContain(issue => issue.Key == "MesApi:BaseUrl" && issue.Severity == IssueSeverity.Error);
    }

    [Fact]
    public void An_unknown_variable_in_a_value_is_an_error()
    {
        var state = new SettingsState();
        state.Set("MesApi:BaseUrl", "http://${Nowhere}:5101");

        SettingValidator.Validate(state).ShouldContain(issue => issue.Key == "MesApi:BaseUrl" && issue.Severity == IssueSeverity.Error);
    }

    [Fact]
    public void A_short_signing_key_is_an_error_and_demo_data_is_a_warning()
    {
        var state = new SettingsState();
        state.Set("Jwt:SigningKey", "short");
        state.Set("Seed:DemoData", "true");

        var issues = SettingValidator.Validate(state);

        issues.ShouldContain(issue => issue.Key == "Jwt:SigningKey" && issue.Severity == IssueSeverity.Error);
        issues.ShouldContain(issue => issue.Key == "Seed:DemoData" && issue.Severity == IssueSeverity.Warning);
    }

    [Fact]
    public void A_bad_variable_name_is_an_error()
    {
        var state = new SettingsState();
        state.Variables["1 bad"] = "x";

        SettingValidator.Validate(state).ShouldContain(issue => issue.Severity == IssueSeverity.Error && issue.Key.Contains("1 bad"));
    }

    [Fact]
    public void Generated_signing_keys_are_long_enough_and_different()
    {
        var first = MES.ConfigurationManager.Services.ConfigurationSession.GenerateSigningKey();
        var second = MES.ConfigurationManager.Services.ConfigurationSession.GenerateSigningKey();

        first.Length.ShouldBeGreaterThanOrEqualTo(32);
        first.ShouldNotBe(second);
    }
}
