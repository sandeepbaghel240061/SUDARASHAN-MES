using MES.Dispensing;

namespace MES.UnitTests.Dispensing;

public class ScaleLineParserTests
{
    [Theory]
    [InlineData("S S      100.00 g", 100.00, "g", true)]
    [InlineData("S D       98.20 g", 98.20, "g", false)]
    [InlineData("ST,GS,   100.25 kg", 100.25, "kg", true)]
    [InlineData("US,GS,     0.50 kg", 0.50, "kg", false)]
    [InlineData("+  12,5 kg", 12.5, "kg", true)]
    [InlineData("  7.5", 7.5, "kg", true)]
    public void A_line_from_the_scale_gives_weight_unit_and_stability(string line, double weight, string unit, bool stable)
    {
        var reading = ScaleLineParser.Parse(line, "kg");

        reading.ShouldNotBeNull();
        reading.Weight.ShouldBe((decimal)weight);
        reading.UnitCode.ShouldBe(unit);
        reading.IsStable.ShouldBe(stable);
    }

    [Theory]
    [InlineData("")]
    [InlineData("S I")]
    [InlineData("S +")]
    [InlineData("S -")]
    [InlineData("hello")]
    public void Error_answers_and_text_without_a_number_give_no_reading(string line)
    {
        ScaleLineParser.Parse(line, "kg").ShouldBeNull();
    }
}
