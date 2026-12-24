using MES.Deployment;
using MES.Domain.Common;
using MES.Domain.Deployment;

namespace MES.UnitTests.Deployment;

public class ServiceHubTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 0, 0, TimeSpan.Zero);

    private static ManagedService NewApiService()
        => new("PLANT-B-API", "API of plant B", ServiceKind.MesApi, "http://plant-b:5101/", null, Guid.NewGuid(), "plant-b", acceptsPackages: true);

    private static Dictionary<string, int> Builds(params (string Project, int Build)[] entries)
        => entries.ToDictionary(entry => entry.Project, entry => entry.Build, StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void A_new_service_is_unknown_has_a_clean_address_and_a_default_health_path()
    {
        var service = NewApiService();

        service.Health.ShouldBe(ServiceHealth.Unknown);
        service.BaseAddress.ShouldBe("http://plant-b:5101");
        service.HealthPath.ShouldBe("/health");
    }

    [Fact]
    public void An_address_that_is_not_a_web_address_is_refused()
    {
        Should.Throw<DomainException>(() => new ManagedService("X", "X", ServiceKind.Other, "not-an-address", null, null, null, false));
    }

    [Fact]
    public void Failed_checks_make_a_service_degraded_then_down_and_one_good_check_makes_it_healthy_again()
    {
        var service = NewApiService();

        service.NoteHealthCheck(false, null, "timeout", Now, failuresBeforeDown: 2);
        service.Health.ShouldBe(ServiceHealth.Degraded);
        service.NoteHealthCheck(false, null, "timeout", Now.AddMinutes(1), failuresBeforeDown: 2);
        service.Health.ShouldBe(ServiceHealth.Down);
        service.LastError.ShouldBe("timeout");

        service.NoteHealthCheck(true, "1.2.3", null, Now.AddMinutes(2), failuresBeforeDown: 2);
        service.Health.ShouldBe(ServiceHealth.Healthy);
        service.Version.ShouldBe("1.2.3");
        service.ConsecutiveFailures.ShouldBe(0);
        service.LastError.ShouldBeNull();
    }

    [Fact]
    public void Reported_builds_are_kept_and_read_back()
    {
        var service = NewApiService();

        service.NoteReport("2.0.0", Builds(("LINE-3", 4), ("LINE-4", 1)), Now);

        service.HasReportedBuilds.ShouldBeTrue();
        service.ReportedBuildMap()["line-3"].ShouldBe(4);
        service.ReportedBuildMap()["LINE-4"].ShouldBe(1);
    }

    [Fact]
    public void Drift_names_projects_that_are_behind_ahead_or_missing_and_ignores_equal_ones()
    {
        var expected = Builds(("A", 3), ("B", 2), ("C", 5), ("D", 1));
        var reported = Builds(("A", 3), ("B", 1), ("C", 6));

        var drift = DeploymentServiceHub.CompareBuilds(expected, reported);

        drift.Select(entry => (entry.ProjectCode, entry.Kind)).ShouldBe(
            [("B", DriftKind.Behind), ("C", DriftKind.Ahead), ("D", DriftKind.Missing)]);
    }

    [Fact]
    public void The_sync_status_follows_health_report_and_drift()
    {
        var expected = Builds(("A", 2));
        var service = NewApiService();
        DeploymentServiceHub.ComputeSyncStatus(service, expected).ShouldBe(ServiceSyncStatus.Unknown);

        service.NoteReport(null, Builds(("A", 1)), Now);
        DeploymentServiceHub.ComputeSyncStatus(service, expected).ShouldBe(ServiceSyncStatus.Drifted);

        service.NoteReport(null, Builds(("A", 2)), Now);
        DeploymentServiceHub.ComputeSyncStatus(service, expected).ShouldBe(ServiceSyncStatus.InSync);

        service.NoteHealthCheck(false, null, "down", Now, failuresBeforeDown: 1);
        DeploymentServiceHub.ComputeSyncStatus(service, expected).ShouldBe(ServiceSyncStatus.Unreachable);
    }

    [Fact]
    public void A_service_that_holds_no_packages_has_no_sync_status()
    {
        var portal = new ManagedService("PORTAL", "Portal", ServiceKind.Portal, "http://localhost:5100", null, null, null, acceptsPackages: false);

        DeploymentServiceHub.ComputeSyncStatus(portal, Builds(("A", 2))).ShouldBe(ServiceSyncStatus.NotApplicable);
    }
}
