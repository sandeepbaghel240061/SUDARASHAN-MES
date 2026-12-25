using System.Net;
using System.Text.Json;
using MES.Licensing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace MES.IntegrationTests;

/// <summary>The licence is enforced by the API itself: modules, the read-only mode after expiry, and the counted limits.</summary>
[Collection(nameof(ApiCollection))]
public class LicenceApiTests(MesApiFactory factory)
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private static LicenceStatus StatusFor(DateTimeOffset validUntil, string[] features, int graceDays = 30, LicenceLimits? limits = null)
    {
        var payload = new LicencePayload
        {
            LicenceId = "LIC-IT-1",
            Customer = new LicenceCustomer { CustomerId = "IT", Name = "Integration Test Works" },
            ValidFromUtc = Now.AddYears(-2),
            ValidUntilUtc = validUntil,
            GraceDays = graceDays,
            Features = features.ToList(),
            Limits = limits ?? new LicenceLimits(),
        };
        return LicenceEvaluator.Evaluate(new LicenceEvaluationInput
        {
            NowUtc = Now,
            HasLicenceFile = true,
            Verification = new LicenceVerification(true, payload, new LicenceEnvelope(), "ok"),
            InstallationId = "MES-TEST",
            TrialStartedUtc = Now,
        });
    }

    private async Task<T> WithLicenceAsync<T>(LicenceStatus status, Func<Task<T>> body)
    {
        factory.TestLicence.Current = status;
        try
        {
            return await body();
        }
        finally
        {
            factory.TestLicence.Current = TestLicenceProvider.Everything;
        }
    }

    private static async Task<string> LicenceCodeAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        return document.RootElement.TryGetProperty("licenceCode", out var code) ? code.GetString() ?? "" : "";
    }

    [Fact]
    public async Task Every_route_of_the_api_belongs_to_a_known_module()
    {
        var routes = factory.Services.GetServices<EndpointDataSource>()
            .SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(endpoint => endpoint.RoutePattern.RawText ?? "")
            .Where(route => route.StartsWith("/api/v1", StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .ToList();

        var unclassified = routes.Where(route => !LicenceFeatures.ResolveApiPath(route).IsKnown).ToList();

        Assert.NotEmpty(routes);
        Assert.True(unclassified.Count == 0,
            "These routes belong to no licensable module (add their prefix to LicenceFeatures): " + string.Join(", ", unclassified));
        await Task.CompletedTask;
    }

    [Fact]
    public async Task A_module_that_is_not_in_the_licence_is_refused_with_a_clear_message()
    {
        var admin = await factory.LoginAsync();
        var licence = StatusFor(Now.AddDays(300), [LicenceFeatures.Production]);

        var (quality, production, own) = await WithLicenceAsync(licence, async () =>
            (await admin.GetAsync("/api/v1/quality/dashboard"),
             await admin.GetAsync("/api/v1/production/orders"),
             await admin.GetAsync("/api/v1/licence")));

        Assert.Equal(HttpStatusCode.Forbidden, quality.StatusCode);
        Assert.Equal("licence.feature_not_licensed", await LicenceCodeAsync(quality));
        Assert.Contains("Quality management", await quality.Content.ReadAsStringAsync());
        Assert.NotEqual("licence.feature_not_licensed", await LicenceCodeAsync(production));
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
    }

    [Fact]
    public async Task When_the_licence_has_ended_data_can_be_read_but_not_changed_and_nobody_is_locked_out()
    {
        var admin = await factory.LoginAsync();
        var ended = StatusFor(Now.AddDays(-100), LicenceFeatures.Licensable.Select(feature => feature.Code).ToArray(), graceDays: 30);
        Assert.Equal(LicenceMode.ReadOnly, ended.Mode);

        var results = await WithLicenceAsync(ended, async () => new
        {
            Read = await admin.GetAsync("/api/v1/organization/plants"),
            ReadModule = await admin.GetAsync("/api/v1/production/orders"),
            Write = await admin.PostJsonAsync("/api/v1/master-data/product-families", new { code = "LIC-RO", name = "Read only test" }),
            WriteModule = await admin.PostJsonAsync("/api/v1/quality/defect-codes", new { code = "LIC-RO", name = "Read only test" }),
            Login = await factory.CreateClient().PostJsonAsync("/api/v1/auth/login", new { userName = "admin", password = MesApiFactory.AdminPassword }),
            Licence = await admin.GetAsync("/api/v1/licence"),
        });

        Assert.Equal(HttpStatusCode.OK, results.Read.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, results.ReadModule.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, results.Write.StatusCode);
        Assert.Equal("licence.read_only", await LicenceCodeAsync(results.Write));
        Assert.Equal("licence.read_only", await LicenceCodeAsync(results.WriteModule));
        Assert.Equal(HttpStatusCode.OK, results.Login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, results.Licence.StatusCode);
        Assert.Equal("ReadOnly", (await results.Licence.JsonAsync()).GetProperty("mode").GetString());
    }

    [Fact]
    public async Task During_the_grace_period_everything_still_works()
    {
        var admin = await factory.LoginAsync();
        var inGrace = StatusFor(Now.AddDays(-5), LicenceFeatures.Licensable.Select(feature => feature.Code).ToArray(), graceDays: 30);
        Assert.Equal(LicenceMode.Grace, inGrace.Mode);

        var response = await WithLicenceAsync(inGrace, () => admin.PostJsonAsync(
            "/api/v1/master-data/product-families", new { code = "LIC-GRACE-" + Guid.NewGuid().ToString("N")[..6], name = "Grace test" }));

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        Assert.Equal("Grace", response.Headers.GetValues("X-Mes-Licence").Single());
    }

    [Fact]
    public async Task The_limits_of_the_licence_stop_adding_more_but_change_nothing_that_exists()
    {
        var admin = await factory.LoginAsync();
        var limited = StatusFor(
            Now.AddDays(300),
            LicenceFeatures.Licensable.Select(feature => feature.Code).ToArray(),
            limits: new LicenceLimits { MaxActiveUsers = 1, MaxPlants = 1, MaxMachines = 1 });

        var (user, plant) = await WithLicenceAsync(limited, async () =>
            (await admin.PostJsonAsync("/api/v1/users", new { userName = "limit.user", email = "limit.user@example.com", displayName = "Limit", password = "Test#Limit-12345", roles = Array.Empty<string>() }),
             await admin.PostJsonAsync("/api/v1/organization/plants", new { code = "LIMIT-PLANT", name = "Limit plant", level = "Plant" })));

        Assert.Equal(HttpStatusCode.Forbidden, user.StatusCode);
        Assert.Equal("licence.limit_users", await LicenceCodeAsync(user));
        Assert.Equal(HttpStatusCode.Forbidden, plant.StatusCode);
        Assert.Equal("licence.limit_plants", await LicenceCodeAsync(plant));

        // The existing data is untouched and the administrator can still sign in and read it.
        var plants = await WithLicenceAsync(limited, () => admin.GetAsync("/api/v1/organization/plants"));
        Assert.Equal(HttpStatusCode.OK, plants.StatusCode);
    }
}
