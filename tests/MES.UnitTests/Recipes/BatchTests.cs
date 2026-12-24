using MES.Domain.Common;
using MES.Domain.Recipes;

namespace MES.UnitTests.Recipes;

public class BatchTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 10, 0, 0, TimeSpan.Zero);

    private static Recipe ReleasedRecipe()
    {
        var recipe = new Recipe("SYRUP", "A", "Syrup", Guid.NewGuid(), "SYRUP-FG", 100, "KG");
        recipe.AddIngredient(Guid.NewGuid(), "SUGAR", 40, 2);
        recipe.AddPhase("Mix", "Mix until clear");
        recipe.AddPhase("Heat", null);
        recipe.AddParameter(1, "Mixing time", "min", 30, 25, 35, isCritical: false);
        recipe.AddParameter(2, "Temperature", "C", 80, 78, 82, isCritical: true);
        recipe.Release(Now, "engineer");
        return recipe;
    }

    [Fact]
    public void A_recipe_needs_phases_and_ingredients_and_is_frozen_after_release()
    {
        var recipe = new Recipe("R1", "A", "Recipe", Guid.NewGuid(), "FG", 10, "KG");
        Should.Throw<DomainException>(() => recipe.Release(Now, "x"));
        recipe.AddPhase("Mix", null);
        Should.Throw<DomainException>(() => recipe.Release(Now, "x"));
        var materialId = Guid.NewGuid();
        recipe.AddIngredient(materialId, "SUGAR", 5, 1);
        Should.Throw<DomainException>(() => recipe.AddIngredient(materialId, "SUGAR", 1, 1));
        recipe.Release(Now, "x");
        Should.Throw<DomainException>(() => recipe.AddPhase("More", null));
        Should.Throw<DomainException>(() => recipe.AddParameter(1, "P", null, null, null, null, false));
    }

    [Fact]
    public void Parameter_limits_are_checked()
    {
        var recipe = new Recipe("R2", "A", "Recipe", Guid.NewGuid(), "FG", 10, "KG");
        recipe.AddPhase("Mix", null);
        Should.Throw<DomainException>(() => recipe.AddParameter(1, "T", "C", 50, 60, 40, false));
        Should.Throw<DomainException>(() => recipe.AddParameter(1, "T", "C", 99, 10, 40, false));
        recipe.AddParameter(1, "T", "C", 20, 10, 40, true);
        Should.Throw<DomainException>(() => recipe.AddParameter(1, "t", "C", 20, 10, 40, true));
    }

    [Fact]
    public void Only_a_released_recipe_makes_a_batch_and_ingredients_are_scaled()
    {
        var draft = new Recipe("R3", "A", "Recipe", Guid.NewGuid(), "FG", 100, "KG");
        Should.Throw<DomainException>(() => new Batch("BAT-2026-00001", draft, 50, null));
        var batch = new Batch("BAT-2026-00002", ReleasedRecipe(), 250, "PO-1");
        batch.Ingredients.Single().PlannedQuantity.ShouldBe(100m);
        batch.Phases.Count.ShouldBe(2);
        Should.Throw<DomainException>(() => batch.StartPhase(1, "op", Now));
    }

    [Fact]
    public void Phases_run_in_order_and_critical_values_are_needed_before_completion()
    {
        var batch = new Batch("BAT-2026-00003", ReleasedRecipe(), 100, null);
        batch.Start(Now);
        Should.Throw<DomainException>(() => batch.StartPhase(2, "op", Now));
        batch.StartPhase(1, "op", Now);
        Should.Throw<DomainException>(() => batch.StartPhase(2, "op", Now));
        batch.CompletePhase(1, "op", Now);

        batch.StartPhase(2, "op", Now);
        Should.Throw<DomainException>(() => batch.CompletePhase(2, "op", Now));
        batch.RecordValue(2, "temperature", 80, null, "op", Now);
        batch.CompletePhase(2, "op", Now);
        batch.DeviationCount.ShouldBe(0);
    }

    [Fact]
    public void A_value_outside_the_limits_needs_a_note_and_counts_once_as_a_deviation()
    {
        var batch = new Batch("BAT-2026-00004", ReleasedRecipe(), 100, null);
        batch.Start(Now);
        batch.StartPhase(1, "op", Now);
        Should.Throw<DomainException>(() => batch.RecordValue(1, "Mixing time", 50, null, "op", Now));
        batch.RecordValue(1, "Mixing time", 50, "Motor stopped once", "op", Now);
        batch.RecordValue(1, "Mixing time", 52, "Still slow", "op", Now);
        batch.DeviationCount.ShouldBe(1);
        batch.Phases[0].Values[0].InSpecification.ShouldBe(false);
    }

    [Fact]
    public void A_batch_completes_only_with_all_phases_done_and_all_ingredients_weighed()
    {
        var batch = new Batch("BAT-2026-00005", ReleasedRecipe(), 100, null);
        Should.Throw<DomainException>(() => batch.WeighIngredient(batch.Ingredients[0].Id, 40, "LOT-1", null));
        batch.Start(Now);
        Should.Throw<DomainException>(() => batch.WeighIngredient(batch.Ingredients[0].Id, 45, "LOT-1", null));
        batch.WeighIngredient(batch.Ingredients[0].Id, 40.5m, "LOT-1", null);
        batch.StartPhase(1, "op", Now);
        batch.CompletePhase(1, "op", Now);
        Should.Throw<DomainException>(() => batch.Complete(99, "SYRUP-1", Now));
        batch.StartPhase(2, "op", Now);
        batch.RecordValue(2, "Temperature", 79, null, "op", Now);
        batch.CompletePhase(2, "op", Now);
        batch.Complete(99, "syrup-1", Now);
        batch.Status.ShouldBe(BatchStatus.Completed);
        batch.ProductLotNumber.ShouldBe("SYRUP-1");
        Should.Throw<DomainException>(() => batch.Abort("late", Now));
    }
}
