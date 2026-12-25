using System.Net;
using System.Net.Http.Headers;
using ClosedXML.Excel;

namespace MES.IntegrationTests;

/// <summary>Excel template, export, dry run and import of master data through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class ExcelImportApiTests(MesApiFactory factory)
{
    private const string Excel = "/api/v1/excel";

    [Fact]
    public async Task Units_can_be_checked_with_a_dry_run_then_imported_updated_skipped_and_exported()
    {
        var admin = await factory.LoginAsync();

        // The template has the headings and an instructions sheet.
        var templateBytes = await (await admin.GetAsync($"{Excel}/units-of-measure/template")).Content.ReadAsByteArrayAsync();
        using (var templateWorkbook = new XLWorkbook(new MemoryStream(templateBytes)))
        {
            templateWorkbook.Worksheets.Select(worksheet => worksheet.Name).ShouldContain("Instructions");
            templateWorkbook.Worksheet(1).Cell(1, 1).GetString().ShouldBe("Code");
        }

        // A sheet with two good rows and one bad row: the dry run reports and saves nothing.
        var mixedSheet = BuildSheet(
            ["Code", "Name", "Category", "Decimal places"],
            ["XLA", "Excel unit A", "Mass", "3"],
            ["XLB", "Excel unit B", "Count", "0"],
            ["XLC", "Broken", "NoSuchCategory", ""]);
        var dryRun = await Import(admin, "units-of-measure", mixedSheet, "dryRun=true");
        dryRun.GetProperty("createdCount").GetInt32().ShouldBe(2);
        dryRun.GetProperty("failedCount").GetInt32().ShouldBe(1);
        dryRun.GetProperty("wasSaved").GetBoolean().ShouldBeFalse();
        var failedRow = dryRun.GetProperty("rows").EnumerateArray().Single(row => row.GetProperty("outcome").GetString() == "Failed");
        failedRow.GetProperty("rowNumber").GetInt32().ShouldBe(4);
        failedRow.GetProperty("message").GetString()!.ShouldContain("NoSuchCategory");
        (await ListUnitCodes(admin)).ShouldNotContain("XLA");

        // Importing the same sheet for real is all-or-nothing: the bad row keeps everything out.
        var rejected = await Import(admin, "units-of-measure", mixedSheet, "dryRun=false");
        rejected.GetProperty("wasSaved").GetBoolean().ShouldBeFalse();
        (await ListUnitCodes(admin)).ShouldNotContain("XLA");

        // With "skip invalid rows" the good rows are saved.
        var partial = await Import(admin, "units-of-measure", mixedSheet, "dryRun=false&skipInvalidRows=true");
        partial.GetProperty("wasSaved").GetBoolean().ShouldBeTrue();
        partial.GetProperty("createdCount").GetInt32().ShouldBe(2);
        (await ListUnitCodes(admin)).ShouldContain("XLA");
        (await ListUnitCodes(admin)).ShouldContain("XLB");
        (await ListUnitCodes(admin)).ShouldNotContain("XLC");

        // Existing records: update, skip or reject.
        var changedSheet = BuildSheet(
            ["Code", "Name", "Category", "Decimal places"],
            ["XLA", "Excel unit A renamed", "Mass", "2"]);
        var skipped = await Import(admin, "units-of-measure", changedSheet, "dryRun=false&existing=Skip");
        skipped.GetProperty("skippedCount").GetInt32().ShouldBe(1);
        var rejectedExisting = await Import(admin, "units-of-measure", changedSheet, "dryRun=false&existing=Reject");
        rejectedExisting.GetProperty("failedCount").GetInt32().ShouldBe(1);
        var updated = await Import(admin, "units-of-measure", changedSheet, "dryRun=false&existing=Update");
        updated.GetProperty("updatedCount").GetInt32().ShouldBe(1);
        var unitRows = (await (await admin.GetAsync("/api/v1/master-data/units?search=XLA")).JsonAsync()).GetProperty("items");
        unitRows[0].GetProperty("name").GetString().ShouldBe("Excel unit A renamed");

        // Export: the same layout the import reads, honouring the search.
        var exportBytes = await (await admin.GetAsync($"{Excel}/units-of-measure/export?search=XL")).Content.ReadAsByteArrayAsync();
        using var exportWorkbook = new XLWorkbook(new MemoryStream(exportBytes));
        var exportedCodes = exportWorkbook.Worksheet(1).RowsUsed().Skip(1).Select(row => row.Cell(1).GetString()).ToList();
        exportedCodes.ShouldBe(["XLA", "XLB"], ignoreOrder: true);
    }

    [Fact]
    public async Task Materials_are_checked_against_units_and_families_and_the_import_is_audited()
    {
        var admin = await factory.LoginAsync();
        var sheet = BuildSheet(
            ["Code", "Name", "Description", "Type", "Base unit", "Product family", "Lot controlled", "Serial controlled", "Shelf life days", "ERP reference"],
            ["xl-mat-1", "Excel material", "from sheet", "RawMaterial", "KG", "", "Yes", "No", "365", "E-1"],
            ["XL-MAT-2", "Bad unit", "", "RawMaterial", "NOPE", "", "", "", "", ""],
            ["XL-MAT-3", "Bad shelf life", "", "RawMaterial", "KG", "", "", "", "abc", ""],
            ["XL-MAT-1", "Duplicate in file", "", "RawMaterial", "KG", "", "", "", "", ""]);
        var report = await Import(admin, "materials", sheet, "dryRun=true");
        report.GetProperty("createdCount").GetInt32().ShouldBe(1);
        report.GetProperty("failedCount").GetInt32().ShouldBe(3);
        var messages = report.GetProperty("rows").EnumerateArray().Select(row => row.GetProperty("message").GetString() ?? "").ToList();
        messages.ShouldContain(message => message.Contains("Unknown base unit"));
        messages.ShouldContain(message => message.Contains("not a whole number"));
        messages.ShouldContain(message => message.Contains("more than once"));

        var good = BuildSheet(
            ["Code", "Name", "Type", "Base unit", "Lot controlled"],
            ["XL-MAT-1", "Excel material", "RawMaterial", "KG", "Yes"]);
        var saved = await Import(admin, "materials", good, "dryRun=false");
        saved.GetProperty("wasSaved").GetBoolean().ShouldBeTrue();
        var materials = (await (await admin.GetAsync("/api/v1/master-data/materials?search=XL-MAT-1")).JsonAsync()).GetProperty("items");
        materials[0].GetProperty("isLotControlled").GetBoolean().ShouldBeTrue();

        // Every check and import is written to the audit trail.
        var audit = await (await admin.GetAsync("/api/v1/audit?entityType=ExcelImport&pageSize=50")).JsonAsync();
        audit.GetProperty("items").EnumerateArray()
            .Select(entry => (entry.GetProperty("reason").GetString() ?? "") + (entry.GetProperty("changes").GetString() ?? ""))
            .ShouldContain(description => description.StartsWith("Import of Materials"));
    }

    [Fact]
    public async Task Wrong_files_and_missing_permissions_are_refused_with_clear_messages()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "xl.operator", "Operator");
        var operatorClient = await factory.LoginAsync("xl.operator", TestUsers.Password);

        // An operator may read master data (export) but not import it.
        (await operatorClient.GetAsync($"{Excel}/materials/export")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await operatorClient.GetAsync($"{Excel}/materials/template")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var forbiddenImport = await operatorClient.PostAsync(
            $"{Excel}/materials/import?dryRun=true",
            new ByteArrayContent(BuildSheet(["Code"], ["X"])));
        forbiddenImport.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var entities = await (await operatorClient.GetAsync($"{Excel}/entities")).JsonAsync();
        entities.EnumerateArray().Single(entity => entity.GetProperty("key").GetString() == "materials")
            .GetProperty("canImport").GetBoolean().ShouldBeFalse();

        // Not a workbook, and a workbook without the required columns.
        var notAWorkbook = await PostRaw(admin, "materials", "this is not excel"u8.ToArray(), "dryRun=true");
        notAWorkbook.GetProperty("fileProblem").GetString()!.ShouldContain(".xlsx");
        var missingColumns = await Import(admin, "materials", BuildSheet(["Code", "Name"], ["A", "B"]), "dryRun=true");
        missingColumns.GetProperty("fileProblem").GetString()!.ShouldContain("Type");

        // The report workbook lists every row.
        var reportJson = await Import(admin, "materials", BuildSheet(["Code", "Name", "Type", "Base unit"], ["XL-R1", "Row", "RawMaterial", "KG"]), "dryRun=true");
        var reportResponse = await admin.PostJsonAsync($"{Excel}/report", reportJson);
        reportResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var reportWorkbook = new XLWorkbook(new MemoryStream(await reportResponse.Content.ReadAsByteArrayAsync()));
        reportWorkbook.Worksheets.Select(worksheet => worksheet.Name).ShouldBe(["Summary", "Rows"]);
    }

    [Fact]
    public async Task Organization_lists_and_reason_codes_are_importable_with_their_parents()
    {
        var admin = await factory.LoginAsync();
        var entities = await (await admin.GetAsync($"{Excel}/entities")).JsonAsync();
        var keys = entities.EnumerateArray().Select(entity => entity.GetProperty("key").GetString()).ToList();
        keys.ShouldContain("work-centers");
        keys.ShouldContain("machines");
        keys.ShouldContain("reason-codes");
        keys.ShouldContain("suppliers");

        // A new reason code under the starter catalog, then a child of it in the same sheet.
        var sheet = BuildSheet(
            ["Code", "Name", "Category", "Parent code", "Contexts", "Severity", "Requires comment"],
            ["XL-SCRAP-A", "Excel scrap group", "Scrap", "", "ScrapReport", "Major", "No"],
            ["XL-SCRAP-B", "Excel scrap child", "Scrap", "XL-SCRAP-A", "ScrapReport, ReworkReport", "Minor", "Yes"],
            ["XL-SCRAP-C", "Bad context", "Scrap", "", "Nowhere", "", ""]);
        var report = await Import(admin, "reason-codes", sheet, "dryRun=false&skipInvalidRows=true");
        report.GetProperty("createdCount").GetInt32().ShouldBe(2);
        report.GetProperty("failedCount").GetInt32().ShouldBe(1);

        // Machines name their work center by code.
        var machineSheet = BuildSheet(
            ["Work center code", "Code", "Name"],
            ["NO-SUCH-WC", "XL-M1", "Machine without a work center"]);
        var machineReport = await Import(admin, "machines", machineSheet, "dryRun=true");
        machineReport.GetProperty("failedCount").GetInt32().ShouldBe(1);
        machineReport.GetProperty("rows")[0].GetProperty("message").GetString()!.ShouldContain("Unknown work center");
    }

    [Fact]
    public async Task Every_sample_file_imports_as_it_is_and_again_without_changes()
    {
        var admin = await factory.LoginAsync();

        // A production order sample needs a product that has a released BOM and routing, so one is set up first
        // (a second run in the same database answers 400 because the product already exists).
        var projectTemplate = await (await admin.GetAsync("/api/v1/product-projects/template?productCode=XL-PUMP")).JsonAsync();
        var projectResponse = await admin.PostJsonAsync("/api/v1/product-projects", projectTemplate);
        var projectText = await projectResponse.Content.ReadAsStringAsync();
        (projectResponse.IsSuccessStatusCode || projectResponse.StatusCode == HttpStatusCode.BadRequest).ShouldBeTrue(projectText);

        var entities = (await (await admin.GetAsync($"{Excel}/entities")).JsonAsync()).EnumerateArray()
            .Where(entity => entity.GetProperty("canImport").GetBoolean())
            .Select(entity => entity.GetProperty("key").GetString()!)
            .ToList();
        entities.Count.ShouldBeGreaterThanOrEqualTo(25);

        // Entities depend on each other (a machine needs a work center), so the order is the order of the list
        // and every sample is imported twice: the second time every row is an update and must still pass.
        foreach (var entityKey in entities)
        {
            var sampleResponse = await admin.GetAsync($"{Excel}/{entityKey}/sample");
            sampleResponse.StatusCode.ShouldBe(HttpStatusCode.OK, entityKey);
            var sampleBytes = await sampleResponse.Content.ReadAsByteArrayAsync();
            using (var sampleWorkbook = new XLWorkbook(new MemoryStream(sampleBytes)))
            {
                sampleWorkbook.Worksheet(1).RowsUsed().Count().ShouldBeGreaterThan(1, $"{entityKey} sample has no example row");
            }
            for (var attempt = 1; attempt <= 2; attempt++)
            {
                var report = await Import(admin, entityKey, sampleBytes, "dryRun=false");
                var failures = string.Join("; ", report.GetProperty("rows").EnumerateArray()
                    .Where(row => row.GetProperty("outcome").GetString() == "Failed")
                    .Select(row => row.GetProperty("message").GetString()));
                report.TryGetProperty("fileProblem", out var fileProblem);
                (fileProblem.ValueKind == System.Text.Json.JsonValueKind.Null ? "" : fileProblem.ToString())
                    .ShouldBe("", $"{entityKey} attempt {attempt}");
                report.GetProperty("failedCount").GetInt32().ShouldBe(0, $"{entityKey} attempt {attempt}: {failures}");
                report.GetProperty("wasSaved").GetBoolean().ShouldBeTrue($"{entityKey} attempt {attempt}");
            }
        }
    }

    [Fact]
    public async Task Every_list_exports_completely_to_excel_and_csv()
    {
        var admin = await factory.LoginAsync();
        var entities = (await (await admin.GetAsync($"{Excel}/entities")).JsonAsync()).EnumerateArray()
            .Where(entity => entity.GetProperty("canExport").GetBoolean())
            .Select(entity => entity.GetProperty("key").GetString()!)
            .ToList();
        // Master data, organization, engineering, production, inventory, quality, maintenance and the newer modules.
        foreach (var expectedKey in new[]
        {
            "materials", "plants", "boms", "routings", "production-orders", "stock", "material-lots", "nonconformances",
            "maintenance-work-orders", "rework-orders", "shipments", "recipes", "documents", "equipment",
        })
        {
            entities.ShouldContain(expectedKey);
        }
        entities.Count.ShouldBeGreaterThanOrEqualTo(40);

        foreach (var entityKey in entities)
        {
            var excelResponse = await admin.GetAsync($"{Excel}/{entityKey}/export");
            excelResponse.StatusCode.ShouldBe(HttpStatusCode.OK, entityKey);
            using var workbook = new XLWorkbook(new MemoryStream(await excelResponse.Content.ReadAsByteArrayAsync()));
            var headerCells = workbook.Worksheet(1).Row(1).CellsUsed().Count();
            headerCells.ShouldBeGreaterThan(0, entityKey);

            var csvResponse = await admin.GetAsync($"{Excel}/{entityKey}/export?format=csv");
            csvResponse.StatusCode.ShouldBe(HttpStatusCode.OK, entityKey);
            csvResponse.Content.Headers.ContentType!.MediaType.ShouldBe("text/csv");
            var csvBytes = await csvResponse.Content.ReadAsByteArrayAsync();
            csvBytes.Take(3).ToArray().ShouldBe(new byte[] { 0xEF, 0xBB, 0xBF }, $"{entityKey} CSV has the UTF-8 marker for Excel");
            var csvText = System.Text.Encoding.UTF8.GetString(csvBytes, 3, csvBytes.Length - 3);
            csvText.Split("\r\n")[0].Split(',').Length.ShouldBeGreaterThanOrEqualTo(headerCells, entityKey);
        }
    }

    [Fact]
    public async Task Bills_of_material_routings_and_orders_report_bad_references_row_by_row()
    {
        var admin = await factory.LoginAsync();
        var bomSheet = BuildSheet(
            ["Product code", "BOM usage", "Alternative", "BOM name", "Base unit", "Revision code", "Item number", "Material code", "Quantity"],
            ["NO-SUCH-PRODUCT", "Engineering", "1", "Bad", "PC", "A", "10", "NO-SUCH-MATERIAL", "1"],
            ["", "Engineering", "1", "Bad", "PC", "A", "10", "X", "1"],
            ["P", "Nonsense", "1", "Bad", "PC", "A", "10", "X", "1"]);
        var bomReport = await Import(admin, "boms", bomSheet, "dryRun=true");
        bomReport.GetProperty("failedCount").GetInt32().ShouldBe(3);
        var bomMessages = bomReport.GetProperty("rows").EnumerateArray().Select(row => row.GetProperty("message").GetString()!).ToList();
        bomMessages.ShouldContain(message => message.Contains("Unknown product") || message.Contains("Unknown material"));
        bomMessages.ShouldContain(message => message.Contains("required"));
        bomMessages.ShouldContain(message => message.Contains("not valid"));

        var routingReport = await Import(
            admin,
            "routings",
            BuildSheet(
                ["Routing code", "Routing name", "Product code", "Revision code", "Operation number", "Operation name"],
                ["XL-RT-BAD", "Bad", "NO-SUCH-PRODUCT", "A", "10", "Op"]),
            "dryRun=true");
        routingReport.GetProperty("rows")[0].GetProperty("message").GetString()!.ShouldContain("Unknown product");

        var orderReport = await Import(
            admin,
            "production-orders",
            BuildSheet(
                ["External reference", "Product code", "Plant code", "Quantity", "Priority", "Due date"],
                ["XL-O-1", "NO-SUCH-PRODUCT", "NO-PLANT", "1", "5", ""],
                ["XL-O-2", "NO-SUCH-PRODUCT", "NO-PLANT", "0", "12", ""],
                ["XL-O-3", "NO-SUCH-PRODUCT", "NO-PLANT", "1", "5", "not a date"]),
            "dryRun=true");
        orderReport.GetProperty("failedCount").GetInt32().ShouldBe(3);
        var orderMessages = orderReport.GetProperty("rows").EnumerateArray().Select(row => row.GetProperty("message").GetString()!).ToList();
        orderMessages.ShouldContain(message => message.Contains("Priority must be"));
        orderMessages.ShouldContain(message => message.Contains("not a date and time"));
    }

    private async Task<List<string>> ListUnitCodes(HttpClient client)
    {
        var page = await (await client.GetAsync("/api/v1/master-data/units?pageSize=200")).JsonAsync();
        return page.GetProperty("items").EnumerateArray().Select(unit => unit.GetProperty("code").GetString()!).ToList();
    }

    private static Task<System.Text.Json.JsonElement> Import(HttpClient client, string entityKey, byte[] workbookBytes, string query)
    {
        return PostRaw(client, entityKey, workbookBytes, query);
    }

    private static async Task<System.Text.Json.JsonElement> PostRaw(HttpClient client, string entityKey, byte[] fileBytes, string query)
    {
        using var content = new ByteArrayContent(fileBytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        var response = await client.PostAsync($"{Excel}/{entityKey}/import?{query}", content);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await response.JsonAsync();
    }

    private static byte[] BuildSheet(string[] headers, params string[][] rows)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Data");
        for (var columnIndex = 0; columnIndex < headers.Length; columnIndex++)
        {
            worksheet.Cell(1, columnIndex + 1).Value = headers[columnIndex];
        }
        for (var rowIndex = 0; rowIndex < rows.Length; rowIndex++)
        {
            for (var columnIndex = 0; columnIndex < rows[rowIndex].Length; columnIndex++)
            {
                worksheet.Cell(rowIndex + 2, columnIndex + 1).Value = rows[rowIndex][columnIndex];
            }
        }
        using var memoryStream = new MemoryStream();
        workbook.SaveAs(memoryStream);
        return memoryStream.ToArray();
    }
}
