using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using ClosedXML.Excel;

namespace MES.IntegrationTests;

/// <summary>The whole organization in one Excel workbook: sample, export, CSV, import and the choice of which organization.</summary>
[Collection(nameof(ApiCollection))]
public class OrganizationWorkbookApiTests(MesApiFactory factory)
{
    private const string Excel = "/api/v1/excel/organization-workbook";

    [Fact]
    public async Task A_workbook_in_the_layout_of_the_organization_master_imports_and_can_be_limited_to_one_plant()
    {
        var admin = await factory.LoginAsync();
        var prefix = "TA";
        var workbook = BuildMasterWorkbook(prefix);

        // Check only: everything is understood, nothing is saved.
        var dryRun = await Post(admin, workbook, "dryRun=true");
        Failures(dryRun).ShouldBeEmpty();
        dryRun.GetProperty("wasSaved").GetBoolean().ShouldBeFalse();
        (await ScopeValues(admin)).ShouldNotContain($"Plant:{prefix}-P1");

        // Import everything in one go.
        var imported = await Post(admin, workbook, "dryRun=false");
        Failures(imported).ShouldBeEmpty();
        imported.GetProperty("wasSaved").GetBoolean().ShouldBeTrue();
        imported.GetProperty("createdCount").GetInt32().ShouldBeGreaterThan(10);
        (await ScopeValues(admin)).ShouldContain($"Plant:{prefix}-P1");
        (await ScopeValues(admin)).ShouldContain($"Company:{prefix}-CO");

        // Lines named only a production unit: an area was created from it. The cycle time became a capacity.
        var workCenters = await (await admin.GetAsync("/api/v1/excel/work-centers/export")).Content.ReadAsByteArrayAsync();
        using (var exported = new XLWorkbook(new MemoryStream(workCenters)))
        {
            var row = exported.Worksheet(1).RowsUsed().Single(candidate => candidate.Cell(2).GetString() == $"{prefix}-WC1");
            row.Cell(1).GetString().ShouldBe($"{prefix}-L1");
            decimal.Parse(row.Cell(5).GetString(), System.Globalization.CultureInfo.InvariantCulture).ShouldBe(80m);
        }

        // Choosing one plant: its rows are imported, its parents are left alone, the other plant's rows are rejected.
        var limited = await Post(admin, workbook, $"dryRun=true&scope=Plant:{prefix}-P1");
        var failedRows = Failures(limited);
        failedRows.ShouldNotBeEmpty();
        failedRows.ShouldAllBe(message => message.Contains($"outside the selected plant {prefix}-P1"));
        var rowKeys = limited.GetProperty("rows").EnumerateArray()
            .Where(row => row.GetProperty("outcome").GetString() == "Failed")
            .Select(row => row.GetProperty("key").GetString()!).ToList();
        rowKeys.ShouldContain(key => key.EndsWith($"{prefix}-P2"));
        rowKeys.ShouldNotContain(key => key.EndsWith($"{prefix}-P1"));
        limited.GetProperty("rows").EnumerateArray()
            .Single(row => row.GetProperty("key").GetString() == $"Company: {prefix}-CO")
            .GetProperty("outcome").GetString().ShouldBe("Skipped");

        // The good rows can still be saved on request.
        var partial = await Post(admin, workbook, $"dryRun=false&skipInvalidRows=true&scope=Plant:{prefix}-P1");
        partial.GetProperty("wasSaved").GetBoolean().ShouldBeTrue();
        partial.GetProperty("updatedCount").GetInt32().ShouldBeGreaterThan(0);

        // An unknown choice is a clear file problem.
        var unknown = await Post(admin, workbook, "dryRun=true&scope=Plant:NO-SUCH-PLANT");
        unknown.GetProperty("fileProblem").GetString()!.ShouldContain("does not exist");
    }

    [Fact]
    public async Task The_organization_can_be_exported_for_one_plant_as_a_workbook_and_as_one_flat_csv()
    {
        var admin = await factory.LoginAsync();
        var prefix = "TB";
        (await Post(admin, BuildMasterWorkbook(prefix), "dryRun=false")).GetProperty("failedCount").GetInt32().ShouldBe(0);

        var workbookBytes = await (await admin.GetAsync($"{Excel}/export?scope=Plant:{prefix}-P1")).Content.ReadAsByteArrayAsync();
        using var exported = new XLWorkbook(new MemoryStream(workbookBytes));
        exported.Worksheets.Select(sheet => sheet.Name).ShouldContain("Plants");
        var plantCodes = exported.Worksheet("Plants").RowsUsed().Skip(1).Select(row => row.Cell(1).GetString()).ToList();
        plantCodes.ShouldBe([$"{prefix}-P1"]);
        exported.Worksheet("Work Centers").RowsUsed().Skip(1).Select(row => row.Cell(1).GetString()).ShouldBe([$"{prefix}-WC1"]);

        // The export imports again into the same plant without any error.
        var again = await Post(admin, workbookBytes, $"dryRun=false&scope=Plant:{prefix}-P1");
        Failures(again).ShouldBeEmpty();

        var csvResponse = await admin.GetAsync($"{Excel}/export?scope=Plant:{prefix}-P1&format=csv");
        var csv = await csvResponse.Content.ReadAsStringAsync();
        csv.ShouldContain("Level,Parent Code,Code,Name");
        csv.ShouldContain($"{prefix}-P1");
        csv.ShouldNotContain($"{prefix}-P2");
    }

