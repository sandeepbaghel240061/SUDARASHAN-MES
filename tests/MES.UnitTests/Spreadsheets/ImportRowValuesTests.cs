using MES.Application.Spreadsheets;
using MES.Domain.Common;
using MES.Domain.MasterData;

namespace MES.UnitTests.Spreadsheets;

public class ImportRowValuesTests
{
    private static ImportRowValues RowOf(params (string Header, string Cell)[] cells)
    {
        return new ImportRowValues(2, cells.ToDictionary(cell => cell.Header, cell => cell.Cell));
    }

    [Fact]
    public void Codes_are_trimmed_and_upper_case_and_required_text_must_not_be_empty()
    {
        var row = RowOf(("Code", "  ab-1 "), ("Name", " "));
        row.RequiredCode("Code").ShouldBe("AB-1");
        Should.Throw<DomainException>(() => row.RequiredText("Name")).Message.ShouldBe("Name is required.");
        row.OptionalText("Name").ShouldBeNull();
        row.OptionalText("Missing column").ShouldBeNull();
    }

    [Fact]
    public void Numbers_dates_and_yes_no_cells_are_understood_or_explained()
    {
        var row = RowOf(("Days", "12.0"), ("Bad", "12x"), ("Factor", "1.25"), ("Due", "2027-03-31"), ("Flag", "Yes"), ("BadFlag", "maybe"));
        row.OptionalInteger("Days").ShouldBe(12);
        Should.Throw<DomainException>(() => row.OptionalInteger("Bad")).Message.ShouldContain("not a whole number");
        row.OptionalDecimal("Factor").ShouldBe(1.25m);
        row.OptionalDate("Due").ShouldBe(new DateOnly(2027, 3, 31));
        row.OptionalBoolean("Flag").ShouldBeTrue();
        row.OptionalBoolean("Empty", true).ShouldBeTrue();
        Should.Throw<DomainException>(() => row.OptionalBoolean("BadFlag")).Message.ShouldContain("Yes or No");
    }

    [Fact]
    public void Enum_cells_ignore_case_and_spaces_and_list_the_allowed_values_on_error()
    {
        var row = RowOf(("Type", "raw material"), ("Wrong", "Gold"), ("Numeric", "99999"));
        row.RequiredEnum<MaterialType>("Type").ShouldBe(MaterialType.RawMaterial);
        Should.Throw<DomainException>(() => row.RequiredEnum<MaterialType>("Wrong")).Message.ShouldContain("RawMaterial");
        Should.Throw<DomainException>(() => row.RequiredEnum<MaterialType>("Numeric")).Message.ShouldContain("not valid");
    }
}
