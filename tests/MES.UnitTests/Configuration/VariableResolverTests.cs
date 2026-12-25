using MES.Configuration;
using Shouldly;

namespace MES.UnitTests.Configuration;

public class VariableResolverTests
{
    private static Dictionary<string, string> Variables(params (string Name, string Value)[] entries)
    {
        return entries.ToDictionary(entry => entry.Name, entry => entry.Value, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_variable_is_replaced_wherever_it_is_written()
    {
        var variables = Variables(("AppAddress", "APP01"));

        VariableResolver.Resolve("http://${AppAddress}:5101/x/${AppAddress}", variables).ShouldBe("http://APP01:5101/x/APP01");
    }

    [Fact]
    public void Variables_may_use_other_variables_and_names_ignore_case()
    {
        var variables = Variables(("Domain", "plant.example.com"), ("AppAddress", "app01.${Domain}"));

        VariableResolver.Resolve("${appaddress}", variables).ShouldBe("app01.plant.example.com");
    }

    [Fact]
    public void A_value_without_variables_is_returned_unchanged()
    {
        VariableResolver.Resolve("plain $text {here}", Variables()).ShouldBe("plain $text {here}");
    }

    [Fact]
    public void An_unknown_variable_is_an_error_that_names_it()
    {
        var failure = Should.Throw<VariableResolutionException>(() => VariableResolver.Resolve("${Missing}", Variables()));

        failure.Message.ShouldContain("Missing");
    }

    [Fact]
    public void Variables_that_refer_to_each_other_in_a_loop_are_an_error()
    {
        var variables = Variables(("First", "${Second}"), ("Second", "${First}"));

        VariableResolver.TryResolve("${First}", variables, out _, out var error).ShouldBeFalse();
        error.ShouldContain("loop");
    }

    [Theory]
    [InlineData("WebAddress", true)]
    [InlineData("_x1", true)]
    [InlineData("1abc", false)]
    [InlineData("with space", false)]
    [InlineData("", false)]
    public void Variable_names_are_checked(string name, bool expected)
    {
        VariableResolver.IsValidName(name).ShouldBe(expected);
    }
}
