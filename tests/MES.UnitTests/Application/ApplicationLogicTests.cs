using MES.Application.Common;
using MES.Application.Configuration;
using MES.Application.Organization;
using MES.Domain.Common;
using MES.Domain.Configuration;
using MES.Domain.Organization;

namespace MES.UnitTests.Application;

public class ConfigurationTests
{
    [Theory]
    [InlineData(ParameterDataType.Integer, "42", true)]
    [InlineData(ParameterDataType.Integer, "4.2", false)]
    [InlineData(ParameterDataType.Decimal, "0.85", true)]
    [InlineData(ParameterDataType.Decimal, "abc", false)]
    [InlineData(ParameterDataType.Boolean, "TRUE", true)]
    [InlineData(ParameterDataType.Boolean, "yes", false)]
    [InlineData(ParameterDataType.Json, "{\"a\":1}", true)]
    [InlineData(ParameterDataType.Json, "{a:1", false)]
    public void Values_are_validated_by_type(ParameterDataType type, string value, bool valid)
    {
        ConfigurationParameter.IsValid(type, value).ShouldBe(valid);
    }

    [Fact]
    public void Keys_are_normalized_and_scopes_checked()
    {
        var configurationParameter = new ConfigurationParameter(
            "Production.OEE.Target",
            ConfigurationScope.Global,
            null,
            ParameterDataType.Boolean,
            " True ",
            null);
        configurationParameter.Key.ShouldBe("production.oee.target");
        configurationParameter.Value.ShouldBe("true");
        Should.Throw<DomainException>(() => new ConfigurationParameter(
            "bad key!",
            ConfigurationScope.Global,
            null,
            ParameterDataType.String,
            "x",
            null));
        Should.Throw<DomainException>(() => new ConfigurationParameter(
            "k",
            ConfigurationScope.Plant,
            null,
            ParameterDataType.String,
            "x",
            null));
        Should.Throw<DomainException>(() => new ConfigurationParameter(
            "k",
            ConfigurationScope.Global,
            Guid.NewGuid(),
            ParameterDataType.String,
            "x",
            null));
    }

    [Fact]
    public void Most_specific_scope_wins()
    {
        Guid plant = Guid.NewGuid(), line = Guid.NewGuid(), workCenterId = Guid.NewGuid(), machine = Guid.NewGuid();
        var global = new ConfigurationParameter(
            "oee",
            ConfigurationScope.Global,
            null,
            ParameterDataType.Decimal,
            "0.85",
            null);
        var lineParameter = new ConfigurationParameter(
            "oee",
            ConfigurationScope.ProductionLine,
            line,
            ParameterDataType.Decimal,
            "0.80",
            null);
        var otherLine = new ConfigurationParameter(
            "oee",
            ConfigurationScope.ProductionLine,
            Guid.NewGuid(),
            ParameterDataType.Decimal,
            "0.50",
            null);
        var chain = new List<(ConfigurationScope, Guid?)>
        {
            (ConfigurationScope.Machine, machine),
            (ConfigurationScope.WorkCenter, workCenterId),
            (ConfigurationScope.ProductionLine, line),
            (ConfigurationScope.Plant, plant),
            (ConfigurationScope.Global, null),
        };
        ConfigurationResolution.PickMostSpecific([global, otherLine, lineParameter], chain).ShouldBe(lineParameter);
        ConfigurationResolution.PickMostSpecific([global, otherLine], chain).ShouldBe(global);
        ConfigurationResolution.PickMostSpecific([otherLine], chain).ShouldBeNull();
    }
}

public class GuardTests
{
    [Theory]
    [InlineData(" pun1 ", "PUN1")]
    [InlineData("TRQ-0001", "TRQ-0001")]
    [InlineData("a/b.c_d", "A/B.C_D")]
    public void Valid_codes(string input, string expected)
    {
        Guard.Code(input).ShouldBe(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("-X")]
    [InlineData("HAS SPACE")]
    [InlineData("ÄÖ")]
    public void Invalid_codes(string input)
    {
        Should.Throw<DomainException>(() => Guard.Code(input));
    }

    [Fact]
    public void Codes_longer_than_50_are_rejected()
    {
        Should.Throw<DomainException>(() => Guard.Code(new string('A', 51)));
    }

    [Fact]
    public void Time_zone_and_currency()
    {
        Guard.TimeZone("Asia/Kolkata").ShouldBe("Asia/Kolkata");
        Should.Throw<DomainException>(() => Guard.TimeZone("Mars/Olympus"));
        Guard.CurrencyCode("inr").ShouldBe("INR");
        Should.Throw<DomainException>(() => Guard.CurrencyCode("RS"));
    }
}

public class CsvTests
{
    [Fact]
    public void Parses_quotes_commas_and_newlines_with_line_numbers()
    {
        var rows = Csv.Parse("code,name\r\nRM01,\"Steel, bar \"\"A\"\"\"\n\nRM02,\"two\nlines\"\nRM03,x");
        rows.Count.ShouldBe(4);
        rows[1].Fields.ShouldBe(["RM01", "Steel, bar \"A\""]);
        rows[2].Line.ShouldBe(4);
        rows[2].Fields[1].ShouldBe("two\nlines");
        rows[3].Line.ShouldBe(6);
    }

    [Fact]
    public void Unterminated_quote_fails()
    {
        Should.Throw<FormatException>(() => Csv.Parse("a,\"b\n"));
    }

    [Theory]
    [InlineData("=SUM(A1)", "'=SUM(A1)")]
    [InlineData("-12.5", "-12.5")]
    [InlineData("@cmd", "'@cmd")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData(null, "")]
    public void Escapes_values_and_blocks_formula_injection(string? input, string expected)
    {
        Csv.Escape(input).ShouldBe(expected);
    }

    [Fact]
    public void Round_trip()
    {
        var text = Csv.Write(["code", "name"], [["A", "x, \"y\""]]);
        Csv.Parse(text)[1].Fields.ShouldBe(["A", "x, \"y\""]);
    }
}

public class OrganizationLevelTests
{
    [Fact]
    public void Hierarchy_from_company_to_machine()
    {
        OrganizationLevels.ParentOf(OrganizationLevel.Company).ShouldBeNull();
        OrganizationLevels.ParentOf(OrganizationLevel.Machine).ShouldBe(OrganizationLevel.WorkCenter);
        OrganizationLevels.ChildrenOf(OrganizationLevel.Plant).ShouldBe(
            [OrganizationLevel.Factory, OrganizationLevel.Department, OrganizationLevel.Warehouse], ignoreOrder: true);
    }

    [Fact]
    public void Every_level_has_a_route_that_round_trips()
    {
        foreach (var level in Enum.GetValues<OrganizationLevel>())
        {
            OrganizationLevels.TryParseRoute(OrganizationLevels.RouteSegment(level), out var parsed).ShouldBeTrue();
            parsed.ShouldBe(level);
        }
        OrganizationLevels.TryParseRoute("galaxies", out _).ShouldBeFalse();
    }
}
