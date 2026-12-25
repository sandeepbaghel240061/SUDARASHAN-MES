using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>Projects (solutions) made in the Process Builder: templates, release, switching on, portal menu and screens, packages.</summary>
[Collection(nameof(ApiCollection))]
public class ProjectSolutionApiTests(MesApiFactory factory)
{
    private const string Custom = "/api/v1/custom";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"{(int)response.StatusCode} {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: {await response.Content.ReadAsStringAsync()}");
        }
        return response.StatusCode == HttpStatusCode.NoContent ? default : await response.JsonAsync();
    }

    [Fact]
    public async Task A_developer_starts_a_project_from_a_template_releases_it_and_operators_use_its_menu()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "proj.designer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "proj.publisher", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "proj.viewer", "Auditor");
        var designer = await factory.LoginAsync("proj.designer", TestUsers.Password);
        var publisher = await factory.LoginAsync("proj.publisher", TestUsers.Password);
        var viewer = await factory.LoginAsync("proj.viewer", TestUsers.Password);

        var templates = await Ok(designer.GetAsync($"{Custom}/projects/templates"));
        templates.GetArrayLength().ShouldBe(5);

        // An unknown template and a bad code are refused.
        (await designer.PostJsonAsync($"{Custom}/projects", new { templateCode = "NOPE", projectCode = "PX1", name = "x" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await designer.PostJsonAsync($"{Custom}/projects", new { templateCode = "ASSEMBLY", projectCode = "bad code!", name = "x" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        await Ok(designer.PostJsonAsync($"{Custom}/projects", new { templateCode = "ASSEMBLY", projectCode = "ASM1", name = "Assembly line 1" }));
        (await designer.PostJsonAsync($"{Custom}/projects", new { templateCode = "ASSEMBLY", projectCode = "ASM1", name = "Again" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // Nothing is published yet: the explorer lists the problems and the project cannot be published.
        var explorer = await Ok(designer.GetAsync($"{Custom}/projects/ASM1/explorer"));
        explorer.GetProperty("problems").GetArrayLength().ShouldBeGreaterThan(0);
        (await publisher.PostAsync($"{Custom}/items/Project/ASM1/publish", null)).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // A second person publishes every item, then the project.
        var parts = explorer.GetProperty("parts").EnumerateArray().Select(part => (kind: part.GetProperty("kind").GetString()!, code: part.GetProperty("code").GetString()!)).ToList();
        parts.Count.ShouldBe(4);
        foreach (var (kind, code) in parts.OrderBy(part => part.kind == "Form" ? 1 : 0))
        {
            await Ok(publisher.PostAsync($"{Custom}/items/{kind}/{code}/publish", null));
        }
        await Ok(publisher.PostAsync($"{Custom}/items/Project/ASM1/publish", null));

        // Not switched on: no menu. Switching on needs custom.publish.
        // (The sample project DEMO-QD of the demo data is already on; only the new project is checked.)
        (await Ok(publisher.GetAsync($"{Custom}/projects/menu"))).EnumerateArray().Any(menu => menu.GetProperty("code").GetString() == "ASM1").ShouldBeFalse();
        (await viewer.PostJsonAsync($"{Custom}/projects/ASM1/enabled", new { enabled = true })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var enablements = await Ok(publisher.PostJsonAsync($"{Custom}/projects/ASM1/enabled", new { enabled = true }));
        enablements.GetArrayLength().ShouldBe(1);

        var menu = (await Ok(publisher.GetAsync($"{Custom}/projects/menu"))).EnumerateArray().Single(entry => entry.GetProperty("code").GetString() == "ASM1");
        menu.GetProperty("entries").GetArrayLength().ShouldBe(5);
        (await Ok(viewer.GetAsync($"{Custom}/projects/menu"))).GetArrayLength().ShouldBe(0);

        // Fill in the form of the menu, then look at the table and the dashboard.
        var formScreen = await Ok(publisher.GetAsync($"{Custom}/projects/ASM1/screens/record"));
        formScreen.GetProperty("form").GetProperty("code").GetString().ShouldBe("ASM1-BUILD-RECORD");
        await Ok(publisher.PostJsonAsync($"{Custom}/forms/ASM1-BUILD-RECORD/submit", new { values = new Dictionary<string, string?> { ["serialNumber"] = "SN-1", ["station"] = "S1", ["torqueNm"] = "10" } }));
        await Ok(publisher.PostJsonAsync($"{Custom}/forms/ASM1-BUILD-RECORD/submit", new { values = new Dictionary<string, string?> { ["serialNumber"] = "SN-2", ["station"] = "S1", ["torqueNm"] = "20", ["result"] = "NOK" } }));

        var tableScreen = await Ok(publisher.GetAsync($"{Custom}/projects/ASM1/screens/builds"));
        tableScreen.GetProperty("rows").GetArrayLength().ShouldBe(2);
        tableScreen.GetProperty("columns").GetArrayLength().ShouldBe(4);

        var dashboard = await Ok(publisher.GetAsync($"{Custom}/projects/ASM1/screens/overview"));
        var tiles = dashboard.GetProperty("tiles").EnumerateArray().Select(tile => tile.GetProperty("text").GetString()).ToList();
        tiles.ShouldBe(["2", "1", "15"]);

        // A person without custom.submit cannot open a screen; an unknown entry is not found.
        (await viewer.GetAsync($"{Custom}/projects/ASM1/screens/builds")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await publisher.GetAsync($"{Custom}/projects/ASM1/screens/nothing")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // A link menu entry may only point inside the portal; a menu entry may not point at an item outside the project.
        var project = await Ok(designer.GetAsync($"{Custom}/items/Project/ASM1"));
        var body = JsonDocument.Parse(project.GetProperty("draftJson").GetString()!).RootElement;
        var changedBody = ReplaceMenu(body, new object[]
        {
            new { key = "evil", title = "Evil", kind = "Link", target = "http://example.com" },
        });
        (await designer.PutJsonAsync($"{Custom}/items/Project/ASM1", new { name = "Assembly line 1", bodyJson = changedBody })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var outsideBody = ReplaceMenu(body, new object[]
        {
            new { key = "ghost", title = "Ghost", kind = "Table", target = "SOMEONE-ELSES-TABLE" },
        });
        (await designer.PutJsonAsync($"{Custom}/items/Project/ASM1", new { name = "Assembly line 1", bodyJson = outsideBody })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // Export, tamper, import.
        var package = await Ok(publisher.GetAsync($"{Custom}/projects/ASM1/package"));
        package.GetProperty("items").GetArrayLength().ShouldBe(4);
        var packageText = package.GetRawText();
        var tampered = packageText.Replace("\"checksum\":\"", "\"checksum\":\"00", StringComparison.Ordinal);
        (await designer.PostAsync($"{Custom}/projects/import", new StringContent($"{{\"package\":{tampered}}}", System.Text.Encoding.UTF8, "application/json")))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var imported = await Ok(designer.PostAsync($"{Custom}/projects/import", new StringContent($"{{\"package\":{packageText}}}", System.Text.Encoding.UTF8, "application/json")));
        imported.GetProperty("projectCode").GetString().ShouldBe("ASM1");

        // Switching off removes the menu again.
        await Ok(publisher.PostJsonAsync($"{Custom}/projects/ASM1/enabled", new { enabled = false }));
        (await Ok(publisher.GetAsync($"{Custom}/projects/menu"))).EnumerateArray().Any(entry => entry.GetProperty("code").GetString() == "ASM1").ShouldBeFalse();
        (await publisher.GetAsync($"{Custom}/projects/ASM1/screens/builds")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static string ReplaceMenu(JsonElement body, object[] menu)
    {
        var dictionary = JsonSerializer.Deserialize<Dictionary<string, object?>>(body.GetRawText())!;
        dictionary["menu"] = menu;
        return JsonSerializer.Serialize(dictionary);
    }
}

/// <summary>The ready-made "Quality defect" project: capture with a reason catalog code, disposition with approval, Pareto.</summary>
[Collection(nameof(ApiCollection))]
public class QualityDefectProjectApiTests(MesApiFactory factory)
{
    private const string Custom = "/api/v1/custom";
    private const string Processes = "/api/v1/processes";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"{(int)response.StatusCode} {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: {await response.Content.ReadAsStringAsync()}");
        }
        return response.StatusCode == HttpStatusCode.NoContent ? default : await response.JsonAsync();
    }

    [Fact]
    public async Task Defects_are_captured_with_catalog_codes_dispositioned_with_approval_and_ranked()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "qd.designer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "qd.publisher", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "qd.inspector", "QualityManager");
        await TestUsers.CreateAsync(admin, "qd.manager", "QualityManager");
        var designer = await factory.LoginAsync("qd.designer", TestUsers.Password);
        var publisher = await factory.LoginAsync("qd.publisher", TestUsers.Password);
        var inspector = await factory.LoginAsync("qd.inspector", TestUsers.Password);
        var manager = await factory.LoginAsync("qd.manager", TestUsers.Password);

        // The defect codes come from the shared reason catalog.
        await Ok(admin.PostAsync("/api/v1/reason-codes/seed-defaults", null));

        await Ok(designer.PostJsonAsync($"{Custom}/projects", new { templateCode = "QUALITY-DEFECT", projectCode = "QD1", name = "Quality defects" }));
        var explorer = await Ok(designer.GetAsync($"{Custom}/projects/QD1/explorer"));
        var parts = explorer.GetProperty("parts").EnumerateArray().Select(part => (kind: part.GetProperty("kind").GetString()!, code: part.GetProperty("code").GetString()!)).ToList();
        parts.Count.ShouldBe(7);

        // The disposition process is a draft design; it needs the operations to be published, then a second person releases it.
        foreach (var (kind, code) in parts.Where(part => part.kind is not ("Process" or "Rule")).OrderBy(part => part.kind == "Form" ? 2 : part.kind == "Operation" ? 1 : 0))
        {
            await Ok(publisher.PostAsync($"{Custom}/items/{kind}/{code}/publish", null));
        }
        // The operations are published now, so the design has no remaining problem.
        var validation = await Ok(designer.GetAsync($"{Processes}/definitions/QD1-DISPOSITION/validation"));
        validation.GetProperty("isValid").GetBoolean().ShouldBeTrue(validation.GetRawText());
        await Ok(publisher.PostJsonAsync($"{Processes}/definitions/QD1-DISPOSITION/versions/1/release", new { releaseNote = "first" }));
        await Ok(publisher.PostAsync($"{Custom}/items/Project/QD1/publish", null));
        await Ok(publisher.PostJsonAsync($"{Custom}/projects/QD1/enabled", new { enabled = true }));

        // The form offers the active defect codes of the catalog.
        var form = await Ok(inspector.GetAsync($"{Custom}/projects/QD1/screens/capture"));
        var reasonField = form.GetProperty("form").GetProperty("body").GetProperty("fields").EnumerateArray().First(field => field.GetProperty("name").GetString() == "reasonCode");
        var codes = reasonField.GetProperty("choices").EnumerateArray().Select(choice => choice.GetString()!).ToList();
        codes.Count.ShouldBeGreaterThan(1);

        // A code that is not in the catalog is refused.
        (await inspector.PostJsonAsync($"{Custom}/forms/QD1-DEFECT-CAPTURE/submit", new { values = new Dictionary<string, string?> { ["reasonCode"] = "NOT-A-CODE", ["partNumber"] = "P-1" } }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // Defect 1: scrap needs a second person's approval.
        var first = await Ok(inspector.PostJsonAsync($"{Custom}/forms/QD1-DEFECT-CAPTURE/submit", new { values = new Dictionary<string, string?> { ["reasonCode"] = codes[0], ["partNumber"] = "P-1", ["serialNumber"] = "SN-1", ["quantity"] = "3" } }));
        first.GetProperty("processInstanceNumber").GetString().ShouldNotBeNullOrEmpty();
        var defects = await Ok(inspector.GetAsync($"{Custom}/projects/QD1/screens/defects"));
        defects.GetProperty("rows").GetArrayLength().ShouldBe(1);
        defects.GetProperty("rows")[0].GetProperty("values").GetProperty("status").GetString().ShouldBe("Open");

        var inputTask = (await Ok(manager.GetAsync($"{Processes}/tasks?mineOnly=true"))).EnumerateArray().First(task => task.GetProperty("title").GetString()!.Contains("SN-1"));
        await Ok(manager.PostJsonAsync($"{Processes}/tasks/{inputTask.GetProperty("id").GetGuid()}/input", new { value = "SCRAP" }));
        var approvalTask = (await Ok(manager.GetAsync($"{Processes}/tasks?mineOnly=true"))).EnumerateArray().First(task => task.GetProperty("title").GetString()!.StartsWith("Approve SCRAP"));
        // The person who captured the defect started the process and may not approve it.
        (await inspector.PostJsonAsync($"{Processes}/tasks/{approvalTask.GetProperty("id").GetGuid()}/decision", new { approve = true })).IsSuccessStatusCode.ShouldBeFalse();
        await Ok(manager.PostJsonAsync($"{Processes}/tasks/{approvalTask.GetProperty("id").GetGuid()}/decision", new { approve = true }));

        // Defect 2: rework needs no approval.
        await Ok(inspector.PostJsonAsync($"{Custom}/forms/QD1-DEFECT-CAPTURE/submit", new { values = new Dictionary<string, string?> { ["reasonCode"] = codes[0], ["partNumber"] = "P-2", ["serialNumber"] = "SN-2" } }));
        var secondInput = (await Ok(manager.GetAsync($"{Processes}/tasks?mineOnly=true"))).EnumerateArray().First(task => task.GetProperty("title").GetString()!.Contains("SN-2"));
        await Ok(manager.PostJsonAsync($"{Processes}/tasks/{secondInput.GetProperty("id").GetGuid()}/input", new { value = "REWORK" }));

        // Defect 3: another code, still waiting for a disposition.
        await Ok(inspector.PostJsonAsync($"{Custom}/forms/QD1-DEFECT-CAPTURE/submit", new { values = new Dictionary<string, string?> { ["reasonCode"] = codes[1], ["partNumber"] = "P-1", ["quantity"] = "2" } }));

        var closed = await Ok(inspector.GetAsync($"{Custom}/projects/QD1/screens/defects"));
        closed.GetProperty("rows").GetArrayLength().ShouldBe(3);
        var statuses = closed.GetProperty("rows").EnumerateArray()
            .ToDictionary(row => row.GetProperty("values").GetProperty("defectNo").GetString()!, row => row.GetProperty("values").GetProperty("status").GetString()!);
        statuses.Values.Count(status => status == "Dispositioned").ShouldBe(2);
        statuses.Values.Count(status => status == "Open").ShouldBe(1);
        (await Ok(inspector.GetAsync($"{Custom}/projects/QD1/screens/dispositions"))).GetProperty("rows").GetArrayLength().ShouldBe(2);

        // The Pareto ranks the defect codes by quantity (3 + 1 for the first code, 2 for the second).
        var pareto = await Ok(inspector.GetAsync($"{Custom}/projects/QD1/screens/pareto"));
        var firstTile = pareto.GetProperty("tiles")[0].GetProperty("pareto").EnumerateArray().ToList();
        firstTile[0].GetProperty("label").GetString().ShouldBe(codes[0]);
        firstTile[0].GetProperty("value").GetDecimal().ShouldBe(4m);
        firstTile[^1].GetProperty("cumulativePercent").GetDecimal().ShouldBe(100m);
    }
}

/// <summary>Copying a project makes an independent set of drafts under a new code.</summary>
[Collection(nameof(ApiCollection))]
public class ProjectCopyApiTests(MesApiFactory factory)
{
    private const string Custom = "/api/v1/custom";

    [Fact]
    public async Task A_copy_of_a_project_is_a_set_of_drafts_under_the_new_code()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "copy.designer", "ProcessEngineer");
        var designer = await factory.LoginAsync("copy.designer", TestUsers.Password);

        (await designer.PostJsonAsync($"{Custom}/projects", new { templateCode = "QUALITY-DEFECT", projectCode = "SRC1", name = "Source" })).IsSuccessStatusCode.ShouldBeTrue();
        var copied = await designer.PostJsonAsync($"{Custom}/projects/SRC1/copy", new { newCode = "MINE1", newName = "My quality" });
        copied.IsSuccessStatusCode.ShouldBeTrue(await copied.Content.ReadAsStringAsync());
        (await designer.PostJsonAsync($"{Custom}/projects/SRC1/copy", new { newCode = "MINE1", newName = "Again" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var explorer = await (await designer.GetAsync($"{Custom}/projects/MINE1/explorer")).JsonAsync();
        var parts = explorer.GetProperty("parts").EnumerateArray().Select(part => part.GetProperty("code").GetString()!).ToList();
        parts.Count.ShouldBe(7);
        parts.ShouldAllBe(code => code.StartsWith("MINE1-"));
        // The copy points at its own items, not at the source.
        var project = await (await designer.GetAsync($"{Custom}/items/Project/MINE1")).JsonAsync();
        project.GetProperty("draftJson").GetString()!.ShouldNotContain("SRC1-");
        var form = await (await designer.GetAsync($"{Custom}/items/Form/MINE1-DEFECT-CAPTURE")).JsonAsync();
        form.GetProperty("draftJson").GetString()!.ShouldContain("MINE1-DISPOSITION");
    }
}


/// <summary>The sample project that comes with the demo data can be opened straight away.</summary>
[Collection(nameof(ApiCollection))]
public class SampleProjectApiTests(MesApiFactory factory)
{
    private const string Custom = "/api/v1/custom";

    [Fact]
    public async Task The_sample_quality_defect_project_is_released_switched_on_and_has_sample_records()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "sample.operator", "QualityManager");
        var client = await factory.LoginAsync("sample.operator", TestUsers.Password);

        var menus = await (await client.GetAsync($"{Custom}/projects/menu")).JsonAsync();
        var sample = menus.EnumerateArray().Single(menu => menu.GetProperty("code").GetString() == "DEMO-QD");
        sample.GetProperty("entries").GetArrayLength().ShouldBe(4);

        var defects = await (await client.GetAsync($"{Custom}/projects/DEMO-QD/screens/defects")).JsonAsync();
        defects.GetProperty("rows").GetArrayLength().ShouldBe(6);
        var pareto = await (await client.GetAsync($"{Custom}/projects/DEMO-QD/screens/pareto")).JsonAsync();
        pareto.GetProperty("tiles")[0].GetProperty("pareto").GetArrayLength().ShouldBeGreaterThan(0);

        // The Order management sample is there too, with its orders.
        sample = menus.EnumerateArray().Single(menu => menu.GetProperty("code").GetString() == "DEMO-OM");
        sample.GetProperty("entries").GetArrayLength().ShouldBe(6);
        (await (await client.GetAsync($"{Custom}/projects/DEMO-OM/screens/orders")).JsonAsync()).GetProperty("rows").GetArrayLength().ShouldBe(6);
        var orderExplorer = await (await admin.GetAsync($"{Custom}/projects/DEMO-OM/explorer")).JsonAsync();
        orderExplorer.GetProperty("problems").GetArrayLength().ShouldBe(0);

        // The sample is a healthy released project.
        var explorer = await (await admin.GetAsync($"{Custom}/projects/DEMO-QD/explorer")).JsonAsync();
        explorer.GetProperty("problems").GetArrayLength().ShouldBe(0);
        explorer.GetProperty("parts").EnumerateArray().ShouldAllBe(part => part.GetProperty("state").GetString() == "Published");
    }
}

/// <summary>The Order management project: every process of it is valid, and the order intake runs end to end.</summary>
[Collection(nameof(ApiCollection))]
public class OrderManagementProjectApiTests(MesApiFactory factory)
{
    private const string Custom = "/api/v1/custom";
    private const string Processes = "/api/v1/processes";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"{(int)response.StatusCode} {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: {await response.Content.ReadAsStringAsync()}");
        }
        return response.StatusCode == HttpStatusCode.NoContent ? default : await response.JsonAsync();
    }

    [Fact]
    public async Task The_order_management_project_is_valid_and_the_intake_runs_to_the_delivery_date()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "om.designer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "om.publisher", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "om.planner", "ProductionPlanner");
        await TestUsers.CreateAsync(admin, "om.planner2", "ProductionPlanner");
        var designer = await factory.LoginAsync("om.designer", TestUsers.Password);
        var publisher = await factory.LoginAsync("om.publisher", TestUsers.Password);
        var planner = await factory.LoginAsync("om.planner", TestUsers.Password);
        var secondPlanner = await factory.LoginAsync("om.planner2", TestUsers.Password);

        await Ok(designer.PostJsonAsync($"{Custom}/projects", new { templateCode = "ORDER-MANAGEMENT", projectCode = "OM1", name = "Orders" }));
        var explorer = await Ok(designer.GetAsync($"{Custom}/projects/OM1/explorer"));
        var parts = explorer.GetProperty("parts").EnumerateArray().Select(part => (kind: part.GetProperty("kind").GetString()!, code: part.GetProperty("code").GetString()!)).ToList();
        parts.Count(part => part.kind == "Process").ShouldBe(4);

        foreach (var (kind, code) in parts.Where(part => part.kind is not ("Process" or "Rule")).OrderBy(part => part.kind switch { "Table" => 0, "Function" => 1, "Operation" => 2, _ => 3 }))
        {
            await Ok(publisher.PostAsync($"{Custom}/items/{kind}/{code}/publish", null));
        }
        foreach (var process in new[] { "OM1-ORDER-INTAKE", "OM1-ORDER-CHECKLIST", "OM1-ORDER-FOLLOW-UP", "OM1-ORDER-REFERENCE" })
        {
            var validation = await Ok(designer.GetAsync($"{Processes}/definitions/{process}/validation"));
            validation.GetProperty("isValid").GetBoolean().ShouldBeTrue($"{process}: {validation.GetRawText()}");
        }
        foreach (var process in new[] { "OM1-ORDER-INTAKE", "OM1-ORDER-CHECKLIST", "OM1-ORDER-FOLLOW-UP", "OM1-ORDER-REFERENCE" })
        {
            await Ok(publisher.PostJsonAsync($"{Processes}/definitions/{process}/versions/1/release", new { releaseNote = "first" }));
        }
        await Ok(publisher.PostAsync($"{Custom}/items/Project/OM1/publish", null));
        await Ok(publisher.PostJsonAsync($"{Custom}/projects/OM1/enabled", new { enabled = true }));

        // A small order: no approval, product from the demo data, then the planner confirms the delivery date.
        var started = await Ok(planner.PostJsonAsync($"{Custom}/forms/OM1-NEW-ORDER/submit", new { values = new Dictionary<string, string?> { ["orderNo"] = "SO-100", ["customer"] = "Apex", ["productCode"] = "DEMO-PUMP-100", ["quantity"] = "2", ["unitPrice"] = "50" } }));
        started.GetProperty("processInstanceNumber").GetString().ShouldNotBeNullOrEmpty();
        var dateTask = (await Ok(secondPlanner.GetAsync($"{Processes}/tasks?mineOnly=true"))).EnumerateArray().First(task => task.GetProperty("title").GetString()!.Contains("SO-100"));
        // The person who entered the order cannot confirm the date (four eyes); a second planner does.
        (await planner.PostJsonAsync($"{Processes}/tasks/{dateTask.GetProperty("id").GetGuid()}/input", new { value = "2026-12-30" })).IsSuccessStatusCode.ShouldBeFalse();
        await Ok(secondPlanner.PostJsonAsync($"{Processes}/tasks/{dateTask.GetProperty("id").GetGuid()}/input", new { value = "2026-12-30" }));

        var orders = await Ok(planner.GetAsync($"{Custom}/projects/OM1/screens/orders"));
        var row = orders.GetProperty("rows").EnumerateArray().Single().GetProperty("values");
        row.GetProperty("orderNo").GetString().ShouldBe("SO-100");
        row.GetProperty("valueTotal").GetDecimal().ShouldBe(100m);
        row.GetProperty("status").GetString().ShouldBe("Open");
        (await Ok(planner.GetAsync($"{Custom}/projects/OM1/screens/events"))).GetProperty("rows").GetArrayLength().ShouldBe(1);
    }
}
