using MES.Domain.ModelDefects;
using MES.ModelDefects;

namespace MES.UnitTests.ModelDefects;

public class ComponentNameMatcherTests
{
    private static readonly MappingCandidate[] Candidates =
    [
        new(ComponentTargetKind.BomComponent, "RM-STEEL-BAR", "Steel bar 40 mm"),
        new(ComponentTargetKind.BomComponent, "CMP-SEAL", "Shaft seal"),
        new(ComponentTargetKind.BomComponent, "CMP-BOLT-M8", "Bolt M8 x 25"),
        new(ComponentTargetKind.Tool, "TL-TORQUE", "Torque wrench"),
        new(ComponentTargetKind.MachinePart, "TRQ-0001", "Torque station"),
    ];

    [Fact]
    public void An_identical_name_scores_one_and_comes_first()
    {
        var suggestions = ComponentNameMatcher.Suggest("shaft seal", Candidates);

        suggestions[0].TargetCode.ShouldBe("CMP-SEAL");
        suggestions[0].Score.ShouldBe(1.0);
        suggestions[0].TargetKind.ShouldBe(ComponentTargetKind.BomComponent);
    }

    [Fact]
    public void Punctuation_and_case_do_not_matter_and_a_code_can_match()
    {
        var suggestions = ComponentNameMatcher.Suggest("trq_0001", Candidates);

        suggestions.ShouldNotBeEmpty();
        suggestions[0].TargetCode.ShouldBe("TRQ-0001");
        suggestions[0].Score.ShouldBe(1.0);
    }

    [Fact]
    public void A_shared_word_gives_a_partial_score_and_unrelated_names_give_nothing()
    {
        var partial = ComponentNameMatcher.Suggest("Torque", Candidates, minimumScore: 0.4);
        var unrelated = ComponentNameMatcher.Suggest("Impeller", Candidates);

        partial.Select(suggestion => suggestion.TargetCode).ShouldContain("TL-TORQUE");
        partial.ShouldAllBe(suggestion => suggestion.Score < 1.0);
        unrelated.ShouldBeEmpty();
    }

    [Fact]
    public void At_most_the_requested_number_of_suggestions_is_returned_best_first()
    {
        var suggestions = ComponentNameMatcher.Suggest("Torque", Candidates, minimumScore: 0.1, maximumSuggestions: 1);

        suggestions.Count.ShouldBe(1);
    }

    [Fact]
    public void An_empty_part_name_gives_no_suggestions()
    {
        ComponentNameMatcher.Suggest("  ", Candidates).ShouldBeEmpty();
    }
}
