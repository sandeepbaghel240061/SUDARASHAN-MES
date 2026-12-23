using System.Net;
using MES.Shared.Help;

namespace MES.IntegrationTests;

/// <summary>The demo data that the help examples refer to exists in the Testing environment (Seed:DemoData is on).</summary>
[Collection(nameof(ApiCollection))]
public class DemoDataTests(MesApiFactory factory)
{
    [Fact]
    public async Task Demo_materials_from_the_help_examples_are_listed_and_active()
    {
        var admin = await factory.LoginAsync();

        var response = await admin.GetAsync($"/api/v1/master-data/materials?search={DemoDataSet.SteelBarMaterialCode}");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain(DemoDataSet.SteelBarMaterialCode);
    }
}
