using MES.Licensing;
using Shouldly;

namespace MES.UnitTests.Licensing;

public class LicenceFilesTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_genuine_licence_verifies_and_a_changed_one_does_not()
    {
        using var authority = new TestAuthority();
        var file = authority.Sign(TestAuthority.Payload(Now.AddDays(-1), Now.AddDays(365)));

        LicenceVerifier.Verify(file, authority.PublicKeyPem).IsValid.ShouldBeTrue();

        // Change one character inside the signed payload (extend the validity by editing the text).
        var envelope = System.Text.Json.JsonSerializer.Deserialize<LicenceEnvelope>(file, LicenceJson.Options)!;
        var payloadText = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(envelope.Payload));
        envelope.Payload = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(payloadText.Replace("Acme Works", "Other Works")));
        var tamperedFile = System.Text.Json.JsonSerializer.Serialize(envelope, LicenceJson.Options);

        var result = LicenceVerifier.Verify(tamperedFile, authority.PublicKeyPem);
        result.IsValid.ShouldBeFalse();
        result.Message.ShouldContain("signature");
    }

    [Fact]
    public void A_licence_signed_by_another_authority_is_refused()
    {
        using var realAuthority = new TestAuthority();
        using var otherAuthority = new TestAuthority();
        var file = otherAuthority.Sign(TestAuthority.Payload(Now.AddDays(-1), Now.AddDays(365)));

        LicenceVerifier.Verify(file, realAuthority.PublicKeyPem).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"format\":\"something-else\"}")]
    public void Rubbish_is_refused_with_a_message(string text)
    {
        using var authority = new TestAuthority();

        var result = LicenceVerifier.Verify(text, authority.PublicKeyPem);

        result.IsValid.ShouldBeFalse();
        result.Message.ShouldNotBeEmpty();
    }

    [Fact]
    public void The_manager_trusts_one_authority_once_and_loads_licences_that_take_effect_at_once()
    {
        using var authority = new TestAuthority();
        var directory = TempDirectory.Create();
        var time = new FixedTimeProvider(Now);
        var locations = new LicenceLocations(directory);
        var provider = new FileLicenceProvider(locations, isDevelopmentEnvironment: false, time);
        var manager = new LicenceManager(locations, provider, time);
        var licence = authority.Sign(TestAuthority.Payload(Now.AddDays(-1), Now.AddDays(365)));

        manager.InstallLicence(licence).Succeeded.ShouldBeFalse("no authority is trusted yet");
        manager.InstallAuthority("garbage").Succeeded.ShouldBeFalse();
        manager.InstallAuthority(authority.PublicKeyPem).Succeeded.ShouldBeTrue();
        using var intruder = new TestAuthority();
        manager.InstallAuthority(intruder.PublicKeyPem).Succeeded.ShouldBeFalse("the authority cannot be swapped from the screen");

        provider.Current.State.ShouldBe(LicenceState.Trial);
        var result = manager.InstallLicence(licence);

        result.Succeeded.ShouldBeTrue();
        provider.Current.State.ShouldBe(LicenceState.Licensed);
        provider.Current.CustomerName.ShouldBe("Acme Works");
        manager.History().Count.ShouldBe(1);

        // A second licence replaces the first; the first stays in the history.
        manager.InstallLicence(authority.Sign(TestAuthority.Payload(Now.AddDays(-1), Now.AddDays(900), features: [LicenceFeatures.Energy]))).Succeeded.ShouldBeTrue();
        provider.Current.IsLicensedFor(LicenceFeatures.Find(LicenceFeatures.Energy)!).ShouldBeTrue();
        provider.Current.IsLicensedFor(LicenceFeatures.Find(LicenceFeatures.Quality)!).ShouldBeFalse();
        manager.History().Count.ShouldBe(2);
    }

    [Fact]
    public void A_refused_licence_leaves_the_working_one_in_place()
    {
        using var authority = new TestAuthority();
        var directory = TempDirectory.Create();
        var time = new FixedTimeProvider(Now);
        var locations = new LicenceLocations(directory);
        var provider = new FileLicenceProvider(locations, false, time);
        var manager = new LicenceManager(locations, provider, time);
        manager.InstallAuthority(authority.PublicKeyPem);
        manager.InstallLicence(authority.Sign(TestAuthority.Payload(Now.AddDays(-1), Now.AddDays(365)))).Succeeded.ShouldBeTrue();

        var wrongInstallation = authority.Sign(TestAuthority.Payload(Now.AddDays(-1), Now.AddDays(365), installationId: "MES-SOMEONE-ELSE"));
        var result = manager.InstallLicence(wrongInstallation);

        result.Succeeded.ShouldBeFalse();
        result.Message.ShouldContain("MES-SOMEONE-ELSE");
        provider.Current.State.ShouldBe(LicenceState.Licensed);
    }

    [Fact]
    public void The_trial_start_is_kept_so_that_it_cannot_be_restarted_and_the_installation_id_is_stable()
    {
        var directory = TempDirectory.Create();
        var time = new FixedTimeProvider(Now);
        var locations = new LicenceLocations(directory);
        var first = new FileLicenceProvider(locations, false, time);

        first.Current.State.ShouldBe(LicenceState.Trial);
        var installationId = first.Current.InstallationId;
        installationId.ShouldStartWith("MES-");

        time.Now = Now.AddDays(LicenceEvaluator.TrialDays + 5);
        var restarted = new FileLicenceProvider(locations, false, time);

        restarted.Current.State.ShouldBe(LicenceState.TrialExpired);
        restarted.Current.InstallationId.ShouldBe(installationId);
    }

    [Fact]
    public void A_new_licence_is_noticed_without_a_restart()
    {
        using var authority = new TestAuthority();
        var directory = TempDirectory.Create();
        var time = new FixedTimeProvider(Now);
        var locations = new LicenceLocations(directory);
        var serviceProvider = new FileLicenceProvider(locations, false, time);
        var manager = new LicenceManager(locations, new FileLicenceProvider(locations, false, time), time);
        serviceProvider.Current.State.ShouldBe(LicenceState.Trial);

        manager.InstallAuthority(authority.PublicKeyPem);
        manager.InstallLicence(authority.Sign(TestAuthority.Payload(Now.AddDays(-1), Now.AddDays(365)))).Succeeded.ShouldBeTrue();
        time.Now = Now.AddSeconds(FileLicenceProvider.RefreshInterval.TotalSeconds + 1);

        serviceProvider.Current.State.ShouldBe(LicenceState.Licensed);
    }
}
