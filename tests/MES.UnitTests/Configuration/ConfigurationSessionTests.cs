using MES.Configuration;
using MES.ConfigurationManager.Services;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace MES.UnitTests.Configuration;

public class ConfigurationSessionTests
{
    private static (ConfigurationSession Session, TemporaryConfigurationDirectory Directory) Create()
    {
        var directory = new TemporaryConfigurationDirectory();
        var services = new ServiceCollection();
        services.AddMesConfigurationManagement(directory.Locations);
        var provider = services.BuildServiceProvider();
        var session = new ConfigurationSession(provider.GetRequiredService<SettingsStore>(), provider.GetRequiredService<ConnectionTestRunner>());
        session.Load();
        return (session, directory);
    }

    [Fact]
    public void A_fresh_installation_suggests_this_computer_as_web_and_application_address()
    {
        var (session, directory) = Create();
        using (directory)
        {
            session.Working.Variables["WebAddress"].ShouldBe(Environment.MachineName);
            session.Working.Variables["AppAddress"].ShouldBe(Environment.MachineName);
            session.HasUnsavedChanges.ShouldBeTrue("The suggestion is a change until it is saved.");
        }
    }

    [Fact]
    public void Changes_are_counted_and_the_default_button_takes_them_back()
    {
        var (session, directory) = Create();
        using (directory)
        {
            session.Save();
            session.HasUnsavedChanges.ShouldBeFalse();

            session.SetValue("Jwt:AccessTokenMinutes", "60");
            session.ChangedKeys().ShouldContain("Jwt:AccessTokenMinutes");

            session.ResetToDefault("Jwt:AccessTokenMinutes");
            session.HasUnsavedChanges.ShouldBeFalse();
        }
    }

    [Fact]
    public void Typing_the_default_value_is_not_a_change()
    {
        var (session, directory) = Create();
        using (directory)
        {
            session.Save();

            session.SetValue("Jwt:AccessTokenMinutes", "30");

            session.HasUnsavedChanges.ShouldBeFalse();
        }
    }

    [Fact]
    public void Saving_with_an_error_is_refused_and_nothing_is_written()
    {
        var (session, directory) = Create();
        using (directory)
        {
            session.SetValue("Jwt:AccessTokenMinutes", "not a number");

            Should.Throw<InvalidOperationException>(() => session.Save());

            File.Exists(directory.Locations.SettingsFilePath).ShouldBeFalse();
        }
    }

    [Fact]
    public void A_saved_secret_is_set_but_never_stored_readable()
    {
        var (session, directory) = Create();
        using (directory)
        {
            session.SetValue("Notification:Smtp:Password", "MailPassword!1");
            session.Save();

            session.Working.IsSet("Notification:Smtp:Password").ShouldBeTrue();
            File.ReadAllText(directory.Locations.SettingsFilePath).ShouldNotContain("MailPassword");

            session.ClearSecret("Notification:Smtp:Password");
            session.Working.IsSet("Notification:Smtp:Password").ShouldBeFalse();
        }
    }

    [Fact]
    public void A_variable_can_be_added_renamed_and_removed()
    {
        var (session, directory) = Create();
        using (directory)
        {
            session.SetVariable("ErpHost", "erp.example.com");
            session.RenameVariable("ErpHost", "Erp");

            session.Working.Variables.ShouldContainKey("Erp");
            session.Working.Variables.ShouldNotContainKey("ErpHost");

            session.RemoveVariable("Erp");
            session.Working.Variables.ShouldNotContainKey("Erp");
        }
    }
}
