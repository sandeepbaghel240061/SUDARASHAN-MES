using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using MES.Domain.Models3D;
using MES.Shared.Help;

namespace MES.IntegrationTests;

/// <summary>3D models through the REST API: upload with checks, download with cache tag, links, annotations, permissions.</summary>
[Collection(nameof(ApiCollection))]
public class Model3DApiTests(MesApiFactory factory)
{
    private const string Models = "/api/v1/models-3d";

    private static ByteArrayContent Binary(byte[] bytes)
    {
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return content;
    }

    [Fact]
    public async Task A_model_is_uploaded_downloaded_linked_annotated_and_found_for_its_target()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "m3d.engineer", "ManufacturingEngineer");
        await TestUsers.CreateAsync(admin, "m3d.operator", "Operator");
        var engineer = await factory.LoginAsync("m3d.engineer", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("m3d.operator", TestUsers.Password);
        var file = DemoModelFactory.CreatePumpGlb();

        // Operators may look but not upload.
        (await operatorClient.PostAsync($"{Models}?code=OPX&name=X&revision=A&fileName=x.glb", Binary(file)))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // Files that are not GLB are refused with a readable message.
        var notAModel = await engineer.PostAsync($"{Models}?code=BAD-1&name=Bad&revision=A&fileName=bad.step", Binary(new byte[100]));
        notAModel.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var created = await engineer.PostAsync($"{Models}?code=M3D-TEST&name=Test%20pump&revision=A&fileName=pump.glb", Binary(file));
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var model = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement;
        var modelId = model.GetProperty("id").GetGuid();
        model.GetProperty("partNames").GetArrayLength().ShouldBe(8);
        (await engineer.PostAsync($"{Models}?code=m3d-test&name=Again&revision=A&fileName=pump.glb", Binary(file)))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // Download: same bytes, a cache tag, and 304 when the tag is sent back.
        var download = await operatorClient.GetAsync($"{Models}/{modelId}/file");
        download.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await download.Content.ReadAsByteArrayAsync()).ShouldBe(file);
        var entityTag = download.Headers.ETag!.Tag;
        var revalidate = new HttpRequestMessage(HttpMethod.Get, $"{Models}/{modelId}/file");
        revalidate.Headers.TryAddWithoutValidation("If-None-Match", entityTag);
        (await operatorClient.SendAsync(revalidate)).StatusCode.ShouldBe(HttpStatusCode.NotModified);

        // Links and the lookup used by the 3D buttons.
        (await engineer.PostJsonAsync($"{Models}/{modelId}/links", new { targetKind = "Operation", targetCode = "rt-9/10" }))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        (await engineer.PostJsonAsync($"{Models}/{modelId}/links", new { targetKind = "Operation", targetCode = "RT-9/10" }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var found = JsonDocument.Parse(await (await operatorClient.GetAsync($"{Models}/for-target?kind=Operation&code=RT-9/10"))
            .Content.ReadAsStringAsync()).RootElement;
        found.GetArrayLength().ShouldBe(1);
        found[0].GetProperty("code").GetString().ShouldBe("M3D-TEST");

        // Annotations: a step must highlight a part that exists.
        (await engineer.PostJsonAsync($"{Models}/{modelId}/annotations", new { stepNumber = 1, title = "Bad", highlightPart = "NO-PART" }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var withStep = await engineer.PostJsonAsync(
            $"{Models}/{modelId}/annotations",
            new { stepNumber = 1, title = "Fit shaft", instruction = "Push in", anchorPosition = "0,1,0", highlightPart = "SHAFT", cameraPosition = "3,2,1", cameraTarget = "0,0,0" });
        withStep.StatusCode.ShouldBe(HttpStatusCode.OK);

        // A retired model is no longer offered.
        (await engineer.PostJsonAsync($"{Models}/{modelId}/active", new { active = false })).StatusCode.ShouldBe(HttpStatusCode.OK);
        var afterRetire = JsonDocument.Parse(await (await operatorClient.GetAsync($"{Models}/for-target?kind=Operation&code=RT-9/10"))
            .Content.ReadAsStringAsync()).RootElement;
        afterRetire.GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task A_file_above_the_size_limit_is_refused()
    {
        var admin = await factory.LoginAsync();
        var tooBig = new byte[(51 * 1024 * 1024)];

        var response = await admin.PostAsync($"{Models}?code=M3D-BIG&name=Big&revision=A&fileName=big.glb", Binary(tooBig));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task The_demo_model_exists_with_its_steps()
    {
        var admin = await factory.LoginAsync();

        var response = await admin.GetAsync($"{Models}?search={DemoDataSet.PumpModelCode}");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldContain(DemoDataSet.PumpModelCode);
    }
}
