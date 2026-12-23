using MES.Domain.Machines;
using MES.MachineIntegration.Integrator;

namespace MES.UnitTests.Integrator;

public sealed class FormulaTests
{
    private static PointReadingSet Readings(params PointReading[] readings) => new(readings);

    private static PointReading Number(string alias, string value, string? previous = null) =>
        new(alias, TagDataType.Int32, value, TagQuality.Good, new DateTimeOffset(2026, 12, 23, 8, 0, 0, TimeSpan.Zero), previous);

    private static PointReading Flag(string alias, bool value) =>
        new(alias, TagDataType.Boolean, value ? "true" : "false", TagQuality.Good, null, null);

    private static PointReading Text(string alias, string value) =>
        new(alias, TagDataType.String, value, TagQuality.Good, null, null);

    [Theory]
    [InlineData("1 + 2 * 3", "7")]
    [InlineData("(1 + 2) * 3", "9")]
    [InlineData("10 / 4", "2.5")]
    [InlineData("10 % 4", "2")]
    [InlineData("-5 + 2", "-3")]
    [InlineData("Round(2.345, 2)", "2.35")]
    [InlineData("Abs(-7)", "7")]
    [InlineData("Min(4, 2, 9)", "2")]
    [InlineData("Max(4, 2, 9)", "9")]
    [InlineData("Floor(2.9)", "2")]
    [InlineData("Ceiling(2.1)", "3")]
    [InlineData("'abc' + 'def'", "abcdef")]
    [InlineData("Upper('abc')", "ABC")]
    [InlineData("Len('abcd')", "4")]
    [InlineData("Iif(1 < 2, 'yes', 'no')", "yes")]
    [InlineData("Contains('Machine fault', 'fault')", "true")]
    [InlineData("1 == 1 && 2 != 3", "true")]
    [InlineData("false || !false", "true")]
    public void Constant_formulas_calculate(string text, string expected)
    {
        var result = Formula.Parse(text).EvaluateToText(Readings());

        result.ShouldBe(expected);
    }

    [Fact]
    public void Point_values_are_read_by_alias_and_compared_as_numbers()
    {
        var readings = Readings(Number("PLC1\\Counters\\GOOD", "120"), Flag("PLC1\\RUNNING", true));

        Formula.Parse("{PLC1\\Counters\\GOOD} >= 100 && {PLC1\\RUNNING}").EvaluateCondition(readings).ShouldBeTrue();
        Formula.Parse("{PLC1\\Counters\\GOOD} > 120").EvaluateCondition(readings).ShouldBeFalse();
        Formula.Parse("{plc1\\counters\\good} * 2").EvaluateToText(readings).ShouldBe("240");
    }

    [Fact]
    public void Point_properties_give_previous_value_quality_and_time()
    {
        var readings = Readings(Number("PLC1\\GOOD", "12", previous: "10"));

        Formula.Parse("{PLC1\\GOOD} - {PLC1\\GOOD.Previous}").EvaluateToText(readings).ShouldBe("2");
        Formula.Parse("{PLC1\\GOOD.Quality}").EvaluateToText(readings).ShouldBe("Good");
        Formula.Parse("{PLC1\\GOOD.IsGood}").EvaluateCondition(readings).ShouldBeTrue();
        Formula.Parse("{PLC1\\GOOD.TimeStamp}").EvaluateToText(readings).ShouldStartWith("2026-12-23T08:00:00");
        Formula.Parse("{PLC1\\GOOD.Alias}").EvaluateToText(readings).ShouldBe("PLC1\\GOOD");
    }

    [Fact]
    public void Text_points_compare_without_regard_to_case()
    {
        var readings = Readings(Text("PLC1\\MODE", "Auto"));

        Formula.Parse("{PLC1\\MODE} == 'auto'").EvaluateCondition(readings).ShouldBeTrue();
        Formula.Parse("{PLC1\\MODE} != 'manual'").EvaluateCondition(readings).ShouldBeTrue();
    }

    [Fact]
    public void Formula_lists_the_points_it_refers_to_once_each()
    {
        var formula = Formula.Parse("{A\\X} + {A\\Y} > {a\\x}");

        formula.PointAliases.ShouldBe(["A\\X", "A\\Y"]);
    }

