using MES.Domain.Common;
using MES.Domain.ProcessEngine.Expressions;

namespace MES.UnitTests.ProcessEngine;

public class ExpressionLanguageTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static ExpressionScope ScopeWith(params (string Name, object? Value)[] values)
    {
        var scope = new ExpressionScope(Now);
        foreach (var (name, value) in values)
        {
            scope.Set(name, value);
        }
        return scope;
    }

    [Theory]
    [InlineData("1 + 2 * 3", 7)]
    [InlineData("(1 + 2) * 3", 9)]
    [InlineData("10 / 4", 2.5)]
    [InlineData("10 % 4", 2)]
    [InlineData("-5 + 8", 3)]
    public void Arithmetic_follows_the_usual_precedence(string expression, double expected)
    {
        var result = ExpressionEvaluator.Evaluate(expression, ScopeWith());

        result.ShouldBe((decimal)expected);
    }

    [Theory]
    [InlineData("quantity > 100 and status == 'Open'", true)]
    [InlineData("quantity > 100 && status == \"Closed\"", false)]
    [InlineData("quantity <= 50 or status = 'Open'", true)]
    [InlineData("not (quantity > 100)", false)]
    [InlineData("between(quantity, 100, 150)", true)]
    public void Conditions_combine_comparisons_with_and_or_not(string expression, bool expected)
    {
        var scope = ScopeWith(("quantity", 120), ("status", "Open"));

        ExpressionEvaluator.IsTrue(expression, scope).ShouldBe(expected);
    }

    [Fact]
    public void Variable_names_are_not_case_sensitive_and_can_be_dotted()
    {
        var scope = ScopeWith(("order.quantity", 5));

        ExpressionEvaluator.Evaluate("ORDER.Quantity * 2", scope).ShouldBe(10m);
    }

    [Fact]
    public void Text_functions_work_on_values()
    {
        var scope = ScopeWith(("serial", "ab-123"));

        ExpressionEvaluator.Evaluate("upper(serial)", scope).ShouldBe("AB-123");
        ExpressionEvaluator.IsTrue("startswith(serial, 'ab')", scope).ShouldBeTrue();
        ExpressionEvaluator.IsTrue("matches(serial, '^[a-z]{2}-[0-9]{3}$')", scope).ShouldBeTrue();
        ExpressionEvaluator.Evaluate("len(serial)", scope).ShouldBe(6m);
        ExpressionEvaluator.Evaluate("coalesce(missing, 'fallback')", scope).ShouldBe("fallback");
    }

    [Fact]
    public void Date_functions_use_the_scope_clock()
    {
        var scope = ScopeWith(("due", Now.AddDays(3)));

        ExpressionEvaluator.Evaluate("daysbetween(now(), due)", scope).ShouldBe(3m);
    }

    [Fact]
    public void Division_by_zero_is_refused_with_a_clear_message()
    {
        var exception = Should.Throw<DomainException>(() => ExpressionEvaluator.Evaluate("1 / 0", ScopeWith()));

        exception.Message.ShouldContain("zero", Case.Insensitive);
    }

    [Theory]
    [InlineData("1 +")]
    [InlineData("quantity >")]
    [InlineData("unknownfunction(1)")]
    [InlineData("(1 + 2")]
    public void Syntax_errors_are_reported_before_anything_runs(string expression)
    {
        ExpressionParser.SyntaxError(expression).ShouldNotBeNull();
    }

    [Fact]
    public void A_valid_expression_has_no_syntax_error_and_lists_the_variables_it_uses()
    {
        var expression = "quantity > limit and status == 'Open'";

        ExpressionParser.SyntaxError(expression).ShouldBeNull();
        ExpressionParser.VariablesOf(ExpressionParser.Parse(expression))
            .ShouldBe(["quantity", "limit", "status"], ignoreOrder: true);
    }

    [Fact]
    public void An_expression_that_is_not_a_condition_cannot_be_used_as_one()
    {
        Should.Throw<DomainException>(() => ExpressionEvaluator.IsTrue("1 + 2", ScopeWith()));
    }
}
