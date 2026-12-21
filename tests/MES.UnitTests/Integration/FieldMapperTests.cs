using System.Text.Json.Nodes;
using MES.Domain.Integration;
using MES.Integration;

namespace MES.UnitTests.Integration;

public class FieldMapperTests
{
    private static FieldDefinition Field(
        string source,
        string target,
        FieldTransform transform = FieldTransform.None,
        bool isRequired = false,
        string? defaultValue = null,
        string? lookupTable = null)
    {
        return new FieldDefinition(source, target, transform, isRequired, defaultValue, lookupTable);
    }

    private static JsonObject Parse(string json)
    {
        return (JsonObject)JsonNode.Parse(json)!;
    }

    [Fact]
    public void Without_fields_the_document_is_passed_on_unchanged()
    {
        var source = Parse("""{ "code": "A-1", "name": "Bolt" }""");

        var result = FieldMapper.Map(source, []);

        result.IsValid.ShouldBeTrue();
        result.Document["code"]!.GetValue<string>().ShouldBe("A-1");
        result.Document.ShouldNotBeSameAs(source);
    }

    [Fact]
    public void Names_are_translated_and_nested_paths_are_read_and_written()
    {
        var source = Parse("""{ "header": { "MATNR": "000123", "Text": "Hex bolt" } }""");
        var fields = new[]
        {
            Field("header.matnr", "code"),
            Field("header.text", "details.name"),
        };

        var result = FieldMapper.Map(source, fields);

        result.IsValid.ShouldBeTrue();
        result.Document["code"]!.GetValue<string>().ShouldBe("000123");
        result.Document["details"]!["name"]!.GetValue<string>().ShouldBe("Hex bolt");
    }

    [Fact]
    public void Transforms_change_text_numbers_flags_and_dates()
    {
        var source = Parse("""
            { "a": "  abc  ", "b": "12,5", "c": "X", "d": "20260131", "e": "pcs", "f": 7 }
            """);
        var fields = new[]
        {
            Field("a", "trimmedUpper", FieldTransform.UpperCase),
            Field("b", "quantity", FieldTransform.Number),
            Field("c", "isActive", FieldTransform.Boolean),
            Field("d", "dueDate", FieldTransform.Date),
            Field("e", "unit", FieldTransform.Lookup, lookupTable: "PCS=EA;KG=KGM"),
            Field("f", "count", FieldTransform.Number),
        };

        var result = FieldMapper.Map(source, fields);

        result.IsValid.ShouldBeTrue(string.Join(" ", result.Errors));
        result.Document["trimmedUpper"]!.GetValue<string>().ShouldBe("ABC");
        result.Document["quantity"]!.GetValue<decimal>().ShouldBe(12.5m);
        result.Document["isActive"]!.GetValue<bool>().ShouldBeTrue();
        DateTimeOffset.Parse(result.Document["dueDate"]!.GetValue<string>()).UtcDateTime.ShouldBe(new DateTime(2026, 1, 31, 0, 0, 0, DateTimeKind.Utc));
        result.Document["unit"]!.GetValue<string>().ShouldBe("EA");
        result.Document["count"]!.GetValue<decimal>().ShouldBe(7m);
    }

    [Fact]
    public void A_value_not_in_the_lookup_table_stays_as_it_is()
    {
        var source = Parse("""{ "e": "BOX" }""");

        var result = FieldMapper.Map(source, [Field("e", "unit", FieldTransform.Lookup, lookupTable: "PCS=EA")]);

        result.Document["unit"]!.GetValue<string>().ShouldBe("BOX");
    }

    [Fact]
    public void Missing_required_fields_and_bad_values_are_reported_together()
    {
        var source = Parse("""{ "qty": "many", "flag": "maybe" }""");
        var fields = new[]
        {
            Field("code", "code", isRequired: true),
            Field("qty", "quantity", FieldTransform.Number),
            Field("flag", "isActive", FieldTransform.Boolean),
        };

        var result = FieldMapper.Map(source, fields);

        result.IsValid.ShouldBeFalse();
        result.Errors.Count.ShouldBe(3);
        result.Errors.ShouldContain(error => error.Contains("'code' is required"));
        result.Errors.ShouldContain(error => error.Contains("not a number"));
        result.Errors.ShouldContain(error => error.Contains("yes/no"));
    }

    [Fact]
    public void Defaults_fill_blank_values_and_satisfy_required_fields()
    {
        var source = Parse("""{ "unit": "   " }""");

        var result = FieldMapper.Map(source, [Field("unit", "baseUom", isRequired: true, defaultValue: "EA")]);

        result.IsValid.ShouldBeTrue();
        result.Document["baseUom"]!.GetValue<string>().ShouldBe("EA");
    }

    [Fact]
    public void Optional_fields_that_are_missing_are_left_out()
    {
        var result = FieldMapper.Map(Parse("""{ "x": 1 }"""), [Field("y", "target")]);

        result.IsValid.ShouldBeTrue();
        result.Document.ContainsKey("target").ShouldBeFalse();
    }

    [Fact]
    public void Lookup_tables_accept_semicolons_and_new_lines()
    {
        var table = FieldMapper.ParseLookupTable("PCS=EA; KG = KGM\nL=LTR");

        table["pcs"].ShouldBe("EA");
        table["KG"].ShouldBe("KGM");
        table["L"].ShouldBe("LTR");
    }

    [Fact]
    public void Signature_matches_a_known_hmac_sha256_value()
    {
        OutboundDelivery.Sign("""{"a":1}""", "secret-key")
            .ShouldBe("b55a81137d0df4a3c2585b246e9dbc7e957811e4fd6613fdab592f15687ec523");
    }
}
