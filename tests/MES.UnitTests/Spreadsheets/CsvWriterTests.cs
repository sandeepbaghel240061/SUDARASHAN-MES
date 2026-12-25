using MES.Application.Spreadsheets;

namespace MES.UnitTests.Spreadsheets;

public class CsvWriterTests
{
    [Fact]
    public void Values_with_commas_quotes_and_line_breaks_are_quoted_and_formulas_are_neutralised()
    {
        var bytes = CsvWriter.Write(["Code", "Name"], new List<IReadOnlyList<string>> { new[] { "A,1", "He said \"hi\"" }, new[] { "=SUM(A1)", "line1\nline2" } });
        var text = System.Text.Encoding.UTF8.GetString(bytes);
        text.ShouldContain("\"A,1\"");
        text.ShouldContain("\"He said \"\"hi\"\"\"");
        text.ShouldContain("'=SUM(A1)");
        text.ShouldContain("\"line1\nline2\"");
        bytes.Take(3).ToArray().ShouldBe(new byte[] { 0xEF, 0xBB, 0xBF });
    }
}