    [Fact]
    public async Task The_sample_file_covers_the_chosen_plant_and_imports_as_it_is()
    {
        var admin = await factory.LoginAsync();
        var prefix = "TC";
        (await Post(admin, BuildMasterWorkbook(prefix), "dryRun=false")).GetProperty("failedCount").GetInt32().ShouldBe(0);

        var sample = await (await admin.GetAsync($"{Excel}/sample?scope=Plant:{prefix}-P2")).Content.ReadAsByteArrayAsync();
        using (var sampleWorkbook = new XLWorkbook(new MemoryStream(sample)))
        {
            sampleWorkbook.Worksheet("Plants").RowsUsed().Count().ShouldBe(1, "a plant sample has no plant row, only its content");
            sampleWorkbook.Worksheet("Production Units").RowsUsed().Count().ShouldBeGreaterThan(1);
        }
        for (var run = 0; run < 2; run++)
        {
            var report = await Post(admin, sample, $"dryRun=false&scope=Plant:{prefix}-P2");
            Failures(report).ShouldBeEmpty();
        }

        // A file for another plant is refused under this choice.
        var otherSample = await (await admin.GetAsync($"{Excel}/sample?scope=Plant:{prefix}-P1")).Content.ReadAsByteArrayAsync();
        var refused = await Post(admin, otherSample, $"dryRun=true&scope=Plant:{prefix}-P2");
        refused.GetProperty("failedCount").GetInt32().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task The_customers_own_organization_workbook_imports_when_it_is_supplied()
    {
        var path = Environment.GetEnvironmentVariable("MES_ORGANIZATION_WORKBOOK");
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return;
        }
        var admin = await factory.LoginAsync();
        var bytes = await File.ReadAllBytesAsync(path);
        var report = await Post(admin, bytes, "dryRun=false");
        foreach (var row in report.GetProperty("rows").EnumerateArray())
        {
            Console.WriteLine($"ROW {row.GetProperty("outcome").GetString()} {row.GetProperty("key").GetString()} #{row.GetProperty("rowNumber").GetInt32()} {row.GetProperty("message").GetString()}");
        }
        Console.WriteLine("REPORT " + report.GetProperty("createdCount") + " created, " + report.GetProperty("failedCount") + " failed, " + report.GetProperty("fileProblem"));
        report.GetProperty("failedCount").GetInt32().ShouldBe(0);
        var secondTime = await Post(admin, bytes, "dryRun=false");
        secondTime.GetProperty("failedCount").GetInt32().ShouldBe(0);
    }

    // ---- helpers ----

    private static List<string> Failures(JsonElement report)
    {
        if (report.GetProperty("fileProblem").ValueKind == JsonValueKind.String)
        {
            return [report.GetProperty("fileProblem").GetString()!];
        }
        return report.GetProperty("rows").EnumerateArray()
            .Where(row => row.GetProperty("outcome").GetString() == "Failed")
            .Select(row => $"{row.GetProperty("key").GetString()} (row {row.GetProperty("rowNumber").GetInt32()}): {row.GetProperty("message").GetString()}")
            .ToList();
    }

    private static async Task<JsonElement> Post(HttpClient client, byte[] workbookBytes, string query)
    {
        using var content = new ByteArrayContent(workbookBytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        var response = await client.PostAsync($"{Excel}/import?{query}", content);
        var text = await response.Content.ReadAsStringAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.OK, text);
        return JsonDocument.Parse(text).RootElement;
    }

    private static async Task<List<string>> ScopeValues(HttpClient client)
    {
        var scopes = await (await client.GetAsync($"{Excel}/scopes")).JsonAsync();
        return scopes.EnumerateArray().Select(scope => scope.GetProperty("value").GetString()!).ToList();
    }

