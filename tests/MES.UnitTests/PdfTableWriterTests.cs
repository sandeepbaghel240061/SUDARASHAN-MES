using System.Text;
using MES.Application.Spreadsheets;

namespace MES.UnitTests;

public class PdfTableWriterTests
{
    private static string Latin1(byte[] bytes) => Encoding.Latin1.GetString(bytes);

    [Fact]
    public void A_table_becomes_a_pdf_with_headings_and_escaped_text()
    {
        var pdf = Latin1(PdfTableWriter.Write("T", ["Name", "Note"], [["A(1)", "back\\slash"], ["B", "\u4e2d"]]));

        pdf.ShouldStartWith("%PDF-1.4");
        pdf.ShouldContain("(Name)");
        pdf.ShouldContain("(A\\(1\\))");
        pdf.ShouldContain("(back\\\\slash)");
        pdf.ShouldContain("(?)");
        pdf.TrimEnd().ShouldEndWith("%%EOF");
    }

    [Fact]
    public void Many_rows_continue_on_more_pages_and_the_page_count_matches()
    {
        var rows = Enumerable.Range(1, 200).Select(number => (IReadOnlyList<string>)[number.ToString(), "x"]).ToList();

        var pdf = Latin1(PdfTableWriter.Write("T", ["No", "Text"], rows));

        pdf.ShouldContain("/Count 5");
    }
}