    [Fact]
    public void And_or_stop_as_soon_as_the_answer_is_known()
    {
        var readings = Readings(Number("A\\DIVISOR", "0"), Number("A\\VALUE", "5"));

        // The second part would divide by zero; it must not be calculated.
        Formula.Parse("{A\\DIVISOR} != 0 && {A\\VALUE} / {A\\DIVISOR} > 1").EvaluateCondition(readings).ShouldBeFalse();
        Formula.Parse("{A\\DIVISOR} == 0 || {A\\VALUE} / {A\\DIVISOR} > 1").EvaluateCondition(readings).ShouldBeTrue();
    }

    [Fact]
    public void Iif_only_calculates_the_branch_that_is_used()
    {
        Formula.Parse("Iif(true, 1, 1 / 0)").EvaluateToText(Readings()).ShouldBe("1");
    }

    [Theory]
    [InlineData("")]
    [InlineData("1 +")]
    [InlineData("(1 + 2")]
    [InlineData("1 = 2")]
    [InlineData("Unknown(1)")]
    [InlineData("Abs()")]
    [InlineData("Abs(1, 2)")]
    [InlineData("{}")]
    [InlineData("{A\\X")]
    [InlineData("'open")]
    [InlineData("bareword")]
    [InlineData("1 2")]
    public void Invalid_formulas_are_rejected_with_a_message(string text)
    {
        var action = () => Formula.Parse(text);

        action.ShouldThrow<FormulaException>();
    }

    [Fact]
    public void Deeply_nested_formulas_are_rejected_instead_of_overflowing_the_stack()
    {
        var text = new string('(', 500) + "1" + new string(')', 500);

        var action = () => Formula.Parse(text);

        action.ShouldThrow<FormulaException>();
    }

    [Fact]
    public void A_missing_point_or_value_is_an_error_when_calculating()
    {
        var formula = Formula.Parse("{A\\X} + 1");

        var withoutPoint = () => formula.Evaluate(Readings());
        withoutPoint.ShouldThrow<FormulaException>();

        var withoutValue = () => formula.Evaluate(Readings(new PointReading("A\\X", TagDataType.Int32, null, TagQuality.Bad, null, null)));
        withoutValue.ShouldThrow<FormulaException>();
    }

    [Fact]
    public void Division_by_zero_is_an_error()
    {
        var action = () => Formula.Parse("1 / 0").Evaluate(Readings());

        action.ShouldThrow<FormulaException>();
    }

    [Fact]
    public void A_condition_that_gives_text_is_an_error()
    {
        var formula = Formula.Parse("'abc'");

        Should.Throw<FormulaException>(() => formula.EvaluateCondition(Readings()));
    }

    [Fact]
    public void A_doubled_quote_inside_text_is_one_quote()
    {
        Formula.Parse("'it''s'").EvaluateToText(Readings()).ShouldBe("it's");
    }
}

public sealed class FormulaTemplateTests
{
    private static PointReadingSet Readings() => new(
    [
        new PointReading("PLC1\\GOOD", TagDataType.Int32, "42", TagQuality.Good, new DateTimeOffset(2026, 12, 23, 8, 0, 0, TimeSpan.Zero), null),
        new PointReading("PLC1\\MODE", TagDataType.String, "Auto", TagQuality.Good, null, null),
    ]);

    [Fact]
    public void Macros_are_replaced_by_point_values()
    {
        var template = FormulaTemplate.Parse("Good={PLC1\\GOOD} mode={PLC1\\MODE} at {PLC1\\GOOD.TimeStamp}");

        template.Expand(Readings()).ShouldBe("Good=42 mode=Auto at 2026-12-23T08:00:00.0000000Z");
        template.PointAliases.ShouldBe(["PLC1\\GOOD", "PLC1\\MODE"]);
    }

    [Fact]
    public void Doubled_braces_are_literal_braces()
    {
        FormulaTemplate.Parse("{{not a macro}").Expand(Readings()).ShouldBe("{not a macro}");
    }

    [Fact]
    public void A_macro_without_closing_brace_is_rejected()
    {
        var action = () => FormulaTemplate.Parse("value {PLC1\\GOOD");

        action.ShouldThrow<FormulaException>();
    }

    [Fact]
    public void An_empty_macro_is_rejected()
    {
        var action = () => FormulaTemplate.Parse("value {}");

        action.ShouldThrow<FormulaException>();
    }

    [Fact]
    public void A_missing_point_is_an_error_when_expanding()
    {
        var template = FormulaTemplate.Parse("{PLC9\\NOPE}");

        var action = () => template.Expand(Readings());

        action.ShouldThrow<FormulaException>();
    }
}