    /// <summary>A workbook in the layout of the organization master: title rows, headings in row 4, one sheet per level.</summary>
    private static byte[] BuildMasterWorkbook(string prefix)
    {
        using var workbook = new XLWorkbook();
        AddSheet(workbook, prefix, "Read Me", ["Master"], ["Companies"]);
        AddSheet(workbook, prefix, "Company",
            ["Company Code", "Company Name", "Description", "Legal Name", "Country ISO", "Currency ISO", "Time Zone", "Default Culture", "Status"],
            ["TA-CO", "Test Enterprise", "Test", "Test Enterprise Ltd", "IN", "INR", "Asia/Kolkata", "en-IN", "Active"]);
        AddSheet(workbook, prefix, "Business Units",
            ["Business Unit Code", "Business Unit Name", "Description", "Company Code", "Status"],
            ["TA-BU", "Test automotive", "", "TA-CO", "Active"]);
        AddSheet(workbook, prefix, "Plants",
            ["Plant Code", "Plant Name", "Description", "Time Zone", "Industry", "Business Unit Code", "Country ISO", "Currency Override", "Address", "City", "Status"],
            ["TA-P1", "Test plant one", "", "Asia/Kolkata", "Engineering", "TA-BU", "IN", "INR", "Road 1", "Pune", "Active"],
            ["TA-P2", "Test plant two", "", "Asia/Kolkata", "Automotive", "TA-BU", "IN", "INR", "Road 2", "Chennai", "Active"]);
        AddSheet(workbook, prefix, "Production Units",
            ["Production Unit Code", "Production Unit Name", "Description", "Plant Code", "Business Unit Code", "Area / Function", "Status"],
            ["TA-P1-F1", "Assembly unit", "", "TA-P1", "TA-BU", "Assembly", "Active"],
            ["TA-P2-F1", "Machining unit", "", "TA-P2", "TA-BU", "Machining", "Active"]);
        AddSheet(workbook, prefix, "Departments",
            ["Department Code", "Department Name", "Description", "Plant Code", "Cost Center Code", "Status"],
            ["TA-P1-DEP", "Production", "", "TA-P1", "CC-TA-1", "Active"],
            ["TA-P2-DEP", "Production", "", "TA-P2", "CC-TA-2", "Active"]);
        AddSheet(workbook, prefix, "Cost Centers",
            ["Cost Center Code", "Cost Center Name", "Description", "Plant Code", "Department Code", "Currency ISO", "Status"],
            ["CC-TA-1", "Cost one", "", "TA-P1", "TA-P1-DEP", "INR", "Active"]);
        AddSheet(workbook, prefix, "Warehouses",
            ["Warehouse Code", "Warehouse Name", "Description", "Plant Code", "Business Unit Code", "Status"],
            ["TA-P1-WH", "Raw material", "", "TA-P1", "TA-BU", "Active"],
            ["TA-P2-WH", "Finished goods", "", "TA-P2", "TA-BU", "Active"]);
        AddSheet(workbook, prefix, "Production Lines",
            ["Production Line Code", "Production Line Name", "Description", "Plant Code", "Production Unit Code", "Business Unit Code", "Area / Function", "Status"],
            ["TA-L1", "Line one", "", "TA-P1", "TA-P1-F1", "TA-BU", "Assembly", "Active"],
            ["TA-L2", "Line two", "", "TA-P2", "TA-P2-F1", "TA-BU", "Machining", "Active"]);
        AddSheet(workbook, prefix, "Work Centers",
            ["Work Center Code", "Work Center Name", "Description", "Type", "Plant Code", "Production Unit Code", "Production Line Code", "Business Unit Code", "Department Code", "Operation Sequence", "Cycle Time (s)", "Operators", "Shift Hours", "Status"],
            ["TA-WC1", "Station 1", "", "Machine", "TA-P1", "TA-P1-F1", "TA-L1", "TA-BU", "TA-P1-DEP", "10", "45", "1", "8", "Active"],
            ["TA-WC2", "Station 2", "", "Manual", "TA-P2", "TA-P2-F1", "TA-L2", "TA-BU", "TA-P2-DEP", "10", "90", "2", "8", "Active"]);
        AddSheet(workbook, prefix, "Organization Hierarchy", ["Level", "Parent Code", "Code"], ["Company", "", "TA-CO"]);
        using var memoryStream = new MemoryStream();
        workbook.SaveAs(memoryStream);
        return memoryStream.ToArray();
    }

    private static void AddSheet(XLWorkbook workbook, string prefix, string name, string[] headers, params string[][] rows)
    {
        var sheet = workbook.Worksheets.Add(name);
        sheet.Cell(1, 1).Value = name.ToUpperInvariant();
        sheet.Cell(2, 1).Value = "Sample master data";
        for (var columnIndex = 0; columnIndex < headers.Length; columnIndex++)
        {
            sheet.Cell(4, columnIndex + 1).Value = headers[columnIndex];
        }
        for (var rowIndex = 0; rowIndex < rows.Length; rowIndex++)
        {
            for (var columnIndex = 0; columnIndex < rows[rowIndex].Length; columnIndex++)
            {
                sheet.Cell(rowIndex + 5, columnIndex + 1).Value = rows[rowIndex][columnIndex].Replace("TA-", prefix + "-");
            }
        }
    }
}
