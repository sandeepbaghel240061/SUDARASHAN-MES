using MES.Domain.Common;
using MES.Domain.Deployment;

namespace MES.UnitTests.Deployment;

public class DeploymentDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

    private static DeploymentEnvironment RemoteEnvironment(string? address = "https://mes-berlin.example.test")
    {
        return new DeploymentEnvironment("BERLIN", "Berlin", EnvironmentKind.Production, "Berlin", "EU", address, "berlin-token", false, false, true);
    }

    private static DeploymentAction NewAction(bool needsApproval, DateTimeOffset? scheduledFor = null)
    {
        return new DeploymentAction(
            Guid.NewGuid(), "LINE-3", 2, Guid.NewGuid(), "BERLIN", DeploymentActionType.Deploy, "{}", "engineer", Now, scheduledFor, needsApproval);
    }

    // ---- environments -----------------------------------------------------------------------------

    [Fact]
    public void An_environment_of_another_system_needs_a_web_address()
    {
        Should.Throw<DomainException>(() => RemoteEnvironment(address: null)).Message.ShouldContain("address");
        Should.Throw<DomainException>(() => RemoteEnvironment(address: "ftp://files.example.test")).Message.ShouldContain("http");
        Should.Throw<DomainException>(() => RemoteEnvironment(address: "not an address")).Message.ShouldContain("web address");
        RemoteEnvironment().Code.ShouldBe("BERLIN");
    }

    [Fact]
    public void The_environment_of_this_system_needs_no_address_and_cannot_be_switched_off()
    {
        var local = new DeploymentEnvironment("main", "Main", EnvironmentKind.Production, null, null, null, null, true, true, false);

        local.Code.ShouldBe("MAIN");
        Should.Throw<DomainException>(() => local.SetActive(false));
    }

    // ---- projects ---------------------------------------------------------------------------------

    [Fact]
    public void A_project_keeps_each_item_once_and_a_manual_add_overrides_an_automatic_one()
    {
        var project = new DeploymentProject("line-3", "Line 3", null, "\\Release 2\\Assembly\\", "MAIN", false);

        project.FolderPath.ShouldBe("Release 2/Assembly");
        project.AddItem(DeploymentItemKind.ProcessDefinition, "p-1", "Process 1", isAutomaticDependency: true);
        project.AddItem(DeploymentItemKind.ProcessDefinition, "P-1", "Process 1", isAutomaticDependency: false);

        project.Items.Count.ShouldBe(1);
        project.Items[0].IsAutomaticDependency.ShouldBeFalse();
    }

    [Fact]
    public void A_project_cannot_require_itself_and_requirements_are_not_duplicated()
    {
        var project = new DeploymentProject("LINE-3", "Line 3", null, null, "MAIN", false);

        Should.Throw<DomainException>(() => project.AddRequirement("line-3"));
        project.AddRequirement("COMMON");
        project.AddRequirement("common");
        project.Requirements.Count.ShouldBe(1);
        Should.Throw<DomainException>(() => project.RemoveRequirement("OTHER"));
    }

    [Fact]
    public void An_imported_project_is_read_only_but_takes_the_items_of_new_packages()
    {
        var project = new DeploymentProject("HQ-LINE", "Head office line", null, null, "HQ", isImported: true);

        Should.Throw<DomainException>(() => project.AddItem(DeploymentItemKind.BusinessRule, "R-1", "Rule", false)).Message.ShouldContain("HQ");
        Should.Throw<DomainException>(() => project.Update("New name", null, null));
        project.ApplyImportedItems([new PackageItem(DeploymentItemKind.BusinessRule, "R-1", "Rule 1", "hash", "{}")]);
        project.ApplyImportedItems([new PackageItem(DeploymentItemKind.BusinessRule, "R-1", "Rule 1 renamed", "hash", "{}")]);
        project.UpdateFromImport("Head office line v2", null, 4);

        project.Items.Single().ItemName.ShouldBe("Rule 1 renamed");
        project.LastBuildNumber.ShouldBe(4);
    }

    [Fact]
    public void A_project_made_here_is_not_changed_by_an_import()
    {
        var project = new DeploymentProject("LOCAL-LINE", "Line", null, null, "MAIN", false);

        Should.Throw<DomainException>(() => project.UpdateFromImport("x", null, 1));
        project.TakeNextBuildNumber().ShouldBe(1);
        project.TakeNextBuildNumber().ShouldBe(2);
    }

    // ---- packages ---------------------------------------------------------------------------------

    private static PackageContent SampleContent(int buildNumber = 2)
    {
        return new PackageContent(
            PackageContent.CurrentFormat,
            "LINE-3",
            "Line 3",
            null,
            buildNumber,
            PackageGenerationMethod.LatestChanges,
            "MAIN",
            Now,
            "engineer",
            "CR-1",
            null,
            [new PackageItem(DeploymentItemKind.BusinessRule, "R-1", "Rule", "abc", "{\"code\":\"R-1\"}")],
            [new PackageRequirement("LINE-3", 1)]);
    }

    [Fact]
    public void The_checksum_of_a_package_is_the_same_for_the_same_content_and_changes_with_any_change()
    {
        var firstJson = SampleContent().ToJson();
        var sameJson = SampleContent().ToJson();
        var otherJson = SampleContent(buildNumber: 3).ToJson();

        PackageContent.ChecksumOf(firstJson).ShouldBe(PackageContent.ChecksumOf(sameJson));
        PackageContent.ChecksumOf(firstJson).ShouldNotBe(PackageContent.ChecksumOf(otherJson));
        PackageContent.ChecksumOf(firstJson).Length.ShouldBe(64);
    }

    [Fact]
    public void Package_content_survives_writing_and_reading_and_a_wrong_format_is_refused()
    {
        var restored = PackageContent.FromJson(SampleContent().ToJson());

        restored.ProjectCode.ShouldBe("LINE-3");
        restored.Items.Single().Code.ShouldBe("R-1");
        restored.Method.ShouldBe(PackageGenerationMethod.LatestChanges);
        Should.Throw<DomainException>(() => PackageContent.FromJson("{\"format\":\"something-else\"}"));
        Should.Throw<DomainException>(() => PackageContent.FromJson("not json"));
    }

    [Fact]
    public void A_package_cannot_depend_on_itself_or_a_later_build_but_can_depend_on_another_project()
    {
        var json = SampleContent().ToJson();
        var package = new DeploymentPackage(
            "LINE-3", "Line 3", 2, PackageGenerationMethod.LatestChanges, PackageOrigin.Generated, "MAIN", json,
            PackageContent.ChecksumOf(json), 1, null, null, "engineer", Now);

        Should.Throw<DomainException>(() => package.AddDependency("LINE-3", 2));
        Should.Throw<DomainException>(() => package.AddDependency("LINE-3", 3));
        package.AddDependency("LINE-3", 1);
        package.AddDependency("COMMON", 7);
        package.AddDependency("COMMON", 7);

        package.Dependencies.Count.ShouldBe(2);
        package.SizeBytes.ShouldBeGreaterThan(0);
    }

    // ---- actions ----------------------------------------------------------------------------------

    [Fact]
    public void An_action_without_approval_is_due_right_away_and_a_scheduled_one_only_at_its_time()
    {
        NewAction(needsApproval: false).IsDue(Now).ShouldBeTrue();
        var scheduled = NewAction(needsApproval: false, Now.AddHours(2));

        scheduled.Status.ShouldBe(DeploymentActionStatus.Scheduled);
        scheduled.IsDue(Now.AddHours(1)).ShouldBeFalse();
        scheduled.IsDue(Now.AddHours(2)).ShouldBeTrue();
    }

    [Fact]
    public void An_action_that_needs_approval_waits_and_cannot_be_approved_by_the_requester()
    {
        var action = NewAction(needsApproval: true);

        action.Status.ShouldBe(DeploymentActionStatus.PendingApproval);
        action.IsDue(Now.AddDays(1)).ShouldBeFalse();
        Should.Throw<DomainException>(() => action.Approve("Engineer", "ok", Now)).Message.ShouldContain("cannot approve");

        action.Approve("manager", "checked", Now.AddMinutes(5));

        action.Status.ShouldBe(DeploymentActionStatus.Scheduled);
        action.DecidedBy.ShouldBe("manager");
        action.IsDue(Now.AddMinutes(5)).ShouldBeTrue();
    }

    [Fact]
    public void A_rejection_needs_a_reason_and_ends_the_action()
    {
        var action = NewAction(needsApproval: true);

        Should.Throw<DomainException>(() => action.Reject("manager", " ", Now));
        action.Reject("manager", "Not during the shift", Now);

        action.Status.ShouldBe(DeploymentActionStatus.Rejected);
        Should.Throw<DomainException>(() => action.Approve("other", null, Now));
        Should.Throw<DomainException>(() => action.Cancel("engineer", Now));
    }

    [Fact]
    public void Failed_items_make_the_action_failed_and_name_the_problem()
    {
        var action = NewAction(needsApproval: false);

        action.CompleteWith(
            [
                new DeploymentItemResult(DeploymentItemKind.BusinessRule, "R-1", ItemOutcome.Updated, "ok", "{}"),
                new DeploymentItemResult(DeploymentItemKind.ProcessDefinition, "P-1", ItemOutcome.Failed, "Open draft", null),
            ],
            Now);

        action.Status.ShouldBe(DeploymentActionStatus.Failed);
        action.ErrorDescription.ShouldBe("P-1: Open draft");
        action.MarkRolledBack(Guid.NewGuid());
        action.Status.ShouldBe(DeploymentActionStatus.RolledBack);
    }

    [Fact]
    public void Skipped_items_do_not_fail_an_action_and_a_waiting_action_cannot_be_rolled_back()
    {
        var action = NewAction(needsApproval: false);
        Should.Throw<DomainException>(() => action.MarkRolledBack(Guid.NewGuid()));

        action.CompleteWith([new DeploymentItemResult(DeploymentItemKind.BusinessRule, "R-1", ItemOutcome.Skipped, "local", null)], Now);

        action.Status.ShouldBe(DeploymentActionStatus.Succeeded);
        action.ErrorDescription.ShouldBeNull();
    }

    [Fact]
    public void A_notification_to_the_primary_site_stays_needed_until_it_was_delivered()
    {
        var action = NewAction(needsApproval: false);

        action.RequirePrimaryNotification();
        action.PrimaryNotificationNeeded.ShouldBeTrue();
        action.NotePrimaryNotified(Now);

        action.PrimaryNotificationNeeded.ShouldBeFalse();
        action.PrimaryNotifiedAtUtc.ShouldBe(Now);
    }

    [Fact]
    public void A_deployed_item_remembers_the_content_that_was_put_in_place()
    {
        var deployed = new DeployedItem(DeploymentItemKind.BusinessRule, "r-1", "hash-1", "line-3", 1, "MAIN", Now);

        deployed.ItemCode.ShouldBe("R-1");
        deployed.Update("hash-2", "LINE-3", 2, "MAIN", Now.AddDays(1));

        deployed.ContentHash.ShouldBe("hash-2");
        deployed.BuildNumber.ShouldBe(2);
    }
}
