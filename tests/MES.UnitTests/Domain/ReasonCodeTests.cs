using MES.Domain.Common;
using MES.Domain.Quality;
using MES.Domain.ReasonCodes;

namespace MES.UnitTests.Domain;

public class ReasonCodeTests
{
    private static ReasonCode NewCode(params ReasonContext[] contexts)
    {
        return new ReasonCode("scrap-dim", "Dimension", ReasonCategory.Scrap, contexts);
    }

    [Fact]
    public void A_code_is_normalized_and_is_only_allowed_in_its_contexts()
    {
        var reasonCode = NewCode(ReasonContext.ScrapReport, ReasonContext.ReworkReport);

        reasonCode.Code.ShouldBe("SCRAP-DIM");
        reasonCode.IsActive.ShouldBeTrue();
        reasonCode.AppliesTo(ReasonContext.ScrapReport).ShouldBeTrue();
        reasonCode.AppliesTo(ReasonContext.MachineDowntime).ShouldBeFalse();
        reasonCode.Contexts.Count.ShouldBe(2);
    }

    [Fact]
    public void A_code_needs_a_valid_code_a_name_and_at_least_one_context()
    {
        Should.Throw<DomainException>(() => new ReasonCode("bad code", "Name", ReasonCategory.Scrap, [ReasonContext.ScrapReport]));
        Should.Throw<DomainException>(() => new ReasonCode("OK", " ", ReasonCategory.Scrap, [ReasonContext.ScrapReport]));
        Should.Throw<DomainException>(() => new ReasonCode("OK", "Name", ReasonCategory.Scrap, []));
    }

    [Fact]
    public void The_quality_rule_runs_from_the_minimum_quantity_and_never_when_switched_off()
    {
        var reasonCode = NewCode(ReasonContext.ScrapReport);

        reasonCode.TriggersQualityAction(10).ShouldBeFalse();

        reasonCode.SetQualityRule(ReasonQualityAction.RaiseNonconformance, null, 5);
        reasonCode.TriggersQualityAction(4).ShouldBeFalse();
        reasonCode.TriggersQualityAction(5).ShouldBeTrue();
        reasonCode.TriggersQualityAction(null).ShouldBeFalse();

        reasonCode.SetQualityRule(ReasonQualityAction.RaiseNonconformanceAndBlockLot, null, 0);
        reasonCode.TriggersQualityAction(null).ShouldBeTrue();
        Should.Throw<DomainException>(() => reasonCode.SetQualityRule(ReasonQualityAction.RaiseNonconformance, null, -1));
    }

    [Fact]
    public void Retiring_keeps_the_code_and_reactivating_brings_it_back()
    {
        var reasonCode = NewCode(ReasonContext.ScrapReport);
        var now = DateTimeOffset.UtcNow;

        reasonCode.Retire(now);
        reasonCode.IsActive.ShouldBeFalse();
        reasonCode.RetiredAtUtc.ShouldBe(now);

        reasonCode.Reactivate();
        reasonCode.IsActive.ShouldBeTrue();
        reasonCode.RetiredAtUtc.ShouldBeNull();
    }

    [Fact]
    public void Names_follow_the_language_with_a_fallback_to_the_language_part_and_to_the_default()
    {
        var reasonCode = NewCode(ReasonContext.ScrapReport);
        reasonCode.SetTranslation("de", "Maß", "Maß außerhalb der Toleranz");
        reasonCode.SetTranslation("hi-IN", "आयाम", null);

        reasonCode.NameFor("de").ShouldBe("Maß");
        reasonCode.NameFor("de-AT").ShouldBe("Maß");
        reasonCode.NameFor("hi-IN").ShouldBe("आयाम");
        reasonCode.NameFor("fr").ShouldBe("Dimension");
        reasonCode.NameFor(null).ShouldBe("Dimension");
        reasonCode.DescriptionFor("de").ShouldBe("Maß außerhalb der Toleranz");

        reasonCode.SetTranslation("de", " ", null);
        reasonCode.NameFor("de").ShouldBe("Dimension");
        Should.Throw<DomainException>(() => reasonCode.SetTranslation("1", "x", null));
    }

    [Fact]
    public void A_code_cannot_be_its_own_parent()
    {
        var reasonCode = NewCode(ReasonContext.ScrapReport);

        Should.Throw<DomainException>(() => reasonCode.Update(
            "Dimension", ReasonCategory.Scrap, [ReasonContext.ScrapReport], null, DefectSeverity.Major, false, reasonCode.Id));
    }

    [Fact]
    public void The_starter_catalog_is_consistent()
    {
        var specifications = ReasonCodeDefaults.Specifications;
        var seen = new HashSet<string>();

        foreach (var specification in specifications)
        {
            // Codes are valid and unique, parents come first, and every code is allowed somewhere.
            var code = Guard.Code(specification.Code);
            seen.Contains(code).ShouldBeFalse($"{code} is listed twice");
            if (specification.ParentCode is { } parentCode)
            {
                seen.ShouldContain(parentCode, $"{code} comes before its parent {parentCode}");
            }
            specification.Contexts.ShouldNotBeEmpty(code);
            seen.Add(code);
        }
        // Every context has at least one code, so every picker offers something.
        foreach (var context in Enum.GetValues<ReasonContext>())
        {
            specifications.ShouldContain(specification => specification.Contexts.Contains(context), context.ToString());
        }
    }

    [Fact]
    public void Every_context_belongs_to_a_module()
    {
        foreach (var context in Enum.GetValues<ReasonContext>())
        {
            ReasonContextModules.ModuleOf(context).ShouldNotBe("Other", context.ToString());
        }
    }
}
