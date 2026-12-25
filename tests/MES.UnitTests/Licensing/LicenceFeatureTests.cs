using MES.Licensing;
using Shouldly;

namespace MES.UnitTests.Licensing;

public class LicenceFeatureTests
{
    [Theory]
    [InlineData("/api/v1/quality/inspections", LicenceFeatures.Quality)]
    [InlineData("/api/v1/production/orders", LicenceFeatures.Production)]
    [InlineData("/api/v1/production/operations/{operationId:guid}/checkpoints", LicenceFeatures.Quality)]
    [InlineData("/api/v1/production/orders/{orderId:guid}/material/issue", LicenceFeatures.Inventory)]
    [InlineData("/api/v1/inventory/stock", LicenceFeatures.Inventory)]
    [InlineData("/api/v1/traceability/genealogy", LicenceFeatures.Inventory)]
    [InlineData("/api/v1/machines", LicenceFeatures.MachineIntegration)]
    [InlineData("/api/v1/organization/machines", LicenceFeatures.Organization)]
    [InlineData("/api/v1/deployment/projects", LicenceFeatures.GlobalProcessManager)]
    [InlineData("/api/v1/auth/login", LicenceFeatures.Platform)]
    [InlineData("/api/v1/licence", LicenceFeatures.Platform)]
    [InlineData("/api/v1/edge/upload", LicenceFeatures.Platform)]
    [InlineData("/API/V1/Quality/Plans", LicenceFeatures.Quality)]
    public void An_api_path_belongs_to_one_module(string path, string expectedCode)
    {
        var match = LicenceFeatures.ResolveApiPath(path);

        match.IsKnown.ShouldBeTrue();
        match.Feature!.Code.ShouldBe(expectedCode);
    }

    [Fact]
    public void A_path_outside_the_catalog_is_not_known()
    {
        LicenceFeatures.ResolveApiPath("/api/v1/something-new/list").IsKnown.ShouldBeFalse();
        LicenceFeatures.ResolveApiPath("/").IsKnown.ShouldBeFalse();
    }

    [Theory]
    [InlineData("/quality/inspections", LicenceFeatures.Quality)]
    [InlineData("/serial-schemes", LicenceFeatures.Serialization)]
    [InlineData("/system/licence", LicenceFeatures.Platform)]
    [InlineData("/master-data/products", LicenceFeatures.MasterData)]
    public void A_portal_screen_belongs_to_one_module(string route, string expectedCode)
    {
        LicenceFeatures.ResolvePortalRoute(route).Feature!.Code.ShouldBe(expectedCode);
    }

    [Fact]
    public void No_prefix_is_claimed_by_two_modules()
    {
        var duplicates = LicenceFeatures.All
            .SelectMany(feature => feature.ApiPrefixes.Select(prefix => (prefix, feature.Code)))
            .GroupBy(entry => entry.prefix)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        duplicates.ShouldBeEmpty();
    }

    [Fact]
    public void Only_the_platform_stays_writable_when_the_licence_is_read_only()
    {
        LicenceFeatures.All.Where(feature => feature.WritableWhenReadOnly).Select(feature => feature.Code)
            .ShouldBe([LicenceFeatures.Platform]);
    }
}
