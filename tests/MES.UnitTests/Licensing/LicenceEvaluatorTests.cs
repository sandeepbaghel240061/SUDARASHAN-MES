using MES.Licensing;
using Shouldly;

namespace MES.UnitTests.Licensing;

public class LicenceEvaluatorTests
{
    private static readonly DateTimeOffset Today = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private static LicenceStatus Evaluate(LicencePayload? payload, bool development = false, DateTimeOffset? trialStart = null, string installationId = "MES-1", string uncheckable = "", bool tampered = false)
    {
        return LicenceEvaluator.Evaluate(new LicenceEvaluationInput
        {
            NowUtc = Today,
            HasLicenceFile = payload is not null || tampered || uncheckable.Length > 0,
            Verification = tampered
                ? LicenceVerification.Failed("The signature of the licence is not valid.")
                : payload is null ? null : new LicenceVerification(true, payload, new LicenceEnvelope(), "ok"),
            UncheckableReason = uncheckable,
            InstallationId = installationId,
            TrialStartedUtc = trialStart ?? Today,
            IsDevelopmentEnvironment = development,
        });
    }

    [Fact]
    public void A_valid_licence_allows_its_modules_and_nothing_else()
    {
        var status = Evaluate(TestAuthority.Payload(Today.AddDays(-10), Today.AddDays(200)));

        status.State.ShouldBe(LicenceState.Licensed);
        status.Mode.ShouldBe(LicenceMode.Full);
        status.IsLicensedFor(LicenceFeatures.Find(LicenceFeatures.Quality)!).ShouldBeTrue();
        status.IsLicensedFor(LicenceFeatures.Find(LicenceFeatures.Energy)!).ShouldBeFalse();
        status.IsLicensedFor(LicenceFeatures.Find(LicenceFeatures.MasterData)!).ShouldBeTrue("core modules are always included");
        status.Limits.MaxActiveUsers.ShouldBe(10);
    }

    [Fact]
    public void A_licence_without_end_date_does_not_expire()
    {
        var status = Evaluate(TestAuthority.Payload(Today.AddYears(-30), null));

        status.State.ShouldBe(LicenceState.Licensed);
        status.DaysLeft.ShouldBeNull();
    }

    [Fact]
    public void A_licence_that_ends_soon_warns_but_works()
    {
        var status = Evaluate(TestAuthority.Payload(Today.AddDays(-300), Today.AddDays(10)));

        status.State.ShouldBe(LicenceState.LicensedExpiresSoon);
        status.Mode.ShouldBe(LicenceMode.Full);
        status.NeedsAttention.ShouldBeTrue();
    }

    [Fact]
    public void After_the_end_date_the_grace_period_keeps_everything_working()
    {
        var status = Evaluate(TestAuthority.Payload(Today.AddDays(-400), Today.AddDays(-5), graceDays: 30));

        status.State.ShouldBe(LicenceState.Grace);
        status.Mode.ShouldBe(LicenceMode.Grace);
    }

    [Fact]
    public void After_the_grace_period_the_installation_is_read_only_and_keeps_its_modules()
    {
        var status = Evaluate(TestAuthority.Payload(Today.AddDays(-400), Today.AddDays(-40), graceDays: 30));

        status.State.ShouldBe(LicenceState.Expired);
        status.Mode.ShouldBe(LicenceMode.ReadOnly);
        status.IsLicensedFor(LicenceFeatures.Find(LicenceFeatures.Quality)!).ShouldBeTrue("data stays visible");
        status.Message.ShouldContain("safe");
    }

    [Fact]
    public void A_licence_for_another_installation_is_not_used_and_the_trial_applies()
    {
        var status = Evaluate(TestAuthority.Payload(Today.AddDays(-1), Today.AddDays(100), installationId: "MES-OTHER"), installationId: "MES-1");

        status.State.ShouldBe(LicenceState.Trial);
        status.LicenceProblem.ShouldContain("MES-OTHER");
    }

    [Fact]
    public void A_licence_for_this_installation_is_used()
    {
        var status = Evaluate(TestAuthority.Payload(Today.AddDays(-1), Today.AddDays(100), installationId: "mes-1"), installationId: "MES-1");

        status.State.ShouldBe(LicenceState.Licensed);
    }

    [Fact]
    public void A_licence_that_has_not_started_is_not_used()
    {
        var status = Evaluate(TestAuthority.Payload(Today.AddDays(20), Today.AddDays(400)));

        status.State.ShouldBe(LicenceState.Trial);
        status.LicenceProblem.ShouldContain("not started");
    }

    [Fact]
    public void A_tampered_licence_gives_the_trial_with_the_reason()
    {
        var status = Evaluate(null, tampered: true);

        status.State.ShouldBe(LicenceState.Trial);
        status.LicenceProblem.ShouldContain("signature");
        status.Message.ShouldContain("not used");
    }

    [Fact]
    public void Without_a_licence_the_trial_runs_with_every_module_and_small_limits()
    {
        var status = Evaluate(null, trialStart: Today.AddDays(-10));

        status.State.ShouldBe(LicenceState.Trial);
        status.Mode.ShouldBe(LicenceMode.Full);
        status.DaysLeft.ShouldBe(LicenceEvaluator.TrialDays - 10);
        LicenceFeatures.Licensable.ShouldAllBe(feature => status.IsLicensedFor(feature));
        status.Limits.MaxActiveUsers.ShouldBe(LicenceEvaluator.TrialMaxActiveUsers);
    }

    [Fact]
    public void After_the_trial_the_installation_is_read_only_not_locked()
    {
        var status = Evaluate(null, trialStart: Today.AddDays(-LicenceEvaluator.TrialDays - 1));

        status.State.ShouldBe(LicenceState.TrialExpired);
        status.Mode.ShouldBe(LicenceMode.ReadOnly);
    }

    [Fact]
    public void A_development_machine_is_never_limited()
    {
        var status = Evaluate(null, development: true, trialStart: Today.AddDays(-1000));

        status.State.ShouldBe(LicenceState.Development);
        status.Mode.ShouldBe(LicenceMode.Full);
        status.Limits.MaxActiveUsers.ShouldBeNull();
        LicenceFeatures.Licensable.ShouldAllBe(feature => status.IsLicensedFor(feature));
    }

    [Fact]
    public void A_licence_that_cannot_be_checked_does_not_lock_anybody_out()
    {
        var status = Evaluate(null, uncheckable: "No authority is trusted.");

        status.Mode.ShouldBe(LicenceMode.Full);
        status.Message.ShouldContain("No authority is trusted.");
    }

    [Fact]
    public void Unknown_module_codes_in_a_licence_are_ignored()
    {
        var status = Evaluate(TestAuthority.Payload(Today.AddDays(-1), Today.AddDays(100), features: ["Quality", "NoSuchModule"]));

        status.Features.ShouldBe(["Quality"]);
    }
}
