using MES.Domain.Common;
using MES.Domain.ProcessEngine;

namespace MES.UnitTests.ProcessEngine;

public class ProcessDefinitionAndRuleTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static ProcessDefinition NewDefinition(string actor = "designer")
    {
        return new ProcessDefinition("NCR-FLOW", "NCR approval", null, null, false, null, ProcessGraph.Empty().ToJson(), actor);
    }

    [Fact]
    public void A_new_process_has_a_first_draft_and_no_active_version()
    {
        var definition = NewDefinition();

        definition.Versions.Count.ShouldBe(1);
        definition.Draft.ShouldNotBeNull();
        definition.ActiveVersionNumber.ShouldBeNull();
    }

    [Fact]
    public void The_person_who_last_edited_a_draft_cannot_release_it()
    {
        var definition = NewDefinition("designer");

        var exception = Should.Throw<DomainException>(() => definition.Release(1, null, Now, "designer"));

        exception.Message.ShouldContain("cannot release");
        definition.Release(1, "first release", Now, "approver").Status.ShouldBe(ProcessVersionStatus.Released);
        definition.ActiveVersionNumber.ShouldBe(1);
    }

    [Fact]
    public void A_released_version_is_frozen_and_a_new_draft_continues_from_it()
    {
        var definition = NewDefinition();
        definition.Release(1, null, Now, "approver");

        Should.Throw<DomainException>(() => definition.GetVersion(1).ChangeDesign("{}", null, "designer"));
        var draft = definition.CreateDraft(null, "second", "designer");

        draft.VersionNumber.ShouldBe(2);
        draft.GraphJson.ShouldBe(definition.GetVersion(1).GraphJson);
        Should.Throw<DomainException>(() => definition.CreateDraft(null, null, "designer"));
    }

    [Fact]
    public void Rollback_makes_an_earlier_released_version_active_and_needs_a_reason()
    {
        var definition = NewDefinition();
        definition.Release(1, null, Now, "approver");
        definition.CreateDraft(null, null, "designer");
        definition.Release(2, null, Now, "approver");
        definition.ActiveVersionNumber.ShouldBe(2);

        Should.Throw<DomainException>(() => definition.Rollback(1, ""));
        definition.Rollback(1, "version 2 fails on line 3");

        definition.ActiveVersionNumber.ShouldBe(1);
        Should.Throw<DomainException>(() => definition.Rollback(1, "again"));
    }

    [Fact]
    public void The_active_version_cannot_be_retired()
    {
        var definition = NewDefinition();
        definition.Release(1, null, Now, "approver");

        Should.Throw<DomainException>(() => definition.Retire(1, Now));
    }

    private static BusinessRuleData RuleData(string condition = "machine.hasFault")
    {
        return new BusinessRuleData(
            "No start on faulty machine",
            null,
            "production.operation.start",
            condition,
            RuleAction.Block,
            "Machine {{machine.code}} has a fault",
            null,
            null,
            100,
            null);
    }

    [Fact]
    public void A_new_rule_is_a_draft_and_a_second_person_activates_it()
    {
        var rule = new BusinessRule("MACHINE-FAULT", RuleData(), "author");

        rule.Status.ShouldBe(RuleStatus.Draft);
        Should.Throw<DomainException>(() => rule.Activate(Now, "author"));
        rule.Activate(Now, "reviewer");
        rule.Status.ShouldBe(RuleStatus.Active);
    }

    [Fact]
    public void Changing_an_active_rule_returns_it_to_draft_with_a_new_revision()
    {
        var rule = new BusinessRule("MACHINE-FAULT", RuleData(), "author");
        rule.Activate(Now, "reviewer");

        rule.Change(RuleData("machine.hasFault or machine.status == 'Down'"), "author");

        rule.Status.ShouldBe(RuleStatus.Draft);
        rule.RevisionNumber.ShouldBe(2);
        rule.ActivatedBy.ShouldBeNull();
    }

    [Fact]
    public void A_start_process_rule_needs_the_process_code()
    {
        var data = RuleData() with { Action = RuleAction.StartProcess, ActionTarget = null };

        Should.Throw<DomainException>(() => new BusinessRule("DEVIATION", data, "author"));
    }
}
