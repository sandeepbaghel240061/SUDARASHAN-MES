using MES.Configuration;
using Shouldly;

namespace MES.UnitTests.Configuration;

public class SecretAndStoreTests
{
    [Fact]
    public void A_secret_is_encrypted_and_can_be_read_back_with_the_same_keys()
    {
        using var directory = new TemporaryConfigurationDirectory();

        var stored = directory.Protector.Protect("S3cret!Value");

        stored.ShouldStartWith(DataProtectionSecretProtector.Prefix);
        stored.ShouldNotContain("S3cret");
        directory.Protector.TryUnprotect(stored, out var plain).ShouldBeTrue();
        plain.ShouldBe("S3cret!Value");
    }

    [Fact]
    public void A_secret_cannot_be_read_with_the_keys_of_another_computer()
    {
        using var first = new TemporaryConfigurationDirectory();
        using var second = new TemporaryConfigurationDirectory();

        var stored = first.Protector.Protect("S3cret!Value");

        second.Protector.TryUnprotect(stored, out _).ShouldBeFalse();
    }

    [Fact]
    public void Saved_passwords_are_not_readable_in_the_file_and_only_changed_values_are_written()
    {
        using var directory = new TemporaryConfigurationDirectory();
        var state = directory.Store.Load();
        state.Variables["AppAddress"] = "APP01";
        state.Set("Notification:Smtp:Host", "smtp.example.com");
        state.Set("Notification:Smtp:Password", "MailPassword!1");
        state.Set("Notification:Smtp:Port", "587"); // equals the default: not written

        directory.Store.Save(state, "tester");

        var fileText = File.ReadAllText(directory.Locations.SettingsFilePath);
        fileText.ShouldNotContain("MailPassword");
        fileText.ShouldContain("smtp.example.com");
        fileText.ShouldNotContain("Notification:Smtp:Port");

        var reloaded = directory.Store.Load();
        reloaded.Get("Notification:Smtp:Password").ShouldBe("MailPassword!1");
        reloaded.Get("Notification:Smtp:Port").ShouldBe("587");
        reloaded.Variables["AppAddress"].ShouldBe("APP01");
        reloaded.Revision.ShouldBe(1);
    }

    [Fact]
    public void The_change_log_lists_changes_but_never_the_value_of_a_secret()
    {
        using var directory = new TemporaryConfigurationDirectory();
        var state = directory.Store.Load();
        state.Set("Notification:Smtp:Host", "smtp.example.com");
        state.Set("Notification:Smtp:Password", "MailPassword!1");
        directory.Store.Save(state, "tester");

        var logText = File.ReadAllText(directory.Locations.ChangeLogPath);
        var entries = directory.Store.ReadChangeLog();

        logText.ShouldNotContain("MailPassword");
        entries.Single().Changes.ShouldContain(change => change.Key == "Notification:Smtp:Host" && change.NewValue == "smtp.example.com");
        entries.Single().Changes.ShouldContain(change => change.Key == "Notification:Smtp:Password" && change.NewValue == SettingsStore.SecretMask);
        entries.Single().By.ShouldBe("tester");
    }

    [Fact]
    public void Saving_over_a_newer_version_is_refused()
    {
        using var directory = new TemporaryConfigurationDirectory();
        var firstEditor = directory.Store.Load();
        var secondEditor = directory.Store.Load();
        firstEditor.Set("Seed:TenantCode", "A");
        directory.Store.Save(firstEditor, "first");

        secondEditor.Set("Seed:TenantCode", "B");

        Should.Throw<SettingsConflictException>(() => directory.Store.Save(secondEditor, "second"));
    }

    [Fact]
    public void Saving_without_changes_does_not_make_a_new_version()
    {
        using var directory = new TemporaryConfigurationDirectory();
        var state = directory.Store.Load();
        state.Set("Seed:TenantCode", "A");
        directory.Store.Save(state, "tester");

        var changes = directory.Store.Save(state, "tester");

        changes.ShouldBeEmpty();
        directory.Store.Load().Revision.ShouldBe(1);
    }

    [Fact]
    public void An_earlier_version_can_be_restored_as_a_new_version()
    {
        using var directory = new TemporaryConfigurationDirectory();
        var state = directory.Store.Load();
        state.Set("Seed:TenantCode", "FIRST");
        directory.Store.Save(state, "tester");
        state.Set("Seed:TenantCode", "SECOND");
        directory.Store.Save(state, "tester");

        var backups = directory.Store.ListBackups();
        backups.Count.ShouldBe(1);
        directory.Store.Restore(backups[0].FileName, directory.Store.Load().Revision, "tester");

        var restored = directory.Store.Load();
        restored.Get("Seed:TenantCode").ShouldBe("FIRST");
        restored.Revision.ShouldBe(3);
        directory.Store.ListBackups().Count.ShouldBe(2);
    }

    [Fact]
    public void A_secret_that_cannot_be_decrypted_is_kept_on_disk_until_a_new_value_is_typed()
    {
        using var directory = new TemporaryConfigurationDirectory();
        var state = directory.Store.Load();
        state.Set("Jwt:SigningKey", new string('k', 40));
        directory.Store.Save(state, "tester");
        File.Delete(Path.Combine(directory.Locations.KeysDirectory, "dummy"));
        foreach (var keyFile in Directory.GetFiles(directory.Locations.KeysDirectory))
        {
            File.Delete(keyFile);
        }
        var storeWithNewKeys = new SettingsStore(directory.Locations, new DataProtectionSecretProtector(directory.Locations.KeysDirectory));

        var reloaded = storeWithNewKeys.Load();

        reloaded.UnreadableSecretKeys.ShouldContain("Jwt:SigningKey");
        reloaded.Set("Seed:TenantCode", "X");
        storeWithNewKeys.Save(reloaded, "tester");
        File.ReadAllText(directory.Locations.SettingsFilePath).ShouldContain("Jwt:SigningKey");
    }
}
