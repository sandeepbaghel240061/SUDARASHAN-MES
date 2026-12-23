using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using MES.Domain.Models3D;
using MES.Shared.Help;

namespace MES.IntegrationTests;

/// <summary>Defects on 3D model parts through the REST API: mapping, recording, photo, NCR, heat-map, Pareto, permissions.</summary>
[Collection(nameof(ApiCollection))]
public class ModelDefectApiTests(MesApiFactory factory)
{
    private const string Defects = "/api/v1/model-defects";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    private static ByteArrayContent Binary(byte[] bytes)
    {
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return content;
    }

    [Fact]
    public async Task Defects_are_mapped_recorded_with_a_photo_and_ncr_and_analysed_per_part()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "mdf.engineer", "ManufacturingEngineer");
        await TestUsers.CreateAsync(admin, "mdf.inspector", "QualityInspector");
        await TestUsers.CreateAsync(admin, "mdf.operator", "Operator");
        var engineer = await factory.LoginAsync("mdf.engineer", TestUsers.Password);
        var inspector = await factory.LoginAsync("mdf.inspector", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("mdf.operator", TestUsers.Password);

        var modelId = (await Ok(engineer.PostAsync(
            "/api/v1/models-3d?code=MDF-PUMP&name=Defect%20test%20pump&revision=A&fileName=pump.glb",
            Binary(DemoModelFactory.CreatePumpGlb())))).GetProperty("id").GetGuid();
        var eachUnit = await ProductionApiTests.Unit(admin, "EA");
        await ProductionApiTests.Material(admin, "MDF-HOUSING", "RawMaterial", eachUnit, isLotControlled: false);
        await ProductionApiTests.Material(admin, "MDF-STEEL", "RawMaterial", eachUnit, isLotControlled: false);
        var defectCodeId = (await Ok(admin.PostJsonAsync(
            "/api/v1/quality/defect-codes",
            new { code = "MDF-CRACK", name = "Crack", category = "Material", defaultSeverity = "Major" }))).GetProperty("id").GetGuid();

        // ---- mapping: permissions, validation, suggestions --------------------------------------------
        var mappingUrl = $"{Defects}/models/{modelId}/mappings";
        (await inspector.PostJsonAsync(mappingUrl, new { partName = "HOUSING", targetKind = "BomComponent", targetCode = "MDF-STEEL" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await engineer.PostJsonAsync(mappingUrl, new { partName = "NO-PART", targetKind = "BomComponent", targetCode = "MDF-STEEL" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await engineer.PostJsonAsync(mappingUrl, new { partName = "SHAFT", targetKind = "BomComponent", targetCode = "NOT-A-MATERIAL" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await engineer.PostJsonAsync(mappingUrl, new { partName = "SHAFT", targetKind = "Operation", targetCode = "BADFORMAT" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var suggestions = await Ok(engineer.GetAsync($"{mappingUrl}/suggestions"));
        var housingSuggestion = suggestions.EnumerateArray().First(entry => entry.GetProperty("partName").GetString() == "HOUSING");
        housingSuggestion.GetProperty("targetCode").GetString().ShouldBe("MDF-HOUSING");
        await Ok(engineer.PostJsonAsync($"{mappingUrl}/accept", new
        {
            suggestions = new[] { new { partName = "HOUSING", targetKind = "BomComponent", targetCode = "MDF-HOUSING" } },
        }));
        await Ok(engineer.PostJsonAsync(mappingUrl, new { partName = "SHAFT", targetKind = "BomComponent", targetCode = "mdf-steel" }));
        (await engineer.PostJsonAsync(mappingUrl, new { partName = "SHAFT", targetKind = "BomComponent", targetCode = "MDF-HOUSING" }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var overview = await Ok(operatorClient.GetAsync(mappingUrl));
        overview.GetProperty("mappings").GetArrayLength().ShouldBe(2);
        overview.GetProperty("unmappedParts").GetArrayLength().ShouldBe(6);

        // ---- recording ----------------------------------------------------------------------------------
        (await inspector.PostJsonAsync(Defects, new { model3DId = modelId, partName = "NO-PART", defectCodeId, quantity = 1 }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await inspector.PostJsonAsync(Defects, new { model3DId = modelId, partName = "HOUSING", defectCodeId, reasonCode = "NOT-A-REASON", quantity = 1 }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await inspector.PostJsonAsync(Defects, new { model3DId = modelId, partName = "HOUSING", defectCodeId, quantity = 1, productionOrderNumber = "NO-SUCH-ORDER" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var first = await Ok(inspector.PostJsonAsync(Defects, new
        {
            model3DId = modelId, partName = "HOUSING", markerPosition = "0,1,0", defectCodeId,
            reasonCode = "def-surface", quantity = 2, notes = "Crack at the port",
        }));
        first.GetProperty("severity").GetString().ShouldBe("Major");
        first.GetProperty("componentCode").GetString().ShouldBe("MDF-HOUSING");
        first.GetProperty("reasonCode").GetString().ShouldBe("DEF-SURFACE");
        first.GetProperty("status").GetString().ShouldBe("Open");
        var firstId = first.GetProperty("id").GetGuid();

        // A reason code allowed in another context only (scrap) is refused.
        (await inspector.PostJsonAsync(Defects, new { model3DId = modelId, partName = "HOUSING", defectCodeId, reasonCode = "SCRAP-TOOL", quantity = 1 }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var second = await Ok(inspector.PostJsonAsync(Defects, new
        {
            model3DId = modelId, partName = "HOUSING", markerPosition = "0.5,1,0", defectCodeId, severity = "Critical", quantity = 1, raiseNonconformance = true,
        }));
        second.GetProperty("nonconformanceNumber").GetString().ShouldStartWith("NC-");

        // The quality rule of MAT-SUPPLIER-DEFECT raises the nonconformance by itself; the defect is linked to it.
        var byRule = await Ok(inspector.PostJsonAsync(Defects, new
        {
            model3DId = modelId, partName = "COVER", markerPosition = "0,1.1,0", defectCodeId, reasonCode = "MAT-SUPPLIER-DEFECT", quantity = 1, raiseNonconformance = true,
        }));
        byRule.GetProperty("nonconformanceNumber").GetString().ShouldStartWith("NC-");
        byRule.GetProperty("nonconformanceNumber").GetString().ShouldNotBe(second.GetProperty("nonconformanceNumber").GetString());
        var third = await Ok(inspector.PostJsonAsync(Defects, new
        {
            model3DId = modelId, partName = "SHAFT", markerPosition = "0.4,0.6,0", defectCodeId, quantity = 1, reasonCode = "DEF-DIMENSION",
        }));
        var thirdId = third.GetProperty("id").GetGuid();

        // The operator may look but not record.
        (await operatorClient.GetAsync($"{Defects}/{firstId}")).StatusCode.ShouldBe(HttpStatusCode.OK);

        // ---- photo ----------------------------------------------------------------------------------------
        var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0 };
        (await inspector.PutAsync($"{Defects}/{firstId}/photo", Binary([1, 2, 3, 4, 5, 6, 7, 8, 9])))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var withPhoto = await Ok(inspector.PutAsync($"{Defects}/{firstId}/photo", Binary(pngBytes)));
        withPhoto.GetProperty("hasPhoto").GetBoolean().ShouldBeTrue();
        var photo = await operatorClient.GetAsync($"{Defects}/{firstId}/photo");
        photo.Content.Headers.ContentType!.MediaType.ShouldBe("image/png");
        (await photo.Content.ReadAsByteArrayAsync()).ShouldBe(pngBytes);

        // ---- NCR for an existing defect ------------------------------------------------------------------
        var linked = await Ok(inspector.PostAsync($"{Defects}/{firstId}/nonconformance", null));
        linked.GetProperty("nonconformanceNumber").GetString().ShouldStartWith("NC-");
        (await inspector.PostAsync($"{Defects}/{firstId}/nonconformance", null)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // ---- heat-map and Pareto ---------------------------------------------------------------------------
        var heatMap = await Ok(operatorClient.GetAsync($"{Defects}/models/{modelId}/heat-map?metric=DefectCount"));
        heatMap.GetProperty("totalDefects").GetInt32().ShouldBe(4);
        var parts = heatMap.GetProperty("parts").EnumerateArray().ToList();
        var housing = parts.First(entry => entry.GetProperty("partName").GetString() == "HOUSING");
        housing.GetProperty("defectCount").GetInt32().ShouldBe(2);
        housing.GetProperty("intensity").GetDouble().ShouldBe(1.0);
        housing.GetProperty("worstSeverity").GetString().ShouldBe("Critical");
        parts.First(entry => entry.GetProperty("partName").GetString() == "FLANGE").GetProperty("defectCount").GetInt32().ShouldBe(0);

        var pareto = await Ok(operatorClient.GetAsync($"{Defects}/models/{modelId}/pareto?groupBy=Component"));
        pareto[0].GetProperty("label").GetString().ShouldBe("HOUSING [MDF-HOUSING]");
        pareto[0].GetProperty("cumulativePercent").GetDouble().ShouldBe(50.0);
        pareto[pareto.GetArrayLength() - 1].GetProperty("cumulativePercent").GetDouble().ShouldBe(100.0);

        // A period in the future shows nothing.
        var future = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddDays(30).ToString("o"));
        var emptyHeatMap = await Ok(operatorClient.GetAsync($"{Defects}/models/{modelId}/heat-map?from={future}"));
        emptyHeatMap.GetProperty("totalDefects").GetInt32().ShouldBe(0);

        // ---- resolving and cancelling ---------------------------------------------------------------------
        (await operatorClient.PostJsonAsync($"{Defects}/{thirdId}/cancel", new { comment = "Recorded on the wrong part" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await inspector.PostJsonAsync($"{Defects}/{thirdId}/cancel", new { comment = "" }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var cancelled = await Ok(inspector.PostJsonAsync($"{Defects}/{thirdId}/cancel", new { comment = "Recorded on the wrong part" }));
        cancelled.GetProperty("status").GetString().ShouldBe("Cancelled");
        var resolved = await Ok(inspector.PostJsonAsync($"{Defects}/{firstId}/resolve", new { comment = "Housing scrapped" }));
        resolved.GetProperty("status").GetString().ShouldBe("Resolved");

        var afterClose = await Ok(operatorClient.GetAsync($"{Defects}/models/{modelId}/heat-map"));
        afterClose.GetProperty("totalDefects").GetInt32().ShouldBe(3); // the cancelled defect no longer counts
        var openOnly = await Ok(operatorClient.GetAsync($"{Defects}?modelId={modelId}&status=Open"));
        openOnly.GetProperty("items").GetArrayLength().ShouldBe(2);

        var summaries = await Ok(operatorClient.GetAsync($"{Defects}/models?search=MDF-PUMP"));
        summaries[0].GetProperty("mappedParts").GetInt32().ShouldBe(2);
        summaries[0].GetProperty("totalDefects").GetInt32().ShouldBe(3);
    }

    [Fact]
    public async Task The_choices_offer_defect_types_and_the_reason_list()
    {
        var admin = await factory.LoginAsync();

        var choices = await Ok(admin.GetAsync($"{Defects}/choices"));

        choices.GetProperty("reasons").EnumerateArray().Select(entry => entry.GetProperty("code").GetString()).ShouldContain("DEF-SURFACE");
        choices.GetProperty("defectTypes").EnumerateArray().Select(entry => entry.GetProperty("code").GetString()).ShouldContain(DemoDataSet.DefectCrackCode);
    }

    [Fact]
    public async Task The_demo_data_has_sample_models_with_mappings_and_defects()
    {
        var admin = await factory.LoginAsync();

        var summaries = await Ok(admin.GetAsync($"{Defects}/models?search=DEMO-SAMPLE"));

        var pump = summaries.EnumerateArray().First(entry => entry.GetProperty("modelCode").GetString() == DemoDataSet.SamplePumpModelCode);
        pump.GetProperty("totalDefects").GetInt32().ShouldBe(10);
        pump.GetProperty("partCount").GetInt32().ShouldBe(14);
        summaries.EnumerateArray().Sum(entry => entry.GetProperty("totalDefects").GetInt32()).ShouldBe(15);
        var pumpId = pump.GetProperty("model3DId").GetGuid();
        var heatMap = await Ok(admin.GetAsync($"{Defects}/models/{pumpId}/heat-map"));
        heatMap.GetProperty("parts").EnumerateArray()
            .First(entry => entry.GetProperty("partName").GetString() == "Pump housing")
            .GetProperty("defectCount").GetInt32().ShouldBe(4);
    }
}
